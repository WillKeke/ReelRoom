# ReelRoom End-to-End Guide

## 1) What runs where
- `ReelRoom` is the server host and renders the interactive Blazor app via server mode.
- `ReelRoom.Client` contains reusable client-side types (interop service/component helpers).
- `ReelRoom.Shared` contains all contract types used by both server and client.
- `ReelRoom.Tests` validates room store and host authorization behavior.

## 2) App startup and hosting
1. Server registers:
   - Razor/Blazor rendering
   - SignalR (`AddSignalR`)
   - In-memory room and cleanup services (`IRoomStore`, `RoomCleanupService`)
   - No SQL store is required for MVP (room state remains in-memory).
2. Endpoints:
   - API routes are registered through `app.MapRoomApi()`.
   - SignalR hub is mapped with `app.MapHub<RoomHub>("/hubs/room")`.
3. On run, `RoomCleanupService` removes expired rooms every minute based on `ExpiresAtUtc`.

## 3) Room lifecycle
### Create
- `POST /api/rooms`:
  - creates a 16-char room id
  - generates hidden host key
  - returns `RoomCreateResponse` with:
    - `HostUrl` in `/room/{roomId}?host={hostKey}`
    - `GuestUrl` in `/room/{roomId}`
- This endpoint is used by the landing page "Create room" button.

### Load snapshot
- `GET /api/rooms/{roomId}`:
  - returns `RoomSnapshotDto` with current room state and participants.
  - host key is never returned in snapshot.

### Expiration
- Rooms track `CreatedAtUtc`, `LastActiveUtc`, `ExpiresAtUtc`.
- Default TTL is 30 minutes.
- `RoomCleanupService` calls `RemoveExpiredRooms` every minute.

## 4) SignalR contract
### Server methods
- `JoinRoom(roomId, nickname, hostKey)`
- `LeaveRoom(roomId)`
- `HostSetVideo(roomId, SetVideoDto)`
- `HostPlay(roomId)`
- `HostPause(roomId)`
- `HostSeek(roomId, timeSeconds)`
- `HostHeartbeat(roomId, PlaybackStateDto)`
- `SendChat(roomId, messageText)`
- `SendReaction(roomId, emoji, videoTimeSeconds)`

### Server broadcasts
- `RoomSnapshot`
- `ParticipantsUpdated`
- `VideoChanged`
- `PlaybackUpdated`
- `ChatMessageReceived`
- `ReactionReceived`
- `RoomError`

## 5) Room page behavior (`/room/{roomId}`)
1. Host visits `HostUrl` or guest visits `GuestUrl`.
2. `?host=...` is parsed client-side on load.
3. If nickname is missing, client prompts and stores it in `localStorage` (`watchParty.nickname`).
4. Client connects to `/hubs/room`, sends `JoinRoom`, and receives a `RoomSnapshot`.
5. UI reflects:
   - room id and participant list
   - nickname list updates via `ParticipantsUpdated`
   - real-time chat and reactions
   - connection status (`Connected`, `Reconnecting...`, etc.)
6. If host key is valid, `IsHost` is true and host control panel appears.

## 6) YouTube playback and sync
- `YouTubePlayer.razor` wraps a JS player module (`wwwroot/js/youtubePlayer.js`).
- Host flow:
  1. Enter a YouTube URL + Load.
  2. Server validates URL and parses video id.
  3. Server updates room state and broadcasts `VideoChanged`.
  4. Guests/host load corresponding video in player.
- Host controls:
  - Load/Play/Pause/Seek call hub methods for source-of-truth sync.
- Sync:
  - Host sends `HostHeartbeat` every second while active.
  - Guests apply playback updates:
    - play/pause state
    - seek drift correction when drift > ~1.5s
  - corrections are throttled (`~2s`) to avoid oscillation.
- Host-left:
  - If no host participant is present, room shows a host-left warning and disables host actions.

## 7) API/feature status at a glance
- ✅ Create/join
- ✅ room presence + cleanup
- ✅ chat + reactions
- ✅ playback control + drift correction
- ✅ shared contract-first client/server typing
- ✅ docs + baseline run/test steps
- ⚪ remaining polish only (UI drawer/overlay behavior, reconnect edge polish)

## 8) Useful commands
- Inspect and validate tooling:
  - `dotnet --info`
  - `dotnet build`
  - `dotnet test`
- Run app:
  - `dotnet run --project ReelRoom --launch-profile http`
    - If non-Windows package fallback resolution complains, add:
      - `-p:RestoreFallbackFolders=\"\"` (or `-p:RestoreIgnoreFailedSources=true`)
  - Default ports are now:
    - `http://localhost:5265`
    - `https://localhost:7285`
  - If needed, override with `--urls http://127.0.0.1:5055`.
