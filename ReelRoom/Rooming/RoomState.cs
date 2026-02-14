using System.Collections.Concurrent;
using ReelRoom.Shared.Contracts;

namespace ReelRoom.Rooming;

public sealed class RoomState
{
    public required string RoomId { get; init; }
    public required string HostKey { get; init; }

    public string? VideoUrl { get; set; }
    public string? VideoId { get; set; }
    public bool IsPlaying { get; set; }
    public double CurrentTimeSeconds { get; set; }
    public long ServerReceivedUnixMs { get; set; }

    public DateTimeOffset CreatedAtUtc { get; init; }
    public DateTimeOffset LastActiveUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }

    public ConcurrentDictionary<string, RoomParticipant> Participants { get; } = new();
}

public sealed class RoomParticipant
{
    public required string ConnectionId { get; init; }
    public string Nickname { get; set; } = string.Empty;
    public bool IsHost { get; set; }
    public DateTimeOffset JoinedAtUtc { get; init; }

    public ParticipantDto ToDto() => new(
        Nickname,
        IsHost,
        JoinedAtUtc);
}
