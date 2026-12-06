# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Overview

`YRCC` is a C# client library for the Yaskawa High Speed Ethernet Server (HSES, a UDP-based robot control protocol) for YRC1000 (tested), DX200 and FS100 (untested). It implements every command in the YRC1000 HSES manual 178942-1CD: 45 robot control commands (§3.3.3) and 5 file control commands (§3.3.4). README.md tracks which ones are hardware-tested.

Solution `YaskawaRobot.sln` contains:
- `YRCC/`: the library (SDK-style csproj, multi-targets `net472;netstandard2.0`; depends on `System.Text.Encoding.CodePages`). Package ID `YaskawaRobot.YHSES`, assembly name `YRCC`.
- `YRCC.Tests/`: xUnit tests (`net8.0`) that run against a local UDP mock server (`MockHsesServer`).
- `Example/`: a .NET Framework 4.7.2 console app that references YRCC (usage demo). Samples live in commented-out `Tested` / `Untested` regions.

## Commands

- Build: `dotnet build YaskawaRobot.sln`
- Test: `dotnet test YRCC.Tests` (no controller needed)
- Run a single test: `dotnet test YRCC.Tests --filter "FullyQualifiedName~<TestName>"`
- Running `Example` requires a reachable controller (default IP `192.168.255.1`).
- There is no linter. CI (`.github/workflows/ci.yml`) builds, tests and packs on every PR and push to `main`.

## Architecture

- Single public class `YHSES` (`public sealed partial class`, implements `IDisposable`), split across files in `YRCC/Library/`:
  - `YHSES.cs`: core. Socket/UDP state, ports (robot control 10040, file control 10041), `Transmit`, connect/disconnect, error-packet synthesis, file block transfer, and the shared plural helpers `ReadPlural<T>` / `WritePlural<T>`.
  - `YHSES.RCCnn.cs`: one file per robot control command, where `nn` is the manual section number (RCC01 = §3.3.3.1 = 0x70 alarm data ... RCC45 = §3.3.3.45 = 0x0413 converter temperature). Each file holds the public method(s), private decode helpers, and the public data classes (e.g. `AlarmData`) for that command.
  - `YHSES.FCC01.cs`: file control commands (`FileDelete`, `FileList`, `FileSave`, `FileLoad`; batch backup is `FileSave("/SPDRV/CMOSBK.BIN", ...)`).
- `YRCC/Packet/`: `PacketHeader` (constants incl. `MAX_DATA_SIZE = 479`), `PacketReq` (builds request bytes), `PacketAns` (parses response).

### Command method pattern
Public methods follow `int ReadXxx(..., ref/out data, out ushort err_code)`: build a `PacketReq(division, req_id, cmd_no, inst, attr, service, data, size)`, call `Transmit(req.ToBytes(), port)`, set `err_code = ans.added_status`, decode `ans.data` only when `ans.status == ERROR_SUCCESS`, and return `ans.status`. Follow this pattern when adding commands.

Plural (batch) commands (0x300-0x309, 0x30C) are named `Read*Plural` / `Write*Plural`. They go through `ReadPlural<T>` / `WritePlural<T>`, so each one only supplies the element size and an encode/decode function. Each exposes its manual maximum count as a `PLURAL_*_MAX` constant, for reference only.

### Validation principle
If the controller can answer a bad request with an error code (manual §3.4.2 Added Status Code), don't check it client-side. Send the request and return status `0x1F` + `err_code`. This covers writable ranges, plural count maximums, multiple-of-2 counts, string lengths in single writes, and even data over the 479-byte packet limit (E49F). The HSES format has been stable across generations (fields reserved on FS100 are used on YRC1000), so hard-coding one generation's value rules would block valid requests on newer controllers. Document the expected error code in XML docs instead.

Only throw before sending when the controller would misread the packet instead of rejecting it:
- overflowing a fixed-width field that shifts later fields (`SelectJob` 32-byte name, 16/32-byte slots in `WriteStrDataPlural` / `WriteStr32DataPlural`)
- null arrays or elements that can't be encoded
- negative counts (they become huge `uint` values)

Exception, a safety gate rather than validation: commands that move the robot (`MoveCartesian` 0x8A, `MovePulse` 0x8B) throw `InvalidOperationException` before sending unless `YHSES.EnableMotionCommands` is true (default false). They are marked experimental (not hardware-verified). Any new motion command must call `EnsureMotionCommandsEnabled` first.

### Transport notes
- `Transmit` is serialized by `SocketLock`; it connects lazily and disconnects after the call if it had to connect.
- Socket errors do not throw: they are converted via `GenerateErrorAnsPacket` into an answer with `ERROR_CONNECTION` (1) and the socket error code as `added_status`, and `IsConnectOK` is updated. Note that 1 can't be told apart from a controller status of 1 (see TODO.md).
- Text encoding: ASCII for dates/ids, UTF-8 for job/file names, and the configurable `YHSES.PendantEncoding` for pendant-language fields (alarm names and sub code strings, `DisplayMessage`, S variables). It must match the controller's pendant language and defaults to Big5 when the constructor's `pendantEncoding` argument is omitted. Big5 requires `CodePagesEncodingProvider`, registered in the `YHSES` static constructor (needed on netstandard/.NET Core). Timestamps use `DATE_PATTERN` (`yyyy/MM/dd HH:mm`).
- Units the manual doesn't define (torque, encoder and converter temperature) are returned as raw values and documented as such.
- Source comments/XML docs are largely in Traditional Chinese; keep that style when editing existing files.

## Tests

- `MockHsesServer` binds a loopback UDP port and replies through a handler (`req => byte[]`); build replies with `MockHsesServer.BuildAnswer(...)`. It runs on its own thread with blocking receives. Don't switch it back to an async thread-pool loop: tests block pool threads while waiting, and the loop was starved on small CI runners, causing random timeouts.
- An exception thrown inside the handler (e.g. an `Assert`) is rethrown on `Dispose`, so the test shows the real failure.
- Tests that call `Encoding.GetEncoding(950)` before constructing a `YHSES` must register `CodePagesEncodingProvider` themselves (see `RccTests`' static constructor). Otherwise they pass or fail depending on test order.

## Release process

The version lives only in `<Version>` in `YRCC/YRCC.csproj`. Changing it does not publish anything; only a `v*` tag does:
1. Bump `<Version>` in its own PR and merge it.
2. Push a matching tag, e.g. `git tag v1.1.0 && git push origin v1.1.0`. CI fails if the tag doesn't match `<Version>`.
3. CI creates a GitHub Release with the nupkg/snupkg. Tags containing `-` (e.g. `v1.1.0-beta.1`) are marked as prereleases.

Any breaking public API change needs a major version bump; TODO.md collects candidates for 2.0.0.
