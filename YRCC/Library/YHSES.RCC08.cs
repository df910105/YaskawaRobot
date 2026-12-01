using System;
using YRCC.Packet;

namespace YRCC
{
    partial class YHSES
    {
        /// <summary>
        /// [RCC08] 讀取扭力資料 (0x77)
        /// </summary>
        /// <remarks>
        /// <para>回傳值為控制器的原始 32bit 有號整數。手冊（178942-1CD 3.3.3.8）未定義單位與比例，
        /// 尚未經實機確認，請勿直接當作 N·m 或額定扭力 % 使用。</para>
        /// <para>軸順序依「軸構成資訊讀取」(RCC05) 的順序排列；不存在的軸不留空位，後面的軸會往前補，
        /// 因此 Axis_n 代表「第 n 個存在的軸」，不一定是實體第 n 軸，多出來的欄位為 0。</para>
        /// </remarks>
        /// <param name="robot_number">控制群組編號（1~8: R1~R8 機器人軸, 11~18: B1~B8 基底軸, 21~44: S1~S24 站台軸）</param>
        /// <param name="data">各軸扭力資料（原始值，單位未定義）</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        public int ReadTorqueData(ushort robot_number, ref Axis data, out ushort err_code)
        {
            var req = new PacketReq(PacketHeader.HEADER_DIVISION_ROBOT_CONTROL, 0,
                0x77, robot_number, 0, 0x01,
                new byte[0], 0);
            var ans = Transmit(req.ToBytes(), PORT_ROBOT_CONTROL);
            err_code = ans.added_status;
            if (ans.status == ERROR_SUCCESS)
            {
                if (data == null) data = new Axis();
                data.Axis_1 = ans.data.Length >= 4 ? BitConverter.ToInt32(ans.data, 0) : 0;
                data.Axis_2 = ans.data.Length >= 8 ? BitConverter.ToInt32(ans.data, 4) : 0;
                data.Axis_3 = ans.data.Length >= 12 ? BitConverter.ToInt32(ans.data, 8) : 0;
                data.Axis_4 = ans.data.Length >= 16 ? BitConverter.ToInt32(ans.data, 12) : 0;
                data.Axis_5 = ans.data.Length >= 20 ? BitConverter.ToInt32(ans.data, 16) : 0;
                data.Axis_6 = ans.data.Length >= 24 ? BitConverter.ToInt32(ans.data, 20) : 0;
                data.Axis_7 = ans.data.Length >= 28 ? BitConverter.ToInt32(ans.data, 24) : 0;
                data.Axis_8 = ans.data.Length >= 32 ? BitConverter.ToInt32(ans.data, 28) : 0;
            }
            return ans.status;
        }
    }
}
