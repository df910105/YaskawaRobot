using System;
using System.Linq;

namespace YRCC
{
    partial class YHSES
    {
        /// <summary>
        /// 多筆 BP 變數（基底位置）一次最多可讀寫的筆數（手冊 178942-1CD 3.3.3.35）。
        /// 僅供參考，library 不檢查；超過時由控制器回傳錯誤碼（預期讀取為 A100/A101、寫入為 E49F，尚未實機確認）。
        /// </summary>
        public const int PLURAL_BASE_POS_MAX = 13;

        /// <summary>
        /// [RCC35] 多筆讀取 BP 變數（基底位置） (0x308)
        /// </summary>
        /// <param name="start">起始變數編號（標準設定 0~127）</param>
        /// <param name="count">讀取筆數（手冊上限 13 筆；不符時由控制器回傳錯誤碼）</param>
        /// <param name="data">讀取到的資料；失敗時為空陣列</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        /// <exception cref="ArgumentOutOfRangeException">count 為負數</exception>
        public int ReadBasePosDataPlural(ushort start, int count, out BasePosistion[] data, out ushort err_code)
        {
            return ReadPlural(0x308, start, count, 36,
                DecodePluralBasePosistion, out data, out err_code);
        }

        /// <summary>
        /// [RCC35] 多筆寫入 BP 變數（基底位置） (0x308)
        /// </summary>
        /// <param name="start">起始變數編號（標準設定 0~127）</param>
        /// <param name="data">要寫入的資料（手冊上限 13 筆；不符時由控制器回傳錯誤碼）</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        /// <exception cref="ArgumentNullException">data 為 null</exception>
        public int WriteBasePosDataPlural(ushort start, BasePosistion[] data, out ushort err_code)
        {
            return WritePlural(0x308, start, data,
                EncodePluralBasePosistion, out err_code);
        }

        private static BasePosistion DecodePluralBasePosistion(byte[] data, int offset)
        {
            return new BasePosistion
            {
                DataType = BitConverter.ToUInt32(data, offset),
                AxisData = DecodePluralAxis(data, offset + 4)
            };
        }

        private byte[] EncodePluralBasePosistion(BasePosistion value)
        {
            if (value == null) throw new ArgumentException("Position elements must not be null.", "data");
            return ParsePositionDataBytes(value);
        }
    }
}
