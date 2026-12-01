using YRCC.Packet;

namespace YRCC
{
    partial class YHSES
    {
        /// <summary>
        /// [RCC38] 讀取歷史異常資訊，含 sub code 字串 (0x30B)
        /// </summary>
        /// <param name="alarm_number">
        /// 1~100: 重故障, 1001~1100: 輕故障, 2001~2100: 使用者警報（系統）,
        /// 3001~3100: 使用者警報（使用者）, 4001~4100: 離線警報
        /// </param>
        /// <param name="alarm">異常資訊</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        public int ReadAlarmHistoryWithSubCode(ushort alarm_number, ref SubCodeAlarmData alarm, out ushort err_code)
        {
            var req = new PacketReq(PacketHeader.HEADER_DIVISION_ROBOT_CONTROL, 0,
                0x30B, alarm_number, 0, 0x01,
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
    }
}
