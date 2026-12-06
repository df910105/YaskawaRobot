using System;
using System.Linq;
using System.Text;
using Xunit;
using YRCC.Packet;

namespace YRCC.Tests
{
    /// <summary>
    /// Tests for RCC37-45: sub code alarms, move instructions, 32-byte strings and monitoring data.
    /// </summary>
    public class ExtendedCommandTests
    {
        private static byte[] Ints(params int[] values) => values.SelectMany(BitConverter.GetBytes).ToArray();

        private static byte[] Fixed(string text, int length)
        {
            byte[] bytes = Encoding.ASCII.GetBytes(text);
            return bytes.Concat(new byte[length - bytes.Length]).ToArray();
        }

        private static MockHsesServer Reply(ushort command, ushort instance, byte attribute, byte service, byte[] payload = null, Action<ReceivedHsesPacket> check = null)
        {
            return new MockHsesServer(req =>
            {
                Assert.Equal(PacketHeader.HEADER_DIVISION_ROBOT_CONTROL, req.Division);
                Assert.Equal(command, req.CommandNo);
                Assert.Equal(instance, req.Instance);
                Assert.Equal(attribute, req.Attribute);
                Assert.Equal(service, req.Service);
                check?.Invoke(req);
                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, payload: payload);
            });
        }

        private static YHSES Client(MockHsesServer server) =>
            new YHSES("127.0.0.1", 1000, Encoding.ASCII) { PORT_ROBOT_CONTROL = server.Port };

        private static YHSES MotionClient(MockHsesServer server)
        {
            var client = Client(server);
            client.EnableMotionCommands = true;
            return client;
        }

        private static byte[] SubCodeAlarmPayload()
        {
            return Ints(123, 456, 7)
                .Concat(Encoding.ASCII.GetBytes("2024/01/02 03:04"))
                .Concat(Fixed("ALARM", 32))
                .Concat(Fixed("[SV#1]", 16))
                .Concat(Fixed("[SLURBT]", 96))
                .Concat(Fixed("[00100000]", 96))
                .ToArray();
        }

        private static void AssertSubCodeAlarm(SubCodeAlarmData alarm)
        {
            Assert.Equal(123u, alarm.Code);
            Assert.Equal(456u, alarm.Data);
            Assert.Equal(7u, alarm.Type);
            Assert.Equal(new DateTime(2024, 1, 2, 3, 4, 0), alarm.Time);
            Assert.Equal("ALARM", alarm.Name);
            Assert.Equal("[SV#1]", alarm.SubCodeInfo);
            Assert.Equal("[SLURBT]", alarm.SubCodeData);
            Assert.Equal("[00100000]", alarm.SubCodeReverse);
        }

        [Fact]
        public void ReadAlarmDataWithSubCode_DecodesAll268Bytes()
        {
            byte[] payload = SubCodeAlarmPayload();
            Assert.Equal(268, payload.Length);
            using var server = Reply(0x30A, 2, 0, 0x01, payload);
            using var client = Client(server);
            var alarm = new SubCodeAlarmData();

            Assert.Equal(0, client.ReadAlarmDataWithSubCode(2, ref alarm, out ushort err));

            Assert.Equal((ushort)0, err);
            AssertSubCodeAlarm(alarm);
            Assert.Contains("SubCodeData: [SLURBT]", alarm.ToString());
        }

        [Fact]
        public void ReadAlarmHistoryWithSubCode_UsesCommand0x30B()
        {
            using var server = Reply(0x30B, 1001, 0, 0x01, SubCodeAlarmPayload());
            using var client = Client(server);
            SubCodeAlarmData alarm = null;

            Assert.Equal(0, client.ReadAlarmHistoryWithSubCode(1001, ref alarm, out _));

            AssertSubCodeAlarm(alarm);
        }

        [Fact]
        public void MoveCartesian_SendsAll26FieldsInManualOrder()
        {
            var data = new MoveCartesianData
            {
                RobotGroup = 1, StationGroup = 0, SpeedType = 1, Speed = 500, Coordinate = 18,
                X = 100000, Y = -200000, Z = 300000, Rx = 1800000, Ry = -900000, Rz = 450000,
                Figure = 0x05, ExtendedType = 0x02, ToolNumber = 3, UserCoordNumber = 4,
                Base_1 = 11, Base_2 = 12, Base_3 = 13,
                Station_1 = 21, Station_2 = 22, Station_3 = 23, Station_4 = 24, Station_5 = 25, Station_6 = 26
            };
            byte[] expected = Ints(1, 0, 1, 500, 18,
                100000, -200000, 300000, 1800000, -900000, 450000,
                0, 0,
                0x05, 0x02, 3, 4,
                11, 12, 13,
                21, 22, 23, 24, 25, 26);
            using var server = Reply(0x8A, 3, 1, 0x02, check: req => Assert.Equal(expected, req.Payload));
            using var client = MotionClient(server);

            Assert.Equal(0, client.MoveCartesian(MOVE_OPERATION.StraightIncrement, data, out ushort err));
            Assert.Equal((ushort)0, err);
            Assert.Equal(104, expected.Length);
        }

        [Fact]
        public void MovePulse_SendsAll22FieldsInManualOrder()
        {
            var data = new MovePulseData
            {
                RobotGroup = 2, StationGroup = 0, SpeedType = 0, Speed = 1000,
                RobotAxes = new Axis { Axis_1 = 1, Axis_2 = -2, Axis_3 = 3, Axis_4 = -4, Axis_5 = 5, Axis_6 = -6, Axis_7 = 7, Axis_8 = -8 },
                ToolNumber = 5,
                Base_1 = 11, Base_2 = 12, Base_3 = 13,
                Station_1 = 21, Station_2 = 22, Station_3 = 23, Station_4 = 24, Station_5 = 25, Station_6 = 26
            };
            byte[] expected = Ints(2, 0, 0, 1000,
                1, -2, 3, -4, 5, -6, 7, -8,
                5,
                11, 12, 13,
                21, 22, 23, 24, 25, 26);
            using var server = Reply(0x8B, 1, 1, 0x02, check: req => Assert.Equal(expected, req.Payload));
            using var client = MotionClient(server);

            Assert.Equal(0, client.MovePulse(MOVE_OPERATION.LinkAbsolute, data, out _));
            Assert.Equal(88, expected.Length);
        }

        [Fact]
        public void MoveCommands_NullDataThrowsWithoutSending()
        {
            using var server = new MockHsesServer(req =>
                MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service));
            using var client = MotionClient(server);

            Assert.Throws<ArgumentNullException>(() => client.MoveCartesian(MOVE_OPERATION.LinkAbsolute, null, out _));
            Assert.Throws<ArgumentNullException>(() => client.MovePulse(MOVE_OPERATION.LinkAbsolute, null, out _));
            Assert.Empty(server.ReceivedPackets);
        }

        [Fact]
        public void MoveCommands_DisabledByDefault_ThrowWithoutSending()
        {
            using var server = new MockHsesServer(req =>
                MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service));
            using var client = Client(server);

            Assert.False(client.EnableMotionCommands);
            Assert.Throws<InvalidOperationException>(() => client.MoveCartesian(MOVE_OPERATION.LinkAbsolute, new MoveCartesianData(), out _));
            Assert.Throws<InvalidOperationException>(() => client.MovePulse(MOVE_OPERATION.LinkAbsolute, new MovePulseData(), out _));
            // The gate is checked before argument validation, so null data also reports the disabled gate.
            Assert.Throws<InvalidOperationException>(() => client.MovePulse(MOVE_OPERATION.LinkAbsolute, null, out _));
            Assert.Empty(server.ReceivedPackets);
        }

        [Fact]
        public void MoveCommand_ControllerErrorIsReturned()
        {
            using var server = new MockHsesServer(req =>
                MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, status: 0x1F, addedStatus: 0xB008));
            using var client = MotionClient(server);

            var data = new MoveCartesianData { RobotGroup = 1, StationGroup = 1 };
            Assert.Equal(0x1F, client.MoveCartesian(MOVE_OPERATION.LinkAbsolute, data, out ushort err));
            Assert.Equal((ushort)0xB008, err);
        }

        [Fact]
        public void Str32Data_ReadsAndWritesWithCommand0x8C()
        {
            byte[] written = null;
            using var server = new MockHsesServer(req =>
            {
                Assert.Equal((ushort)0x8C, req.CommandNo);
                Assert.Equal((ushort)5, req.Instance);
                Assert.Equal((byte)1, req.Attribute);
                if (req.Service == 0x10)
                {
                    written = req.Payload;
                    return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service);
                }
                Assert.Equal((byte)0x0E, req.Service);
                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, payload: Fixed("THIRTY-TWO BYTE STRING VALUE", 32));
            });
            using var client = Client(server);

            Assert.Equal(0, client.WriteStr32Data(5, "HELLO", out _));
            Assert.Equal(Encoding.ASCII.GetBytes("HELLO"), written);

            string value = null;
            Assert.Equal(0, client.ReadStr32Data(5, ref value, out _));
            Assert.Equal("THIRTY-TWO BYTE STRING VALUE", value);
        }

        [Fact]
        public void WriteStr32Data_LeavesOver32BytesToTheController()
        {
            int payloadLength = -1;
            using var server = new MockHsesServer(req =>
            {
                payloadLength = req.Payload.Length;
                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, status: 0x1F, addedStatus: 0xB004);
            });
            using var client = Client(server);

            Assert.Equal(0x1F, client.WriteStr32Data(0, new string('A', 33), out ushort err));
            Assert.Equal((ushort)0xB004, err);
            Assert.Equal(33, payloadLength);
        }

        [Fact]
        public void Str32DataPlural_RoundTripsWith32ByteSlots()
        {
            string[] values = { "FIRST", new string('X', 32), "" };
            byte[] stored = null;
            using var server = new MockHsesServer(req =>
            {
                Assert.Equal((ushort)0x30C, req.CommandNo);
                Assert.Equal((ushort)7, req.Instance);
                Assert.Equal((byte)0, req.Attribute);
                if (req.Service == 0x34)
                {
                    stored = req.Payload;
                    return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service);
                }
                Assert.Equal((byte)0x33, req.Service);
                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, payload: stored);
            });
            using var client = Client(server);

            Assert.Equal(0, client.WriteStr32DataPlural(7, values, out _));
            Assert.Equal(4 + 32 * values.Length, stored.Length);
            Assert.Equal(0, client.ReadStr32DataPlural(7, values.Length, out string[] read, out _));
            Assert.Equal(values, read);
        }

        [Fact]
        public void WriteStr32DataPlural_ValueOver32BytesThrowsWithoutSending()
        {
            using var server = new MockHsesServer(req =>
                MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service));
            using var client = Client(server);

            Assert.Throws<ArgumentException>(() => client.WriteStr32DataPlural(0, new[] { new string('A', 33) }, out _));
            Assert.Empty(server.ReceivedPackets);
        }

        [Fact]
        public void WriteStr32DataPlural_ManualMaximumFitsInOnePacket()
        {
            int payloadLength = -1;
            using var server = new MockHsesServer(req =>
            {
                payloadLength = req.Payload.Length;
                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service);
            });
            using var client = Client(server);

            Assert.Equal(0, client.WriteStr32DataPlural(0, new string[YHSES.PLURAL_STR32_MAX], out _));
            Assert.InRange(payloadLength, 1, PacketHeader.MAX_DATA_SIZE);
        }

        [Fact]
        public void ReadEncoderTemperature_DecodesEightAxes()
        {
            using var server = Reply(0x0411, 11, 1, 0x01, Ints(30, 31, 32, 33, 34, 35, 36, 37));
            using var client = Client(server);
            Axis temperature = null;

            Assert.Equal(0, client.ReadEncoderTemperature(11, ref temperature, out _));

            Assert.Equal("1: 30, 2: 31, 3: 32, 4: 33, 5: 34, 6: 35, 7: 36, 8: 37", temperature.ToString());
        }

        [Fact]
        public void ReadRegenerativePower_DecodesHeaderAndEightBoards()
        {
            byte[] payload = BitConverter.GetBytes(0x03u)
                .Concat(new byte[] { 2, 1, 0, 0 })
                .Concat(Ints(Enumerable.Range(1, 24).ToArray()))
                .ToArray();
            Assert.Equal(104, payload.Length);
            using var server = Reply(0x0412, 1, 1, 0x01, payload);
            using var client = Client(server);
            RegenerativePower power = null;

            Assert.Equal(0, client.ReadRegenerativePower(ref power, out _));

            Assert.Equal(0x03u, power.EnabledBoards);
            Assert.Equal((byte)2, power.Status);
            Assert.Equal((byte)1, power.Unit);
            Assert.Equal(8, power.Boards.Length);
            Assert.Equal(1u, power.Boards[0].Today);
            Assert.Equal(2u, power.Boards[0].Yesterday);
            Assert.Equal(3u, power.Boards[0].Accumulated);
            Assert.Equal(22u, power.Boards[7].Today);
            Assert.Equal(24u, power.Boards[7].Accumulated);
            Assert.Contains("Board 8: Today: 22, Yesterday: 23, Accumulated: 24", power.ToString());
        }

        [Fact]
        public void ReadConverterTemperature_DecodesFirstFieldAndIgnoresReserved()
        {
            using var server = Reply(0x0413, 2, 1, 0x01, Ints(45, 0, 0, 0, 0, 0));
            using var client = Client(server);
            int temperature = 0;

            Assert.Equal(0, client.ReadConverterTemperature(2, ref temperature, out _));

            Assert.Equal(45, temperature);
        }

        [Fact]
        public void ReadConverterTemperature_ControllerErrorKeepsValue()
        {
            using var server = new MockHsesServer(req =>
                MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, status: 0x1F, addedStatus: 0xA000));
            using var client = Client(server);
            int temperature = -1;

            Assert.Equal(0x1F, client.ReadConverterTemperature(1, ref temperature, out ushort err));

            Assert.Equal((ushort)0xA000, err);
            Assert.Equal(-1, temperature);
        }
    }
}
