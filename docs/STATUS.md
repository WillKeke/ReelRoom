# Status Snapshot

## Current State
- Core MVP pipeline for the watch-party app is implemented across Prompt 1–7:
  - Shared DTOs and enums in `ReelRoom.Shared`.
  - In-memory room model + cleanup host at `ReelRoom/Rooming`.
  - REST endpoints:
    - `POST /api/rooms`
    - `GET /api/rooms/{roomId}`
  - SignalR hub mapped at `/hubs/room` with join/host actions/chat/reactions.
  - Blazor landing page at `/` with create/join flow and room invite copy.
  - Room page at `/room/{roomId}` with real-time presence, chat, reactions, and role.
  - YouTube iframe wrapper + JS interop + host controls + guest sync heartbeat.
  - Prompt 7 baseline sync and host-left UX status behavior are wired.

## Missing vs MVP Spec
- [x] Shared contracts and DTOs
- [x] REST room creation + snapshot endpoint
- [x] In-memory room store with TTL cleanup
- [x] SignalR hub (join/video/playback/chat/reactions/heartbeat)
- [x] Landing page for create/join + clipboard helper
- [x] Room page skeleton with localStorage nickname + SignalR wiring
- [x] YouTube player interop + host controls + peer sync
- [x] Drift-based playback correction (>=1.5s) and heartbeat loop (1s)
- [x] Host-left state handling + connection status/error banners
- [ ] Optional UX hardening:
  - More resilient host-left UX across tabs during reconnection windows
  - “Autoplay blocked” prompt and retry UX polish
  - Better mobile drawer experience for chat/reactions
- [x] Security hardening pass for public open-source release (initial)
  - CSP and security headers are now enforced.
  - Dependency/vulnerability checks have been run.
  - Participant snapshots no longer expose transport identifiers (`ConnectionId`).

## Run Commands
- `dotnet --info` (verify SDK 10 is available)
- `dotnet build`
- `dotnet test`
- `dotnet list ReelRoom/ReelRoom.csproj package --vulnerable --include-transitive`
- `dotnet list ReelRoom.Tests/ReelRoom.Tests.csproj package --vulnerable --include-transitive`
- This launch profile change is only for this project (`ReelRoom`); other apps are unchanged unless they explicitly use the same ports.
- `dotnet run --project ReelRoom --launch-profile http` (environment in this repo may need:
  - `-p:RestoreFallbackFolders=\"\"` (or `-p:RestoreIgnoreFailedSources=true`) to avoid a Windows fallback package path resolution issue on non-Windows)
- Default urls from `ReelRoom/Properties/launchSettings.json`:
  - `http://localhost:5265`
  - `https://localhost:7285`
