using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Threading;

namespace YRCC.Tests
{
    internal sealed class ReceivedHsesPacket
    {
        public byte[] Raw { get; }
        public string Identifier => Encoding.ASCII.GetString(Raw, 0, 4);
        public ushort HeaderSize => BitConverter.ToUInt16(Raw, 4);
        public ushort DataSize => BitConverter.ToUInt16(Raw, 6);
        public byte Reserve1 => Raw[8];
        public byte Division => Raw[9];
        public byte Ack => Raw[10];
        public byte RequestId => Raw[11];
        public uint BlockNo => BitConverter.ToUInt32(Raw, 12);
        public string Reserve2 => Encoding.ASCII.GetString(Raw, 16, 8);
        public ushort CommandNo => BitConverter.ToUInt16(Raw, 24);
        public ushort Instance => BitConverter.ToUInt16(Raw, 26);
        public byte Attribute => Raw[28];
        public byte Service => Raw[29];
        public byte[] Payload => Raw.Skip(32).Take(DataSize).ToArray();

        public ReceivedHsesPacket(byte[] raw)
        {
            Raw = raw;
        }
    }

    /// <summary>
    /// Lightweight local loopback UDP mock server implementing the Yaskawa HSES wire format.
    /// </summary>
    internal sealed class MockHsesServer : IDisposable
    {
        private readonly UdpClient _udp;
        private readonly Thread _loopThread;
        private volatile bool _stopping;
        private Exception _handlerException;

        public int Port { get; }
        public ConcurrentQueue<ReceivedHsesPacket> ReceivedPackets { get; } = new ConcurrentQueue<ReceivedHsesPacket>();

        public MockHsesServer(Func<ReceivedHsesPacket, byte[]> handler)
        {
            _udp = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
            Port = ((IPEndPoint)_udp.Client.LocalEndPoint).Port;

            // Use a dedicated thread with blocking receives instead of the thread pool.
            // Tests block thread pool threads while waiting for replies, so an async loop
            // could be starved on small CI runners and make the client time out.
            _loopThread = new Thread(() => Run(handler))
            {
                IsBackground = true,
                Name = "MockHsesServer"
            };
            _loopThread.Start();
        }

        private void Run(Func<ReceivedHsesPacket, byte[]> handler)
        {
            while (!_stopping)
            {
                try
                {
                    var remote = new IPEndPoint(IPAddress.Any, 0);
                    byte[] buffer = _udp.Receive(ref remote);
                    var pkt = new ReceivedHsesPacket(buffer);
                    ReceivedPackets.Enqueue(pkt);

                    byte[] reply;
                    try
                    {
                        reply = handler(pkt);
                    }
                    catch (Exception ex)
                    {
                        // Keep the first failure (e.g. an Assert inside the handler) and rethrow it on Dispose,
                        // so the test reports the real cause instead of a client timeout.
                        Interlocked.CompareExchange(ref _handlerException, ex, null);
                        continue;
                    }

                    if (reply != null)
                    {
                        _udp.Send(reply, reply.Length, remote);
                    }
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (SocketException)
                {
                    // Closing the socket during Dispose unblocks Receive with a SocketException.
                    // On Windows, an ICMP "port unreachable" from a closed client also surfaces here; keep serving.
                    if (_stopping) break;
                }
            }
        }

        public static byte[] BuildAnswer(
            byte division,
            byte reqId,
            uint blockNo,
            byte service,
            byte status = 0x00,
            ushort addedStatus = 0x0000,
            byte[] payload = null)
        {
            payload = payload ?? Array.Empty<byte>();
            byte addedStatusSize = (byte)(addedStatus == 0 ? 0 : 1);

            return Encoding.ASCII.GetBytes("YERC")
                .Concat(BitConverter.GetBytes((ushort)0x0020))
                .Concat(BitConverter.GetBytes((ushort)payload.Length))
                .Concat(new byte[] { 0x03, division, 0x01, reqId })
                .Concat(BitConverter.GetBytes(blockNo))
                .Concat(Encoding.ASCII.GetBytes("99999999"))
                .Concat(new byte[] { (byte)(service | 0x80), status, addedStatusSize, 0x00 })
                .Concat(BitConverter.GetBytes(addedStatus))
                .Concat(BitConverter.GetBytes((ushort)0x0000))
                .Concat(payload)
                .ToArray();
        }

        public void Dispose()
        {
            _stopping = true;
            _udp.Close();
            _udp.Dispose();
            _loopThread.Join(TimeSpan.FromSeconds(1));

            Exception handlerException = Volatile.Read(ref _handlerException);
            if (handlerException != null)
            {
                ExceptionDispatchInfo.Capture(handlerException).Throw();
            }
        }
    }
}
