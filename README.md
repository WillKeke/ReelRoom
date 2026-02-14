# ReelRoom

A YouTube watch-room built with Blazor + SignalR.
Guests join via room URL, host uses a secret query key, and everyone syncs playback, chat, and reactions in real time.

When deployed, room links and invite URLs are generated from the request host, so in production they will be rooted at your domain (`reelroom.app`).

## Run (Windows/WSL)
- `dotnet --info`
- `dotnet build`
- `dotnet test`
- `dotnet list ReelRoom/ReelRoom.csproj package --vulnerable --include-transitive`
- `dotnet list ReelRoom.Tests/ReelRoom.Tests.csproj package --vulnerable --include-transitive`
- This launch-profile port update is scoped to this `ReelRoom` project only; other repositories/projects are unaffected unless they share the same explicit ports.
- This MVP runs without SQL Server/EF setup (no required DB).
- `dotnet run --project ReelRoom --launch-profile http`
  - In this environment, if restore fails on Linux/WSL with
    `Unable to find fallback package folder 'C:\\Program Files (x86)\\Microsoft Visual Studio\\Shared\\NuGetPackages'`,
    use:
    - `-p:RestoreFallbackFolders=\"\"` (or `-p:RestoreIgnoreFailedSources=true`)
  - If you see `Address already in use`, kill the process on 5265 (or change `applicationUrl`):
    `lsof -tiTCP:5265 -sTCP:LISTEN | xargs kill -9`
  - If port `5265` is busy, pass `--urls http://127.0.0.1:5055` (or another free port).
  - For Visual Studio/JS debugger instability, start without hot reload + browser debug attach:
    `dotnet run --project ReelRoom --launch-profile http --no-hot-reload`

## Core URLs
- Create/join UI: `/`
- Room page: `/room/{roomId}`
- API: `/api/rooms`, `/api/rooms/{roomId}`
- SignalR hub: `/hubs/room`

## Security
- Review `docs/SECURITY.md` before public release.
- Current hardening includes:
  - Security headers and CSP
  - Request/connection limits
  - Room/host-key and video-id validation
  - Hub host-authorized actions only

## State
Implementation includes all Prompt 1–7 pieces:
- shared contracts
- room store + cleanup
- REST endpoints
- SignalR sync/chats/reactions + heartbeat
- room landing + room UI
- YouTube iframe interop + host controls
- baseline drift correction and host-left UX

See `docs/END_TO_END.md` and `docs/STATUS.md` for detailed behavior.
