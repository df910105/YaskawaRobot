using System;
using System.Linq;
using YRCC.Packet;

namespace YRCC
{
    partial class YHSES
    {
        /// <summary>
        /// [RCC17] 讀取基底位置變數資料 (BP) (0x80)
        /// </summary>
        /// <param name="number">變數編號（標準設定 0~127）</param>
        /// <param name="config">基底位置資料（DataType: 0=Pulse, 16=基底座標 μm）</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        public int ReadBasePosData(ushort number, ref BasePosistion config, out ushort err_code)
        {
            try
            {
                var req = new PacketReq(PacketHeader.HEADER_DIVISION_ROBOT_CONTROL, 0,
                    0x80, number, 0, 0x01,
                    new byte[0], 0);
                var ans = Transmit(req.ToBytes(), PORT_ROBOT_CONTROL);
                err_code = ans.added_status;
                if (ans.status == ERROR_SUCCESS)
                {
                    if (config == null) config = new BasePosistion();
                    if (config.AxisData == null) config.AxisData = new Axis();
                    config.DataType = ans.data.Length >= 4 ? BitConverter.ToUInt32(ans.data, 0) : 0;
                    config.AxisData.Axis_1 = ans.data.Length >= 8 ? BitConverter.ToInt32(ans.data, 4) : 0;
                    config.AxisData.Axis_2 = ans.data.Length >= 12 ? BitConverter.ToInt32(ans.data, 8) : 0;
                    config.AxisData.Axis_3 = ans.data.Length >= 16 ? BitConverter.ToInt32(ans.data, 12) : 0;
                    config.AxisData.Axis_4 = ans.data.Length >= 20 ? BitConverter.ToInt32(ans.data, 16) : 0;
                    config.AxisData.Axis_5 = ans.data.Length >= 24 ? BitConverter.ToInt32(ans.data, 20) : 0;
                    config.AxisData.Axis_6 = ans.data.Length >= 28 ? BitConverter.ToInt32(ans.data, 24) : 0;
                    config.AxisData.Axis_7 = ans.data.Length >= 32 ? BitConverter.ToInt32(ans.data, 28) : 0;
                    config.AxisData.Axis_8 = ans.data.Length >= 36 ? BitConverter.ToInt32(ans.data, 32) : 0;
                }
                return ans.status;
            }
            catch (Exception)
            {
                throw;
            }
        }

        /// <summary>
        /// [RCC17] 寫入基底位置變數資料 (BP) (0x80)
        /// </summary>
        /// <param name="number">變數編號（標準設定 0~127）</param>
        /// <param name="config">基底位置資料（DataType: 0=Pulse, 16=基底座標 μm）</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        public int WriteBasePosData(ushort number, BasePosistion config, out ushort err_code)
        {
            try
            {
                var bytes = ParsePositionDataBytes(config);
                var req = new PacketReq(PacketHeader.HEADER_DIVISION_ROBOT_CONTROL, 0,
                    0x80, number, 0, 0x02,
                    bytes, (ushort)bytes.Length);
                var ans = Transmit(req.ToBytes(), PORT_ROBOT_CONTROL);
                err_code = ans.added_status;
                return ans.status;
            }
            catch (Exception)
            {
                throw;
            }
        }

        private byte[] ParsePositionDataBytes(BasePosistion config)
        {
            try
            {
                var axis = config.AxisData ?? new Axis();
                return BitConverter.GetBytes(config.DataType)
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
            catch (Exception)
            {
                throw;
            }
        }
    }

    /// <summary>
    /// 軸資訊，需自行轉換單位
    /// </summary>
    public class BasePosistion
    {
        /// <summary>
        /// 軸型態（0: Pulse, 16: 基底座標）
        /// </summary>
        public uint DataType = 0;

        /// <summary>
        /// 各軸座標資料
        /// </summary>
        public Axis AxisData = new Axis();

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public override string ToString()
        {
            return $"DataType: {DataType},\r\n" +
                $"AxisData:\r\n{AxisData}\r\n";
        }
    }
}
