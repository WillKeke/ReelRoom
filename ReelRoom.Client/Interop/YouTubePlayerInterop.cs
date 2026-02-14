using System.Text.RegularExpressions;
using Microsoft.JSInterop.Infrastructure;
using Microsoft.JSInterop;

namespace ReelRoom.Client.Interop;

public sealed class YouTubePlayerInterop : IAsyncDisposable
{
    private readonly IJSRuntime _jsRuntime;
    private static readonly Regex VideoIdPattern = new("^[A-Za-z0-9_-]{11}$", RegexOptions.Compiled);
    private IJSObjectReference? _module;

    public YouTubePlayerInterop(IJSRuntime jsRuntime)
    {
        _jsRuntime = jsRuntime;
    }

    public async Task InitializeAsync(string elementId, DotNetObjectReference<object>? dotnetRef, string? initialVideoId)
    {
        _module ??= await _jsRuntime.InvokeAsync<IJSObjectReference>("import", "/js/youtubePlayer.js");
        var sanitizedVideoId = SanitizeVideoId(initialVideoId);
        await _module.InvokeVoidAsync("initPlayer", elementId, dotnetRef, sanitizedVideoId);
    }

    public async Task LoadVideoAsync(string elementId, string videoId)
    {
        await EnsureModule();
        var sanitizedVideoId = SanitizeVideoId(videoId);
        if (string.IsNullOrWhiteSpace(sanitizedVideoId))
        {
            return;
        }

        await _module!.InvokeVoidAsync("loadVideo", elementId, sanitizedVideoId);
    }

    public async Task PlayAsync(string elementId)
    {
        await EnsureModule();
        await _module!.InvokeVoidAsync("play", elementId);
    }

    public async Task PauseAsync(string elementId)
    {
        await EnsureModule();
        await _module!.InvokeVoidAsync("pause", elementId);
    }

    public async Task SeekToAsync(string elementId, double seconds)
    {
        await EnsureModule();
        await _module!.InvokeVoidAsync("seekTo", elementId, seconds);
    }

    public async Task<double> GetCurrentTimeAsync(string elementId)
    {
        await EnsureModule();
        return await _module!.InvokeAsync<double>("getCurrentTime", elementId);
    }

    public async Task<int> GetPlayerStateAsync(string elementId)
    {
        await EnsureModule();
        return await _module!.InvokeAsync<int>("getPlayerState", elementId);
    }

    private static string? SanitizeVideoId(string? videoId)
    {
        if (string.IsNullOrWhiteSpace(videoId))
        {
            return null;
        }

        var trimmed = videoId.Trim();
        return VideoIdPattern.IsMatch(trimmed) ? trimmed : null;
    }

    private async Task EnsureModule()
    {
        _module ??= await _jsRuntime.InvokeAsync<IJSObjectReference>("import", "/js/youtubePlayer.js");
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            try
            {
                await _module.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
                // Ignore disconnected-circuit disposal races.
            }
            catch (InvalidOperationException)
            {
                // Ignore disposal races during teardown.
            }
            _module = null;
        }
    }
}
