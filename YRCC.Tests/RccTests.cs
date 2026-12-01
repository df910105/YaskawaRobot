using System;
using System.Linq;
using Xunit;

namespace YRCC.Tests
{
    public class RccTests
    {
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
    }
}
