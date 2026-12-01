using System;
using System.Linq;

namespace YRCC
{
    partial class YHSES
    {
        /// <summary>
        /// 多筆 32 byte S 變數一次最多可讀寫的筆數（手冊 178942-1CD 3.3.3.42）。
        /// 僅供參考，library 不檢查；超過時由控制器回傳錯誤碼。
        /// </summary>
        public const int PLURAL_STR32_MAX = 14;

        /// <summary>
        /// [RCC42] 多筆讀取 32 byte S 變數 (0x30C)
        /// </summary>
        /// <param name="start">起始變數編號（標準設定 0~99）</param>
        /// <param name="count">讀取筆數（手冊上限 14 筆；不符時由控制器回傳錯誤碼）</param>
        /// <param name="data">讀取到的資料；失敗時為空陣列</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        /// <exception cref="ArgumentOutOfRangeException">count 為負數</exception>
        public int ReadStr32DataPlural(ushort start, int count, out string[] data, out ushort err_code)
        {
            return ReadPlural(0x30C, start, count, 32,
                (d, i) => PendantEncoding.GetString(d, i, 32).TrimEnd('\0'), out data, out err_code);
        }

        /// <summary>
        /// [RCC42] 多筆寫入 32 byte S 變數 (0x30C)。每筆以 PendantEncoding 編碼，最多 32 bytes
        /// </summary>
        /// <param name="start">起始變數編號（標準設定 0~99）</param>
        /// <param name="data">要寫入的資料（手冊上限 14 筆；不符時由控制器回傳錯誤碼）</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        /// <exception cref="ArgumentNullException">data 為 null</exception>
        /// <exception cref="ArgumentException">任一筆超過 32 bytes</exception>
        public int WriteStr32DataPlural(ushort start, string[] data, out ushort err_code)
        {
            return WritePlural(0x30C, start, data, EncodePluralString32, out err_code);
        }

        private byte[] EncodePluralString32(string value)
        {
            var bytes = PendantEncoding.GetBytes(value ?? string.Empty);
            if (bytes.Length > 32)
            {
                //多筆時每筆固定佔 32 bytes，超過會讓後面每一筆錯位，因此必須在送出前擋下
                throw new ArgumentException("Each string must be at most 32 bytes in the pendant encoding.", "data");
            }
            return bytes.Concat(new byte[32 - bytes.Length]).ToArray();
        }
    }
}
