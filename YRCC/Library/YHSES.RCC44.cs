using System;
using YRCC.Packet;

namespace YRCC
{
    partial class YHSES
    {
        /// <summary>
        /// [RCC44] 讀取再生電力量 (0x0412)。需系統軟體 YAS4.90-00 以後
        /// </summary>
        /// <param name="data">再生電力資料</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        public int ReadRegenerativePower(ref RegenerativePower data, out ushort err_code)
        {
            var req = new PacketReq(PacketHeader.HEADER_DIVISION_ROBOT_CONTROL, 0,
                0x0412, 1, 1, 0x01,
                new byte[0], 0);
            var ans = Transmit(req.ToBytes(), PORT_ROBOT_CONTROL);
            err_code = ans.added_status;
            if (ans.status == ERROR_SUCCESS)
            {
                if (data == null) data = new RegenerativePower();
                byte[] d = ans.data;
                data.EnabledBoards = d.Length >= 4 ? BitConverter.ToUInt32(d, 0) : 0;
                data.Status = d.Length >= 5 ? d[4] : (byte)0;
                data.Unit = d.Length >= 6 ? d[5] : (byte)0;
                for (int i = 0; i < data.Boards.Length; i++)
                {
                    int offset = 8 + i * 12;
                    data.Boards[i] = new RegenerativePowerBoard
                    {
                        Today = d.Length >= offset + 4 ? BitConverter.ToUInt32(d, offset) : 0,
                        Yesterday = d.Length >= offset + 8 ? BitConverter.ToUInt32(d, offset + 4) : 0,
                        Accumulated = d.Length >= offset + 12 ? BitConverter.ToUInt32(d, offset + 8) : 0
                    };
                }
            }
            return ans.status;
        }
    }

    /// <summary>
    /// 再生電力資料（RCC44, 0x0412）
    /// </summary>
    public class RegenerativePower
    {
        /// <summary>
        /// 再生電力有效的伺服控制板（bit0: 伺服板 1 ~ bit7: 伺服板 8，1 為有效）
        /// </summary>
        public uint EnabledBoards = 0;

        /// <summary>
        /// 狀態（0: 伺服 OFF, 1: 消耗電力中, 2: 再生電力中）
        /// </summary>
        public byte Status = 0;

        /// <summary>
        /// 電力單位（0: kWh, 1: 10 Wh (0.01 kWh)）
        /// </summary>
        public byte Unit = 0;

        /// <summary>
        /// 伺服控制板 1~8 的再生電力量（索引 0 為伺服板 1），單位見 <see cref="Unit"/>
        /// </summary>
        public RegenerativePowerBoard[] Boards = new RegenerativePowerBoard[8];

        /// <summary>
        ///
        /// </summary>
        /// <returns></returns>
        public override string ToString()
        {
            var text = $"EnabledBoards: 0x{EnabledBoards:X2}, Status: {Status}, Unit: {Unit}";
            for (int i = 0; i < Boards.Length; i++)
            {
                if (Boards[i] != null)
                {
                    text += $"\r\nBoard {i + 1}: {Boards[i]}";
                }
            }
            return text;
        }
    }

    /// <summary>
    /// 單一伺服控制板的再生電力量
    /// </summary>
    public class RegenerativePowerBoard
    {
        /// <summary>
        /// 今日再生電力量
        /// </summary>
        public uint Today = 0;

        /// <summary>
        /// 昨日再生電力量
        /// </summary>
        public uint Yesterday = 0;

        /// <summary>
        /// 累計再生電力量
        /// </summary>
        public uint Accumulated = 0;

        /// <summary>
        ///
        /// </summary>
        /// <returns></returns>
        public override string ToString()
        {
            return $"Today: {Today}, Yesterday: {Yesterday}, Accumulated: {Accumulated}";
        }
    }
}
