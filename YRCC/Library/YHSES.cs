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
            try
            {
                IP = ip;
                TimeOut = timeout;
                socket.ReceiveTimeout = TimeOut;
                socket.SendTimeout = TimeOut;
                PendantEncoding = pendantEncoding ?? Encoding.GetEncoding("big5");
            }
            catch (Exception)
            {
                throw;
            }
        }

        private void Connect(int port)
        {
            try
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
            catch (Exception)
            {
                throw;
            }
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
            try
            {
                if (socket != null)
                {
                    socket.Close();
                    socket.Dispose();
                }
            }
            catch (Exception)
            {
                throw;
            }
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
