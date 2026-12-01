using System;
using System.Linq;
using YRCC.Packet;

namespace YRCC
{
    partial class YHSES
    {
        /// <summary>
        /// [RCC37] 讀取目前異常資訊，含 sub code 字串 (0x30A)
        /// </summary>
        /// <param name="last_number">1: 最新, 2~4: 第 2~4 新的異常（教導盒同時最多顯示 4 筆）</param>
        /// <param name="alarm">異常資訊</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        public int ReadAlarmDataWithSubCode(ushort last_number, ref SubCodeAlarmData alarm, out ushort err_code)
        {
            var req = new PacketReq(PacketHeader.HEADER_DIVISION_ROBOT_CONTROL, 0,
                0x30A, last_number, 0, 0x01,
                new byte[0], 0);
            var ans = Transmit(req.ToBytes(), PORT_ROBOT_CONTROL);
            err_code = ans.added_status;
            if (ans.status == ERROR_SUCCESS)
            {
                if (alarm == null) alarm = new SubCodeAlarmData();
                SubCodeAlarmDataDecode(alarm, ans.data);
            }
            return ans.status;
        }

        /// <summary>
        /// 解碼含 sub code 的異常資料：前 60 bytes 與 RCC01 相同，
        /// 之後為 sub code 附加資訊 (16)、sub code 字串 (96)、反白資訊 (96)。
        /// </summary>
        private void SubCodeAlarmDataDecode(SubCodeAlarmData alarm, byte[] packetData)
        {
            AlarmDataDecode(alarm, packetData);
            alarm.SubCodeInfo = DecodePendantString(packetData, 60, 16);
            alarm.SubCodeData = DecodePendantString(packetData, 76, 96);
            alarm.SubCodeReverse = DecodePendantString(packetData, 172, 96);
        }

        private string DecodePendantString(byte[] data, int offset, int length)
        {
            return PendantEncoding.GetString(data.Skip(offset).Take(length).ToArray()).TrimEnd('\0');
        }
    }

    /// <summary>
    /// 含 sub code 字串的異常資訊（RCC37 / RCC38）
    /// </summary>
    public class SubCodeAlarmData : AlarmData
    {
        /// <summary>
        /// Sub code 附加資訊字串（例如 [SV#1] 表示伺服板 1、[FSU#1(CPU#1)] 表示安全板 1 的 CPU#1）
        /// </summary>
        public string SubCodeInfo = string.Empty;

        /// <summary>
        /// Sub code 字串（例如 [SLURBT]、[R1]）
        /// </summary>
        public string SubCodeData = string.Empty;

        /// <summary>
        /// Sub code 字串的反白資訊（一般字元為 0、反白字元為 1）
        /// </summary>
        public string SubCodeReverse = string.Empty;

        /// <summary>
        ///
        /// </summary>
        /// <returns></returns>
        public override string ToString()
        {
            return base.ToString() + "\r\n" +
                $"SubCodeInfo: {SubCodeInfo}, " +
                $"SubCodeData: {SubCodeData}, " +
                $"SubCodeReverse: {SubCodeReverse}";
        }
    }
}
