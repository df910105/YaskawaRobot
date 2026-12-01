using YRCC.Packet;

namespace YRCC
{
    partial class YHSES
    {
        /// <summary>
        /// [RCC41] 讀取 32 byte 字串型 S 變數 (0x8C)
        /// </summary>
        /// <param name="number">變數編號（標準設定 0~99）</param>
        /// <param name="data">讀取到的字串（PendantEncoding）</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        public int ReadStr32Data(ushort number, ref string data, out ushort err_code)
        {
            var req = new PacketReq(PacketHeader.HEADER_DIVISION_ROBOT_CONTROL, 0,
                0x8C, number, 1, 0x0E,
                new byte[0], 0);
            var ans = Transmit(req.ToBytes(), PORT_ROBOT_CONTROL);
            err_code = ans.added_status;
            if (ans.status == ERROR_SUCCESS)
            {
                data = DecodePendantString(ans.data, 0, 32);
            }
            return ans.status;
        }

        /// <summary>
        /// [RCC41] 寫入 32 byte 字串型 S 變數 (0x8C)。超過 32 bytes 時由控制器回傳錯誤碼
        /// </summary>
        /// <param name="number">變數編號（標準設定 0~99）</param>
        /// <param name="data">要寫入的字串（PendantEncoding）</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        public int WriteStr32Data(ushort number, string data, out ushort err_code)
        {
            var bytes = PendantEncoding.GetBytes(data ?? string.Empty);
            var req = new PacketReq(PacketHeader.HEADER_DIVISION_ROBOT_CONTROL, 0,
                0x8C, number, 1, 0x10,
                bytes, (ushort)bytes.Length);
            var ans = Transmit(req.ToBytes(), PORT_ROBOT_CONTROL);
            err_code = ans.added_status;
            return ans.status;
        }
    }
}
