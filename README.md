# YaskawaRobot
Yaskawa High Speed Ethernet Server for .NET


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

## Methods
43/47 Robot control commands is completed.

## Usage
```C#
using YRCC;

class Program
{
    static void Main()
    {
        YHSES yrc1000 = new YHSES("192.168.255.1");
        
        SystemInfo systemInfo = new SystemInfo();
        rt = yrc1000.ReadSystemInfoData(11, ref systemInfo, out err);
        Console.WriteLine(systemInfo);
    }
}
```

## Ref
* https://github.com/hsinkoyu/fs100
* [Documentation](https://www.motoman.com/getmedia/38CD89D5-C90D-4C5A-8628-0551C44C9A6C/178942-1CD.pdf.aspx?ext=.pdf)

### Controller support sources
* [Motoman 175837-1CD](https://www.motoman.com/getmedia/05801eba-f31a-4360-b67b-a0d624f579df/175837-1CD)
* [YMConnect Frequently Asked Questions](https://knowledge.motoman.com/hc/en-us/articles/33634471611154-YMConnect-Frequently-Asked-Questions)
* [YMConnect Overview](https://knowledge.motoman.com/hc/en-us/articles/21550281015319-YMConnect-Overview)
* [YMConnect developer portal](https://developer.motoman.com/en/YMConnect)
* [Motoman NEXT (YNX controller)](https://www.motoman.com/en-us/campaign/next)
