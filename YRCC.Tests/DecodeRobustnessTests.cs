using System;
using System.Linq;
using Xunit;

namespace YRCC.Tests
{
    /// <summary>
    /// Answers shorter than the manual layout, and null data objects, must not throw.
    /// </summary>
    public class DecodeRobustnessTests
    {
        private static MockHsesServer EmptyAnswerServer()
        {
            return new MockHsesServer(req =>
                MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service));
        }

        private static YHSES Client(MockHsesServer server)
        {
            return new YHSES("127.0.0.1", 1000) { PORT_ROBOT_CONTROL = server.Port };
        }

        [Fact]
        public void StructReads_WithEmptyAnswer_ReturnStatusAndZeroFields()
        {
            using var server = EmptyAnswerServer();
            using var client = Client(server);

            var alarm = new AlarmData { Code = 9 };
            Assert.Equal(0, client.ReadAlarmData(1, ref alarm, out _));
            Assert.Equal(0u, alarm.Code);

            var status = new StatusInfo { Data1 = 9 };
            Assert.Equal(0, client.ReadStatusInfo(ref status, out _));
            Assert.Equal(0u, status.Data1);

            uint d1 = 9, d2 = 9;
            Assert.Equal(0, client.ReadStatusInfo(ref d1, ref d2, out _));
            Assert.Equal(0u, d1);

            var job = new JobInfo { Line = 9 };
            Assert.Equal(0, client.ReadExecutingJob(1, ref job, out _));
            Assert.Equal(0u, job.Line);

            var robotPos = new Position { DataType = 9 };
            Assert.Equal(0, client.ReadRobotPos(1, ref robotPos, out _));
            Assert.Equal(0u, robotPos.DataType);
            Assert.Equal(0, robotPos.AxisData.Axis_1);

            var posVar = new Position { DataType = 9 };
            Assert.Equal(0, client.ReadPosData(1, ref posVar, out _));
            Assert.Equal(0u, posVar.DataType);
        }

        [Fact]
        public void ScalarReads_WithEmptyAnswer_ReturnStatusAndKeepValue()
        {
            using var server = EmptyAnswerServer();
            using var client = Client(server);

            byte io = 7;
            Assert.Equal(0, client.ReadIOData(1, ref io, out _));
            Assert.Equal(7, io);

            ushort reg = 7;
            Assert.Equal(0, client.ReadRegData(1, ref reg, out _));
            Assert.Equal(7, reg);

            byte b = 7;
            Assert.Equal(0, client.ReadByteData(1, ref b, out _));
            Assert.Equal(7, b);

            short i = 7;
            Assert.Equal(0, client.ReadIntData(1, ref i, out _));
            Assert.Equal(7, i);

            int d = 7;
            Assert.Equal(0, client.ReadDIntData(1, ref d, out _));
            Assert.Equal(7, d);

            float r = 7f;
            Assert.Equal(0, client.ReadRealData(1, ref r, out _));
            Assert.Equal(7f, r);
        }

        [Fact]
        public void PositionReads_InitializeNullConfigAndAxisData()
        {
            int[] payload = { 0, 1, 2, 3, 4, 10, 20, 30, 40, 50, 60, 70, 80 };
            using var server = new MockHsesServer(req =>
                MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service,
                    payload: payload.SelectMany(BitConverter.GetBytes).ToArray()));
            using var client = Client(server);

            Position robotPos = null;
            Assert.Equal(0, client.ReadRobotPos(1, ref robotPos, out _));
            Assert.NotNull(robotPos);
            Assert.Equal(80, robotPos.AxisData.Axis_8);

            var posVar = new Position { AxisData = null };
            Assert.Equal(0, client.ReadPosData(1, ref posVar, out _));
            Assert.Equal(10, posVar.AxisData.Axis_1);
        }

        [Fact]
        public void WritePosData_WithNullAxisData_SendsZeroAxes()
        {
            byte[] received = null;
            using var server = new MockHsesServer(req =>
            {
                received = req.Payload;
                return MockHsesServer.BuildAnswer(0x01, req.RequestId, 0x80000000, req.Service);
            });
            using var client = Client(server);

            var config = new Position { DataType = 16, ToolNumber = 3, AxisData = null };
            Assert.Equal(0, client.WritePosData(5, config, out _));

            Assert.NotNull(received);
            Assert.Equal(52, received.Length);
            Assert.Equal(16u, BitConverter.ToUInt32(received, 0));
            Assert.Equal(3u, BitConverter.ToUInt32(received, 8));
            Assert.All(received.Skip(20), x => Assert.Equal(0, x));
        }

        [Fact]
        public void PositionWrites_WithNullConfig_Throw()
        {
            using var client = new YHSES("127.0.0.1", 1000);

            Assert.Throws<ArgumentNullException>(() => client.WritePosData(0, null, out _));
            Assert.Throws<ArgumentNullException>(() => client.WriteBasePosData(0, null, out _));
            Assert.Throws<ArgumentNullException>(() => client.WriteExAxisData(0, null, out _));
        }
    }
}
