using System;
using System.Linq;
using YRCC.Packet;

namespace YRCC
{
    partial class YHSES
    {
        /// <summary>
        /// [RCC39] 移動指令，直角座標 (0x8A)。會使機器人實際移動，請確認安全後再執行。
        /// </summary>
        /// <remarks>
        /// <para>實驗性功能：尚未經實機驗證。須先將 <see cref="EnableMotionCommands"/> 設為 true 才能使用。</para>
        /// 不可同時指定機器人與站台，否則控制器回傳 0xB008（控制群組設定錯誤）。
        /// 參數 S2C1949 = 1 時，教導模式與再生模式下的執行會受到限制。
        /// </remarks>
        /// <param name="operation">1: 關節絕對位置, 2: 直線絕對位置, 3: 直線增量</param>
        /// <param name="data">移動資料</param>
        /// <param name="err_code">附加錯誤碼</param>
        /// <returns>狀態碼（0 表示成功）</returns>
        /// <exception cref="InvalidOperationException"><see cref="EnableMotionCommands"/> 未啟用</exception>
        /// <exception cref="ArgumentNullException">data 為 null</exception>
        public int MoveCartesian(MOVE_OPERATION operation, MoveCartesianData data, out ushort err_code)
        {
            EnsureMotionCommandsEnabled(nameof(MoveCartesian));
            if (data == null) throw new ArgumentNullException(nameof(data));
            var bytes = new[]
            {
                (int)data.RobotGroup, (int)data.StationGroup, (int)data.SpeedType, (int)data.Speed,
                (int)data.Coordinate,
                data.X, data.Y, data.Z, data.Rx, data.Ry, data.Rz,
                0, 0, //保留
                (int)data.Figure, (int)data.ExtendedType, (int)data.ToolNumber, (int)data.UserCoordNumber,
                data.Base_1, data.Base_2, data.Base_3,
                data.Station_1, data.Station_2, data.Station_3, data.Station_4, data.Station_5, data.Station_6
            }.SelectMany(BitConverter.GetBytes).ToArray();
            var req = new PacketReq(PacketHeader.HEADER_DIVISION_ROBOT_CONTROL, 0,
                0x8A, (ushort)operation, 1, 0x02,
                bytes, (ushort)bytes.Length);
            var ans = Transmit(req.ToBytes(), PORT_ROBOT_CONTROL);
            err_code = ans.added_status;
            return ans.status;
        }
    }

    /// <summary>
    /// 移動指令的動作方式（Instance）
    /// </summary>
    public enum MOVE_OPERATION : ushort
    {
        /// <summary>
        /// 關節（Link）絕對位置
        /// </summary>
        LinkAbsolute = 1,

        /// <summary>
        /// 直線絕對位置
        /// </summary>
        StraightAbsolute = 2,

        /// <summary>
        /// 直線增量（僅直角座標移動 RCC39 可用）
        /// </summary>
        StraightIncrement = 3,
    }

    /// <summary>
    /// 直角座標移動資料（RCC39, 0x8A）
    /// </summary>
    public class MoveCartesianData
    {
        /// <summary>
        /// 機器人控制群組（1~8: R1~R8，不使用時為 0）
        /// </summary>
        public uint RobotGroup = 1;

        /// <summary>
        /// 站台控制群組（1~24: S1~S24，不使用時為 0）
        /// </summary>
        public uint StationGroup = 0;

        /// <summary>
        /// 速度種類（0: % 關節動作, 1: V 直角動作, 2: VR 直角動作）
        /// </summary>
        public uint SpeedType = 0;

        /// <summary>
        /// 速度（%: 0.01%, V: 0.1 mm/s, VR: 0.1 度/s）
        /// </summary>
        public uint Speed = 0;

        /// <summary>
        /// 動作座標系（16: 基座, 17: 機器人, 18: 使用者, 19: 工具）
        /// </summary>
        public uint Coordinate = 16;

        /// <summary>
        /// X 座標（μm）
        /// </summary>
        public int X = 0;

        /// <summary>
        /// Y 座標（μm）
        /// </summary>
        public int Y = 0;

        /// <summary>
        /// Z 座標（μm）
        /// </summary>
        public int Z = 0;

        /// <summary>
        /// Rx（手冊為 Tx）座標（0.0001 度）
        /// </summary>
        public int Rx = 0;

        /// <summary>
        /// Ry（手冊為 Ty）座標（0.0001 度）
        /// </summary>
        public int Ry = 0;

        /// <summary>
        /// Rz（手冊為 Tz）座標（0.0001 度）
        /// </summary>
        public int Rz = 0;

        /// <summary>
        /// 姿態 Type（bit0: 0 前/1 後, bit1: 0 上臂/1 下臂, bit2: 0 Flip/1 No flip, bit3~5: R/T/S 是否 ≥ 180）
        /// </summary>
        public uint Figure = 0;

        /// <summary>
        /// 擴充姿態 Expanded type（bit0~4: L/U/B/E/W 是否 ≥ 180）
        /// </summary>
        public uint ExtendedType = 0;

        /// <summary>
        /// 工具編號（0~63）
        /// </summary>
        public uint ToolNumber = 0;

        /// <summary>
        /// 使用者座標編號（1~63）
        /// </summary>
        public uint UserCoordNumber = 0;

        /// <summary>
        /// 基座第 1 軸位置（μm）
        /// </summary>
        public int Base_1 = 0;

        /// <summary>
        /// 基座第 2 軸位置（μm）
        /// </summary>
        public int Base_2 = 0;

        /// <summary>
        /// 基座第 3 軸位置（μm）
        /// </summary>
        public int Base_3 = 0;

        /// <summary>
        /// 站台第 1 軸位置（pulse）
        /// </summary>
        public int Station_1 = 0;

        /// <summary>
        /// 站台第 2 軸位置（pulse）
        /// </summary>
        public int Station_2 = 0;

        /// <summary>
        /// 站台第 3 軸位置（pulse）
        /// </summary>
        public int Station_3 = 0;

        /// <summary>
        /// 站台第 4 軸位置（pulse）
        /// </summary>
        public int Station_4 = 0;

        /// <summary>
        /// 站台第 5 軸位置（pulse）
        /// </summary>
        public int Station_5 = 0;

        /// <summary>
        /// 站台第 6 軸位置（pulse）
        /// </summary>
        public int Station_6 = 0;
    }
}
