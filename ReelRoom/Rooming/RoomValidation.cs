using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace ReelRoom.Rooming;

public static class RoomValidation
{
    public const int RoomIdLength = 16;
    public const int HostKeyLength = 32;

    private static readonly Regex RoomIdPattern = new(
        $"^[A-Fa-f0-9]{{{RoomIdLength}}}$",
        RegexOptions.Compiled);

    private static readonly Regex HostKeyPattern = new(
        $"^[A-Fa-f0-9]{{{HostKeyLength}}}$",
        RegexOptions.Compiled);

    public static bool TryNormalizeRoomId(string? roomId, out string normalizedRoomId)
    {
        normalizedRoomId = (roomId ?? string.Empty).Trim().ToLowerInvariant();
        return RoomIdPattern.IsMatch(normalizedRoomId);
    }

    public static bool IsValidHostKey(string? hostKey)
    {
        return HostKeyPattern.IsMatch((hostKey ?? string.Empty).Trim());
    }

    public static bool AreHostKeysEqual(string expectedHostKey, string? providedHostKey)
    {
        var expected = (expectedHostKey ?? string.Empty).Trim();
        var provided = (providedHostKey ?? string.Empty).Trim();

        var expectedBytes = GetHostKeyBytes(expected);
        var providedBytes = GetHostKeyBytes(provided);

        return CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes);
    }

    public static string NewRoomId()
    {
        return RandomHex(RoomIdLength / 2);
    }

    public static string NewHostKey()
    {
        return RandomHex(HostKeyLength / 2);
    }

    private static string RandomHex(int bytes)
    {
        var buffer = new byte[bytes];
        RandomNumberGenerator.Fill(buffer);
        return Convert.ToHexString(buffer).ToLowerInvariant();
    }

    private static byte[] GetHostKeyBytes(string hostKey)
    {
        if (!HostKeyPattern.IsMatch(hostKey))
        {
            return new byte[HostKeyLength / 2];
        }

        try
        {
            var bytes = Convert.FromHexString(hostKey);
            if (bytes.Length != HostKeyLength / 2)
            {
                return new byte[HostKeyLength / 2];
            }

            return bytes;
        }
        catch
        {
            return new byte[HostKeyLength / 2];
        }
    }
}
