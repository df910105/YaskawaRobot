using System;
using System.Linq;
using YRCC.Packet;

namespace YRCC
{
    partial class YHSES
    {
        /// 本頁功能確認於 2022/10/26 by Willy

        /// <summary>
        /// [RCC16] 讀取機器人位置資料 (0x7F)
        /// </summary>
        /// <param name="number"></param>
        /// <param name="config"></param>
        /// <param name="err_code"></param>
        /// <returns></returns>
        public int ReadPosData(ushort number, ref Position config, out ushort err_code)
        {
            var req = new PacketReq(PacketHeader.HEADER_DIVISION_ROBOT_CONTROL, 0,
                0x7F, number, 0, 0x01,
                new byte[0], 0);
            var ans = Transmit(req.ToBytes(), PORT_ROBOT_CONTROL);
            err_code = ans.added_status;
            if (ans.status == ERROR_SUCCESS)
            {
                if (config == null) config = new Position();
                if (config.AxisData == null) config.AxisData = new Axis();
                config.DataType = ToUInt32OrZero(ans.data, 0);
                config.Figure = ToUInt32OrZero(ans.data, 4);
                config.ToolNumber = ToUInt32OrZero(ans.data, 8);
                config.UserCoordNumber = ToUInt32OrZero(ans.data, 12);
                config.ExtendedType = ToUInt32OrZero(ans.data, 16);
                config.AxisData.Axis_1 = ToInt32OrZero(ans.data, 20);
                config.AxisData.Axis_2 = ToInt32OrZero(ans.data, 24);
                config.AxisData.Axis_3 = ToInt32OrZero(ans.data, 28);
                config.AxisData.Axis_4 = ToInt32OrZero(ans.data, 32);
                config.AxisData.Axis_5 = ToInt32OrZero(ans.data, 36);
                config.AxisData.Axis_6 = ToInt32OrZero(ans.data, 40);
                config.AxisData.Axis_7 = ToInt32OrZero(ans.data, 44);
                config.AxisData.Axis_8 = ToInt32OrZero(ans.data, 48);
            }
            return ans.status;
        }

        /// <summary>
        /// [RCC16] 寫入機器人位置資料 (0x7F)
        /// </summary>
        /// <param name="number"></param>
        /// <param name="config"></param>
        /// <param name="err_code"></param>
        /// <returns></returns>
        /// <exception cref="ArgumentNullException">config 為 null</exception>
        public int WritePosData(ushort number, Position config, out ushort err_code)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            var bytes = ParsePositionDataBytes(config);
            var req = new PacketReq(PacketHeader.HEADER_DIVISION_ROBOT_CONTROL, 0,
                0x7F, number, 0, 0x02,
                bytes, (ushort)bytes.Length);
            var ans = Transmit(req.ToBytes(), PORT_ROBOT_CONTROL);
            err_code = ans.added_status;
            return ans.status;
        }

        private byte[] ParsePositionDataBytes(Position config)
        {
            var axis = config.AxisData ?? new Axis();
            return BitConverter.GetBytes(config.DataType)
                .Concat(BitConverter.GetBytes(config.Figure))
                .Concat(BitConverter.GetBytes(config.ToolNumber))
                .Concat(BitConverter.GetBytes(config.UserCoordNumber))
                .Concat(BitConverter.GetBytes(config.ExtendedType))
                .Concat(BitConverter.GetBytes(axis.Axis_1))
                .Concat(BitConverter.GetBytes(axis.Axis_2))
                .Concat(BitConverter.GetBytes(axis.Axis_3))
                .Concat(BitConverter.GetBytes(axis.Axis_4))
                .Concat(BitConverter.GetBytes(axis.Axis_5))
                .Concat(BitConverter.GetBytes(axis.Axis_6))
                .Concat(BitConverter.GetBytes(axis.Axis_7))
                .Concat(BitConverter.GetBytes(axis.Axis_8))
                .ToArray();
        }
    }
}
