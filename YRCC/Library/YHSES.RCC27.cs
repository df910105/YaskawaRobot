using System;
using System.Linq;

namespace YRCC
{
    partial class YHSES
    {
        /// <summary>
        /// 多筆 I/O 資料一次最多可讀寫的筆數（手冊 178942-1CD 3.3.3.27）。
        /// 僅供參考，library 不檢查；超過時由控制器回傳錯誤碼（預期讀取為 A100/A101、寫入為 E49F，尚未實機確認）。
        /// </summary>
        public const int PLURAL_IO_MAX = 474;

        /// <summary>
        /// [RCC27] 多筆讀取 I/O 資料 (0x300)
        /// </summary>
        /// <param name="start">起始 I/O 編號（例如 1~512 一般輸入、1001~1512 一般輸出、2701~2956 網路輸入），每筆為 8 個訊號組成的 1 byte</param>
        /// <param name="count">讀取筆數（手冊上限 474 筆，且須為 2 的倍數；不符時由控制器回傳錯誤碼）</param>
        /// <param name="data">讀取到的資料；失敗時為空陣列</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        /// <exception cref="ArgumentOutOfRangeException">count 為負數</exception>
        public int ReadIODataPlural(ushort start, int count, out byte[] data, out ushort err_code)
        {
            return ReadPlural(0x300, start, count, 1,
                (d, i) => d[i], out data, out err_code);
        }

        /// <summary>
        /// [RCC27] 多筆寫入 I/O 資料 (0x300)。只有網路輸入訊號 (2701~2956) 可寫入
        /// </summary>
        /// <param name="start">起始 I/O 編號（例如 1~512 一般輸入、1001~1512 一般輸出、2701~2956 網路輸入），每筆為 8 個訊號組成的 1 byte</param>
        /// <param name="data">要寫入的資料（手冊上限 474 筆，且須為 2 的倍數；不符時由控制器回傳錯誤碼）</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        /// <exception cref="ArgumentNullException">data 為 null</exception>
        public int WriteIODataPlural(ushort start, byte[] data, out ushort err_code)
        {
            return WritePlural(0x300, start, data,
                v => new[] { v }, out err_code);
        }
    }
}
