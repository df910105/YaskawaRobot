using System;
using YRCC.Packet;

namespace YRCC
{
    partial class YHSES
    {
        /// <summary>
        /// [RCC45] 讀取變頻器溫度 (0x0413)。需系統軟體 YAS5.20-00 以後
        /// </summary>
        /// <remarks>
        /// 回傳值為控制器的原始 32bit 整數，手冊（178942-1CD 3.3.3.45）未定義單位，尚未經實機確認。
        /// </remarks>
        /// <param name="board_number">伺服板編號（1~8）</param>
        /// <param name="temperature">對應伺服板的變頻器溫度（原始值）</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        public int ReadConverterTemperature(ushort board_number, ref int temperature, out ushort err_code)
        {
            var req = new PacketReq(PacketHeader.HEADER_DIVISION_ROBOT_CONTROL, 0,
                0x0413, board_number, 1, 0x01,
                new byte[0], 0);
            var ans = Transmit(req.ToBytes(), PORT_ROBOT_CONTROL);
            err_code = ans.added_status;
            if (ans.status == ERROR_SUCCESS && ans.data.Length >= 4)
            {
                temperature = BitConverter.ToInt32(ans.data, 0);
            }
            return ans.status;
        }
    }
}
