# YaskawaRobot
Yaskawa High Speed Ethernet Server for .NET


## Usage
```C#
using System;
using YRCC;

class Program
{
    static void Main()
    {
        using (var yrc1000 = new YHSES("192.168.255.1"))
        {
            var systemInfo = new SystemInfo();
            int rt = yrc1000.ReadSystemInfoData(11, ref systemInfo, out ushort err);
            Console.WriteLine(rt == 0 ? systemInfo.ToString() : $"Error: {rt}, {err:X4}");
        }
    }
}
```

## Controller Support
| Controller   | Status |
|--------------|--------|
| YRC1000      | Tested |
| YRC1000micro | Untested (same generation as YRC1000, expected to work) |
| DX200        | Untested |
| FS100        | Untested |
| DX100        | Untested (requires system software DS2.07.00A or later) |

Notes:
* The High Speed Ethernet Server is a controller option; it must be enabled on the controller (contact your local Yaskawa office).
* Protocol support does not guarantee every command works on older controllers. Yaskawa's own YMConnect SDK limits motion and kinematics features to YRC1000 and newer.
* Support for the newer YNX1000 controller is unknown.
* This list is based on Yaskawa's YMConnect supported-controller list and Motoman documentation (see [Controller support sources](#controller-support-sources)).

## Platform Support
* C# (.NET Framework 4.7.2, .NET Standard 2.0 -- covers .NET Core 2.0+, .NET 5/6/7/8/9+)
* LabVIEW (.NET Framework 4.7.2)

## Features
Supports the robot control commands (port 10040) and file control commands (port 10041) of the High Speed Ethernet Server.

Methods return the controller status (0 = OK) and the error code through `err_code`. Connection errors return 1 instead of throwing.

Pendant-language text (alarm names, `DisplayMessage`, S variables) uses `YHSES.PendantEncoding`, which defaults to Big5. Set it to match the pendant language.

## Implementation Status
Based on the manual [178942-1CD](#ref). "Tested" means tested on a YRC1000. "Untested" means it's only covered by unit tests against a mock server.

### Robot control (45/45)
| Command | Method | Status |
|---|---|---|
| 0x70 | `ReadAlarmData` | Tested |
| 0x71 | `ReadAlarmHistory` | Tested |
| 0x72 | `ReadStatusInfo` | Tested |
| 0x73 | `ReadExecutingJob` | Tested |
| 0x74 | `ReadAxisName` | Untested |
| 0x75 | `ReadRobotPos` | Tested |
| 0x76 | `ReadPosErrorData` | Untested |
| 0x77 | `ReadTorqueData` | Untested, the unit is not documented in the manual |
| 0x78 | `ReadIOData` / `WriteIOData` | Tested |
| 0x79 | `ReadRegData` / `WriteRegData` | Tested |
| 0x7A | `ReadByteData` / `WriteByteData` | Tested |
| 0x7B | `ReadIntData` / `WriteIntData` | Tested |
| 0x7C | `ReadDIntData` / `WriteDIntData` | Tested |
| 0x7D | `ReadRealData` / `WriteRealData` | Tested |
| 0x7E | `ReadStrData` / `WriteStrData` | Tested |
| 0x7F | `ReadPosData` / `WritePosData` | Tested |
| 0x80 | `ReadBasePosData` / `WriteBasePosData` | Untested |
| 0x81 | `ReadExAxisData` / `WriteExAxisData` | Untested |
| 0x82 | `AlarmReset` / `ErrorCancel` | Tested |
| 0x83 | `HoldSwitch` / `ServoSwitch` | Tested |
| 0x83 | `HLockSwitch` | Untested |
| 0x84 | `SwitchCycleType` | Tested |
| 0x85 | `DisplayMessage` | Tested |
| 0x86 | `StartJob` | Tested |
| 0x87 | `SelectJob` | Tested |
| 0x88 | `ReadTimeData` | Tested |
| 0x89 | `ReadSystemInfoData` | Tested |
| 0x300 | `ReadIODataPlural` / `WriteIODataPlural` | Untested |
| 0x301 | `ReadRegDataPlural` / `WriteRegDataPlural` | Untested |
| 0x302 | `ReadByteDataPlural` / `WriteByteDataPlural` | Untested |
| 0x303 | `ReadIntDataPlural` / `WriteIntDataPlural` | Untested |
| 0x304 | `ReadDIntDataPlural` / `WriteDIntDataPlural` | Untested |
| 0x305 | `ReadRealDataPlural` / `WriteRealDataPlural` | Untested |
| 0x306 | `ReadStrDataPlural` / `WriteStrDataPlural` | Untested |
| 0x307 | `ReadPosDataPlural` / `WritePosDataPlural` | Untested |
| 0x308 | `ReadBasePosDataPlural` / `WriteBasePosDataPlural` | Untested |
| 0x309 | `ReadExAxisDataPlural` / `WriteExAxisDataPlural` | Untested |
| 0x30A | `ReadAlarmDataWithSubCode` | Untested |
| 0x30B | `ReadAlarmHistoryWithSubCode` | Untested |
| 0x8A | `MoveCartesian` | Experimental, untested, moves the robot. Disabled unless `EnableMotionCommands = true` |
| 0x8B | `MovePulse` | Experimental, untested, moves the robot. Disabled unless `EnableMotionCommands = true` |
| 0x8C | `ReadStr32Data` / `WriteStr32Data` | Untested |
| 0x30C | `ReadStr32DataPlural` / `WriteStr32DataPlural` | Untested |
| 0x0411 | `ReadEncoderTemperature` | Untested, needs YAS4.81 or later, the unit is not documented |
| 0x0412 | `ReadRegenerativePower` | Untested, needs YAS4.90 or later |
| 0x0413 | `ReadConverterTemperature` | Untested, needs YAS5.20 or later, the unit is not documented |

The plural methods read or write several consecutive items in one request. Each command has a maximum count from the manual (`YHSES.PLURAL_*_MAX`). The library doesn't check it. The controller returns an error code instead.

### File control (5/5)
`FileDelete`, `FileLoad`, `FileSave`, `FileList`. For a batch CMOS backup, call `FileSave("/SPDRV/CMOSBK.BIN", ...)`. None of these have been tested on hardware yet.

## Ref
* https://github.com/hsinkoyu/fs100
* [Documentation](https://www.motoman.com/getmedia/38CD89D5-C90D-4C5A-8628-0551C44C9A6C/178942-1CD.pdf.aspx?ext=.pdf)

### Controller support sources
* [Motoman 175837-1CD](https://www.motoman.com/getmedia/05801eba-f31a-4360-b67b-a0d624f579df/175837-1CD)
* [YMConnect Frequently Asked Questions](https://knowledge.motoman.com/hc/en-us/articles/33634471611154-YMConnect-Frequently-Asked-Questions)
* [YMConnect Overview](https://knowledge.motoman.com/hc/en-us/articles/21550281015319-YMConnect-Overview)
* [YMConnect developer portal](https://developer.motoman.com/en/YMConnect)
* [Motoman NEXT (YNX controller)](https://www.motoman.com/en-us/campaign/next)
