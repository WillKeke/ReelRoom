using Xunit;

using ReelRoom.Rooming;

namespace ReelRoom.Tests;

public class RoomValidationTests
{
    [Fact]
    public void TryNormalizeRoomId_RejectsInvalidIds()
    {
        Assert.False(RoomValidation.TryNormalizeRoomId("abc123", out _));
        Assert.False(RoomValidation.TryNormalizeRoomId("GHIJKLmnopqrstuvwxyz", out _));
        Assert.False(RoomValidation.TryNormalizeRoomId("12345678901234567", out _));
    }

    [Fact]
    public void TryNormalizeRoomId_NormalizesAndAcceptsValidIds()
    {
        Assert.True(RoomValidation.TryNormalizeRoomId("0123456789ABCDEF", out var normalized));
        Assert.Equal("0123456789abcdef", normalized);
        Assert.Equal(RoomValidation.RoomIdLength, normalized.Length);
    }

    [Fact]
    public void IsValidHostKey_RequiresValidHexKeyLength()
    {
        Assert.False(RoomValidation.IsValidHostKey("short"));
        Assert.False(RoomValidation.IsValidHostKey("G1234"));
        Assert.True(RoomValidation.IsValidHostKey("0123456789ABCDEF0123456789ABCDEF"));
        Assert.True(RoomValidation.IsValidHostKey("0123456789abcdef0123456789abcdef"));
    }

    [Fact]
    public void AreHostKeysEqual_IsCaseInsensitiveAndRejectsInvalid()
    {
        var hostKey = "0123456789ABCDEF0123456789ABCDEF";
        var upper = hostKey.ToUpperInvariant();
        var lower = hostKey.ToLowerInvariant();
        var invalid = "zzzz";

        Assert.True(RoomValidation.AreHostKeysEqual(upper, lower));
        Assert.True(RoomValidation.AreHostKeysEqual(lower, upper));
        Assert.False(RoomValidation.AreHostKeysEqual(hostKey, invalid));
        Assert.False(RoomValidation.AreHostKeysEqual(hostKey, string.Empty));
    }
}
