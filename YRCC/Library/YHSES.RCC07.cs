using System;
using YRCC.Packet;

namespace YRCC
{
    partial class YHSES
    {
        /// <summary>
        /// [RCC07] 讀取位置偏差資料 (0x76)
        /// </summary>
        /// <param name="robot_number">控制群組編號（1~8: R1~R8 機器人軸, 11~18: B1~B8 基底軸, 21~44: S1~S24 站台軸）</param>
        /// <param name="data">各軸位置偏差資料（單位：pulse）</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        public int ReadPosErrorData(ushort robot_number, ref Axis data, out ushort err_code)
        {
            try
            {
                var req = new PacketReq(PacketHeader.HEADER_DIVISION_ROBOT_CONTROL, 0,
                    0x76, robot_number, 0, 0x01,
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
            catch (Exception)
            {
                throw;
            }
        }
    }
}
