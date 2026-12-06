using System;
using System.Threading;
using YRCC;

namespace Example
{
    class Program
    {
        static int countT1 = 0;
        static int countT2 = 0;

        private static void Callback(object state)
        {
            int rt;
            ushort err;
            SystemInfo systemInfo = new SystemInfo();
            rt = ((YHSES)state).ReadSystemInfoData(11, ref systemInfo, out err);
            Console.WriteLine(systemInfo);
            ErrMsg(rt, err);
            countT1++;
            Console.WriteLine($"count thread1: {countT1}");
        }

        private static void Callback2(object state)
        {
            int rt;
            ushort err;
            byte b0 = 0;
            rt = ((YHSES)state).ReadByteData(1, ref b0, out err);
            Console.WriteLine(b0);
            ErrMsg(rt, err);
            countT2++;
            Console.WriteLine($"count thread2: {countT2}");
        }

        static void Main(string[] args)
        {
            YHSES yrc1000 = new YHSES("192.168.255.1");
            Timer timer = new Timer(Callback, yrc1000, 1, 25);
            Timer timer2 = new Timer(Callback2, yrc1000, 1, 25);

            int rt;
            ushort err;

            //Initial.
            Console.WriteLine("Robot safety check before press ENTER!!!");
            Console.ReadLine();

            try
            {
                SystemInfo systemInfo = new SystemInfo();
                rt = yrc1000.ReadSystemInfoData(11, ref systemInfo, out err);
                Console.WriteLine(systemInfo);
                ErrMsg(rt, err);

                #region -- Tested--
                Console.WriteLine("----------Tested----------\r\n");

                /*
                //RCC01
                var alarm = new AlarmData();
                rt = yrc1000.ReadAlarmData(0, ref alarm, out err);
                Console.WriteLine(alarm);
                ErrMsg(rt, err);

                //RCC02
                rt = yrc1000.ReadAlarmHistory(1001, ref alarm, out err);
                Console.WriteLine(alarm);
                ErrMsg(rt, err);
                rt = yrc1000.ReadAlarmHistory(1002, ref alarm, out err);
                Console.WriteLine(alarm);
                ErrMsg(rt, err);
                rt = yrc1000.ReadAlarmHistory(1003, ref alarm, out err);
                Console.WriteLine(alarm);
                ErrMsg(rt, err);

                //RCC03
                uint d1 = 0, d2 = 0;
                StatusInfo statusInfo = new StatusInfo();
                rt = yrc1000.ReadStatusInfo(ref d1, ref d2, out err);
                Console.WriteLine($"{d1}, {d2}");
                ErrMsg(rt, err);
                rt = yrc1000.ReadStatusInfo(ref statusInfo, out err);
                Console.WriteLine(statusInfo);
                ErrMsg(rt, err);

                //RCC04
                var jobinfo = new JobInfo();
                rt = yrc1000.ReadExecutingJob(1, ref jobinfo, out err);
                Console.WriteLine(jobinfo);
                ErrMsg(rt, err);

                //RCC06
                Position r = new Position();
                rt = yrc1000.ReadRobotPos(1, ref r, out err);
                ErrMsg(rt, err);
                Console.WriteLine(r);
                //RCC06
                Position r1 = new Position();
                rt = yrc1000.ReadRobotPos(101, ref r1, out err);
                ErrMsg(rt, err);
                Console.WriteLine(r1);

                //RCC09
                byte b = 0;
                rt = yrc1000.ReadIOData(2701, ref b, out err);
                Console.WriteLine(b);
                ErrMsg(rt, err);
                b = 255;
                Console.WriteLine(b);
                rt = yrc1000.WriteIOData(2701, b, out err);
                ErrMsg(rt, err);
                rt = yrc1000.ReadIOData(2701, ref b, out err);
                Console.WriteLine(b);
                ErrMsg(rt, err);

                //RCC10
                ushort u16 = 0;
                rt = yrc1000.ReadRegData(1, ref u16, out err);
                Console.WriteLine(u16);
                ErrMsg(rt, err);
                u16 = 65535;
                Console.WriteLine(u16);
                rt = yrc1000.WriteRegData(1, u16, out err);
                ErrMsg(rt, err);
                rt = yrc1000.ReadRegData(1, ref u16, out err);
                Console.WriteLine(u16);
                ErrMsg(rt, err);

                //RCC11
                byte u8 = 0;
                rt = yrc1000.ReadByteData(0, ref u8, out err);
                Console.WriteLine(u8);
                ErrMsg(rt, err);
                u8 = 255;
                Console.WriteLine(u8);
                rt = yrc1000.WriteByteData(0, u8, out err);
                ErrMsg(rt, err);
                rt = yrc1000.ReadByteData(0, ref u8, out err);
                Console.WriteLine(u8);
                ErrMsg(rt, err);

                //RCC12
                short i16 = 0;
                rt = yrc1000.ReadIntData(0, ref i16, out err);
                Console.WriteLine(i16);
                ErrMsg(rt, err);
                i16 = -32767;
                Console.WriteLine(i16);
                rt = yrc1000.WriteIntData(0, i16, out err);
                ErrMsg(rt, err);
                rt = yrc1000.ReadIntData(0, ref i16, out err);
                Console.WriteLine(i16);
                ErrMsg(rt, err);

                //RCC13
                int i32 = 0;
                rt = yrc1000.ReadDIntData(0, ref i32, out err);
                Console.WriteLine(i32);
                ErrMsg(rt, err);
                i32 = int.MinValue;
                Console.WriteLine(i32);
                rt = yrc1000.WriteDIntData(0, i32, out err);
                ErrMsg(rt, err);
                rt = yrc1000.ReadDIntData(0, ref i32, out err);
                Console.WriteLine(i32);
                ErrMsg(rt, err);
                
                //RCC14
                Random random = new Random();
                float real = 0;
                rt = yrc1000.ReadRealData(0, ref real, out err);
                Console.WriteLine(real);
                ErrMsg(rt, err);
                real = random.Next();
                Console.WriteLine(real);
                rt = yrc1000.WriteRealData(0, real, out err);
                ErrMsg(rt, err);
                rt = yrc1000.ReadRealData(0, ref real, out err);
                Console.WriteLine(real);
                ErrMsg(rt, err);
                
                //RCC15
                string str = string.Empty;
                rt = yrc1000.ReadStrData(0, ref str, out err);
                Console.WriteLine(str);
                ErrMsg(rt, err);
                str = "中文123456abcdefghijklmn";
                Console.WriteLine(str);
                rt = yrc1000.WriteStrData(0, str, out err);
                ErrMsg(rt, err);
                rt = yrc1000.ReadStrData(0, ref str, out err);
                Console.WriteLine(str);
                ErrMsg(rt, err);

                //RCC16
                Position p = new Position();
                rt = yrc1000.ReadPosData(0, ref p, out err);
                ErrMsg(rt, err);
                Console.WriteLine(p);
                rt = yrc1000.ReadPosData(1, ref p, out err);
                ErrMsg(rt, err);
                Console.WriteLine(p);
                rt = yrc1000.ReadPosData(2, ref p, out err);
                Console.WriteLine(p);
                ErrMsg(rt, err);

                p.AxisData = new Axis
                {
                    Axis_1 = 0,
                    Axis_2 = 10,
                    Axis_3 = 20,
                    Axis_4 = 30,
                    Axis_5 = 50,
                    Axis_6 = 100,
                    Axis_7 = 0,
                    Axis_8 = 0,
                };
                p.DataType = 0;
                Console.WriteLine(p);
                rt = yrc1000.WritePosData(3, p, out err);
                ErrMsg(rt, err);

                //RCC19
                rt = yrc1000.AlarmReset(out err);
                ErrMsg(rt, err);
                rt = yrc1000.ErrorCancel(out err);
                ErrMsg(rt, err);            

                //RCC20
                rt = yrc1000.ServoSwitch(SWITCH.ON, out err);
                ErrMsg(rt, err);
                SpinWait.SpinUntil(() => false, 5000);
                rt = yrc1000.ServoSwitch(SWITCH.OFF, out err);
                ErrMsg(rt, err);

                rt = yrc1000.HoldSwitch(SWITCH.ON, out err);
                ErrMsg(rt, err);
                SpinWait.SpinUntil(() => false, 2000);
                rt = yrc1000.HoldSwitch(SWITCH.OFF, out err);
                ErrMsg(rt, err);

                //RCC21
                rt = yrc1000.SwitchCycleType(CYCLE_TYPE.Step, out err);
                ErrMsg(rt, err);
                SpinWait.SpinUntil(() => false, 2000);
                rt = yrc1000.SwitchCycleType(CYCLE_TYPE.Cycle, out err);
                ErrMsg(rt, err); 

                //RCC22
                rt = yrc1000.DisplayMessage("安安安安安安安安安安安", out err);
                ErrMsg(rt, err);                
                
                //RCC23
                rt = yrc1000.StartJob(out err);
                ErrMsg(rt, err);

                //RCC24
                rt = yrc1000.SelectJob("TEST", 0, out err);
                ErrMsg(rt, err);

                //RCC25
                Time time = new Time();
                rt = yrc1000.ReadTimeData(1, ref time, out err);
                Console.WriteLine(time);
                ErrMsg(rt, err);

                //RCC26
                SystemInfo systemInfo = new SystemInfo();
                rt = yrc1000.ReadSystemInfoData(11, ref systemInfo, out err);
                Console.WriteLine(systemInfo);
                ErrMsg(rt, err);
                 
                */

                #endregion

                #region -- Untested --
                Console.WriteLine("----------Untested----------\r\n");

                /*
                //RCC05 軸名稱（R1）
                AxisName axisName = new AxisName();
                rt = yrc1000.ReadAxisName(1, ref axisName, out err);
                Console.WriteLine($"{axisName.Axis_1}, {axisName.Axis_2}, {axisName.Axis_3}, {axisName.Axis_4}, " +
                    $"{axisName.Axis_5}, {axisName.Axis_6}, {axisName.Axis_7}, {axisName.Axis_8}");
                ErrMsg(rt, err);

                //RCC07 位置偏差（R1，單位 pulse；Axis_n 為第 n 個存在的軸）
                Axis posError = new Axis();
                rt = yrc1000.ReadPosErrorData(1, ref posError, out err);
                Console.WriteLine(posError);
                ErrMsg(rt, err);

                //RCC08 扭力（R1，原始值，單位未定義）
                Axis torque = new Axis();
                rt = yrc1000.ReadTorqueData(1, ref torque, out err);
                Console.WriteLine(torque);
                ErrMsg(rt, err);

                //RCC08 扭力單位確認：只讀取，不會移動機器人。請在伺服 ON、靜止狀態下手動擺好各姿勢再記錄。
                //建議先註解掉 Main 開頭的兩個 Timer，避免輸出混在一起。
                LogTorqueByPosture(yrc1000, 1);

                //RCC17 基底位置變數 BP（讀 BP000，寫入 BP001 後讀回比對）
                BasePosition bp = new BasePosition();
                rt = yrc1000.ReadBasePosData(0, ref bp, out err);
                Console.WriteLine(bp);
                ErrMsg(rt, err);
                bp.DataType = 0; //0: Pulse, 16: 基底座標（μm）
                bp.AxisData = new Axis { Axis_1 = 1000 };
                rt = yrc1000.WriteBasePosData(1, bp, out err);
                ErrMsg(rt, err);
                rt = yrc1000.ReadBasePosData(1, ref bp, out err);
                Console.WriteLine(bp);
                ErrMsg(rt, err);

                //RCC18 外部軸變數 EX（DataType 只能是 0: Pulse；讀 EX000，寫入 EX001 後讀回比對）
                BasePosition ex = new BasePosition();
                rt = yrc1000.ReadExAxisData(0, ref ex, out err);
                Console.WriteLine(ex);
                ErrMsg(rt, err);
                ex.DataType = 0;
                ex.AxisData = new Axis { Axis_1 = 1000 };
                rt = yrc1000.WriteExAxisData(1, ex, out err);
                ErrMsg(rt, err);
                rt = yrc1000.ReadExAxisData(1, ref ex, out err);
                Console.WriteLine(ex);
                ErrMsg(rt, err);

                //RCC20 HLock（鎖定教導盒、外部訊號操作）
                rt = yrc1000.HLockSwitch(SWITCH.ON, out err);
                ErrMsg(rt, err);
                SpinWait.SpinUntil(() => false, 2000);
                rt = yrc1000.HLockSwitch(SWITCH.OFF, out err);
                ErrMsg(rt, err);

                //RCC27~36 多筆讀寫：筆數上限見 YHSES.PLURAL_xxx_MAX，超過時由控制器回傳錯誤碼
                //RCC27 I/O：從 2701（網路輸入）開始讀 2 筆，I/O 與 B 變數的筆數須為 2 的倍數
                byte[] ios;
                rt = yrc1000.ReadIODataPlural(2701, 2, out ios, out err);
                Console.WriteLine(string.Join(", ", ios));
                ErrMsg(rt, err);

                //RCC29 B 變數：寫入 B000~B003 後讀回
                rt = yrc1000.WriteByteDataPlural(0, new byte[] { 1, 2, 3, 4 }, out err);
                ErrMsg(rt, err);
                byte[] bs;
                rt = yrc1000.ReadByteDataPlural(0, 4, out bs, out err);
                Console.WriteLine(string.Join(", ", bs));
                ErrMsg(rt, err);

                //RCC31 D 變數：寫入 D000~D002 後讀回（暫存器、I、R 用法相同）
                rt = yrc1000.WriteDIntDataPlural(0, new[] { -1, 0, 1 }, out err);
                ErrMsg(rt, err);
                int[] ds;
                rt = yrc1000.ReadDIntDataPlural(0, 3, out ds, out err);
                Console.WriteLine(string.Join(", ", ds));
                ErrMsg(rt, err);

                //RCC33 S 變數：每筆最多 16 bytes（PendantEncoding）
                rt = yrc1000.WriteStrDataPlural(0, new[] { "ABC", "中文" }, out err);
                ErrMsg(rt, err);
                string[] ss;
                rt = yrc1000.ReadStrDataPlural(0, 2, out ss, out err);
                Console.WriteLine(string.Join(", ", ss));
                ErrMsg(rt, err);

                //RCC34 P 變數：讀 P000~P002（BP、EX 用法相同）
                Position[] ps;
                rt = yrc1000.ReadPosDataPlural(0, 3, out ps, out err);
                foreach (var pos in ps) Console.WriteLine(pos);
                ErrMsg(rt, err);

                //RCC37/38 含 sub code 字串的異常資訊（目前 / 歷史）
                SubCodeAlarmData subAlarm = new SubCodeAlarmData();
                rt = yrc1000.ReadAlarmDataWithSubCode(1, ref subAlarm, out err);
                Console.WriteLine(subAlarm);
                ErrMsg(rt, err);
                rt = yrc1000.ReadAlarmHistoryWithSubCode(1001, ref subAlarm, out err);
                Console.WriteLine(subAlarm);
                ErrMsg(rt, err);

                //RCC41/42 32 byte S 變數（單筆 / 多筆）
                string s32 = string.Empty;
                rt = yrc1000.WriteStr32Data(0, "32 byte string 中文", out err);
                ErrMsg(rt, err);
                rt = yrc1000.ReadStr32Data(0, ref s32, out err);
                Console.WriteLine(s32);
                ErrMsg(rt, err);
                string[] s32s;
                rt = yrc1000.ReadStr32DataPlural(0, 2, out s32s, out err);
                Console.WriteLine(string.Join(", ", s32s));
                ErrMsg(rt, err);

                //RCC43 編碼器溫度（YAS4.81 以後，原始值，單位未定義）
                Axis encoderTemp = new Axis();
                rt = yrc1000.ReadEncoderTemperature(1, ref encoderTemp, out err);
                Console.WriteLine(encoderTemp);
                ErrMsg(rt, err);

                //RCC44 再生電力量（YAS4.90 以後）
                RegenerativePower regen = new RegenerativePower();
                rt = yrc1000.ReadRegenerativePower(ref regen, out err);
                Console.WriteLine(regen);
                ErrMsg(rt, err);

                //RCC45 變頻器溫度（YAS5.20 以後，原始值，單位未定義）
                int converterTemp = 0;
                rt = yrc1000.ReadConverterTemperature(1, ref converterTemp, out err);
                Console.WriteLine(converterTemp);
                ErrMsg(rt, err);

                //RCC39/40 移動指令：機器人會實際移動！
                //請先確認工作範圍淨空、以低速測試，並準備好緊急停止。需伺服 ON 且為遠端模式。
                //實驗性功能（尚未經實機驗證），預設停用，必須明確啟用才能呼叫。
                yrc1000.EnableMotionCommands = true;
                //RCC40 脈波移動：R1 以 1% 速度關節移動到各軸 0 pulse（請依實際情況修改目標位置）
                var pulseMove = new MovePulseData
                {
                    RobotGroup = 1,
                    SpeedType = 0,  //0: %（關節）
                    Speed = 100,    //0.01% 單位 → 1%
                    RobotAxes = new Axis()
                };
                rt = yrc1000.MovePulse(MOVE_OPERATION.LinkAbsolute, pulseMove, out err);
                ErrMsg(rt, err);

                //RCC39 直角座標移動：R1 沿基座座標 X 方向直線增量移動 10 mm，速度 10 mm/s
                var cartesianMove = new MoveCartesianData
                {
                    RobotGroup = 1,
                    SpeedType = 1,   //1: V（直角）
                    Speed = 100,     //0.1 mm/s 單位 → 10 mm/s
                    Coordinate = 16, //16: 基座座標
                    X = 10000        //μm → 10 mm
                };
                rt = yrc1000.MoveCartesian(MOVE_OPERATION.StraightIncrement, cartesianMove, out err);
                ErrMsg(rt, err);

                //FCC01 檔案控制：列出 → 下載 → 上傳 → 刪除
                //注意：FileLoad 會覆寫、FileDelete 會刪除控制器上的檔案，請使用測試用的 JOB 名稱。
                string[] jobs;
                rt = yrc1000.FileList("*.JBI", out jobs, out err);
                Console.WriteLine(string.Join("\r\n", jobs));
                ErrMsg(rt, err); //沒有符合的檔案時 err 可能為 E2A7

                rt = yrc1000.FileSave("TEST.JBI", @"C:\temp\TEST.JBI", out err);
                ErrMsg(rt, err); //檔案不存在時 err 可能為 E29C，且不會建立本機檔案

                byte[] jobBytes;
                rt = yrc1000.FileSave("TEST.JBI", out jobBytes, out err);
                Console.WriteLine($"downloaded {jobBytes.Length} bytes");
                ErrMsg(rt, err);

                rt = yrc1000.FileLoad("TEST.JBI", @"C:\temp\TEST.JBI", out err);
                ErrMsg(rt, err);

                rt = yrc1000.FileDelete("TEST.JBI", out err);
                ErrMsg(rt, err);
                */

                #endregion

            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
            Console.ReadLine();
        }

        /// <summary>
        /// 用來推測 ReadTorqueData 原始值的意義：在不同姿勢下各取樣數次，最後列出比較表。
        /// 判讀方式：
        /// 1. 重力方向相反的姿勢（例如手臂前伸 / 後伸），L、U 軸的值應該變號 → 確認有號整數解析正確。
        /// 2. S 軸繞垂直軸旋轉、不承受重力，靜止時應接近 0。
        /// 3. 手臂水平伸直時 L 軸的大小：約數十 → 可能是 1%（額定扭力）；約數千 → 可能是 0.01%。
        /// </summary>
        /// <param name="robot">已建立的 YHSES</param>
        /// <param name="group">控制群組（1: R1）</param>
        private static void LogTorqueByPosture(YHSES robot, ushort group)
        {
            const int samples = 10;
            const int intervalMs = 50;
            var rows = new System.Collections.Generic.List<Tuple<string, double[], int[], int[]>>();

            while (true)
            {
                Console.Write("姿勢名稱（直接按 ENTER 結束）: ");
                string label = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(label)) break;

                var sum = new double[8];
                var min = new int[8];
                var max = new int[8];
                int ok = 0;
                for (int i = 0; i < samples; i++)
                {
                    var axis = new Axis();
                    int rt = robot.ReadTorqueData(group, ref axis, out ushort err);
                    if (rt != 0)
                    {
                        ErrMsg(rt, err);
                        continue;
                    }

                    int[] v = { axis.Axis_1, axis.Axis_2, axis.Axis_3, axis.Axis_4,
                                axis.Axis_5, axis.Axis_6, axis.Axis_7, axis.Axis_8 };
                    for (int a = 0; a < 8; a++)
                    {
                        sum[a] += v[a];
                        min[a] = ok == 0 ? v[a] : Math.Min(min[a], v[a]);
                        max[a] = ok == 0 ? v[a] : Math.Max(max[a], v[a]);
                    }
                    ok++;
                    Thread.Sleep(intervalMs);
                }

                if (ok == 0)
                {
                    Console.WriteLine("讀取全部失敗，略過此姿勢。");
                    continue;
                }

                var avg = new double[8];
                for (int a = 0; a < 8; a++) avg[a] = sum[a] / ok;
                rows.Add(Tuple.Create(label, avg, min, max));
                Console.WriteLine($"  avg: {string.Join(", ", Array.ConvertAll(avg, x => x.ToString("F1")))}");
            }

            Console.WriteLine("\r\n===== 扭力原始值比較（平均 [最小~最大]）=====");
            foreach (var row in rows)
            {
                Console.WriteLine(row.Item1);
                for (int a = 0; a < 8; a++)
                {
                    Console.WriteLine($"  Axis_{a + 1}: {row.Item2[a],10:F1} [{row.Item3[a]} ~ {row.Item4[a]}]");
                }
            }
        }

        private static void ErrMsg(int rt, ushort err)
        {
            Console.WriteLine($"result: {rt}, {err:X4}");
        }
    }
}
