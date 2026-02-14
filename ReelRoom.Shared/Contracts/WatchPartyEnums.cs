namespace ReelRoom.Shared.Contracts;

public enum ClientRole
{
    Host,
    Guest
}

public enum RoomErrorCode
{
    NotFound,
    NotHost,
    InvalidHostKey,
    InvalidYouTubeUrl,
    VideoNotEmbeddable
}
