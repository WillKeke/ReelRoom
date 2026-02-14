

# Sequential build prompts (run in order after Prompt 0)

## Prompt 1: Shared contracts (DTOs) + core domain types

```text
Goal: Add shared contracts/types for the WatchParty MVP.

Create these DTOs (names can vary slightly but keep intent):
- RoomCreateResponse: RoomId, HostKey, HostUrl, GuestUrl, ExpiresAtUtc
- RoomSnapshotDto: RoomId, VideoUrl (nullable), VideoId (nullable), IsPlaying, CurrentTimeSeconds, ServerTimeUnixMs, Participants[]
- ParticipantDto: ConnectionId (or opaque id), Nickname, IsHost, JoinedAtUtc
- ChatMessageDto: Id, Nickname, Message, SentAtUtc
- ReactionDto: Nickname, Emoji, VideoTimeSeconds, SentAtUtc
- PlaybackStateDto: IsPlaying, CurrentTimeSeconds, ClientSentUnixMs, ServerReceivedUnixMs
- SetVideoDto: YouTubeUrl

Also add enums:
- ClientRole: Host, Guest
- RoomErrorCode: NotFound, NotHost, InvalidHostKey, InvalidYouTubeUrl, VideoNotEmbeddable

Rules:
- Enable nullable reference types.
- Use DateTimeOffset for times and long UnixMs where needed.
- Keep serialization-friendly (System.Text.Json defaults).
- Place in a shared project if the solution has one; otherwise create a /Shared folder under the main project (or create a small Shared class library referenced by both server/client if applicable).

Validation:
- dotnet build passes.

Do not implement logic yet.
```

---

## Prompt 2: Server in-memory room store + REST endpoints

```text
Goal: Implement server-side room management for WatchParty MVP.

Implement:
1) IRoomStore + InMemoryRoomStore using ConcurrentDictionary<string, RoomState>.
2) RoomState should hold:
   - RoomId
   - HostKey
   - VideoUrl (nullable), VideoId (nullable)
   - IsPlaying, CurrentTimeSeconds
   - Participants dictionary (by ConnectionId)
   - CreatedAtUtc, LastActiveUtc, ExpiresAtUtc
3) Add a background cleanup service that removes expired rooms every 1–5 minutes.
4) Add minimal REST API:
   - POST /api/rooms
     - creates a room
     - returns RoomCreateResponse including HostUrl and GuestUrl
     - HostUrl should be /room/{roomId}?host={hostKey}
     - GuestUrl should be /room/{roomId}
   - GET /api/rooms/{roomId}
     - returns RoomSnapshotDto (without exposing HostKey)

Rules:
- No DB.
- No auth.
- Treat HostKey as secret (never returned from GET).
- Use app base URL from request to build absolute URLs when possible; otherwise return relative urls too.

Validation:
- Add minimal unit tests for InMemoryRoomStore:
  - creates room
  - cannot fetch non-existent
  - expiry cleanup removes old rooms (can be tested by manipulating timestamps or by calling cleanup method directly)
- dotnet test passes (add a test project if missing).
- dotnet run still works.

Keep code readable and MVP-focused.
```

---

## Prompt 3: SignalR hub for join/sync/chat/reactions

```text
Goal: Implement SignalR RoomHub for WatchParty MVP.

Add a SignalR hub (RoomHub) with these client->server methods:

Join/leave:
- JoinRoom(roomId, nickname, hostKeyNullable)
  - Validates room exists
  - If hostKey matches room.HostKey: mark this connection as host (IsHost=true)
  - Add participant and join SignalR group for roomId
  - Send caller a RoomSnapshotDto (initial state)
  - Broadcast ParticipantsUpdated (participants list or snapshot) to group
- LeaveRoom(roomId) optional; otherwise handle via OnDisconnectedAsync.

Host-only methods (reject if caller not host):
- HostSetVideo(roomId, SetVideoDto)
  - Parse YouTubeUrl into VideoId (support youtu.be and youtube.com/watch?v=)
  - Store VideoUrl + VideoId in room state
  - Reset playback state to paused at 0 unless you choose to keep it
  - Broadcast VideoChanged (payload includes videoId/videoUrl)
- HostPlay(roomId)
- HostPause(roomId)
- HostSeek(roomId, timeSeconds)
- HostHeartbeat(roomId, PlaybackStateDto)
  - Update room state
  - Broadcast PlaybackUpdated (include ServerReceivedUnixMs)

Everyone methods:
- SendChat(roomId, messageText)
  - sanitize (trim, max length 300, reject empty)
  - Broadcast ChatMessageReceived(ChatMessageDto)
- SendReaction(roomId, emoji, videoTimeSeconds)
  - allow only a small whitelist emoji set for MVP
  - Broadcast ReactionReceived(ReactionDto)

Server->client event names (string constants):
- RoomSnapshot
- ParticipantsUpdated
- VideoChanged
- PlaybackUpdated
- ChatMessageReceived
- ReactionReceived
- RoomError

Also implement:
- OnDisconnectedAsync: remove participant from any room they joined. Track connectionId->roomId mapping (in room store or hub Context.Items).
- Update room.LastActiveUtc on any interaction.

Validation:
- Add at least one unit test for host enforcement logic if feasible (e.g., call internal methods or extract authorization checks into a testable helper).
- Update README with manual test steps:
  - create room
  - open host in one tab and guest in another
  - verify chat broadcasts
  - verify non-host cannot call host methods (should get RoomError)

No DB. Keep it tight.
```

---

## Prompt 4: Landing page (create/join) + routing + clipboard helper

```text
Goal: Build the Blazor UI landing page for WatchParty.

Implement:
- Route "/" page with:
  - Create button:
    - calls POST /api/rooms
    - redirects to HostUrl returned
    - also offers “Copy invite link” (GuestUrl) to clipboard
  - Join form:
    - accepts either roomId or a URL containing /room/{roomId}
    - navigates client-side to /room/{roomId}
- Add a lightweight layout with dark-mode styling (CSS variables ok).
- Add a small “How it works” section:
  - Host pastes YouTube link in room
  - Guests join via link
  - Host controls sync

Implementation notes:
- Use HttpClient correctly depending on the template structure (server-rendered + interactive components may use different patterns).
- Add a tiny client-side clipboard helper via JS interop (navigator.clipboard.writeText).

Validation:
- dotnet build
- dotnet run and confirm create/join flow works (room page can be placeholder for now).
```

---

## Prompt 5: Room page UI skeleton + SignalR client connection

```text
Goal: Implement the Room page client behaviors (without YouTube playback yet).

Implement /room/{roomId} page with:
- Reads query string `host` (hostKey) and stores IsHost flag client-side if present.
- Nickname:
  - If not in localStorage, prompt user for nickname (max 20 chars, trim).
  - Persist nickname in localStorage.
- SignalR:
  - Create HubConnection to /hubs/room
  - OnConnected: invoke JoinRoom(roomId, nickname, hostKeyNullable)
  - Register handlers for:
    - RoomSnapshot -> update local state
    - ParticipantsUpdated -> update participants list
    - ChatMessageReceived -> append to chat
    - ReactionReceived -> show in UI (for now, append to a “reactions feed” list)
    - RoomError -> show banner

UI structure:
- Header: Room ID, participant count, “Copy invite link” button
- Main area: placeholder panel where video player will go later
- Sidebar / bottom drawer (responsive):
  - Participant list
  - Chat panel (messages + input)
  - Reaction buttons (simple grid)

UI components (create separate Razor components):
- ParticipantList.razor
- ChatPanel.razor
- ReactionPanel.razor
- RoomHeader.razor

State management:
- Keep state in a RoomStateViewModel owned by the Room page, passed down to components.
- Keep it simple: no external state library.

Validation:
- Manual: open host room URL in one tab, guest URL in another, type chat both ways, confirm participant list updates.
- dotnet build passes.
```

---

## Prompt 6: YouTube IFrame player + JS interop wrapper + host controls

```text
Goal: Implement YouTube playback using the YouTube IFrame API + Blazor JS interop.

Implement:
1) A JS module (wwwroot/js/youtubePlayer.js) that:
   - loads the YouTube IFrame API once
   - creates a player in a target div
   - exposes functions:
     - initPlayer(elementId, dotNetRef, initialVideoIdNullable)
     - loadVideo(videoId)
     - play()
     - pause()
     - seekTo(seconds)
     - getCurrentTime()
     - getPlayerState()
   - optionally calls back to .NET on state changes for host mode only (keep minimal).

2) A C# service wrapper (YouTubePlayerInterop) that calls the JS module via IJSRuntime.

3) A YouTubePlayer.razor component:
   - hosts the div container
   - initializes player on first render
   - accepts parameters: VideoId, IsHost
   - exposes methods or callbacks so Room page can call play/pause/seek.

4) Room page wiring:
   - Host UI:
     - input for YouTube URL + “Load” button
     - Play/Pause buttons
     - Seek slider (or a simple input for seconds for MVP)
   - When host clicks Load, call hub HostSetVideo(roomId, url)
   - On VideoChanged, all clients call player.loadVideo(videoId)
   - On PlaybackUpdated, guests apply play/pause/seek to match host state

Edge cases:
- Some videos disallow embedding. If player error indicates embedding disabled, show a clear message.
- Autoplay may be blocked. If play fails, show “Click play to start” overlay for guests.

Sync baseline (simple version for this phase):
- Guests: if drift > 2.0 seconds, seek to host time.
- Otherwise do nothing.

Validation:
- Manual multi-tab test:
  - host loads a YouTube video, plays/pauses/seeks
  - guest follows along and stays roughly synced
- dotnet build passes.
```

---

## Prompt 7: Sync algorithm (heartbeat) + responsive polish + “host left” UX

```text
Goal: Improve synchronization stability and UX polish.

Implement sync strategy:
- Host:
  - Start a timer when in room with a video loaded.
  - Every 1s: read player current time + playing state and call HostHeartbeat(roomId, PlaybackStateDto).
- Server:
  - On HostHeartbeat: store state and broadcast PlaybackUpdated with ServerReceivedUnixMs.
- Guests:
  - On PlaybackUpdated: compute drift = abs(localTime - hostTimeAdjusted)
  - If drift > 1.5s, seekTo(hostTime)
  - If play/pause mismatch, apply play/pause
  - Rate-limit corrections so it doesn’t oscillate (e.g., no more than once per 2 seconds).

UX polish:
- Responsive layout:
  - desktop: video + chat sidebar
  - mobile: video on top, chat/reactions in a bottom drawer or stacked layout
- Add “Copy Invite Link” button that copies GuestUrl (no host key).
- Add participant count and connection status (“Connected”, “Reconnecting…”).
- Show toast/banner for errors from RoomError.
- If host disconnects:
  - show “Host left” message
  - disable host controls for everyone until host returns
  - keep chat usable

Validation:
- Manual: run server, open 3 tabs, let it play for 1–2 minutes, confirm drift doesn’t explode.
- dotnet build passes.
```

---

That’s the whole “runbook.” Prompt 0 gives you a clean, honest inventory of what exists and what’s missing, then Prompts 1–7 build the rest without turning your repo into an archeological site.
