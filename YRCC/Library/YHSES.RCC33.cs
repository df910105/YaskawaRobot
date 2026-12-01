using System;
using System.Linq;

namespace YRCC
{
    partial class YHSES
    {
        /// <summary>
        /// 多筆 S 變數（16 byte 字串）一次最多可讀寫的筆數（手冊 178942-1CD 3.3.3.33）。
        /// 僅供參考，library 不檢查；超過時由控制器回傳錯誤碼（預期讀取為 A100/A101、寫入為 E49F，尚未實機確認）。
        /// </summary>
        public const int PLURAL_STR_MAX = 29;

        /// <summary>
        /// [RCC33] 多筆讀取 S 變數（16 byte 字串） (0x306)
        /// </summary>
        /// <param name="start">起始變數編號（標準設定 0~99）</param>
        /// <param name="count">讀取筆數（手冊上限 29 筆；不符時由控制器回傳錯誤碼）</param>
        /// <param name="data">讀取到的資料；失敗時為空陣列</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        /// <exception cref="ArgumentOutOfRangeException">count 為負數</exception>
        public int ReadStrDataPlural(ushort start, int count, out string[] data, out ushort err_code)
        {
            return ReadPlural(0x306, start, count, 16,
                DecodePluralString, out data, out err_code);
        }

        /// <summary>
        /// [RCC33] 多筆寫入 S 變數（16 byte 字串） (0x306)。每筆以 PendantEncoding 編碼，最多 16 bytes
        /// </summary>
        /// <param name="start">起始變數編號（標準設定 0~99）</param>
        /// <param name="data">要寫入的資料（手冊上限 29 筆；不符時由控制器回傳錯誤碼）</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        /// <exception cref="ArgumentNullException">data 為 null</exception>
        public int WriteStrDataPlural(ushort start, string[] data, out ushort err_code)
        {
            return WritePlural(0x306, start, data,
                EncodePluralString, out err_code);
        }

        private string DecodePluralString(byte[] data, int offset)
        {
            return PendantEncoding.GetString(data, offset, 16).TrimEnd('\0');
        }

        private byte[] EncodePluralString(string value)
        {
            var bytes = PendantEncoding.GetBytes(value ?? string.Empty);
            if (bytes.Length > 16)
            {
                //多筆時每筆固定佔 16 bytes，超過會讓後面每一筆錯位，因此必須在送出前擋下
                throw new ArgumentException("Each string must be at most 16 bytes in the pendant encoding.", "data");
            }
            return bytes.Concat(new byte[16 - bytes.Length]).ToArray();
        }
    }
}
