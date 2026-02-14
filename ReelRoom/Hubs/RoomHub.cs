using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.WebUtilities;
using System.Text.RegularExpressions;
using ReelRoom.Rooming;
using ReelRoom.Shared.Contracts;

namespace ReelRoom.Hubs;

public sealed class RoomHub : Hub
{
    private const int MaxMessageLength = 300;
    private const double MaxPlaybackSeconds = 12 * 60 * 60;

    private static readonly HashSet<string> AllowedEmojis = new(StringComparer.Ordinal)
    {
        "😀", "😄", "👍", "🔥", "👏", "🎉", "❤️", "😂"
    };

    private static class EventNames
    {
        public const string RoomSnapshot = "RoomSnapshot";
        public const string ParticipantsUpdated = "ParticipantsUpdated";
        public const string VideoChanged = "VideoChanged";
        public const string PlaybackUpdated = "PlaybackUpdated";
        public const string ChatMessageReceived = "ChatMessageReceived";
        public const string ReactionReceived = "ReactionReceived";
        public const string RoomError = "RoomError";
    }

    private readonly IRoomStore _roomStore;

    public RoomHub(IRoomStore roomStore)
    {
        _roomStore = roomStore;
    }

    public async Task JoinRoom(string roomId, string nickname, string? hostKey)
    {
        if (!TryValidateRoomId(roomId, out var normalizedRoomId))
        {
            await SendError(RoomErrorCode.NotFound, "Room not found.");
            return;
        }

        if (!_roomStore.TryGetRoom(normalizedRoomId, out var room))
        {
            await SendError(RoomErrorCode.NotFound, "Room not found.");
            return;
        }

        var cleanNickname = (nickname ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(cleanNickname) || cleanNickname.Length > 20)
        {
            await SendError(RoomErrorCode.NotHost, "Nickname is required and must be 20 chars or fewer.");
            return;
        }

        var safeHostKey = (hostKey ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(safeHostKey) && !RoomValidation.AreHostKeysEqual(room.HostKey, safeHostKey))
        {
            await SendError(RoomErrorCode.InvalidHostKey, "Invalid host key. Joined as guest.");
        }

        var isHost = RoomValidation.AreHostKeysEqual(room.HostKey, safeHostKey);
        if (_roomStore.AddOrUpdateParticipant(normalizedRoomId, Context.ConnectionId, cleanNickname, isHost, out _))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, normalizedRoomId);

            await Clients.Caller.SendAsync(EventNames.RoomSnapshot, _roomStore.ToSnapshot(normalizedRoomId, Context.ConnectionId)!);
            await Clients.Group(normalizedRoomId).SendAsync(
                EventNames.ParticipantsUpdated,
                room.Participants.Values.Select(p => p.ToDto()).ToArray());

            _roomStore.TouchRoom(normalizedRoomId, DateTimeOffset.UtcNow);
            if (room.VideoId is not null)
            {
                await Clients.Caller.SendAsync(
                    EventNames.VideoChanged,
                    room.VideoId,
                    room.VideoUrl,
                    room.IsPlaying,
                    room.CurrentTimeSeconds);
            }

            return;
        }

        await SendError(RoomErrorCode.NotFound, "Unable to join room at this time.");
    }

    public async Task LeaveRoom(string roomId)
    {
        if (!TryValidateRoomId(roomId, out var normalizedRoomId))
        {
            await SendError(RoomErrorCode.NotFound, "Room not found.");
            return;
        }

        if (_roomStore.RemoveParticipant(Context.ConnectionId, out var room, out _))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, room.RoomId);
            await BroadcastParticipants(room);
        }
        else
        {
            await SendError(RoomErrorCode.NotFound, "Room not found.");
        }
    }

    public async Task HostSetVideo(string roomId, SetVideoDto dto)
    {
        if (!TryValidateRoomId(roomId, out var normalizedRoomId))
        {
            await SendError(RoomErrorCode.NotFound, "Room not found.");
            return;
        }

        if (!RoomAuthorization.TryValidateHost(_roomStore, normalizedRoomId, Context.ConnectionId, out var room, out var code, out var message))
        {
            await SendError(code, message);
            return;
        }

        var trimmedUrl = (dto.YouTubeUrl ?? string.Empty).Trim();
        if (trimmedUrl.Length > 2048)
        {
            await SendError(RoomErrorCode.InvalidYouTubeUrl, "Invalid or unsupported YouTube URL.");
            return;
        }

        if (!TryParseYouTubeVideoId(trimmedUrl, out var videoId))
        {
            await SendError(RoomErrorCode.InvalidYouTubeUrl, "Invalid or unsupported YouTube URL.");
            return;
        }

        room.VideoUrl = trimmedUrl;
        room.VideoId = videoId;
        room.IsPlaying = false;
        room.CurrentTimeSeconds = 0;
        _roomStore.SetVideo(normalizedRoomId, trimmedUrl, videoId, DateTimeOffset.UtcNow);

        await Clients.Group(normalizedRoomId).SendAsync(
            EventNames.VideoChanged,
            room.VideoId,
            room.VideoUrl,
            room.IsPlaying,
            room.CurrentTimeSeconds);

        await BroadcastPlayback(normalizedRoomId);
    }

    public async Task HostPlay(string roomId)
    {
        if (!TryValidateRoomId(roomId, out var normalizedRoomId))
        {
            await SendError(RoomErrorCode.NotFound, "Room not found.");
            return;
        }

        if (!RoomAuthorization.TryValidateHost(_roomStore, normalizedRoomId, Context.ConnectionId, out var _, out var code, out var message))
        {
            await SendError(code, message);
            return;
        }

        var serverTime = DateTimeOffset.UtcNow;
        _roomStore.SetPlaybackState(
            normalizedRoomId,
            true,
            GetCurrentTime(normalizedRoomId),
            serverTime.ToUnixTimeMilliseconds(),
            serverTime);
        await BroadcastPlayback(normalizedRoomId);
    }

    public async Task HostPause(string roomId)
    {
        if (!TryValidateRoomId(roomId, out var normalizedRoomId))
        {
            await SendError(RoomErrorCode.NotFound, "Room not found.");
            return;
        }

        if (!RoomAuthorization.TryValidateHost(_roomStore, normalizedRoomId, Context.ConnectionId, out var _, out var code, out var message))
        {
            await SendError(code, message);
            return;
        }

        var serverTime = DateTimeOffset.UtcNow;
        _roomStore.SetPlaybackState(
            normalizedRoomId,
            false,
            GetCurrentTime(normalizedRoomId),
            serverTime.ToUnixTimeMilliseconds(),
            serverTime);
        await BroadcastPlayback(normalizedRoomId);
    }

    public async Task HostSeek(string roomId, double timeSeconds)
    {
        if (!TryValidateRoomId(roomId, out var normalizedRoomId))
        {
            await SendError(RoomErrorCode.NotFound, "Room not found.");
            return;
        }

        if (!RoomAuthorization.TryValidateHost(_roomStore, normalizedRoomId, Context.ConnectionId, out var _, out var code, out var message))
        {
            await SendError(code, message);
            return;
        }

        var clampedTime = NormalizeTime(timeSeconds);
        var serverTime = DateTimeOffset.UtcNow;
        _roomStore.SetPlaybackState(normalizedRoomId, false, clampedTime, serverTime.ToUnixTimeMilliseconds(), serverTime);
        await BroadcastPlayback(normalizedRoomId);
    }

    public async Task HostHeartbeat(string roomId, PlaybackStateDto state)
    {
        if (!TryValidateRoomId(roomId, out var normalizedRoomId))
        {
            await SendError(RoomErrorCode.NotFound, "Room not found.");
            return;
        }

        if (!RoomAuthorization.TryValidateHost(_roomStore, normalizedRoomId, Context.ConnectionId, out var _, out var code, out var message))
        {
            await SendError(code, message);
            return;
        }

        var clampedTime = NormalizeTime(state.CurrentTimeSeconds);
        var serverTime = DateTimeOffset.UtcNow;
        var safeSentUnixMs = state.ClientSentUnixMs < 0 ? 0 : state.ClientSentUnixMs;

        _roomStore.SetPlaybackState(normalizedRoomId, state.IsPlaying, clampedTime, serverTime.ToUnixTimeMilliseconds(), serverTime);

        await BroadcastPlayback(normalizedRoomId, safeSentUnixMs, serverTime.ToUnixTimeMilliseconds());
    }

    public async Task SendChat(string roomId, string messageText)
    {
        if (!TryValidateRoomId(roomId, out var normalizedRoomId))
        {
            await SendError(RoomErrorCode.NotFound, "Room not found.");
            return;
        }

        if (!_roomStore.TryGetRoom(normalizedRoomId, out var room) || !_roomStore.TryGetRoomByConnectionId(Context.ConnectionId, out var joinedRoom) || joinedRoom.RoomId != normalizedRoomId)
        {
            await SendError(RoomErrorCode.NotFound, "Room not found.");
            return;
        }

        var trimmed = (messageText ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return;
        }

        if (trimmed.Length > MaxMessageLength)
        {
            trimmed = trimmed[..MaxMessageLength];
        }

        var participant = room.Participants.GetValueOrDefault(Context.ConnectionId);
        var payload = new ChatMessageDto(
            Guid.NewGuid().ToString("N"),
            participant?.Nickname ?? "Guest",
            trimmed,
            DateTimeOffset.UtcNow);

        _roomStore.TouchRoom(normalizedRoomId, DateTimeOffset.UtcNow);
        await Clients.Group(normalizedRoomId).SendAsync(EventNames.ChatMessageReceived, payload);
    }

    public async Task SendReaction(string roomId, string emoji, double videoTimeSeconds)
    {
        if (!TryValidateRoomId(roomId, out var normalizedRoomId))
        {
            await SendError(RoomErrorCode.NotFound, "Room not found.");
            return;
        }

        if (!_roomStore.TryGetRoom(normalizedRoomId, out var room) || !_roomStore.TryGetRoomByConnectionId(Context.ConnectionId, out var joinedRoom) || joinedRoom.RoomId != normalizedRoomId)
        {
            await SendError(RoomErrorCode.NotFound, "Room not found.");
            return;
        }

        if (!AllowedEmojis.Contains(emoji))
        {
            return;
        }

        var participant = room.Participants.GetValueOrDefault(Context.ConnectionId);
        var payload = new ReactionDto(
            participant?.Nickname ?? "Guest",
            emoji,
            NormalizeTime(videoTimeSeconds),
            DateTimeOffset.UtcNow);

        _roomStore.TouchRoom(normalizedRoomId, DateTimeOffset.UtcNow);
        await Clients.Group(normalizedRoomId).SendAsync(EventNames.ReactionReceived, payload);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (_roomStore.RemoveParticipant(Context.ConnectionId, out var room, out var participant))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, room.RoomId);
            await BroadcastParticipants(room);

            if (participant.IsHost)
            {
                await Clients.Group(room.RoomId).SendAsync(EventNames.RoomError, new RoomErrorDto(
                    RoomErrorCode.NotHost,
                    "Host left the room."));
            }
        }

        await base.OnDisconnectedAsync(exception);
    }

    private async Task BroadcastParticipants(RoomState room)
    {
        var participants = room.Participants.Values.Select(participant => participant.ToDto()).ToArray();
        await Clients.Group(room.RoomId).SendAsync(EventNames.ParticipantsUpdated, participants);
    }

    private async Task BroadcastPlayback(string roomId, long? clientSentUnixMs = null, long? serverReceivedUnixMs = null)
    {
        if (!_roomStore.TryGetRoom(roomId, out var room))
        {
            return;
        }

        await Clients.Group(roomId).SendAsync(
            EventNames.PlaybackUpdated,
            new PlaybackStateDto(
                room.IsPlaying,
                room.CurrentTimeSeconds,
                clientSentUnixMs ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                serverReceivedUnixMs ?? room.ServerReceivedUnixMs));
    }

    private async Task SendError(RoomErrorCode code, string message)
    {
        await Clients.Caller.SendAsync(EventNames.RoomError, new RoomErrorDto(code, message));
    }

    private double GetCurrentTime(string roomId)
    {
        return _roomStore.TryGetRoom(roomId, out var room)
            ? room.CurrentTimeSeconds
            : 0;
    }

    private static bool TryValidateRoomId(string roomId, out string normalizedRoomId)
    {
        return RoomValidation.TryNormalizeRoomId(roomId, out normalizedRoomId);
    }

    private static double NormalizeTime(double timeSeconds)
    {
        if (double.IsNaN(timeSeconds) || double.IsInfinity(timeSeconds))
        {
            return 0;
        }

        if (timeSeconds <= 0)
        {
            return 0;
        }

        return timeSeconds > MaxPlaybackSeconds
            ? MaxPlaybackSeconds
            : timeSeconds;
    }

    private static bool TryParseYouTubeVideoId(string url, out string videoId)
    {
        videoId = string.Empty;
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        var trimmed = url.Trim();
        if (VideoIdPattern.IsMatch(trimmed))
        {
            videoId = trimmed;
            return true;
        }

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri))
        {
            var withScheme = $"https://{trimmed}";
            if (!Uri.TryCreate(withScheme, UriKind.Absolute, out uri))
            {
                return false;
            }
        }

        var host = uri.Host;
        if (host.Equals("youtu.be", StringComparison.OrdinalIgnoreCase) || host.EndsWith(".youtu.be", StringComparison.OrdinalIgnoreCase))
        {
            var pathSegment = uri.AbsolutePath.Trim('/');
            if (VideoIdPattern.IsMatch(pathSegment))
            {
                videoId = pathSegment;
                return true;
            }

            return false;
        }

        if (!string.Equals(host, "youtube.com", StringComparison.OrdinalIgnoreCase) &&
            !host.EndsWith(".youtube.com", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (uri.AbsolutePath.StartsWith("/watch", StringComparison.OrdinalIgnoreCase) &&
            TryGetQueryValue(uri, "v", out var vValue) &&
            VideoIdPattern.IsMatch(vValue))
        {
            videoId = vValue;
            return true;
        }

        if (uri.AbsolutePath.StartsWith("/embed/", StringComparison.OrdinalIgnoreCase) ||
            uri.AbsolutePath.StartsWith("/shorts/", StringComparison.OrdinalIgnoreCase))
        {
            var segment = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? string.Empty;
            if (VideoIdPattern.IsMatch(segment))
            {
                videoId = segment;
                return true;
            }
        }

        return false;
    }

    private static bool TryGetQueryValue(Uri uri, string key, out string value)
    {
        if (!QueryHelpers.ParseQuery(uri.Query).TryGetValue(key, out var values))
        {
            value = string.Empty;
            return false;
        }

        value = values.FirstOrDefault() ?? string.Empty;
        return !string.IsNullOrWhiteSpace(value);
    }

    private static readonly Regex VideoIdPattern = new("^[A-Za-z0-9_-]{11}$", RegexOptions.Compiled);
}
