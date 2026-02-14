using ReelRoom.Shared.Contracts;

namespace ReelRoom.Rooming;

public interface IRoomStore
{
    TimeSpan DefaultRoomTtl { get; }

    RoomState CreateRoom(DateTimeOffset nowUtc);
    bool TryGetRoom(string roomId, out RoomState room);
    RoomState? GetRoom(string roomId);

    void TouchRoom(string roomId, DateTimeOffset nowUtc);

    bool AddOrUpdateParticipant(string roomId, string connectionId, string nickname, bool isHost, out RoomParticipant participant);
    bool TryGetRoomByConnectionId(string connectionId, out RoomState room);
    bool RemoveParticipant(string connectionId, out RoomState room, out RoomParticipant participant);

    bool SetVideo(string roomId, string videoUrl, string videoId, DateTimeOffset nowUtc);
    bool SetPlaybackState(string roomId, bool isPlaying, double currentTimeSeconds, long serverReceivedUnixMs, DateTimeOffset nowUtc);
    void RemoveExpiredRooms(DateTimeOffset nowUtc);

    RoomSnapshotDto? ToSnapshot(string roomId, string? requestingConnectionId = null);
}
