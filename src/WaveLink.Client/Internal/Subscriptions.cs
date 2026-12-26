using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;

namespace WaveLink.Client.Internal;

/// <summary>
/// What one connection asked Wave Link to tell. Each thing is asked for once, however many follow it, and turned off
/// when the last one stops.
/// </summary>
/// <param name="connection">The connection.</param>
/// <param name="logger">The logger.</param>
[SuppressMessage(
    "Design",
    "CA1001",
    Justification = "The semaphore holds nothing to free while its wait handle is unused."
)]
internal sealed partial class Subscriptions(WaveLinkConnection connection, ILogger logger)
{
    private readonly Dictionary<Subscription, int> _followers = [];

    // Keeps the requests in the order of the changes, so that the last one Wave Link gets is the one that counts.
    private readonly SemaphoreSlim _changing = new(1, 1);

    /// <summary>Follows the volume of a source, or without one the app in front.</summary>
    public async Task<IAsyncDisposable> FollowAsync(LevelSource? source, CancellationToken ct)
    {
        var subscription = Subscription.To(source, isEnabled: true);
        await _changing.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            int followers = _followers.GetValueOrDefault(subscription);
            if (followers is 0)
            {
                await SendAsync(subscription, ct).ConfigureAwait(false);
            }

            _followers[subscription] = followers + 1;
            return new Follower(this, source);
        }
        finally
        {
            _ = _changing.Release();
        }
    }

    [LoggerMessage(
        EventId = 6,
        Level = LogLevel.Debug,
        Message = "Wave Link could not be told to stop sending something."
    )]
    private static partial void LogUnfollowFailed(ILogger logger, Exception exception);

    private Task<bool> SendAsync(Subscription subscription, CancellationToken ct) =>
        connection.SendAsync(
            "setSubscription",
            JsonSerializer.SerializeToNode(subscription, WaveLinkJsonContext.Default.Subscription)
                as JsonObject,
            static _ => true,
            ct
        );

    private async Task UnfollowAsync(LevelSource? source)
    {
        var subscription = Subscription.To(source, isEnabled: true);
        await _changing.WaitAsync().ConfigureAwait(false);
        try
        {
            _followers[subscription]--;
            if (_followers[subscription] is 0 && !connection.Completion.IsCompleted)
            {
                await SendAsync(Subscription.To(source, isEnabled: false), CancellationToken.None)
                    .ConfigureAwait(false);
            }
        }
        catch (WaveLinkException ex)
        {
            LogUnfollowFailed(logger, ex);
        }
        finally
        {
            _ = _changing.Release();
        }
    }

    private sealed class Follower(Subscriptions subscriptions, LevelSource? source)
        : IAsyncDisposable
    {
        private int _isDisposed;

        public async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _isDisposed, 1) is 0)
            {
                await subscriptions.UnfollowAsync(source).ConfigureAwait(false);
            }
        }
    }
}
