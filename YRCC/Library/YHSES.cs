using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using YRCC.Packet;

/***
 * 
 * YASKAWA High Speed Ethernet Server Functions (C#)
 * 
 * This C# Library is implement from YASKAWA High Speed Ethernet Server, 
 * which is a UDP base robot control protocal provide by YASKAWA.
 * 
 * This program is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; 
 * without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  
 * See the GNU General Public License for more details.
 * 
 * Authors:
 *    Willy Wu <df910105@gmail.com>
 * 
 * Greatest Thanks To:
 *    Hsinko Yu <hsinkoyu@fih-foxconn.com>
 *    Ref: https://github.com/hsinkoyu/fs100
 *    
 ***/

namespace YRCC
{
    /// <summary>
    /// YASKAWA High Speed Ethernet Server Functions (C#)
    /// </summary>
    public sealed partial class YHSES : IDisposable
    {
        #region -- Field --

        static YHSES()
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        }

        Socket socket = new Socket(SocketType.Dgram, ProtocolType.Udp);
        EndPoint endPoint;

        private readonly object SocketLock = new object();
        readonly Encoding ascii = Encoding.ASCII;
        readonly Encoding utf_8 = Encoding.UTF8;
        #endregion

        #region -- Constant --

        const int TRANSMISSION_SEND = 1;
        const int TRANSMISSION_SEND_AND_RECV = 2;

        const int ERROR_SUCCESS = 0;
        const int ERROR_CONNECTION = 1;

        /// <summary>
        /// Ex:2011/10/10 15:49
        /// </summary>
        const string DATE_PATTERN = @"yyyy/MM/dd HH\:mm";

        #endregion

        #region -- Property --

        /// <summary>
        /// Robot IP
        /// </summary>
        public string IP { get; private set; }

        /// <summary>
        /// 逾時設定(ms)
        /// </summary>
        public int TimeOut { get; private set; }

        /// <summary>
        /// 手臂控制埠，預設10040
        /// </summary>
        public int PORT_ROBOT_CONTROL { get; set; } = 10040;

        /// <summary>
        /// 檔案傳輸埠，預設10041
        /// </summary>
        public int PORT_FILE_CONTROL { get; set; } = 10041;

        /// <summary>
        /// 連線是否正常? (測試中)
        /// </summary>
        public bool IsConnectOK { get; private set; } = false;

        /// <summary>
        /// Encoding used for pendant-language-dependent fields (alarm name, DisplayMessage, string variables).
        /// Must match the language configured on the controller's teach pendant.
        /// Defaults to big5 (Traditional Chinese) for backward compatibility.
        /// </summary>
        public Encoding PendantEncoding { get; set; }

        /// <summary>
        /// 是否允許送出會使機器人實際移動的指令（<see cref="MoveCartesian"/>、<see cref="MovePulse"/>）。預設為 false。
        /// 未啟用時呼叫移動指令會丟出 <see cref="InvalidOperationException"/>，且不會送出任何封包。
        /// 移動指令為實驗性功能，尚未經實機驗證，啟用前請確認工作範圍淨空、以低速測試並準備好緊急停止。
        /// </summary>
        public bool EnableMotionCommands { get; set; } = false;

        #endregion

        /// <summary>
        /// YASKAWA High Speed Ethernet Server
        /// </summary>
        /// <param name="ip">IP位址 ex."192.168.255.1"</param>
        /// <param name="timeout">連線逾時</param>
        /// <param name="pendantEncoding">
        /// Encoding matching the controller's teach pendant language. Defaults to big5 if not provided.
        /// </param>
        public YHSES(string ip, int timeout = 800, Encoding pendantEncoding = null)
        {
            IP = ip;
            TimeOut = timeout;
            socket.ReceiveTimeout = TimeOut;
            socket.SendTimeout = TimeOut;
            PendantEncoding = pendantEncoding ?? Encoding.GetEncoding("big5");
        }

        private void Connect(int port)
        {
            if (!socket.Connected)
            {
                socket.Dispose();
                socket = new Socket(SocketType.Dgram, ProtocolType.Udp)
                {
                    ReceiveTimeout = TimeOut,
                    SendTimeout = TimeOut
                };
            }
            endPoint = new IPEndPoint(IPAddress.Parse(IP), port);
            socket.Connect(endPoint);
        }

        /// <summary>
        /// Release the underlying socket.
        /// </summary>
        public void Dispose()
        {
            lock (SocketLock)
            {
                Disconnect();
            }
        }

        private void Disconnect()
        {
            if (socket != null)
            {
                socket.Close();
                socket.Dispose();
            }
        }

        /// <summary>
        /// 送出多筆讀寫 (Plural) 請求。資料區為「筆數 (4 bytes)」+ 寫入資料（讀取時為空）。
        /// Attribute 固定為 0，Service 0x33 為讀取、0x34 為寫入。
        /// 筆數上限、倍數、封包大小等規則交由控制器判斷並回傳錯誤碼，這裡不檢查。
        /// </summary>
        private PacketAns TransmitPlural(ushort command, ushort start, byte service, int count, byte[] values)
        {
            byte[] data = BitConverter.GetBytes((uint)count)
                .Concat(values ?? new byte[0])
                .ToArray();
            var req = new PacketReq(PacketHeader.HEADER_DIVISION_ROBOT_CONTROL, 0,
                command, start, 0, service,
                data, (ushort)data.Length);
            return Transmit(req.ToBytes(), PORT_ROBOT_CONTROL);
        }

        /// <summary>
        /// 多筆讀取 (Service 0x33)。回應資料區為「筆數 (4 bytes)」+ 每筆 elementSize bytes 的資料。
        /// </summary>
        /// <param name="command">指令編號 (0x300~0x309)</param>
        /// <param name="start">起始編號</param>
        /// <param name="count">讀取筆數</param>
        /// <param name="elementSize">每筆資料的位元組數</param>
        /// <param name="decode">由 (資料, 位移) 解出一筆資料</param>
        /// <param name="values">讀取到的資料；失敗時為空陣列</param>
        /// <param name="err_code">附加錯誤碼</param>
        private int ReadPlural<T>(ushort command, ushort start, int count,
            int elementSize, Func<byte[], int, T> decode, out T[] values, out ushort err_code)
        {
            if (count < 0)
            {
                //筆數以 32bit 無號整數送出，負數會變成錯誤的值
                throw new ArgumentOutOfRangeException(nameof(count), count, "Count must not be negative.");
            }
            var ans = TransmitPlural(command, start, 0x33, count, null);
            err_code = ans.added_status;
            values = new T[0];
            if (ans.status == ERROR_SUCCESS && ans.data.Length >= 4)
            {
                //以回應中的筆數為準，但不超過實際收到的完整筆數
                long answered = BitConverter.ToUInt32(ans.data, 0);
                int available = (ans.data.Length - 4) / elementSize;
                int n = (int)Math.Min(answered, available);
                values = new T[n];
                for (int i = 0; i < n; i++)
                {
                    values[i] = decode(ans.data, 4 + i * elementSize);
                }
            }
            return ans.status;
        }

        /// <summary>
        /// 多筆寫入 (Service 0x34)。請求資料區為「筆數 (4 bytes)」+ 依序編碼的每筆資料。
        /// </summary>
        /// <param name="command">指令編號 (0x300~0x309)</param>
        /// <param name="start">起始編號</param>
        /// <param name="values">要寫入的資料</param>
        /// <param name="encode">將一筆資料編碼為位元組</param>
        /// <param name="err_code">附加錯誤碼</param>
        private int WritePlural<T>(ushort command, ushort start, T[] values,
            Func<T, byte[]> encode, out ushort err_code)
        {
            if (values == null) throw new ArgumentNullException("data");
            byte[] bytes = values.SelectMany(encode).ToArray();
            var ans = TransmitPlural(command, start, 0x34, values.Length, bytes);
            err_code = ans.added_status;
            return ans.status;
        }

        /// <summary>
        /// 移動指令的安全閘門：未啟用 <see cref="EnableMotionCommands"/> 時在送出前丟出例外。
        /// </summary>
        private void EnsureMotionCommandsEnabled(string command)
        {
            if (!EnableMotionCommands)
            {
                throw new InvalidOperationException(
                    command + " moves the robot and is experimental (not verified on hardware). " +
                    "Set EnableMotionCommands = true to allow motion commands.");
            }
        }

        /// <summary>
        /// 由回應資料讀取 32bit 有號整數；資料長度不足時回傳 0，避免控制器回應比手冊短時丟出例外。
        /// </summary>
        private static int ToInt32OrZero(byte[] data, int offset)
        {
            return data.Length >= offset + 4 ? BitConverter.ToInt32(data, offset) : 0;
        }

        /// <summary>
        /// 由回應資料讀取 32bit 無號整數；資料長度不足時回傳 0，避免控制器回應比手冊短時丟出例外。
        /// </summary>
        private static uint ToUInt32OrZero(byte[] data, int offset)
        {
            return data.Length >= offset + 4 ? BitConverter.ToUInt32(data, offset) : 0;
        }

        private byte[] GenerateErrorAnsPacket(byte result, ushort errno)
        {
            //when error, result and error number are what callers care about
            return new byte[25]
                .Concat(new byte[1] { result })
                .Concat(new byte[2])
                .Concat(BitConverter.GetBytes(errno))
                .Concat(new byte[2])
                .ToArray();
        }

        private PacketAns Transmit(byte[] packet, int port, int direction = TRANSMISSION_SEND_AND_RECV)
        {
            PacketAns ans = null;
            byte[] ans_packet = new byte[512];
            lock (SocketLock)
            {
                bool to_disc = !socket.Connected;
                try
                {
                    if (!socket.Connected)
                    {
                        Connect(port);
                    }

                    try
                    {
                        socket.Send(packet);
                        if (direction == TRANSMISSION_SEND_AND_RECV)
                        {
                            int count = socket.Receive(ans_packet);
                            if (count < PacketHeader.HEADER_SIZE)
                            {
                                //truncated/garbage datagram
                                IsConnectOK = false;
                                ans_packet = GenerateErrorAnsPacket(ERROR_CONNECTION, 0);
                            }
                            else
                            {
                                IsConnectOK = true;
                            }
                        }
                    }
                    catch (SocketException ex)
                    {
                        IsConnectOK = false;
                        ans_packet = GenerateErrorAnsPacket(ERROR_CONNECTION, (ushort)ex.ErrorCode);
                    }

                    if (direction != TRANSMISSION_SEND_AND_RECV)
                    {
                        //no reply expected: report success so callers never see null
                        ans_packet = GenerateErrorAnsPacket(ERROR_SUCCESS, 0);
                    }
                    ans = new PacketAns(ans_packet);
                }
                finally
                {
                    if (to_disc)
                    {
                        Disconnect();
                    }
                }
            }
            return ans;
        }

        private PacketAns SendAndReceiveOnConnectedSocket(byte[] packet, byte[] buffer)
        {
            try
            {
                socket.Send(packet);
                int count = socket.Receive(buffer);
                if (count < PacketHeader.HEADER_SIZE)
                {
                    IsConnectOK = false;
                    return new PacketAns(GenerateErrorAnsPacket(ERROR_CONNECTION, 0));
                }
                IsConnectOK = true;
                return new PacketAns(buffer);
            }
            catch (SocketException ex)
            {
                IsConnectOK = false;
                return new PacketAns(GenerateErrorAnsPacket(ERROR_CONNECTION, (ushort)ex.ErrorCode));
            }
        }

        private PacketAns ReceiveFileBlocks(byte service, byte[] requestData, out byte[] receivedData)
        {
            receivedData = new byte[0];
            PacketAns ans;
            byte[] buffer = new byte[512];
            using (var ms = new System.IO.MemoryStream())
            {
                lock (SocketLock)
                {
                    bool to_disc = !socket.Connected;
                    try
                    {
                        if (!socket.Connected)
                        {
                            Connect(PORT_FILE_CONTROL);
                        }

                        var req = new PacketReq(PacketHeader.HEADER_DIVISION_FILE_CONTROL, 0,
                            0x00, 0x00, 0x00, service,
                            requestData, (ushort)requestData.Length);

                        ans = SendAndReceiveOnConnectedSocket(req.ToBytes(), buffer);
                        if (ans.status != ERROR_SUCCESS)
                        {
                            return ans;
                        }

                        while (true)
                        {
                            if (ans.data.Length > 0)
                            {
                                ms.Write(ans.data, 0, ans.data.Length);
                            }

                            bool isLast = (ans.block_no & PacketHeader.HEADER_BLOCK_NUMBER_LAST) != 0;
                            var ack = new PacketReq(
                                PacketHeader.HEADER_DIVISION_FILE_CONTROL,
                                PacketHeader.HEADER_ACK_NOT_REQUEST,
                                ans.req_id,
                                ans.block_no,
                                0x00, 0x00, 0x00, service,
                                new byte[0], 0);

                            if (isLast)
                            {
                                try
                                {
                                    socket.Send(ack.ToBytes());
                                }
                                catch (SocketException ex)
                                {
                                    IsConnectOK = false;
                                    return new PacketAns(GenerateErrorAnsPacket(ERROR_CONNECTION, (ushort)ex.ErrorCode));
                                }
                                break;
                            }

                            if (ans.added_status != 0)
                            {
                                break;
                            }

                            ans = SendAndReceiveOnConnectedSocket(ack.ToBytes(), buffer);
                            if (ans.status != ERROR_SUCCESS)
                            {
                                return ans;
                            }
                        }

                        receivedData = ms.ToArray();
                    }
                    finally
                    {
                        if (to_disc)
                        {
                            Disconnect();
                        }
                    }
                }
            }
            return ans;
        }

        private PacketAns SendFileBlocks(byte service, byte[] requestData, byte[] fileData)
        {
            PacketAns ans;
            byte[] buffer = new byte[512];
            if (fileData == null) fileData = new byte[0];

            lock (SocketLock)
            {
                bool to_disc = !socket.Connected;
                try
                {
                    if (!socket.Connected)
                    {
                        Connect(PORT_FILE_CONTROL);
                    }

                    var req = new PacketReq(PacketHeader.HEADER_DIVISION_FILE_CONTROL, 0,
                        0x00, 0x00, 0x00, service,
                        requestData, (ushort)requestData.Length);

                    ans = SendAndReceiveOnConnectedSocket(req.ToBytes(), buffer);
                    if (ans.status != ERROR_SUCCESS)
                    {
                        return ans;
                    }

                    int offset = 0;
                    uint blockIndex = 1;
                    do
                    {
                        int chunkSize = Math.Min(PacketHeader.MAX_DATA_SIZE, fileData.Length - offset);
                        bool isLast = (offset + chunkSize) >= fileData.Length;
                        uint blockNo = isLast ? (blockIndex | PacketHeader.HEADER_BLOCK_NUMBER_LAST) : blockIndex;

                        byte[] chunk = new byte[chunkSize];
                        if (chunkSize > 0)
                        {
                            Buffer.BlockCopy(fileData, offset, chunk, 0, chunkSize);
                        }

                        var dataPacket = new PacketReq(
                            PacketHeader.HEADER_DIVISION_FILE_CONTROL,
                            PacketHeader.HEADER_ACK_NOT_REQUEST,
                            ans.req_id,
                            blockNo,
                            0x00, 0x00, 0x00, service,
                            chunk, (ushort)chunk.Length);

                        ans = SendAndReceiveOnConnectedSocket(dataPacket.ToBytes(), buffer);
                        if (ans.status != ERROR_SUCCESS)
                        {
                            return ans;
                        }

                        offset += chunkSize;
                        blockIndex++;
                    }
                    while (offset < fileData.Length);
                }
                finally
                {
                    if (to_disc)
                    {
                        Disconnect();
                    }
                }
            }
            return ans;
        }
    }
}
