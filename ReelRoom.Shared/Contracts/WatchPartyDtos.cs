namespace ReelRoom.Shared.Contracts;

public sealed record RoomCreateResponse(
    string RoomId,
    string HostKey,
    string HostUrl,
    string GuestUrl,
    DateTimeOffset ExpiresAtUtc);

public sealed record RoomSnapshotDto(
    string RoomId,
    string? VideoUrl,
    string? VideoId,
    bool IsPlaying,
    double CurrentTimeSeconds,
    long ServerTimeUnixMs,
    bool IsCallerHost,
    ParticipantDto[] Participants);

public sealed record ParticipantDto(
    string Nickname,
    bool IsHost,
    DateTimeOffset JoinedAtUtc);

public sealed record ChatMessageDto(
    string Id,
    string Nickname,
    string Message,
    DateTimeOffset SentAtUtc);

public sealed record ReactionDto(
    string Nickname,
    string Emoji,
    double VideoTimeSeconds,
    DateTimeOffset SentAtUtc);

public sealed record PlaybackStateDto(
    bool IsPlaying,
    double CurrentTimeSeconds,
    long ClientSentUnixMs,
    long ServerReceivedUnixMs);

public sealed record SetVideoDto(
    string YouTubeUrl);

public sealed record RoomErrorDto(
    RoomErrorCode Code,
    string Message);
