using System;
using System.Linq;
using Xunit;
using YRCC.Packet;

namespace YRCC.Tests
{
    public class PluralTests
    {
        private static byte[] PluralAnswerPayload(int count, byte[] values)
        {
            return BitConverter.GetBytes((uint)count).Concat(values).ToArray();
        }

        [Fact]
        public void ReadByteDataPlural_SendsCountAndDecodesValues()
        {
            byte[] values = { 1, 2, 3, 4 };
            using var server = new MockHsesServer(req =>
            {
                Assert.Equal(PacketHeader.HEADER_DIVISION_ROBOT_CONTROL, req.Division);
                Assert.Equal((ushort)0x302, req.CommandNo);
                Assert.Equal((ushort)10, req.Instance);
                Assert.Equal((byte)0, req.Attribute);
                Assert.Equal((byte)0x33, req.Service);
                Assert.Equal(BitConverter.GetBytes(4u), req.Payload);
                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service,
                    payload: PluralAnswerPayload(4, values));
            });
            using var client = new YHSES("127.0.0.1", 1000) { PORT_ROBOT_CONTROL = server.Port };

            int status = client.ReadByteDataPlural(10, 4, out byte[] data, out ushort err);

            Assert.Equal(0, status);
            Assert.Equal((ushort)0, err);
            Assert.Equal(values, data);
        }

        [Fact]
        public void WriteByteDataPlural_SendsCountFollowedByValues()
        {
            byte[] values = { 0xAA, 0xBB, 0xCC, 0xDD, 0xEE, 0xFF };
            using var server = new MockHsesServer(req =>
            {
                Assert.Equal((ushort)0x302, req.CommandNo);
                Assert.Equal((ushort)20, req.Instance);
                Assert.Equal((byte)0, req.Attribute);
                Assert.Equal((byte)0x34, req.Service);
                Assert.Equal(BitConverter.GetBytes(6u).Concat(values).ToArray(), req.Payload);
                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service);
            });
            using var client = new YHSES("127.0.0.1", 1000) { PORT_ROBOT_CONTROL = server.Port };

            int status = client.WriteByteDataPlural(20, values, out ushort err);

            Assert.Equal(0, status);
            Assert.Equal((ushort)0, err);
        }

        [Fact]
        public void ReadByteDataPlural_MaximumCountFitsInOnePacket()
        {
            byte[] values = Enumerable.Range(0, YHSES.PLURAL_BYTE_MAX).Select(i => (byte)i).ToArray();
            using var server = new MockHsesServer(req =>
                MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service,
                    payload: PluralAnswerPayload(values.Length, values)));
            using var client = new YHSES("127.0.0.1", 1000) { PORT_ROBOT_CONTROL = server.Port };

            int status = client.ReadByteDataPlural(0, YHSES.PLURAL_BYTE_MAX, out byte[] data, out _);

            Assert.Equal(0, status);
            Assert.Equal(values, data);
        }

        [Fact]
        public void WriteByteDataPlural_MaximumCountFitsInOnePacket()
        {
            byte[] values = new byte[YHSES.PLURAL_BYTE_MAX];
            int payloadLength = -1;
            using var server = new MockHsesServer(req =>
            {
                payloadLength = req.Payload.Length;
                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service);
            });
            using var client = new YHSES("127.0.0.1", 1000) { PORT_ROBOT_CONTROL = server.Port };

            Assert.Equal(0, client.WriteByteDataPlural(0, values, out _));
            Assert.Equal(4 + YHSES.PLURAL_BYTE_MAX, payloadLength);
        }

        [Fact]
        public void ReadByteDataPlural_NegativeCountThrowsWithoutSending()
        {
            using var server = new MockHsesServer(req =>
                MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service));
            using var client = new YHSES("127.0.0.1", 1000) { PORT_ROBOT_CONTROL = server.Port };

            Assert.Throws<ArgumentOutOfRangeException>(() => client.ReadByteDataPlural(0, -2, out _, out _));
            Assert.Empty(server.ReceivedPackets);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        [InlineData(476)]
        public void ReadByteDataPlural_ControllerRuleViolationsAreSentAndReportedByController(int count)
        {
            uint sentCount = uint.MaxValue;
            using var server = new MockHsesServer(req =>
            {
                sentCount = BitConverter.ToUInt32(req.Payload, 0);
                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, status: 0x1F, addedStatus: 0xB004);
            });
            using var client = new YHSES("127.0.0.1", 1000) { PORT_ROBOT_CONTROL = server.Port };

            int status = client.ReadByteDataPlural(0, count, out byte[] data, out ushort err);

            Assert.Equal(0x1F, status);
            Assert.Equal((ushort)0xB004, err);
            Assert.Empty(data);
            Assert.Equal((uint)count, sentCount);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        [InlineData(475)]
        public void WriteByteDataPlural_ControllerRuleViolationsAreSentToController(int count)
        {
            using var server = new MockHsesServer(req =>
                MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, status: 0x1F, addedStatus: 0xB004));
            using var client = new YHSES("127.0.0.1", 1000) { PORT_ROBOT_CONTROL = server.Port };

            Assert.Equal(0x1F, client.WriteByteDataPlural(0, new byte[count], out ushort err));
            Assert.Equal((ushort)0xB004, err);
            Assert.Single(server.ReceivedPackets);
        }

        [Fact]
        public void WriteByteDataPlural_NullDataThrows()
        {
            using var client = new YHSES("127.0.0.1", 100);

            Assert.Throws<ArgumentNullException>(() => client.WriteByteDataPlural(0, (byte[])null, out _));
        }

        [Fact]
        public void ReadByteDataPlural_ControllerErrorReturnsEmptyData()
        {
            using var server = new MockHsesServer(req =>
                MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, status: 0x1F, addedStatus: 0xB008));
            using var client = new YHSES("127.0.0.1", 1000) { PORT_ROBOT_CONTROL = server.Port };

            int status = client.ReadByteDataPlural(0, 2, out byte[] data, out ushort err);

            Assert.Equal(0x1F, status);
            Assert.Equal((ushort)0xB008, err);
            Assert.Empty(data);
        }

        /// <summary>
        /// Mock controller that stores the payload of each plural write (0x34) per command
        /// and echoes it back on the next plural read (0x33) of the same command.
        /// </summary>
        private static MockHsesServer CreateEchoServer(ushort expectedCommand, ushort expectedStart, Action<byte[]> onWrite = null)
        {
            byte[] stored = null;
            return new MockHsesServer(req =>
            {
                Assert.Equal(PacketHeader.HEADER_DIVISION_ROBOT_CONTROL, req.Division);
                Assert.Equal(expectedCommand, req.CommandNo);
                Assert.Equal(expectedStart, req.Instance);
                Assert.Equal((byte)0, req.Attribute);

                if (req.Service == 0x34)
                {
                    stored = req.Payload;
                    onWrite?.Invoke(req.Payload);
                    return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service);
                }

                Assert.Equal((byte)0x33, req.Service);
                Assert.Equal(4, req.Payload.Length);
                Assert.Equal(BitConverter.ToUInt32(stored, 0), BitConverter.ToUInt32(req.Payload, 0));
                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, payload: stored);
            });
        }

        private static YHSES CreateClient(MockHsesServer server)
        {
            return new YHSES("127.0.0.1", 1000) { PORT_ROBOT_CONTROL = server.Port };
        }

        [Fact]
        public void IODataPlural_RoundTripsAndUsesCommand0x300()
        {
            byte[] values = { 0x01, 0x80 };
            using var server = CreateEchoServer(0x300, 2701,
                payload => Assert.Equal(BitConverter.GetBytes(2u).Concat(values).ToArray(), payload));
            using var client = CreateClient(server);

            Assert.Equal(0, client.WriteIODataPlural(2701, values, out _));
            Assert.Equal(0, client.ReadIODataPlural(2701, 2, out byte[] read, out _));
            Assert.Equal(values, read);
        }

        [Fact]
        public void RegDataPlural_RoundTripsAndUsesCommand0x301()
        {
            ushort[] values = { 0, 1, 0xBEEF, ushort.MaxValue };
            using var server = CreateEchoServer(0x301, 5,
                payload => Assert.Equal(4 + values.Length * 2, payload.Length));
            using var client = CreateClient(server);

            Assert.Equal(0, client.WriteRegDataPlural(5, values, out _));
            Assert.Equal(0, client.ReadRegDataPlural(5, values.Length, out ushort[] read, out _));
            Assert.Equal(values, read);
        }

        [Fact]
        public void IntDataPlural_RoundTripsAndUsesCommand0x303()
        {
            short[] values = { short.MinValue, -1, 0, 1234, short.MaxValue };
            using var server = CreateEchoServer(0x303, 7,
                payload => Assert.Equal(4 + values.Length * 2, payload.Length));
            using var client = CreateClient(server);

            Assert.Equal(0, client.WriteIntDataPlural(7, values, out _));
            Assert.Equal(0, client.ReadIntDataPlural(7, values.Length, out short[] read, out _));
            Assert.Equal(values, read);
        }

        [Fact]
        public void DIntDataPlural_RoundTripsAndUsesCommand0x304()
        {
            int[] values = { int.MinValue, -123456789, 0, int.MaxValue };
            using var server = CreateEchoServer(0x304, 8,
                payload => Assert.Equal(4 + values.Length * 4, payload.Length));
            using var client = CreateClient(server);

            Assert.Equal(0, client.WriteDIntDataPlural(8, values, out _));
            Assert.Equal(0, client.ReadDIntDataPlural(8, values.Length, out int[] read, out _));
            Assert.Equal(values, read);
        }

        [Fact]
        public void RealDataPlural_RoundTripsAndUsesCommand0x305()
        {
            float[] values = { -1.5f, 0f, 12.5f, float.MaxValue };
            using var server = CreateEchoServer(0x305, 9,
                payload => Assert.Equal(4 + values.Length * 4, payload.Length));
            using var client = CreateClient(server);

            Assert.Equal(0, client.WriteRealDataPlural(9, values, out _));
            Assert.Equal(0, client.ReadRealDataPlural(9, values.Length, out float[] read, out _));
            Assert.Equal(values, read);
        }

        [Fact]
        public void StrDataPlural_PadsEachValueTo16BytesInPendantEncoding()
        {
            string[] values = { "ABC", "中文", "" };
            using var server = CreateEchoServer(0x306, 3, payload =>
            {
                Assert.Equal(4 + 16 * values.Length, payload.Length);
                Assert.Equal((byte)'A', payload[4]);
                Assert.Equal(0, payload[4 + 3]);
            });
            // Default pendant encoding is Big5, so the two Chinese characters take 4 bytes.
            using var client = CreateClient(server);

            Assert.Equal(0, client.WriteStrDataPlural(3, values, out _));
            Assert.Equal(0, client.ReadStrDataPlural(3, values.Length, out string[] read, out _));
            Assert.Equal(values, read);
        }

        [Fact]
        public void StrDataPlural_ValueOver16BytesThrowsWithoutSending()
        {
            using var server = new MockHsesServer(req =>
                MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service));
            using var client = CreateClient(server);

            Assert.Throws<ArgumentException>(() =>
                client.WriteStrDataPlural(0, new[] { "OK", new string('X', 17) }, out _));
            Assert.Empty(server.ReceivedPackets);
        }

        [Fact]
        public void PosDataPlural_RoundTripsAllFieldsAndUsesCommand0x307()
        {
            var values = new[]
            {
                new Posistion { DataType = 0, AxisData = new Axis { Axis_1 = 1, Axis_8 = -8 } },
                new Posistion
                {
                    DataType = 16, Figure = 2, ToolNumber = 3, UserCoordNumber = 4, ExtendedType = 5,
                    AxisData = new Axis { Axis_1 = 1000, Axis_2 = -2000, Axis_3 = 3000, Axis_4 = -4000,
                        Axis_5 = 5000, Axis_6 = -6000, Axis_7 = 7000, Axis_8 = -8000 }
                }
            };
            using var server = CreateEchoServer(0x307, 10,
                payload => Assert.Equal(4 + 52 * values.Length, payload.Length));
            using var client = CreateClient(server);

            Assert.Equal(0, client.WritePosDataPlural(10, values, out _));
            Assert.Equal(0, client.ReadPosDataPlural(10, values.Length, out Posistion[] read, out _));

            Assert.Equal(values.Length, read.Length);
            for (int i = 0; i < values.Length; i++)
            {
                Assert.Equal(values[i].DataType, read[i].DataType);
                Assert.Equal(values[i].Figure, read[i].Figure);
                Assert.Equal(values[i].ToolNumber, read[i].ToolNumber);
                Assert.Equal(values[i].UserCoordNumber, read[i].UserCoordNumber);
                Assert.Equal(values[i].ExtendedType, read[i].ExtendedType);
                Assert.Equal(values[i].AxisData.ToString(), read[i].AxisData.ToString());
            }
        }

        [Fact]
        public void BasePosAndExAxisDataPlural_RoundTripAndUseCommands0x308And0x309()
        {
            var values = new[]
            {
                new BasePosistion { DataType = 0, AxisData = new Axis { Axis_1 = 11, Axis_8 = -88 } },
                new BasePosistion { DataType = 16, AxisData = new Axis { Axis_2 = -22, Axis_7 = 77 } }
            };

            using (var server = CreateEchoServer(0x308, 1, payload => Assert.Equal(4 + 36 * values.Length, payload.Length)))
            using (var client = CreateClient(server))
            {
                Assert.Equal(0, client.WriteBasePosDataPlural(1, values, out _));
                Assert.Equal(0, client.ReadBasePosDataPlural(1, values.Length, out BasePosistion[] read, out _));
                Assert.Equal(values.Select(v => v.ToString()), read.Select(v => v.ToString()));
            }

            using (var server = CreateEchoServer(0x309, 2, payload => Assert.Equal(4 + 36 * values.Length, payload.Length)))
            using (var client = CreateClient(server))
            {
                Assert.Equal(0, client.WriteExAxisDataPlural(2, values, out _));
                Assert.Equal(0, client.ReadExAxisDataPlural(2, values.Length, out BasePosistion[] read, out _));
                Assert.Equal(values.Select(v => v.ToString()), read.Select(v => v.ToString()));
            }
        }

        [Fact]
        public void PosDataPlural_NullElementThrowsWithoutSending()
        {
            using var server = new MockHsesServer(req =>
                MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service));
            using var client = CreateClient(server);

            Assert.Throws<ArgumentException>(() => client.WritePosDataPlural(0, new Posistion[] { null }, out _));
            Assert.Throws<ArgumentException>(() => client.WriteBasePosDataPlural(0, new BasePosistion[] { null }, out _));
            Assert.Empty(server.ReceivedPackets);
        }

        [Fact]
        public void AllPluralReads_OverManualMaximumAreSentToController()
        {
            using var server = new MockHsesServer(req =>
                MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, status: 0x1F, addedStatus: 0xA101));
            using var client = CreateClient(server);

            var reads = new (int Max, Func<int, int> Read)[]
            {
                (YHSES.PLURAL_IO_MAX, n => client.ReadIODataPlural(0, n, out _, out _)),
                (YHSES.PLURAL_REG_MAX, n => client.ReadRegDataPlural(0, n, out _, out _)),
                (YHSES.PLURAL_BYTE_MAX, n => client.ReadByteDataPlural(0, n, out _, out _)),
                (YHSES.PLURAL_INT_MAX, n => client.ReadIntDataPlural(0, n, out _, out _)),
                (YHSES.PLURAL_DINT_MAX, n => client.ReadDIntDataPlural(0, n, out _, out _)),
                (YHSES.PLURAL_REAL_MAX, n => client.ReadRealDataPlural(0, n, out _, out _)),
                (YHSES.PLURAL_STR_MAX, n => client.ReadStrDataPlural(0, n, out _, out _)),
                (YHSES.PLURAL_POS_MAX, n => client.ReadPosDataPlural(0, n, out _, out _)),
                (YHSES.PLURAL_BASE_POS_MAX, n => client.ReadBasePosDataPlural(0, n, out _, out _)),
                (YHSES.PLURAL_EX_AXIS_MAX, n => client.ReadExAxisDataPlural(0, n, out _, out _)),
            };

            foreach (var (max, read) in reads)
            {
                Assert.Equal(0x1F, read(max + 1));
            }

            Assert.Equal(reads.Length, server.ReceivedPackets.Count);
        }

        [Fact]
        public void AllPluralWrites_OverManualMaximumAreSentToController()
        {
            using var server = new MockHsesServer(req =>
                MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, status: 0x1F, addedStatus: 0xE49F));
            using var client = CreateClient(server);

            Assert.Equal(0x1F, client.WriteIODataPlural(2701, new byte[YHSES.PLURAL_IO_MAX + 2], out _));
            Assert.Equal(0x1F, client.WriteRegDataPlural(0, new ushort[YHSES.PLURAL_REG_MAX + 1], out _));
            Assert.Equal(0x1F, client.WriteByteDataPlural(0, new byte[YHSES.PLURAL_BYTE_MAX + 2], out _));
            Assert.Equal(0x1F, client.WriteIntDataPlural(0, new short[YHSES.PLURAL_INT_MAX + 1], out _));
            Assert.Equal(0x1F, client.WriteDIntDataPlural(0, new int[YHSES.PLURAL_DINT_MAX + 1], out _));
            Assert.Equal(0x1F, client.WriteRealDataPlural(0, new float[YHSES.PLURAL_REAL_MAX + 1], out _));
            Assert.Equal(0x1F, client.WriteStrDataPlural(0, new string[YHSES.PLURAL_STR_MAX + 1], out _));
            Assert.Equal(0x1F, client.WritePosDataPlural(0,
                Enumerable.Range(0, YHSES.PLURAL_POS_MAX + 1).Select(_ => new Posistion()).ToArray(), out _));
            Assert.Equal(0x1F, client.WriteBasePosDataPlural(0,
                Enumerable.Range(0, YHSES.PLURAL_BASE_POS_MAX + 1).Select(_ => new BasePosistion()).ToArray(), out _));
            Assert.Equal(0x1F, client.WriteExAxisDataPlural(0,
                Enumerable.Range(0, YHSES.PLURAL_EX_AXIS_MAX + 1).Select(_ => new BasePosistion()).ToArray(), out _));

            Assert.Equal(10, server.ReceivedPackets.Count);
        }

        [Fact]
        public void AllPluralCommands_MaximumCountFitsInOnePacket()
        {
            int maxPayload = 0;
            using var server = new MockHsesServer(req =>
            {
                maxPayload = Math.Max(maxPayload, req.Payload.Length);
                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service);
            });
            using var client = CreateClient(server);

            Assert.Equal(0, client.WriteIODataPlural(2701, new byte[YHSES.PLURAL_IO_MAX], out _));
            Assert.Equal(0, client.WriteRegDataPlural(0, new ushort[YHSES.PLURAL_REG_MAX], out _));
            Assert.Equal(0, client.WriteIntDataPlural(0, new short[YHSES.PLURAL_INT_MAX], out _));
            Assert.Equal(0, client.WriteDIntDataPlural(0, new int[YHSES.PLURAL_DINT_MAX], out _));
            Assert.Equal(0, client.WriteRealDataPlural(0, new float[YHSES.PLURAL_REAL_MAX], out _));
            Assert.Equal(0, client.WriteStrDataPlural(0, new string[YHSES.PLURAL_STR_MAX], out _));
            Assert.Equal(0, client.WritePosDataPlural(0,
                Enumerable.Range(0, YHSES.PLURAL_POS_MAX).Select(_ => new Posistion()).ToArray(), out _));
            Assert.Equal(0, client.WriteBasePosDataPlural(0,
                Enumerable.Range(0, YHSES.PLURAL_BASE_POS_MAX).Select(_ => new BasePosistion()).ToArray(), out _));

            Assert.InRange(maxPayload, 1, PacketHeader.MAX_DATA_SIZE);
        }

        [Fact]
        public void ReadPlural_UsesCountFromAnswer()
        {
            // Requested 4, but the controller answers with count 2 (plus extra trailing bytes).
            using var server = new MockHsesServer(req =>
                MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service,
                    payload: PluralAnswerPayload(2, new byte[] { 1, 0, 2, 0, 3, 0, 4, 0 })));
            using var client = CreateClient(server);

            Assert.Equal(0, client.ReadIntDataPlural(0, 4, out short[] read, out _));
            Assert.Equal(new short[] { 1, 2 }, read);
        }

        [Fact]
        public void ReadPlural_AnswerWithoutCountReturnsEmptyData()
        {
            using var server = new MockHsesServer(req =>
                MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, payload: new byte[] { 1, 2 }));
            using var client = CreateClient(server);

            Assert.Equal(0, client.ReadIntDataPlural(0, 2, out short[] read, out _));
            Assert.Empty(read);
        }

        [Fact]
        public void ReadPlural_ShortAnswerReturnsOnlyCompleteElements()
        {
            using var server = new MockHsesServer(req =>
                MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service,
                    payload: PluralAnswerPayload(3, new byte[] { 1, 0, 2, 0, 3 })));
            using var client = CreateClient(server);

            Assert.Equal(0, client.ReadIntDataPlural(0, 3, out short[] read, out _));
            Assert.Equal(new short[] { 1, 2 }, read);
        }
    }
}
