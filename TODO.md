# TODO

Last updated: 2026-12-06

## NuGet publishing

Package ID `YaskawaRobot.YHSES` (assembly name is still `YRCC`). Current version `1.0.1` (published as a GitHub Release, not yet on nuget.org).

- [x] Package metadata, single version source (`Version`), XML docs, snupkg, SourceLink (`chore/nuget-packaging`)
- [x] Verify `dotnet pack -c Release` output locally (net472 + netstandard2.0, with the CodePages dependency)
- [ ] Create a nuget.org account and API key (never commit it to the repo)
- [ ] Publish `1.0.1`: `dotnet nuget push <nupkg> -k <key> -s https://api.nuget.org/v3/index.json`
- [ ] Add NuGet install instructions to the README
- [x] Fix the README sample code (`rt` and `err` were undeclared, so it couldn't be copied as-is)
- [x] GitHub Actions: build + pack, create a GitHub Release on `v*` tags (`.github/workflows/ci.yml`, packs `YRCC/YRCC.csproj` only)
- [x] Publish GitHub Release `v1.0.1` (with nupkg / snupkg); the old `v1.0.0.0` release is annotated as a legacy DLL zip
- [ ] Add a nuget.org publish step to the workflow (API key as a repo secret)
- [ ] Confirm the hsinkoyu/fs100 license allows it to be referenced, and credit it in the package description

## Next release (2.0.0)

`1.0.1` is released; skipping `1.1.0` and batching new features + breaking API changes into `2.0.0`. Release steps: bump `<Version>` in `YRCC/YRCC.csproj` in its own PR, merge, then push tag `v2.0.0`. Only the tag triggers the release.

- [ ] Bump `<Version>` to `2.0.0`
- [ ] Release notes: plural read/write methods for 0x300-0x309 (`Read*Plural` / `Write*Plural`, `PLURAL_*_MAX` constants)
- [ ] Release notes: remaining robot control commands (0x30A/0x30B sub code alarms, 0x8A/0x8B move instructions, 0x8C/0x30C 32-byte strings, 0x0411-0x0413 encoder temperature, regenerative power, converter temperature). All 45 robot control commands are now implemented
- [ ] Release notes: `MoveCartesian` / `MovePulse` are experimental and disabled by default. Set `YHSES.EnableMotionCommands = true` to call them; otherwise they throw `InvalidOperationException` without sending anything
- [ ] Release notes, behavior change: `WriteStrData` no longer throws `ArgumentException` for values over 16 bytes. It sends the request and returns the controller's error code
- [ ] Release notes, behavior change: older single read methods (RCC01-06, RCC09-14, RCC16) no longer throw when the answer is shorter than the manual layout; missing fields read as 0 (scalar reads keep the old value). `WritePosData` / `WriteBasePosData` / `WriteExAxisData` throw `ArgumentNullException` for a null `config` (was `NullReferenceException`), and `WritePosData` sends zero axes when `AxisData` is null
- [x] Breaking change: `Posistion` / `BasePosistion` renamed to `Position` / `BasePosition`
- [ ] `ERROR_CONNECTION = 1` can't be told apart from controller status value 1 (transport errors and controller status share the `int` return value)
- [ ] `req_id` is always 0, so responses aren't matched to requests (a late packet after a timeout can be read by the next request)
- [ ] `DisplayMessage` has no length limit check (confirm the protocol's maximum length first)
- [ ] The `Read*` decoders don't check `data.Length`; a short response throws `ArgumentException`
- [x] Automated tests added (`YRCC.Tests`, xUnit + local UDP mock server, runs in CI); still only hardware-tested on YRC1000, DX200 / FS100 untested
- [ ] Extend tests to the remaining RCC01~RCC26 commands, short-response handling, and timeout behavior

## Features

- [x] Commands enabled (untested on hardware): `RCC07` (position error), `RCC08` (torque), `RCC17` (base position), `RCC18` (external axis), `FCC01` (file control: `FileDelete`, `FileList`, `FileSave`, `FileLoad`)
- [x] Before enabling `RCC17`, handle `BasePosition.AxisData` defaulting to null
- [x] Removed the client-side 16-byte check in `WriteStrData`; the controller returns an error code for longer values. `WriteStrDataPlural` keeps it because each value has a fixed 16-byte slot
- [ ] Lightweight CLI tool (`YRCC.Cli`, callable from `cmd` / scripts, optional `--json` output): prioritize read-only diagnostics, file backup, and hardware-test probing (avoid or guard motion commands)

## Hardware testing (YRC1000)

Implemented and unit-tested against the mock server, but not yet tested on a real controller. Examples are in the `Untested` region of `Example/Program.cs`.

- [x] Opened [#24](https://github.com/df910105/YaskawaRobot/issues/24) calling for community volunteers to run hardware tests on real controllers (YRC1000 / DX200 / FS100); report results there

- [ ] `ReadAxisName` (0x74)
- [ ] `ReadPosErrorData` (0x76)
- [ ] `ReadTorqueData` (0x77): the manual doesn't define the unit; use `LogTorqueByPosture` to work it out, then update the XML docs and README
- [ ] `ReadBasePosData` / `WriteBasePosData` (0x80): test both data type 0 (pulse) and 16 (base coordinate)
- [ ] `ReadExAxisData` / `WriteExAxisData` (0x81)
- [ ] `HLockSwitch` (0x83)
- [ ] `FileList`
- [ ] `FileSave` (byte array and local file), including batch backup `/SPDRV/CMOSBK.BIN`
- [ ] `FileLoad` (byte array and local file)
- [ ] `FileDelete`
- [ ] Plural read/write (0x300-0x309): `ReadIODataPlural`, `ReadRegDataPlural`, `ReadByteDataPlural`, `ReadIntDataPlural`, `ReadDIntDataPlural`, `ReadRealDataPlural`, `ReadStrDataPlural`, `ReadPosDataPlural`, `ReadBasePosDataPlural`, `ReadExAxisDataPlural` and the matching `Write*Plural` methods. Record the error codes returned for counts over `PLURAL_*_MAX` (reads) and for odd I/O / B counts
- [ ] Plural writes that cross a writable boundary (e.g. registers from 550 with 20 values, past the writable 0-559; I/O from 2950 with 10 values, past 2956): check whether the controller rejects the whole request or writes the valid part before returning an error
- [ ] `ReadAlarmDataWithSubCode` / `ReadAlarmHistoryWithSubCode` (0x30A / 0x30B): check the sub code strings with an alarm that has a sub code (e.g. a servo alarm)
- [ ] `MovePulse` / `MoveCartesian` (0x8B / 0x8A): **moves the robot**. Once verified, drop the "experimental" note (keep the `EnableMotionCommands` opt-in). Test at low speed with a clear work area, in remote mode with servo on. Check units (μm, 0.0001 degree, speed units) and `StraightIncrement`
- [ ] `ReadStr32Data` / `WriteStr32Data` / `ReadStr32DataPlural` / `WriteStr32DataPlural` (0x8C / 0x30C)
- [ ] `ReadEncoderTemperature` (0x0411, YAS4.81+): the manual doesn't define the unit
- [ ] `ReadRegenerativePower` (0x0412, YAS4.90+)
- [ ] `ReadConverterTemperature` (0x0413, YAS5.20+): the manual doesn't define the unit

## Documentation

- [x] Update `CLAUDE.md`: `YHSES` implements `IDisposable`; package release process (bump `<Version>` → merge → push a matching `v*` tag); validation principle; test project and mock server notes
