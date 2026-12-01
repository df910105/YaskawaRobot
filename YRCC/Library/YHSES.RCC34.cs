using System;
using System.Linq;

namespace YRCC
{
    partial class YHSES
    {
        /// <summary>
        /// 多筆 P 變數（機器人位置）一次最多可讀寫的筆數（手冊 178942-1CD 3.3.3.34）。
        /// 僅供參考，library 不檢查；超過時由控制器回傳錯誤碼（預期讀取為 A100/A101、寫入為 E49F，尚未實機確認）。
        /// </summary>
        public const int PLURAL_POS_MAX = 9;

        /// <summary>
        /// [RCC34] 多筆讀取 P 變數（機器人位置） (0x307)
        /// </summary>
        /// <param name="start">起始變數編號（標準設定 0~127）</param>
        /// <param name="count">讀取筆數（手冊上限 9 筆；不符時由控制器回傳錯誤碼）</param>
        /// <param name="data">讀取到的資料；失敗時為空陣列</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        /// <exception cref="ArgumentOutOfRangeException">count 為負數</exception>
        public int ReadPosDataPlural(ushort start, int count, out Posistion[] data, out ushort err_code)
        {
            return ReadPlural(0x307, start, count, 52,
                DecodePluralPosistion, out data, out err_code);
        }

        /// <summary>
        /// [RCC34] 多筆寫入 P 變數（機器人位置） (0x307)
        /// </summary>
        /// <param name="start">起始變數編號（標準設定 0~127）</param>
        /// <param name="data">要寫入的資料（手冊上限 9 筆；不符時由控制器回傳錯誤碼）</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        /// <exception cref="ArgumentNullException">data 為 null</exception>
        public int WritePosDataPlural(ushort start, Posistion[] data, out ushort err_code)
        {
            return WritePlural(0x307, start, data,
                EncodePluralPosistion, out err_code);
        }

        private static Posistion DecodePluralPosistion(byte[] data, int offset)
        {
            return new Posistion
            {
                DataType = BitConverter.ToUInt32(data, offset),
                Figure = BitConverter.ToUInt32(data, offset + 4),
                ToolNumber = BitConverter.ToUInt32(data, offset + 8),
                UserCoordNumber = BitConverter.ToUInt32(data, offset + 12),
                ExtendedType = BitConverter.ToUInt32(data, offset + 16),
                AxisData = DecodePluralAxis(data, offset + 20)
            };
        }

        private byte[] EncodePluralPosistion(Posistion value)
        {
            if (value == null) throw new ArgumentException("Position elements must not be null.", "data");
            if (value.AxisData != null) return ParsePositionDataBytes(value);
            return ParsePositionDataBytes(new Posistion
            {
                DataType = value.DataType,
                Figure = value.Figure,
                ToolNumber = value.ToolNumber,
                UserCoordNumber = value.UserCoordNumber,
                ExtendedType = value.ExtendedType,
                AxisData = new Axis()
            });
        }

        private static Axis DecodePluralAxis(byte[] data, int offset)
        {
            return new Axis
            {
                Axis_1 = BitConverter.ToInt32(data, offset),
                Axis_2 = BitConverter.ToInt32(data, offset + 4),
                Axis_3 = BitConverter.ToInt32(data, offset + 8),
                Axis_4 = BitConverter.ToInt32(data, offset + 12),
                Axis_5 = BitConverter.ToInt32(data, offset + 16),
                Axis_6 = BitConverter.ToInt32(data, offset + 20),
                Axis_7 = BitConverter.ToInt32(data, offset + 24),
                Axis_8 = BitConverter.ToInt32(data, offset + 28)
            };
        }
    }
}
