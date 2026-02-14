using Xunit;

using ReelRoom.Rooming;

namespace ReelRoom.Tests;

public class InMemoryRoomStoreTests
{
    [Fact]
    public void CreateRoom_StoresAndReturnsRoom()
    {
        var store = new InMemoryRoomStore();
        var room = store.CreateRoom(DateTimeOffset.UtcNow);

        Assert.False(string.IsNullOrWhiteSpace(room.RoomId));
        Assert.Equal(RoomValidation.RoomIdLength, room.RoomId.Length);
        Assert.False(string.IsNullOrWhiteSpace(room.HostKey));
        Assert.Equal(RoomValidation.HostKeyLength, room.HostKey.Length);
        Assert.True(store.TryGetRoom(room.RoomId, out var found));
        Assert.Equal(room.RoomId, found.RoomId);
    }

    [Fact]
    public void TryGetRoom_MissingRoom_ReturnsFalse()
    {
        var store = new InMemoryRoomStore();

        Assert.False(store.TryGetRoom("missing", out _));
    }

    [Fact]
    public void RemoveExpiredRooms_RemovesOldRooms()
    {
        var store = new InMemoryRoomStore();
        var oldRoom = store.CreateRoom(DateTimeOffset.UtcNow.AddMinutes(-40));
        var freshRoom = store.CreateRoom(DateTimeOffset.UtcNow);

        oldRoom.ExpiresAtUtc = DateTimeOffset.UtcNow.AddSeconds(-1);
        freshRoom.ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(30);

        store.RemoveExpiredRooms(DateTimeOffset.UtcNow);

        Assert.False(store.TryGetRoom(oldRoom.RoomId, out _));
        Assert.True(store.TryGetRoom(freshRoom.RoomId, out _));
    }

    [Fact]
    public void ToSnapshot_DoesNotLeakConnectionId_ToParticipantsAndReportsCallerRole()
    {
        var store = new InMemoryRoomStore();
        var room = store.CreateRoom(DateTimeOffset.UtcNow);

        store.AddOrUpdateParticipant(room.RoomId, "host-conn", "Host", isHost: true, out _);
        store.AddOrUpdateParticipant(room.RoomId, "guest-conn", "Guest", isHost: false, out _);

        var snapshotForHost = store.ToSnapshot(room.RoomId, "host-conn");
        Assert.NotNull(snapshotForHost);
        Assert.NotEmpty(snapshotForHost!.Participants);
        Assert.Equal(2, snapshotForHost.Participants.Length);
        Assert.Contains(snapshotForHost.Participants, p => p.Nickname == "Host" && p.IsHost);
        Assert.Contains(snapshotForHost.Participants, p => p.Nickname == "Guest" && !p.IsHost);
        Assert.True(snapshotForHost.IsCallerHost);

        var snapshotForGuest = store.ToSnapshot(room.RoomId, "guest-conn");
        Assert.NotNull(snapshotForGuest);
        Assert.False(snapshotForGuest!.IsCallerHost);
        Assert.All(snapshotForGuest.Participants, participant =>
            Assert.False(string.IsNullOrWhiteSpace(participant.Nickname)));
    }
}
