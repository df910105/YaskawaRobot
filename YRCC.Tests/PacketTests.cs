using System;
using System.Linq;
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

        [Fact]
        public void PacketAns_ToBytesReconstructsAnswerWithAddedStatusAndPayload()
        {
            byte[] payload = Encoding.ASCII.GetBytes("ERROR");
            byte[] raw = MockHsesServer.BuildAnswer(
                PacketHeader.HEADER_DIVISION_FILE_CONTROL,
                reqId: 0x07,
                blockNo: 0x80000002,
                service: 0x16,
                status: 0x1F,
                addedStatus: 0xE29C,
                payload: payload);

            var answer = new PacketAns(raw);

            Assert.Equal((byte)0x07, answer.req_id);
            Assert.Equal(0x80000002u, answer.block_no);
            Assert.Equal((byte)0x96, answer.service);
            Assert.Equal((byte)0x1F, answer.status);
            Assert.Equal((byte)1, answer.added_status_size);
            Assert.Equal((ushort)0xE29C, answer.added_status);
            Assert.Equal(payload, answer.data);
            Assert.Equal(raw, answer.ToBytes());
        }

        [Fact]
        public void PacketAns_IgnoresUnusedReceiveBufferBytes()
        {
            byte[] payload = Encoding.ASCII.GetBytes("DATA");
            byte[] packet = MockHsesServer.BuildAnswer(
                PacketHeader.HEADER_DIVISION_ROBOT_CONTROL,
                reqId: 0x02,
                blockNo: PacketHeader.HEADER_BLOCK_NUMBER_LAST,
                service: 0x72,
                payload: payload);
            byte[] receiveBuffer = Enumerable.Repeat((byte)0xCC, 512).ToArray();
            Buffer.BlockCopy(packet, 0, receiveBuffer, 0, packet.Length);

            var answer = new PacketAns(receiveBuffer);

            Assert.Equal(payload, answer.data);
            Assert.Equal(packet, answer.ToBytes());
        }

        [Fact]
        public void PacketReq_ClonePreservesRequestOrReplacesPayload()
        {
            var request = new PacketReq(
                PacketHeader.HEADER_DIVISION_ROBOT_CONTROL,
                0x03,
                0x007C,
                12,
                1,
                0x10,
                new byte[] { 1, 2, 3 },
                3);

            byte[] replacement = { 9, 8 };
            byte[] originalClone = request.Clone().ToBytes();
            byte[] replacementClone = request.Clone(replacement).ToBytes();

            Assert.Equal(request.ToBytes(), originalClone);
            Assert.Equal(34, replacementClone.Length);
            Assert.Equal((ushort)2, BitConverter.ToUInt16(replacementClone, 6));
            Assert.Equal(replacement, replacementClone.Skip(PacketHeader.HEADER_SIZE).ToArray());
            Assert.Equal(35, request.ToBytes().Length);

            Assert.Equal(PacketHeader.HEADER_DIVISION_ROBOT_CONTROL, replacementClone[9]);
            Assert.Equal(PacketHeader.HEADER_ACK_REQUEST, replacementClone[10]);
            Assert.Equal((byte)0x03, replacementClone[11]);
            Assert.Equal(0u, BitConverter.ToUInt32(replacementClone, 12));
            Assert.Equal((ushort)0x007C, BitConverter.ToUInt16(replacementClone, 24));
            Assert.Equal((ushort)12, BitConverter.ToUInt16(replacementClone, 26));
            Assert.Equal((byte)1, replacementClone[28]);
            Assert.Equal((byte)0x10, replacementClone[29]);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(479)]
        public void PacketReq_CloneSetsHeaderSizeToReplacementPayloadLength(int payloadSize)
        {
            var request = new PacketReq(
                PacketHeader.HEADER_DIVISION_FILE_CONTROL,
                0x05,
                0x0016,
                1,
                0,
                0x15,
                new byte[] { 0xAA },
                1);
            byte[] payload = Enumerable.Range(0, payloadSize).Select(value => (byte)value).ToArray();

            byte[] bytes = request.Clone(payload).ToBytes();

            Assert.Equal((ushort)payloadSize, BitConverter.ToUInt16(bytes, 6));
            Assert.Equal(PacketHeader.HEADER_SIZE + payloadSize, bytes.Length);
            Assert.Equal(payload, bytes.Skip(PacketHeader.HEADER_SIZE).ToArray());
        }
    }
}
