using System;
using System.IO;
using YRCC.Packet;

namespace YRCC
{
    partial class YHSES
    {
        /// <summary>
        /// [FCC01] 刪除控制器內的檔案 (Service 0x09)
        /// </summary>
        /// <param name="fileName">要刪除的檔案名稱（例如 "TESTJOB.JBI"）</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        public int FileDelete(string fileName, out ushort err_code)
        {
            try
            {
                byte[] bytes = utf_8.GetBytes(fileName ?? string.Empty);
                var req = new PacketReq(PacketHeader.HEADER_DIVISION_FILE_CONTROL, 0,
                    0x00, 0x00, 0x00, 0x09,
                    bytes, (ushort)bytes.Length);
                var ans = Transmit(req.ToBytes(), PORT_FILE_CONTROL);
                err_code = ans.added_status;
                return ans.status;
            }
            catch (Exception)
            {
                throw;
            }
        }

        /// <summary>
        /// [FCC01] 取得控制器內的檔案清單 (Service 0x32)
        /// </summary>
        /// <param name="pattern">檔案篩選條件（如 "*.JBI"、"*.DAT"、"*.CND"、"*.PRM"、"*.SYS"、"*.LST"、"*.*" 或空字串）</param>
        /// <param name="fileList">取得的檔案名稱陣列</param>
        /// <param name="err_code">附加錯誤碼（注意：即使狀態碼為 0，若無符合檔案仍可能回傳 0xE2A7）</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        public int FileList(string pattern, out string[] fileList, out ushort err_code)
        {
            try
            {
                fileList = new string[0];
                byte[] requestData = utf_8.GetBytes(pattern ?? string.Empty);
                var ans = ReceiveFileBlocks(0x32, requestData, out byte[] received);
                err_code = ans.added_status;
                if (ans.status == ERROR_SUCCESS && received.Length > 0)
                {
                    string raw = utf_8.GetString(received);
                    fileList = raw.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                }
                return ans.status;
            }
            catch (Exception)
            {
                throw;
            }
        }

        /// <summary>
        /// [FCC01] 從控制器下載檔案 (File Saving, Service 0x16)
        /// </summary>
        /// <param name="fileName">控制器上的檔案名稱（例如 "TESTJOB.JBI" 或批次備份 "/SPDRV/CMOSBK.BIN"）</param>
        /// <param name="data">下載的原始檔案位元組</param>
        /// <param name="err_code">附加錯誤碼（注意：即使狀態碼為 0，若檔案不存在或大小為 0 仍可能回傳 0xE29C）</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        public int FileSave(string fileName, out byte[] data, out ushort err_code)
        {
            try
            {
                byte[] requestData = utf_8.GetBytes(fileName ?? string.Empty);
                var ans = ReceiveFileBlocks(0x16, requestData, out data);
                err_code = ans.added_status;
                return ans.status;
            }
            catch (Exception)
            {
                throw;
            }
        }

        /// <summary>
        /// [FCC01] 從控制器下載檔案並儲存至本機路徑 (File Saving, Service 0x16)
        /// </summary>
        /// <param name="remoteFileName">控制器上的檔案名稱（例如 "TESTJOB.JBI"）</param>
        /// <param name="localFilePath">要儲存的本機檔案路徑</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        public int FileSave(string remoteFileName, string localFilePath, out ushort err_code)
        {
            int status = FileSave(remoteFileName, out byte[] data, out err_code);
            if (status == ERROR_SUCCESS && err_code == 0)
            {
                File.WriteAllBytes(localFilePath, data);
            }
            return status;
        }

        /// <summary>
        /// [FCC01] 上傳檔案至控制器 (File Loading, Service 0x15)
        /// </summary>
        /// <param name="fileName">上傳至控制器的檔案名稱（例如 "TESTJOB.JBI"）</param>
        /// <param name="data">要上傳的檔案內容位元組</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        public int FileLoad(string fileName, byte[] data, out ushort err_code)
        {
            try
            {
                byte[] requestData = utf_8.GetBytes(fileName ?? string.Empty);
                var ans = SendFileBlocks(0x15, requestData, data);
                err_code = ans.added_status;
                return ans.status;
            }
            catch (Exception)
            {
                throw;
            }
        }

        /// <summary>
        /// [FCC01] 從本機路徑讀取檔案並上傳至控制器 (File Loading, Service 0x15)
        /// </summary>
        /// <param name="remoteFileName">上傳至控制器的檔案名稱（例如 "TESTJOB.JBI"）</param>
        /// <param name="localFilePath">要讀取的本機檔案路徑</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        public int FileLoad(string remoteFileName, string localFilePath, out ushort err_code)
        {
            byte[] data = File.ReadAllBytes(localFilePath);
            return FileLoad(remoteFileName, data, out err_code);
        }
    }
}
