using ReelRoom.Shared.Contracts;

namespace ReelRoom.Rooming;

public static class RoomAuthorization
{
    public static bool TryValidateHost(IRoomStore roomStore, string roomId, string connectionId, out RoomState room, out RoomErrorCode errorCode, out string errorMessage)
    {
        errorCode = RoomErrorCode.NotFound;
        errorMessage = "Room not found.";
        room = null!;

        if (!roomStore.TryGetRoom(roomId, out room))
        {
            return false;
        }

        if (!roomStore.TryGetRoomByConnectionId(connectionId, out var joinedRoom))
        {
            errorCode = RoomErrorCode.NotHost;
            errorMessage = "You are not connected to this room.";
            return false;
        }

        if (joinedRoom.RoomId != roomId ||
            !joinedRoom.Participants.TryGetValue(connectionId, out var participant) ||
            !participant.IsHost)
        {
            errorCode = RoomErrorCode.NotHost;
            errorMessage = "Only host can perform this action.";
            return false;
        }

        errorCode = default;
        errorMessage = string.Empty;
        return true;
    }
}
