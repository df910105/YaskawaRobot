using System;
using System.Linq;

namespace YRCC
{
    partial class YHSES
    {
        /// <summary>
        /// 多筆 R 變數一次最多可讀寫的筆數（手冊 178942-1CD 3.3.3.32）。
        /// 僅供參考，library 不檢查；超過時由控制器回傳錯誤碼（預期讀取為 A100/A101、寫入為 E49F，尚未實機確認）。
        /// </summary>
        public const int PLURAL_REAL_MAX = 118;

        /// <summary>
        /// [RCC32] 多筆讀取 R 變數 (0x305)
        /// </summary>
        /// <param name="start">起始變數編號（標準設定 0~99）</param>
        /// <param name="count">讀取筆數（手冊上限 118 筆；不符時由控制器回傳錯誤碼）</param>
        /// <param name="data">讀取到的資料；失敗時為空陣列</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        /// <exception cref="ArgumentOutOfRangeException">count 為負數</exception>
        public int ReadRealDataPlural(ushort start, int count, out float[] data, out ushort err_code)
        {
            return ReadPlural(0x305, start, count, 4,
                BitConverter.ToSingle, out data, out err_code);
        }

        /// <summary>
        /// [RCC32] 多筆寫入 R 變數 (0x305)
        /// </summary>
        /// <param name="start">起始變數編號（標準設定 0~99）</param>
        /// <param name="data">要寫入的資料（手冊上限 118 筆；不符時由控制器回傳錯誤碼）</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        /// <exception cref="ArgumentNullException">data 為 null</exception>
        public int WriteRealDataPlural(ushort start, float[] data, out ushort err_code)
        {
            return WritePlural(0x305, start, data,
                BitConverter.GetBytes, out err_code);
        }
    }
}
