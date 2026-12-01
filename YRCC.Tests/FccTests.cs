using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Xunit;
using YRCC.Packet;

namespace YRCC.Tests
{
    public class FccTests
    {
        [Fact]
        public void FileDelete_SendsExpectedRequestAndReturnsSuccess()
        {
            using var server = new MockHsesServer(req =>
            {
                Assert.Equal(PacketHeader.HEADER_DIVISION_FILE_CONTROL, req.Division);
                Assert.Equal(PacketHeader.HEADER_ACK_REQUEST, req.Ack);
                Assert.Equal(0u, req.BlockNo);
                Assert.Equal((ushort)0x00, req.CommandNo);
                Assert.Equal((ushort)0x00, req.Instance);
                Assert.Equal((byte)0x00, req.Attribute);
                Assert.Equal((byte)0x09, req.Service);
                Assert.Equal("TESTJOB.JBI", Encoding.UTF8.GetString(req.Payload));

                return MockHsesServer.BuildAnswer(0x02, req.RequestId, 0x80000000, 0x09);
            });

            using var client = new YHSES("127.0.0.1", 1000) { PORT_FILE_CONTROL = server.Port };

            int status = client.FileDelete("TESTJOB.JBI", out ushort err);

            Assert.Equal(0, status);
            Assert.Equal((ushort)0, err);
        }

        [Fact]
        public void FileList_MultiBlock_ReassemblesAndAcksEveryBlock()
        {
            // Build 3 blocks where a filename spans across block boundaries
            string fullListing = string.Join("\r\n", Enumerable.Range(1, 60).Select(i => $"JOB_{i:000}.JBI")) + "\r\n";
            byte[] allBytes = Encoding.UTF8.GetBytes(fullListing);
            var blocks = new List<byte[]>
            {
                allBytes.Take(200).ToArray(),
                allBytes.Skip(200).Take(200).ToArray(),
                allBytes.Skip(400).ToArray()
            };

            var ackedBlocks = new List<uint>();
            var lastAckEvent = new ManualResetEventSlim(false);

            using var server = new MockHsesServer(req =>
            {
                Assert.Equal(PacketHeader.HEADER_DIVISION_FILE_CONTROL, req.Division);
                Assert.Equal((byte)0x32, req.Service);

                if (req.Ack == PacketHeader.HEADER_ACK_REQUEST)
                {
                    Assert.Equal("*.JBI", Encoding.UTF8.GetString(req.Payload));
                    return MockHsesServer.BuildAnswer(0x02, req.RequestId, 0x00000001, 0x32, 0x00, 0, blocks[0]);
                }

                ackedBlocks.Add(req.BlockNo);
                if (req.BlockNo == 0x00000001)
                {
                    return MockHsesServer.BuildAnswer(0x02, req.RequestId, 0x00000002, 0x32, 0x00, 0, blocks[1]);
                }
                if (req.BlockNo == 0x00000002)
                {
                    return MockHsesServer.BuildAnswer(0x02, req.RequestId, 0x80000003, 0x32, 0x00, 0, blocks[2]);
                }

                lastAckEvent.Set();
                return null;
            });

            using var client = new YHSES("127.0.0.1", 1000) { PORT_FILE_CONTROL = server.Port };

            int status = client.FileList("*.JBI", out string[] files, out ushort err);

            Assert.Equal(0, status);
            Assert.Equal((ushort)0, err);
            Assert.Equal(60, files.Length);
            Assert.Equal("JOB_001.JBI", files[0]);
            Assert.Equal("JOB_060.JBI", files[59]);

            Assert.True(lastAckEvent.Wait(TimeSpan.FromSeconds(2)));
            Assert.Equal(new uint[] { 0x00000001, 0x00000002, 0x80000003 }, ackedBlocks);
        }

        [Fact]
        public void FileList_EmptyWithAddedStatusE2A7_ReturnsImmediately()
        {
            using var server = new MockHsesServer(req =>
            {
                if (req.Ack == PacketHeader.HEADER_ACK_REQUEST)
                {
                    return MockHsesServer.BuildAnswer(0x02, req.RequestId, 0x80000000, 0x32, status: 0x00, addedStatus: 0xE2A7);
                }
                return null;
            });

            using var client = new YHSES("127.0.0.1", 1000) { PORT_FILE_CONTROL = server.Port };

            int status = client.FileList("*.JBI", out string[] files, out ushort err);

            Assert.Equal(0, status);
            Assert.Equal((ushort)0xE2A7, err);
            Assert.Empty(files);
        }

        [Fact]
        public void FileSave_MultiBlock_DownloadsExactBytesAndWritesFile()
        {
            // 1200 bytes -> 479 + 479 + 242 (3 blocks)
            byte[] expectedBytes = Enumerable.Range(0, 1200).Select(i => (byte)(i % 251)).ToArray();
            var chunks = new List<byte[]>
            {
                expectedBytes.Take(479).ToArray(),
                expectedBytes.Skip(479).Take(479).ToArray(),
                expectedBytes.Skip(958).ToArray()
            };

            using var server = new MockHsesServer(req =>
            {
                Assert.Equal((byte)0x16, req.Service);
                if (req.Ack == PacketHeader.HEADER_ACK_REQUEST)
                {
                    Assert.Equal("TESTJOB.JBI", Encoding.UTF8.GetString(req.Payload));
                    return MockHsesServer.BuildAnswer(0x02, req.RequestId, 1, 0x16, 0x00, 0, chunks[0]);
                }
                if (req.BlockNo == 1)
                {
                    return MockHsesServer.BuildAnswer(0x02, req.RequestId, 2, 0x16, 0x00, 0, chunks[1]);
                }
                if (req.BlockNo == 2)
                {
                    return MockHsesServer.BuildAnswer(0x02, req.RequestId, 0x80000003, 0x16, 0x00, 0, chunks[2]);
                }
                return null;
            });

            using var client = new YHSES("127.0.0.1", 1000) { PORT_FILE_CONTROL = server.Port };

            string tempFile = Path.Combine(Path.GetTempPath(), $"yrcc_save_{Guid.NewGuid():N}.jbi");
            try
            {
                int status = client.FileSave("TESTJOB.JBI", tempFile, out ushort err);

                Assert.Equal(0, status);
                Assert.Equal((ushort)0, err);
                Assert.True(File.Exists(tempFile));
                Assert.Equal(expectedBytes, File.ReadAllBytes(tempFile));
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        [Fact]
        public void FileLoad_MultiBlock_UploadsExactBytesIn479ByteChunks()
        {
            // 1100 bytes -> 479 + 479 + 142 (3 blocks)
            byte[] fileData = Enumerable.Range(0, 1100).Select(i => (byte)((i * 7) % 256)).ToArray();
            string requestedFileName = null;
            var receivedBlockNos = new List<uint>();
            var receivedChunkSizes = new List<int>();
            using var receivedStream = new MemoryStream();

            using var server = new MockHsesServer(req =>
            {
                Assert.Equal(PacketHeader.HEADER_DIVISION_FILE_CONTROL, req.Division);
                Assert.Equal((byte)0x15, req.Service);

                if (req.Ack == PacketHeader.HEADER_ACK_REQUEST)
                {
                    requestedFileName = Encoding.UTF8.GetString(req.Payload);
                    return MockHsesServer.BuildAnswer(0x02, req.RequestId, 0x00000000, 0x15);
                }

                receivedBlockNos.Add(req.BlockNo);
                receivedChunkSizes.Add(req.Payload.Length);
                receivedStream.Write(req.Payload, 0, req.Payload.Length);
                return MockHsesServer.BuildAnswer(0x02, req.RequestId, req.BlockNo, 0x15);
            });

            using var client = new YHSES("127.0.0.1", 1000) { PORT_FILE_CONTROL = server.Port };

            string tempFile = Path.Combine(Path.GetTempPath(), $"yrcc_load_{Guid.NewGuid():N}.jbi");
            File.WriteAllBytes(tempFile, fileData);
            try
            {
                int status = client.FileLoad("UPLOAD.JBI", tempFile, out ushort err);

                Assert.Equal(0, status);
                Assert.Equal((ushort)0, err);
                Assert.Equal("UPLOAD.JBI", requestedFileName);
                Assert.Equal(new uint[] { 0x00000001, 0x00000002, 0x80000003 }, receivedBlockNos);
                Assert.Equal(new[] { 479, 479, 142 }, receivedChunkSizes);
                Assert.Equal(fileData, receivedStream.ToArray());
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        [Fact]
        public void FileLoad_AbortsWhenInitialRequestRejected()
        {
            int packetCount = 0;
            using var server = new MockHsesServer(req =>
            {
                packetCount++;
                return MockHsesServer.BuildAnswer(0x02, req.RequestId, 0x00000000, 0x15, status: 0x1F, addedStatus: 0xE28C);
            });

            using var client = new YHSES("127.0.0.1", 1000) { PORT_FILE_CONTROL = server.Port };

            int status = client.FileLoad("READONLY.JBI", new byte[] { 1, 2, 3 }, out ushort err);

            Assert.Equal(0x1F, status);
            Assert.Equal((ushort)0xE28C, err);
            Assert.Equal(1, packetCount);
        }

        [Fact]
        public void FileSave_AbortsWhenInitialRequestRejected()
        {
            using var server = new MockHsesServer(req =>
                MockHsesServer.BuildAnswer(0x02, req.RequestId, 0, 0x16, status: 0x1F, addedStatus: 0xE29C));
            using var client = new YHSES("127.0.0.1", 1000) { PORT_FILE_CONTROL = server.Port };

            int status = client.FileSave("MISSING.JBI", out byte[] data, out ushort err);

            Assert.Equal(0x1F, status);
            Assert.Equal((ushort)0xE29C, err);
            Assert.Empty(data);
        }

        [Fact]
        public void FileSave_DoesNotWriteLocalFileWhenControllerReturnsAddedStatus()
        {
            using var server = new MockHsesServer(req =>
                MockHsesServer.BuildAnswer(0x02, req.RequestId, 0x80000001, 0x16, addedStatus: 0xE29C));
            using var client = new YHSES("127.0.0.1", 1000) { PORT_FILE_CONTROL = server.Port };
            string tempFile = Path.Combine(Path.GetTempPath(), $"yrcc_save_error_{Guid.NewGuid():N}.jbi");

            try
            {
                int status = client.FileSave("MISSING.JBI", tempFile, out ushort err);

                Assert.Equal(0, status);
                Assert.Equal((ushort)0xE29C, err);
                Assert.False(File.Exists(tempFile));
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        [Fact]
        public void FileLoad_AbortsWhenADataBlockIsRejected()
        {
            int packetCount = 0;
            using var server = new MockHsesServer(req =>
            {
                packetCount++;
                if (req.Ack == PacketHeader.HEADER_ACK_REQUEST)
                {
                    return MockHsesServer.BuildAnswer(0x02, req.RequestId, 0, 0x15);
                }

                Assert.Equal(1u, req.BlockNo);
                return MockHsesServer.BuildAnswer(0x02, req.RequestId, req.BlockNo, 0x15, status: 0x1F, addedStatus: 0xE28C);
            });
            using var client = new YHSES("127.0.0.1", 1000) { PORT_FILE_CONTROL = server.Port };

            int status = client.FileLoad("UPLOAD.JBI", Enumerable.Range(0, 500).Select(i => (byte)i).ToArray(), out ushort err);

            Assert.Equal(0x1F, status);
            Assert.Equal((ushort)0xE28C, err);
            Assert.Equal(2, packetCount);
        }

        [Fact]
        public void FileLoad_EmptyFileSendsOneEmptyFinalBlock()
        {
            uint receivedBlockNo = 0;
            int receivedPayloadSize = -1;
            using var server = new MockHsesServer(req =>
            {
                if (req.Ack == PacketHeader.HEADER_ACK_REQUEST)
                {
                    return MockHsesServer.BuildAnswer(0x02, req.RequestId, 0, 0x15);
                }

                receivedBlockNo = req.BlockNo;
                receivedPayloadSize = req.Payload.Length;
                return MockHsesServer.BuildAnswer(0x02, req.RequestId, req.BlockNo, 0x15);
            });
            using var client = new YHSES("127.0.0.1", 1000) { PORT_FILE_CONTROL = server.Port };

            int status = client.FileLoad("EMPTY.JBI", Array.Empty<byte>(), out ushort err);

            Assert.Equal(0, status);
            Assert.Equal((ushort)0, err);
            Assert.Equal(0x80000001u, receivedBlockNo);
            Assert.Equal(0, receivedPayloadSize);
        }

        [Fact]
        public void FileLoad_ExactMaximumBlockSizeSendsSingleFinalBlock()
        {
            uint receivedBlockNo = 0;
            int receivedPayloadSize = 0;
            using var server = new MockHsesServer(req =>
            {
                if (req.Ack == PacketHeader.HEADER_ACK_REQUEST)
                {
                    return MockHsesServer.BuildAnswer(0x02, req.RequestId, 0, 0x15);
                }

                receivedBlockNo = req.BlockNo;
                receivedPayloadSize = req.Payload.Length;
                return MockHsesServer.BuildAnswer(0x02, req.RequestId, req.BlockNo, 0x15);
            });
            using var client = new YHSES("127.0.0.1", 1000) { PORT_FILE_CONTROL = server.Port };

            int status = client.FileLoad("EXACT.JBI", new byte[PacketHeader.MAX_DATA_SIZE], out ushort err);

            Assert.Equal(0, status);
            Assert.Equal((ushort)0, err);
            Assert.Equal(0x80000001u, receivedBlockNo);
            Assert.Equal(PacketHeader.MAX_DATA_SIZE, receivedPayloadSize);
            Assert.Single(server.ReceivedPackets, packet => packet.Ack == PacketHeader.HEADER_ACK_NOT_REQUEST);
        }

        [Fact]
        public void FileList_InitialControllerErrorReturnsEmptyList()
        {
            using var server = new MockHsesServer(req =>
                MockHsesServer.BuildAnswer(0x02, req.RequestId, 0, 0x32, status: 0x1F, addedStatus: 0xE2A7));
            using var client = new YHSES("127.0.0.1", 1000) { PORT_FILE_CONTROL = server.Port };

            int status = client.FileList("*.JBI", out string[] files, out ushort err);

            Assert.Equal(0x1F, status);
            Assert.Equal((ushort)0xE2A7, err);
            Assert.Empty(files);
        }

        [Fact]
        public void FileSave_TruncatedReplyMidTransferReturnsConnectionErrorAndNoData()
        {
            using var server = new MockHsesServer(req =>
            {
                if (req.Ack == PacketHeader.HEADER_ACK_REQUEST)
                {
                    return MockHsesServer.BuildAnswer(0x02, req.RequestId, 0x00000001, 0x16, payload: new byte[] { 1, 2, 3 });
                }

                return new byte[] { 0x59, 0x45, 0x52 };
            });
            using var client = new YHSES("127.0.0.1", 1000) { PORT_FILE_CONTROL = server.Port };

            int status = client.FileSave("TESTJOB.JBI", out byte[] data, out ushort err);

            Assert.Equal(1, status);
            Assert.Equal((ushort)0, err);
            Assert.Empty(data);
            Assert.False(client.IsConnectOK);
        }

        [Fact]
        public void FileSave_TimeoutMidTransferReturnsConnectionErrorAndNoData()
        {
            using var server = new MockHsesServer(req =>
                req.Ack == PacketHeader.HEADER_ACK_REQUEST
                    ? MockHsesServer.BuildAnswer(0x02, req.RequestId, 0x00000001, 0x16, payload: new byte[] { 1, 2, 3 })
                    : null);
            using var client = new YHSES("127.0.0.1", 100) { PORT_FILE_CONTROL = server.Port };

            int status = client.FileSave("TESTJOB.JBI", out byte[] data, out ushort err);

            Assert.Equal(1, status);
            Assert.NotEqual((ushort)0, err);
            Assert.Empty(data);
            Assert.False(client.IsConnectOK);
        }

        [Fact]
        public void FileSave_NonFinalBlockWithAddedStatusStopsWithoutAcking()
        {
            using var server = new MockHsesServer(req =>
                MockHsesServer.BuildAnswer(0x02, req.RequestId, 0x00000001, 0x16, addedStatus: 0xE29C, payload: new byte[] { 1, 2, 3 }));
            using var client = new YHSES("127.0.0.1", 1000) { PORT_FILE_CONTROL = server.Port };

            int status = client.FileSave("TESTJOB.JBI", out byte[] data, out ushort err);

            Assert.Equal(0, status);
            Assert.Equal((ushort)0xE29C, err);
            Assert.Equal(new byte[] { 1, 2, 3 }, data);
            Assert.Single(server.ReceivedPackets);
        }

        [Fact]
        public void FileList_ControllerErrorMidTransferReturnsEmptyList()
        {
            using var server = new MockHsesServer(req =>
                req.Ack == PacketHeader.HEADER_ACK_REQUEST
                    ? MockHsesServer.BuildAnswer(0x02, req.RequestId, 0x00000001, 0x32, payload: Encoding.UTF8.GetBytes("A.JBI\r\n"))
                    : MockHsesServer.BuildAnswer(0x02, req.RequestId, req.BlockNo, 0x32, status: 0x1F, addedStatus: 0xE2B1));
            using var client = new YHSES("127.0.0.1", 1000) { PORT_FILE_CONTROL = server.Port };

            int status = client.FileList("*.JBI", out string[] files, out ushort err);

            Assert.Equal(0x1F, status);
            Assert.Equal((ushort)0xE2B1, err);
            Assert.Empty(files);
        }
    }
}
