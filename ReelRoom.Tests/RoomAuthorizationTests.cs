using Xunit;

using ReelRoom.Rooming;
using ReelRoom.Shared.Contracts;

namespace ReelRoom.Tests;

public class RoomAuthorizationTests
{
    [Fact]
    public void TryValidateHost_ReturnsFalseForGuestConnection()
    {
        var store = new InMemoryRoomStore();
        var room = store.CreateRoom(DateTimeOffset.UtcNow);
        var connectionId = "conn-guest";

        store.AddOrUpdateParticipant(room.RoomId, connectionId, "Guest", isHost: false, out _);

        var result = RoomAuthorization.TryValidateHost(store, room.RoomId, connectionId, out _, out var code, out _);

        Assert.False(result);
        Assert.Equal(RoomErrorCode.NotHost, code);
    }

    [Fact]
    public void TryValidateHost_ReturnsTrueForHostConnection()
    {
        var store = new InMemoryRoomStore();
        var room = store.CreateRoom(DateTimeOffset.UtcNow);
        var hostConnectionId = "conn-host";

        store.AddOrUpdateParticipant(room.RoomId, hostConnectionId, "Host", isHost: true, out _);

        var result = RoomAuthorization.TryValidateHost(store, room.RoomId, hostConnectionId, out _, out var code, out _);

        Assert.True(result);
        Assert.Equal(default(RoomErrorCode), code);
    }
}
