using ReelRoom.Shared.Contracts;

namespace ReelRoom.Components.Pages.Room;

public sealed class RoomStateViewModel
{
    public string RoomId { get; set; } = string.Empty;
    public bool IsHost { get; set; }
    public bool IsConnected { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;
    public string ConnectionStatus { get; set; } = "Connecting";

    public string? VideoId { get; set; }
    public bool IsPlaying { get; set; }
    public double CurrentTimeSeconds { get; set; }
    public long ServerTimeUnixMs { get; set; }

    public List<ParticipantDto> Participants { get; } = new();
    public List<ChatMessageDto> Messages { get; } = new();
    public List<ReactionDto> Reactions { get; } = new();
}
