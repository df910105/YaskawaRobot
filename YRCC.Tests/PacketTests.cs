using System;
using System.Text;
using Xunit;
using YRCC.Packet;

namespace YRCC.Tests
{
    public class PacketTests
    {
        [Fact]
        public void PacketReq_RobotControl_MatchesManualExample()
        {
            // Manual 3.3.5.1 Status Information Reading (0x0072, inst=1, attr=0, service=0x01)
            var req = new PacketReq(
                PacketHeader.HEADER_DIVISION_ROBOT_CONTROL,
                0x00,
                0x0072,
                0x0001,
                0x00,
                0x01,
                Array.Empty<byte>(),
                0);

            byte[] bytes = req.ToBytes();
            byte[] expected = new byte[]
            {
                0x59, 0x45, 0x52, 0x43, 0x20, 0x00, 0x00, 0x00,
                0x03, 0x01, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
                0x39, 0x39, 0x39, 0x39, 0x39, 0x39, 0x39, 0x39,
                0x72, 0x00, 0x01, 0x00, 0x00, 0x01, 0x00, 0x00
            };

            Assert.Equal(expected, bytes);
        }

        [Fact]
        public void PacketReq_FileControlAck_MatchesManualExample()
        {
            // Manual 3.3.5.6 Last ACK for File List (division=2, ack=1, block_no=0x80000001, service=0x32)
            var ack = new PacketReq(
                PacketHeader.HEADER_DIVISION_FILE_CONTROL,
                PacketHeader.HEADER_ACK_NOT_REQUEST,
                0x00,
                0x80000001,
                0x0000,
                0x0000,
                0x00,
                0x32,
                Array.Empty<byte>(),
                0);

            byte[] bytes = ack.ToBytes();
            byte[] expected = new byte[]
            {
                0x59, 0x45, 0x52, 0x43, 0x20, 0x00, 0x00, 0x00,
                0x03, 0x02, 0x01, 0x00, 0x01, 0x00, 0x00, 0x80,
                0x39, 0x39, 0x39, 0x39, 0x39, 0x39, 0x39, 0x39,
                0x00, 0x00, 0x00, 0x00, 0x00, 0x32, 0x00, 0x00
            };

            Assert.Equal(expected, bytes);
        }

        [Fact]
        public void PacketAns_ParsesBlockNoReqIdStatusAndPayload()
        {
            byte[] payload = Encoding.ASCII.GetBytes("TESTJOB.JBI\r\n");
            byte[] raw = MockHsesServer.BuildAnswer(
                PacketHeader.HEADER_DIVISION_FILE_CONTROL,
                reqId: 0x04,
                blockNo: 0x80000001,
                service: 0x32,
                status: 0x00,
                addedStatus: 0x0000,
                payload: payload);

            var ans = new PacketAns(raw);

            Assert.Equal((byte)0x04, ans.req_id);
            Assert.Equal(0x80000001u, ans.block_no);
            Assert.Equal((byte)0xB2, ans.service);
            Assert.Equal((byte)0x00, ans.status);
            Assert.Equal((ushort)0x0000, ans.added_status);
            Assert.Equal(payload, ans.data);
        }
    }
}
