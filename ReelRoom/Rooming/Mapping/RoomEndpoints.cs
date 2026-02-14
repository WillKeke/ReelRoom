using Microsoft.AspNetCore.Mvc;
using ReelRoom.Shared.Contracts;
using ReelRoom.Rooming;

namespace ReelRoom.Rooming.Mapping;

public static class RoomEndpoints
{
    public static IEndpointConventionBuilder MapRoomApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");

        api.MapPost("/rooms", (HttpContext context, IRoomStore roomStore) =>
        {
            var now = DateTimeOffset.UtcNow;
            var room = roomStore.CreateRoom(now);
            var baseUri = BuildBaseUri(context);
            var roomId = room.RoomId;
            var hostUrl = new Uri(baseUri, $"/room/{roomId}?host={Uri.EscapeDataString(room.HostKey)}").ToString();
            var guestUrl = new Uri(baseUri, $"/room/{roomId}").ToString();

            return Results.Created(
                $"/api/rooms/{roomId}",
                new RoomCreateResponse(
                    roomId,
                    room.HostKey,
                    hostUrl,
                    guestUrl,
                    room.ExpiresAtUtc));
        });

        api.MapGet("/rooms/{roomId}", (string roomId, IRoomStore roomStore) =>
        {
            if (!RoomValidation.TryNormalizeRoomId(roomId, out var normalizedRoomId))
            {
                return Results.NotFound(new { message = "Room not found." });
            }

            if (!roomStore.TryGetRoom(normalizedRoomId, out var room))
            {
                return Results.NotFound(new { message = "Room not found." });
            }

            return Results.Ok(roomStore.ToSnapshot(normalizedRoomId));
        });

        return api;
    }

    private static Uri BuildBaseUri(HttpContext context)
    {
        return new Uri($"{context.Request.Scheme}://{context.Request.Host}");
    }
}
