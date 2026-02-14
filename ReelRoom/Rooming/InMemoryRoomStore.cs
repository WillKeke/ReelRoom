using System.Collections.Concurrent;
using ReelRoom.Shared.Contracts;

namespace ReelRoom.Rooming;

public sealed class InMemoryRoomStore : IRoomStore
{
    private readonly ConcurrentDictionary<string, RoomState> _rooms = new();
    private readonly ConcurrentDictionary<string, string> _connectionRoomMap = new();

    public TimeSpan DefaultRoomTtl { get; } = TimeSpan.FromMinutes(30);

    public RoomState CreateRoom(DateTimeOffset nowUtc)
    {
        var room = new RoomState
        {
            RoomId = RoomValidation.NewRoomId(),
            HostKey = RoomValidation.NewHostKey(),
            CreatedAtUtc = nowUtc,
            LastActiveUtc = nowUtc,
            ExpiresAtUtc = nowUtc.Add(DefaultRoomTtl),
        };

        _rooms[room.RoomId] = room;
        return room;
    }

    public bool TryGetRoom(string roomId, out RoomState room)
    {
        return _rooms.TryGetValue(roomId, out room!);
    }

    public RoomState? GetRoom(string roomId)
    {
        return _rooms.TryGetValue(roomId, out var room) ? room : null;
    }

    public void TouchRoom(string roomId, DateTimeOffset nowUtc)
    {
        if (_rooms.TryGetValue(roomId, out var room))
        {
            room.LastActiveUtc = nowUtc;
            room.ExpiresAtUtc = nowUtc.Add(DefaultRoomTtl);
        }
    }

    public bool AddOrUpdateParticipant(string roomId, string connectionId, string nickname, bool isHost, out RoomParticipant participant)
    {
        participant = new RoomParticipant
        {
            ConnectionId = connectionId,
            Nickname = nickname,
            IsHost = isHost,
            JoinedAtUtc = DateTimeOffset.UtcNow
        };

        if (_connectionRoomMap.TryGetValue(connectionId, out var existingRoomId) &&
            _rooms.TryGetValue(existingRoomId, out var existingRoom))
        {
            existingRoom.Participants.TryRemove(connectionId, out _);
        }

        if (!_rooms.TryGetValue(roomId, out var room))
        {
            _connectionRoomMap.TryRemove(connectionId, out _);
            return false;
        }

        room.Participants.AddOrUpdate(
            connectionId,
            participant,
            (_, existing) =>
            {
                existing.Nickname = nickname;
                existing.IsHost = isHost;
                return existing;
            });

        _connectionRoomMap[connectionId] = roomId;
        if (isHost)
        {
            foreach (var entry in room.Participants)
            {
                if (entry.Key != connectionId)
                {
                    entry.Value.IsHost = false;
                }
            }
        }

        participant = room.Participants[connectionId];
        TouchRoom(roomId, DateTimeOffset.UtcNow);
        return true;
    }

    public bool TryGetRoomByConnectionId(string connectionId, out RoomState room)
    {
        room = null!;
        if (!_connectionRoomMap.TryGetValue(connectionId, out var roomId))
        {
            return false;
        }

        return _rooms.TryGetValue(roomId, out room!);
    }

    public bool RemoveParticipant(string connectionId, out RoomState room, out RoomParticipant participant)
    {
        participant = null!;
        room = null!;

        if (!_connectionRoomMap.TryRemove(connectionId, out var roomId) ||
            !_rooms.TryGetValue(roomId, out var roomValue))
        {
            return false;
        }

        room = roomValue;

        if (!room.Participants.TryRemove(connectionId, out var removedParticipant))
        {
            return false;
        }

        participant = removedParticipant!;
        TouchRoom(roomId, DateTimeOffset.UtcNow);
        return true;
    }

    public bool SetVideo(string roomId, string videoUrl, string videoId, DateTimeOffset nowUtc)
    {
        if (!_rooms.TryGetValue(roomId, out var room))
        {
            return false;
        }

        room.VideoUrl = videoUrl;
        room.VideoId = videoId;
        room.IsPlaying = false;
        room.CurrentTimeSeconds = 0;
        room.ServerReceivedUnixMs = nowUtc.ToUnixTimeMilliseconds();
        TouchRoom(roomId, nowUtc);
        return true;
    }

    public bool SetPlaybackState(string roomId, bool isPlaying, double currentTimeSeconds, long serverReceivedUnixMs, DateTimeOffset nowUtc)
    {
        if (!_rooms.TryGetValue(roomId, out var room))
        {
            return false;
        }

        room.IsPlaying = isPlaying;
        room.CurrentTimeSeconds = currentTimeSeconds;
        room.ServerReceivedUnixMs = serverReceivedUnixMs;
        TouchRoom(roomId, nowUtc);
        return true;
    }

    public void RemoveExpiredRooms(DateTimeOffset nowUtc)
    {
        foreach (var room in _rooms)
        {
            if (room.Value.ExpiresAtUtc < nowUtc)
            {
                _rooms.TryRemove(room.Key, out var removedRoom);

                if (removedRoom != null)
                {
                    foreach (var connectionId in removedRoom.Participants.Keys)
                    {
                        _connectionRoomMap.TryRemove(connectionId, out _);
                    }
                }
            }
        }
    }

    public RoomSnapshotDto? ToSnapshot(string roomId, string? requestingConnectionId = null)
    {
        if (!_rooms.TryGetValue(roomId, out var room))
        {
            return null;
        }

        var participants = room.Participants.Values.Select(participant => participant.ToDto()).ToArray();
        var isCallerHost = room.Participants.TryGetValue(requestingConnectionId ?? string.Empty, out var requester) && requester.IsHost;

        return new RoomSnapshotDto(
            room.RoomId,
            room.VideoUrl,
            room.VideoId,
            room.IsPlaying,
            room.CurrentTimeSeconds,
            room.ServerReceivedUnixMs,
            isCallerHost,
            participants);
    }
}
