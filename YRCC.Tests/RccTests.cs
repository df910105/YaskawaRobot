using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Xunit;
using YRCC.Packet;

namespace YRCC.Tests
{
    public class RccTests
    {
        // Some tests call Encoding.GetEncoding(950) before any YHSES instance exists,
        // so register the code-pages provider here instead of relying on YHSES's static constructor.
        static RccTests()
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        }

        private static byte[] ToInt32Bytes(params int[] values)
        {
            return values.SelectMany(BitConverter.GetBytes).ToArray();
        }

        [Fact]
        public void ReadPosErrorData_DecodesAll8Axes()
        {
            int[] expected = { 10, -20, 300, -400, 5000, -6000, 7, -8 };
            using var server = new MockHsesServer(req =>
            {
                Assert.Equal(0x01, req.Division);
                Assert.Equal((ushort)0x76, req.CommandNo);
                Assert.Equal((ushort)1, req.Instance);
                Assert.Equal((byte)0, req.Attribute);
                Assert.Equal((byte)0x01, req.Service);
                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, 0x00, 0, ToInt32Bytes(expected));
            });

            using var client = new YHSES("127.0.0.1", 1000) { PORT_ROBOT_CONTROL = server.Port };
            Axis axis = null; // Also verifies null ref initialization

            int status = client.ReadPosErrorData(1, ref axis, out ushort err);

            Assert.Equal(0, status);
            Assert.Equal((ushort)0, err);
            Assert.NotNull(axis);
            Assert.Equal(expected[0], axis.Axis_1);
            Assert.Equal(expected[1], axis.Axis_2);
            Assert.Equal(expected[2], axis.Axis_3);
            Assert.Equal(expected[3], axis.Axis_4);
            Assert.Equal(expected[4], axis.Axis_5);
            Assert.Equal(expected[5], axis.Axis_6);
            Assert.Equal(expected[6], axis.Axis_7);
            Assert.Equal(expected[7], axis.Axis_8);
        }

        [Fact]
        public void ReadPosErrorData_Handles6AxisShortResponse()
        {
            int[] expected = { 1, 2, 3, 4, 5, 6 };
            using var server = new MockHsesServer(req =>
                MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, 0x00, 0, ToInt32Bytes(expected)));

            using var client = new YHSES("127.0.0.1", 1000) { PORT_ROBOT_CONTROL = server.Port };
            var axis = new Axis { Axis_7 = 99, Axis_8 = 88 };

            int status = client.ReadPosErrorData(1, ref axis, out ushort err);

            Assert.Equal(0, status);
            Assert.Equal((ushort)0, err);
            Assert.Equal(6, axis.Axis_6);
            Assert.Equal(0, axis.Axis_7);
            Assert.Equal(0, axis.Axis_8);
        }

        [Fact]
        public void ReadTorqueData_DecodesAll8Axes()
        {
            int[] expected = { 12, -34, 56, -78, 90, -11, 22, -33 };
            using var server = new MockHsesServer(req =>
            {
                Assert.Equal((ushort)0x77, req.CommandNo);
                Assert.Equal((ushort)11, req.Instance);
                Assert.Equal((byte)0x01, req.Service);
                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, 0x00, 0, ToInt32Bytes(expected));
            });

            using var client = new YHSES("127.0.0.1", 1000) { PORT_ROBOT_CONTROL = server.Port };
            var axis = new Axis();

            int status = client.ReadTorqueData(11, ref axis, out ushort err);

            Assert.Equal(0, status);
            Assert.Equal((ushort)0, err);
            Assert.Equal(12, axis.Axis_1);
            Assert.Equal(-34, axis.Axis_2);
            Assert.Equal(-33, axis.Axis_8);
        }

        [Fact]
        public void BasePosistion_InitializesAxisDataByDefault()
        {
            var bp = new BasePosistion();
            Assert.NotNull(bp.AxisData);
        }

        [Fact]
        public void ReadAndWriteBasePosData_RoundTrip()
        {
            byte[] storedPayload = BitConverter.GetBytes((uint)16)
                .Concat(ToInt32Bytes(100000, 200000, -50000, 0, 0, 0, 0, 0))
                .ToArray();

            using var server = new MockHsesServer(req =>
            {
                Assert.Equal((ushort)0x80, req.CommandNo);
                Assert.Equal((ushort)5, req.Instance);
                Assert.Equal((byte)0, req.Attribute);

                if (req.Service == 0x02)
                {
                    Assert.Equal(36, req.Payload.Length);
                    storedPayload = req.Payload;
                    return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service);
                }

                Assert.Equal((byte)0x01, req.Service);
                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, 0x00, 0, storedPayload);
            });

            using var client = new YHSES("127.0.0.1", 1000) { PORT_ROBOT_CONTROL = server.Port };

            var writePos = new BasePosistion
            {
                DataType = 16,
                AxisData = new Axis { Axis_1 = 123456, Axis_2 = -654321, Axis_3 = 5000 }
            };

            int writeStatus = client.WriteBasePosData(5, writePos, out ushort writeErr);
            Assert.Equal(0, writeStatus);
            Assert.Equal((ushort)0, writeErr);

            var readPos = new BasePosistion();
            int readStatus = client.ReadBasePosData(5, ref readPos, out ushort readErr);
            Assert.Equal(0, readStatus);
            Assert.Equal((ushort)0, readErr);
            Assert.Equal(16u, readPos.DataType);
            Assert.Equal(123456, readPos.AxisData.Axis_1);
            Assert.Equal(-654321, readPos.AxisData.Axis_2);
            Assert.Equal(5000, readPos.AxisData.Axis_3);
        }

        [Fact]
        public void ReadAndWriteExAxisData_RoundTrip()
        {
            byte[] storedPayload = Array.Empty<byte>();

            using var server = new MockHsesServer(req =>
            {
                Assert.Equal((ushort)0x81, req.CommandNo);
                Assert.Equal((ushort)12, req.Instance);

                if (req.Service == 0x02)
                {
                    Assert.Equal(36, req.Payload.Length);
                    storedPayload = req.Payload;
                    return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service);
                }

                Assert.Equal((byte)0x01, req.Service);
                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, 0x00, 0, storedPayload);
            });

            using var client = new YHSES("127.0.0.1", 1000) { PORT_ROBOT_CONTROL = server.Port };

            var writeEx = new BasePosistion
            {
                DataType = 0,
                AxisData = new Axis { Axis_1 = 500, Axis_2 = 600, Axis_3 = 700, Axis_8 = -99 }
            };

            Assert.Equal(0, client.WriteExAxisData(12, writeEx, out ushort wErr));
            Assert.Equal((ushort)0, wErr);

            BasePosistion readEx = null;
            Assert.Equal(0, client.ReadExAxisData(12, ref readEx, out ushort rErr));
            Assert.Equal((ushort)0, rErr);
            Assert.Equal(0u, readEx.DataType);
            Assert.Equal(500, readEx.AxisData.Axis_1);
            Assert.Equal(600, readEx.AxisData.Axis_2);
            Assert.Equal(700, readEx.AxisData.Axis_3);
            Assert.Equal(-99, readEx.AxisData.Axis_8);
        }

        [Fact]
        public void ReadPosErrorData_PropagatesControllerErrorStatus()
        {
            using var server = new MockHsesServer(req =>
                MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, status: 0x1F, addedStatus: 0xB008));

            using var client = new YHSES("127.0.0.1", 1000) { PORT_ROBOT_CONTROL = server.Port };
            var axis = new Axis();

            int status = client.ReadPosErrorData(99, ref axis, out ushort err);

            Assert.Equal(0x1F, status);
            Assert.Equal((ushort)0xB008, err);
        }

        [Fact]
        public void ReadStatusInfo_DecodesRawValuesAndStatusFlags()
        {
            byte[] payload = BitConverter.GetBytes(0xFFu)
                .Concat(BitConverter.GetBytes(0x7Eu))
                .ToArray();

            using var server = new MockHsesServer(req =>
            {
                Assert.Equal((ushort)0x72, req.CommandNo);
                Assert.Equal((ushort)1, req.Instance);
                Assert.Equal((byte)0, req.Attribute);
                Assert.Equal((byte)0x01, req.Service);
                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, payload: payload);
            });

            using var client = new YHSES("127.0.0.1", 1000) { PORT_ROBOT_CONTROL = server.Port };

            uint data1 = 0;
            uint data2 = 0;
            Assert.Equal(0, client.ReadStatusInfo(ref data1, ref data2, out ushort rawErr));
            Assert.Equal((ushort)0, rawErr);
            Assert.Equal(0xFFu, data1);
            Assert.Equal(0x7Eu, data2);

            var status = new StatusInfo();
            Assert.Equal(0, client.ReadStatusInfo(ref status, out ushort statusErr));
            Assert.Equal((ushort)0, statusErr);
            Assert.True(status.Step);
            Assert.True(status.OneCycle);
            Assert.True(status.AutoAndCont);
            Assert.True(status.Running);
            Assert.True(status.InGuardSafe);
            Assert.True(status.Teach);
            Assert.True(status.Play);
            Assert.True(status.CmdRemote);
            Assert.True(status.InHold_Pendant);
            Assert.True(status.InHold_Ext);
            Assert.True(status.InHold_Cmd);
            Assert.True(status.Alarming);
            Assert.True(status.ErrOccurring);
            Assert.True(status.ServoON);
        }

        [Fact]
        public void ReadAlarmDataAndHistory_DecodeCommonAlarmPayload()
        {
            byte[] name = Encoding.ASCII.GetBytes("ALARM");
            byte[] payload = BitConverter.GetBytes(123u)
                .Concat(BitConverter.GetBytes(456u))
                .Concat(BitConverter.GetBytes(7u))
                .Concat(Encoding.ASCII.GetBytes("2024/01/02 03:04"))
                .Concat(name)
                .Concat(new byte[32 - name.Length])
                .ToArray();

            int requestNumber = 0;
            using var server = new MockHsesServer(req =>
            {
                Assert.Equal((ushort)(requestNumber++ == 0 ? 0x70 : 0x71), req.CommandNo);
                Assert.Equal((byte)0x01, req.Service);
                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, payload: payload);
            });

            using var client = new YHSES("127.0.0.1", 1000, Encoding.ASCII) { PORT_ROBOT_CONTROL = server.Port };
            var currentAlarm = new AlarmData();
            var historyAlarm = new AlarmData();

            Assert.Equal(0, client.ReadAlarmData(1, ref currentAlarm, out ushort currentErr));
            Assert.Equal((ushort)0, currentErr);
            Assert.Equal(0, client.ReadAlarmHistory(2, ref historyAlarm, out ushort historyErr));
            Assert.Equal((ushort)0, historyErr);

            foreach (var alarm in new[] { currentAlarm, historyAlarm })
            {
                Assert.Equal(123u, alarm.Code);
                Assert.Equal(456u, alarm.Data);
                Assert.Equal(7u, alarm.Type);
                Assert.Equal(new DateTime(2024, 1, 2, 3, 4, 0), alarm.Time);
                Assert.Equal("ALARM", alarm.Name);
            }
        }

        [Fact]
        public void ReadExecutingJob_DecodesNameAndExecutionPosition()
        {
            byte[] jobName = Encoding.UTF8.GetBytes("JOB1");
            byte[] payload = jobName
                .Concat(new byte[32 - jobName.Length])
                .Concat(BitConverter.GetBytes(12u))
                .Concat(BitConverter.GetBytes(34u))
                .Concat(BitConverter.GetBytes(50u))
                .ToArray();

            using var server = new MockHsesServer(req =>
            {
                Assert.Equal((ushort)0x73, req.CommandNo);
                Assert.Equal((ushort)3, req.Instance);
                Assert.Equal((byte)0x01, req.Service);
                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, payload: payload);
            });

            using var client = new YHSES("127.0.0.1", 1000) { PORT_ROBOT_CONTROL = server.Port };
            var job = new JobInfo();

            Assert.Equal(0, client.ReadExecutingJob(3, ref job, out ushort err));

            Assert.Equal((ushort)0, err);
            Assert.Equal("JOB1", job.JobName);
            Assert.Equal(12u, job.Line);
            Assert.Equal(34u, job.Step);
            Assert.Equal(50u, job.SpeedOverride);
        }

        [Fact]
        public void ReadAndWriteStringData_UsesPendantEncoding()
        {
            Encoding pendantEncoding = Encoding.GetEncoding(950);
            byte[] readPayload = pendantEncoding.GetBytes("\u4E2D\u6587")
                .Concat(new byte[16 - pendantEncoding.GetByteCount("\u4E2D\u6587")])
                .ToArray();
            byte[] writtenPayload = null;

            using var server = new MockHsesServer(req =>
            {
                Assert.Equal((ushort)0x7E, req.CommandNo);
                Assert.Equal((ushort)5, req.Instance);
                Assert.Equal((byte)1, req.Attribute);
                if (req.Service == 0x10)
                {
                    writtenPayload = req.Payload;
                }
                else
                {
                    Assert.Equal((byte)0x0E, req.Service);
                }

                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, payload: readPayload);
            });

            using var client = new YHSES("127.0.0.1", 1000, pendantEncoding) { PORT_ROBOT_CONTROL = server.Port };

            Assert.Equal(0, client.WriteStrData(5, "\u4E2D\u6587", out ushort writeErr));
            Assert.Equal((ushort)0, writeErr);
            Assert.Equal(pendantEncoding.GetBytes("\u4E2D\u6587"), writtenPayload);

            string value = null;
            Assert.Equal(0, client.ReadStrData(5, ref value, out ushort readErr));
            Assert.Equal((ushort)0, readErr);
            Assert.Equal("\u4E2D\u6587", value);
        }

        [Fact]
        public void WriteStringData_LeavesOver16BytesToTheController()
        {
            byte[] sentPayload = null;
            using var server = new MockHsesServer(req =>
            {
                sentPayload = req.Payload;
                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, status: 0x1F, addedStatus: 0xB004);
            });
            using var client = new YHSES("127.0.0.1", 1000, Encoding.GetEncoding(950))
            {
                PORT_ROBOT_CONTROL = server.Port
            };

            int status = client.WriteStrData(1, new string('\u4E2D', 9), out ushort err);

            Assert.Equal(0x1F, status);
            Assert.Equal((ushort)0xB004, err);
            Assert.Equal(18, sentPayload.Length);
        }

        [Fact]
        public void WriteStringData_OverPacketDataLimitIsLeftToTheController()
        {
            int payloadLength = -1;
            using var server = new MockHsesServer(req =>
            {
                payloadLength = req.Payload.Length;
                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, status: 0x1F, addedStatus: 0xE49F);
            });
            using var client = new YHSES("127.0.0.1", 1000) { PORT_ROBOT_CONTROL = server.Port };

            int status = client.WriteStrData(1, new string('A', PacketHeader.MAX_DATA_SIZE + 1), out ushort err);

            Assert.Equal(0x1F, status);
            Assert.Equal((ushort)0xE49F, err);
            Assert.Equal(PacketHeader.MAX_DATA_SIZE + 1, payloadLength);
        }

        [Fact]
        public void ScalarVariableCommands_RoundTripByteAndNumericValues()
        {
            var commandByInstance = new Dictionary<ushort, ushort>
            {
                { 2701, 0x78 },
                { 42, 0x79 },
                { 43, 0x7A },
                { 44, 0x7B },
                { 45, 0x7C },
                { 46, 0x7D }
            };
            var storedValues = new Dictionary<ushort, byte[]>();

            using var server = new MockHsesServer(req =>
            {
                Assert.Equal((byte)0x01, req.Division);
                Assert.Equal(PacketHeader.HEADER_ACK_REQUEST, req.Ack);
                Assert.Equal(commandByInstance[req.Instance], req.CommandNo);
                Assert.Equal((byte)1, req.Attribute);

                if (req.Service == 0x10)
                {
                    Assert.NotEmpty(req.Payload);
                    storedValues[req.Instance] = req.Payload;
                }
                else
                {
                    Assert.Equal((byte)0x0E, req.Service);
                    Assert.Empty(req.Payload);
                }

                byte[] response = req.Service == 0x0E
                    ? storedValues[req.Instance]
                    : Array.Empty<byte>();
                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, payload: response);
            });

            using var client = new YHSES("127.0.0.1", 1000) { PORT_ROBOT_CONTROL = server.Port };

            Assert.Equal(0, client.WriteIOData(2701, 0xA5, out ushort ioWriteErr));
            Assert.Equal((ushort)0, ioWriteErr);
            byte ioData = 0;
            Assert.Equal(0, client.ReadIOData(2701, ref ioData, out ushort ioReadErr));
            Assert.Equal((ushort)0, ioReadErr);
            Assert.Equal((byte)0xA5, ioData);

            Assert.Equal(0, client.WriteRegData(42, 0xBEEF, out ushort regWriteErr));
            Assert.Equal((ushort)0, regWriteErr);
            ushort regData = 0;
            Assert.Equal(0, client.ReadRegData(42, ref regData, out ushort regReadErr));
            Assert.Equal((ushort)0, regReadErr);
            Assert.Equal((ushort)0xBEEF, regData);

            Assert.Equal(0, client.WriteByteData(43, 0x7E, out ushort byteWriteErr));
            Assert.Equal((ushort)0, byteWriteErr);
            byte byteData = 0;
            Assert.Equal(0, client.ReadByteData(43, ref byteData, out ushort byteReadErr));
            Assert.Equal((ushort)0, byteReadErr);
            Assert.Equal((byte)0x7E, byteData);

            Assert.Equal(0, client.WriteIntData(44, -1234, out ushort intWriteErr));
            Assert.Equal((ushort)0, intWriteErr);
            short intData = 0;
            Assert.Equal(0, client.ReadIntData(44, ref intData, out ushort intReadErr));
            Assert.Equal((ushort)0, intReadErr);
            Assert.Equal((short)-1234, intData);

            Assert.Equal(0, client.WriteDIntData(45, -123456789, out ushort dintWriteErr));
            Assert.Equal((ushort)0, dintWriteErr);
            int dintData = 0;
            Assert.Equal(0, client.ReadDIntData(45, ref dintData, out ushort dintReadErr));
            Assert.Equal((ushort)0, dintReadErr);
            Assert.Equal(-123456789, dintData);

            Assert.Equal(0, client.WriteRealData(46, 12.5f, out ushort realWriteErr));
            Assert.Equal((ushort)0, realWriteErr);
            float realData = 0;
            Assert.Equal(0, client.ReadRealData(46, ref realData, out ushort realReadErr));
            Assert.Equal((ushort)0, realReadErr);
            Assert.Equal(12.5f, realData);
        }

        [Fact]
        public void ControlCommands_SendExpectedInstancesAndPayloads()
        {
            var expectedRequests = new[]
            {
                new { Command = (ushort)0x82, Instance = (ushort)1, Payload = BitConverter.GetBytes(1) },
                new { Command = (ushort)0x82, Instance = (ushort)2, Payload = BitConverter.GetBytes(1) },
                new { Command = (ushort)0x83, Instance = (ushort)2, Payload = BitConverter.GetBytes(1) },
                new { Command = (ushort)0x83, Instance = (ushort)3, Payload = BitConverter.GetBytes(2) },
                new { Command = (ushort)0x83, Instance = (ushort)1, Payload = BitConverter.GetBytes(1) },
                new { Command = (ushort)0x84, Instance = (ushort)2, Payload = BitConverter.GetBytes(3u) },
                new { Command = (ushort)0x86, Instance = (ushort)1, Payload = BitConverter.GetBytes(1) }
            };
            int requestIndex = 0;

            using var server = new MockHsesServer(req =>
            {
                var expected = expectedRequests[requestIndex++];
                Assert.Equal((byte)0x01, req.Division);
                Assert.Equal(PacketHeader.HEADER_ACK_REQUEST, req.Ack);
                Assert.Equal(expected.Command, req.CommandNo);
                Assert.Equal(expected.Instance, req.Instance);
                Assert.Equal((byte)1, req.Attribute);
                Assert.Equal((byte)0x10, req.Service);
                Assert.Equal(expected.Payload, req.Payload);
                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service);
            });

            using var client = new YHSES("127.0.0.1", 1000) { PORT_ROBOT_CONTROL = server.Port };

            Assert.Equal(0, client.AlarmReset(out ushort alarmErr));
            Assert.Equal((ushort)0, alarmErr);
            Assert.Equal(0, client.ErrorCancel(out ushort cancelErr));
            Assert.Equal((ushort)0, cancelErr);
            Assert.Equal(0, client.ServoSwitch(SWITCH.ON, out ushort servoErr));
            Assert.Equal((ushort)0, servoErr);
            Assert.Equal(0, client.HLockSwitch(SWITCH.OFF, out ushort lockErr));
            Assert.Equal((ushort)0, lockErr);
            Assert.Equal(0, client.HoldSwitch(SWITCH.ON, out ushort holdErr));
            Assert.Equal((ushort)0, holdErr);
            Assert.Equal(0, client.SwitchCycleType(CYCLE_TYPE.AUTO, out ushort cycleErr));
            Assert.Equal((ushort)0, cycleErr);
            Assert.Equal(0, client.StartJob(out ushort startErr));
            Assert.Equal((ushort)0, startErr);
        }

        [Fact]
        public void ReadTimeAndSystemInfo_DecodeFixedWidthFields()
        {
            byte[] timePayload = Encoding.ASCII.GetBytes("2024/01/02 03:04")
                .Concat(Encoding.ASCII.GetBytes("12:34'56"))
                .Concat(new byte[4])
                .ToArray();

            byte[] softwareVersion = Encoding.ASCII.GetBytes("VER-1");
            byte[] modelName = Encoding.ASCII.GetBytes("YRC1000");
            byte[] parameterVersion = Encoding.ASCII.GetBytes("P-123");
            byte[] systemInfoPayload = softwareVersion.Concat(new byte[24 - softwareVersion.Length])
                .Concat(modelName).Concat(new byte[16 - modelName.Length])
                .Concat(parameterVersion).Concat(new byte[8 - parameterVersion.Length])
                .ToArray();

            using var server = new MockHsesServer(req =>
            {
                Assert.Equal((byte)0x01, req.Division);
                Assert.Equal((byte)0x01, req.Service);
                if (req.CommandNo == 0x88)
                {
                    Assert.Equal((ushort)4, req.Instance);
                    return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, payload: timePayload);
                }

                Assert.Equal((ushort)0x89, req.CommandNo);
                Assert.Equal((ushort)5, req.Instance);
                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, payload: systemInfoPayload);
            });

            using var client = new YHSES("127.0.0.1", 1000) { PORT_ROBOT_CONTROL = server.Port };
            var time = new Time();
            Assert.Equal(0, client.ReadTimeData(4, ref time, out ushort timeErr));
            Assert.Equal((ushort)0, timeErr);
            Assert.Equal(new DateTime(2024, 1, 2, 3, 4, 0), time.DateStart);
            Assert.Equal(new TimeSpan(12, 34, 56), time.TimeElapsed);

            var info = new SystemInfo();
            Assert.Equal(0, client.ReadSystemInfoData(5, ref info, out ushort infoErr));
            Assert.Equal((ushort)0, infoErr);
            Assert.Equal("VER-1", info.SysSoftwareVer);
            Assert.Equal("YRC1000", info.ModelName_App);
            Assert.Equal("P-123", info.ParameterVer);
        }

        [Fact]
        public void SelectJob_SendsUtf8NameAndLineAndRejectsOversizedName()
        {
            byte[] jobName = Encoding.UTF8.GetBytes("JOB1");
            byte[] expectedPayload = jobName
                .Concat(new byte[32 - jobName.Length])
                .Concat(BitConverter.GetBytes(250u))
                .ToArray();

            using var server = new MockHsesServer(req =>
            {
                Assert.Equal((byte)0x01, req.Division);
                Assert.Equal(PacketHeader.HEADER_ACK_REQUEST, req.Ack);
                Assert.Equal((ushort)0x87, req.CommandNo);
                Assert.Equal((ushort)1, req.Instance);
                Assert.Equal((byte)0, req.Attribute);
                Assert.Equal((byte)0x02, req.Service);
                Assert.Equal(expectedPayload, req.Payload);
                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service);
            });

            using var client = new YHSES("127.0.0.1", 1000) { PORT_ROBOT_CONTROL = server.Port };

            Assert.Equal(0, client.SelectJob("JOB1", 250, out ushort err));
            Assert.Equal((ushort)0, err);
            Assert.Throws<ArgumentException>(() =>
                client.SelectJob(new string('J', 33), 1, out _));
        }

        [Fact]
        public void ReadAxisName_DecodesEightFixedWidthNames()
        {
            string[] expectedNames = { "S", "L", "U", "R", "B", "T", "E", "X" };
            byte[] payload = expectedNames
                .SelectMany(name =>
                {
                    byte[] nameBytes = Encoding.UTF8.GetBytes(name);
                    return nameBytes.Concat(new byte[4 - nameBytes.Length]);
                })
                .ToArray();

            using var server = new MockHsesServer(req =>
            {
                Assert.Equal((ushort)0x74, req.CommandNo);
                Assert.Equal((ushort)1, req.Instance);
                Assert.Equal((byte)0, req.Attribute);
                Assert.Equal((byte)0x01, req.Service);
                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, payload: payload);
            });

            using var client = new YHSES("127.0.0.1", 1000) { PORT_ROBOT_CONTROL = server.Port };
            var axisNames = new AxisName();

            Assert.Equal(0, client.ReadAxisName(1, ref axisNames, out ushort err));

            Assert.Equal((ushort)0, err);
            Assert.Equal(expectedNames[0], axisNames.Axis_1);
            Assert.Equal(expectedNames[1], axisNames.Axis_2);
            Assert.Equal(expectedNames[2], axisNames.Axis_3);
            Assert.Equal(expectedNames[3], axisNames.Axis_4);
            Assert.Equal(expectedNames[4], axisNames.Axis_5);
            Assert.Equal(expectedNames[5], axisNames.Axis_6);
            Assert.Equal(expectedNames[6], axisNames.Axis_7);
            Assert.Equal(expectedNames[7], axisNames.Axis_8);
        }

        [Fact]
        public void PositionCommands_RoundTripMetadataAndAllAxes()
        {
            byte[] storedPayload = null;
            using var server = new MockHsesServer(req =>
            {
                Assert.Equal((byte)0x01, req.Division);
                Assert.Equal((ushort)7, req.Instance);
                Assert.Equal((byte)0, req.Attribute);

                if (req.Service == 0x02)
                {
                    Assert.Equal((ushort)0x7F, req.CommandNo);
                    Assert.Equal(52, req.Payload.Length);
                    storedPayload = req.Payload;
                }
                else
                {
                    Assert.Equal((byte)0x01, req.Service);
                    Assert.True(req.CommandNo == 0x7F || req.CommandNo == 0x75);
                }

                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, payload: storedPayload);
            });

            using var client = new YHSES("127.0.0.1", 1000) { PORT_ROBOT_CONTROL = server.Port };
            var original = new Posistion
            {
                DataType = 16,
                Figure = 2,
                ToolNumber = 3,
                UserCoordNumber = 4,
                ExtendedType = 5,
                AxisData = new Axis
                {
                    Axis_1 = 1000,
                    Axis_2 = -2000,
                    Axis_3 = 3000,
                    Axis_4 = -4000,
                    Axis_5 = 5000,
                    Axis_6 = -6000,
                    Axis_7 = 7000,
                    Axis_8 = -8000
                }
            };

            Assert.Equal(0, client.WritePosData(7, original, out ushort writeErr));
            Assert.Equal((ushort)0, writeErr);

            var read = new Posistion();
            Assert.Equal(0, client.ReadPosData(7, ref read, out ushort readErr));
            Assert.Equal((ushort)0, readErr);
            Assert.Equal(original.DataType, read.DataType);
            Assert.Equal(original.Figure, read.Figure);
            Assert.Equal(original.ToolNumber, read.ToolNumber);
            Assert.Equal(original.UserCoordNumber, read.UserCoordNumber);
            Assert.Equal(original.ExtendedType, read.ExtendedType);
            Assert.Equal(original.AxisData.Axis_1, read.AxisData.Axis_1);
            Assert.Equal(original.AxisData.Axis_2, read.AxisData.Axis_2);
            Assert.Equal(original.AxisData.Axis_3, read.AxisData.Axis_3);
            Assert.Equal(original.AxisData.Axis_4, read.AxisData.Axis_4);
            Assert.Equal(original.AxisData.Axis_5, read.AxisData.Axis_5);
            Assert.Equal(original.AxisData.Axis_6, read.AxisData.Axis_6);
            Assert.Equal(original.AxisData.Axis_7, read.AxisData.Axis_7);
            Assert.Equal(original.AxisData.Axis_8, read.AxisData.Axis_8);

            var robotPosition = new Posistion();
            Assert.Equal(0, client.ReadRobotPos(7, ref robotPosition, out ushort robotErr));
            Assert.Equal((ushort)0, robotErr);
            Assert.Equal(original.DataType, robotPosition.DataType);
            Assert.Equal(original.Figure, robotPosition.Figure);
            Assert.Equal(original.AxisData.Axis_8, robotPosition.AxisData.Axis_8);
        }

        [Fact]
        public void PositionAndAxisToString_FormatsSupportedAndUnknownDataTypes()
        {
            var axis = new Axis { Axis_1 = 1000, Axis_2 = -2000, Axis_8 = 8 };
            Assert.Equal("1: 1000, 2: -2000, 3: 0, 4: 0, 5: 0, 6: 0, 7: 0, 8: 8", axis.ToString());

            var pulsePosition = new Posistion { DataType = 0, AxisData = axis };
            Assert.Contains("DataType: 0 (Pulse)", pulsePosition.ToString());

            var coordinatePosition = new Posistion { DataType = 16, AxisData = axis };
            Assert.Contains("X: 1.000, Y: -2.000", coordinatePosition.ToString());

            var unsupportedPosition = new Posistion { DataType = 1, AxisData = axis };
            Assert.Equal("Undefined data type", unsupportedPosition.ToString());
        }

        [Fact]
        public void DisplayMessage_EncodesMessageWithPendantEncoding()
        {
            Encoding pendantEncoding = Encoding.GetEncoding(950);
            byte[] expectedPayload = pendantEncoding.GetBytes("\u4E2D\u6587");

            using var server = new MockHsesServer(req =>
            {
                Assert.Equal((byte)0x01, req.Division);
                Assert.Equal(PacketHeader.HEADER_ACK_REQUEST, req.Ack);
                Assert.Equal((ushort)0x85, req.CommandNo);
                Assert.Equal((ushort)1, req.Instance);
                Assert.Equal((byte)1, req.Attribute);
                Assert.Equal((byte)0x10, req.Service);
                Assert.Equal(expectedPayload, req.Payload);
                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service);
            });

            using var client = new YHSES("127.0.0.1", 1000, pendantEncoding) { PORT_ROBOT_CONTROL = server.Port };

            Assert.Equal(0, client.DisplayMessage("\u4E2D\u6587", out ushort err));
            Assert.Equal((ushort)0, err);
        }

        [Fact]
        public void ReadByteData_MalformedShortResponseReturnsConnectionError()
        {
            using var server = new MockHsesServer(req => new byte[] { 0x59, 0x45 });
            using var client = new YHSES("127.0.0.1", 1000) { PORT_ROBOT_CONTROL = server.Port };
            byte value = 0xA5;

            int status = client.ReadByteData(1, ref value, out ushort err);

            Assert.Equal(1, status);
            Assert.Equal((ushort)0, err);
            Assert.Equal((byte)0xA5, value);
            Assert.False(client.IsConnectOK);
        }

        [Fact]
        public void ReadByteData_TimeoutReturnsConnectionError()
        {
            using var server = new MockHsesServer(req => null);
            using var client = new YHSES("127.0.0.1", 100) { PORT_ROBOT_CONTROL = server.Port };
            byte value = 0xA5;

            int status = client.ReadByteData(1, ref value, out _);

            Assert.Equal(1, status);
            Assert.Equal((byte)0xA5, value);
            Assert.False(client.IsConnectOK);
        }

        [Fact]
        public void ReadTimeAndSystemInfo_ControllerErrorPreservesExistingValues()
        {
            using var server = new MockHsesServer(req =>
                MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service, status: 0x1F, addedStatus: 0xB008));
            using var client = new YHSES("127.0.0.1", 1000) { PORT_ROBOT_CONTROL = server.Port };
            var start = new DateTime(2020, 5, 6, 7, 8, 0);
            var elapsed = new TimeSpan(1, 2, 3);
            var time = new Time { DateStart = start, TimeElapsed = elapsed };
            var info = new SystemInfo
            {
                SysSoftwareVer = "old-software",
                ModelName_App = "old-model",
                ParameterVer = "old-parameter"
            };

            Assert.Equal(0x1F, client.ReadTimeData(1, ref time, out ushort timeErr));
            Assert.Equal((ushort)0xB008, timeErr);
            Assert.Equal(start, time.DateStart);
            Assert.Equal(elapsed, time.TimeElapsed);

            Assert.Equal(0x1F, client.ReadSystemInfoData(1, ref info, out ushort infoErr));
            Assert.Equal((ushort)0xB008, infoErr);
            Assert.Equal("old-software", info.SysSoftwareVer);
            Assert.Equal("old-model", info.ModelName_App);
            Assert.Equal("old-parameter", info.ParameterVer);
        }

        [Fact]
        public void DataClassToString_IncludesAllFields()
        {
            var date = new DateTime(2024, 1, 2, 3, 4, 0);

            string alarm = new AlarmData { Time = date, Name = "ALARM", Code = 123, Data = 456, Type = 7 }.ToString();
            Assert.StartsWith($"Time: {date:g}\r\n", alarm);
            Assert.EndsWith("Name: ALARM\r\nCode: 123, Data: 456, Type: 7", alarm);

            string status = new StatusInfo { Data1 = 0x08, Data2 = 0x40 }.ToString();
            Assert.Contains("Data1: 8\r\n", status);
            Assert.Contains("Running: True", status);
            Assert.Contains("Teach: False", status);
            Assert.Contains("Data2: 64\r\n", status);
            Assert.Contains("ServoON: True", status);
            Assert.Contains("Alarming: False", status);

            Assert.Equal(
                "JobName: JOB1\r\nLine: 12, Step: 34, SpeedOverride: 50",
                new JobInfo { JobName = "JOB1", Line = 12, Step = 34, SpeedOverride = 50 }.ToString());

            Assert.Equal(
                $"Operation start time: {date:g},\r\nElapse time: 12:34:56\r\n",
                new Time { DateStart = date, TimeElapsed = new TimeSpan(12, 34, 56) }.ToString());

            Assert.Equal(
                "System software version: VER-1,\r\nModel name / application: YRC1000,\r\nParameter version: P-123\r\n",
                new SystemInfo { SysSoftwareVer = "VER-1", ModelName_App = "YRC1000", ParameterVer = "P-123" }.ToString());

            var axis = new Axis { Axis_1 = 1, Axis_8 = -8 };
            Assert.Equal(
                $"DataType: 16,\r\nAxisData:\r\n{axis}\r\n",
                new BasePosistion { DataType = 16, AxisData = axis }.ToString());
        }

        [Fact]
        public void InvalidIpAddress_ThrowsFormatExceptionOnFirstCommand()
        {
            using var client = new YHSES("not-an-ip", 100);
            byte value = 0;

            Assert.Throws<FormatException>(() => client.ReadByteData(1, ref value, out _));
        }
    }
}
