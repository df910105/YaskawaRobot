using System;
using System.Linq;

namespace YRCC
{
    partial class YHSES
    {
        /// <summary>
        /// 多筆暫存器資料一次最多可讀寫的筆數（手冊 178942-1CD 3.3.3.28）。
        /// 僅供參考，library 不檢查；超過時由控制器回傳錯誤碼（預期讀取為 A100/A101、寫入為 E49F，尚未實機確認）。
        /// </summary>
        public const int PLURAL_REG_MAX = 237;

        /// <summary>
        /// [RCC28] 多筆讀取暫存器資料 (0x301)
        /// </summary>
        /// <param name="start">起始暫存器編號（0~999，可寫入範圍 0~559）</param>
        /// <param name="count">讀取筆數（手冊上限 237 筆；不符時由控制器回傳錯誤碼）</param>
        /// <param name="data">讀取到的資料；失敗時為空陣列</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        /// <exception cref="ArgumentOutOfRangeException">count 為負數</exception>
        public int ReadRegDataPlural(ushort start, int count, out ushort[] data, out ushort err_code)
        {
            return ReadPlural(0x301, start, count, 2,
                BitConverter.ToUInt16, out data, out err_code);
        }

        /// <summary>
        /// [RCC28] 多筆寫入暫存器資料 (0x301)。可寫入範圍為 0~559
        /// </summary>
        /// <param name="start">起始暫存器編號（0~999，可寫入範圍 0~559）</param>
        /// <param name="data">要寫入的資料（手冊上限 237 筆；不符時由控制器回傳錯誤碼）</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        /// <exception cref="ArgumentNullException">data 為 null</exception>
        public int WriteRegDataPlural(ushort start, ushort[] data, out ushort err_code)
        {
            return WritePlural(0x301, start, data,
                BitConverter.GetBytes, out err_code);
        }
    }
}
