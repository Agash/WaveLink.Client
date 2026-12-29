using System.Buffers;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;

namespace WaveLink.Client.Internal;

/// <summary>
/// One connection to Wave Link, from its opening to its end: sends JSON-RPC requests, and matches the answers by id.
/// </summary>
internal sealed partial class WaveLinkConnection : IAsyncDisposable
{
    private const int ReadSize = 16 * 1024;

    private static readonly TimeSpan _closeTimeout = TimeSpan.FromSeconds(2);
    private static readonly JsonNodeOptions _nodes = new() { PropertyNameCaseInsensitive = false };
    private static readonly JsonDocumentOptions _strict = new()
    {
        AllowDuplicateProperties = false,
    };

    private readonly ClientWebSocket _socket;
    private readonly WaveLinkClientOptions _options;
    private readonly ILogger _logger;
    private readonly Action<string, JsonObject> _onNotification;
    private readonly ConcurrentDictionary<int, PendingRequest> _pending = new();

    [SuppressMessage(
        "Usage",
        "CA2213",
        Justification = "Holds nothing to free while its wait handle is unused, and a send may still release it."
    )]
    private readonly SemaphoreSlim _sending = new(1, 1);
    private readonly CancellationTokenSource _stop = new();
    private int _lastId;
    private int _isDisposed;
    private volatile bool _hasEnded;

    private WaveLinkConnection(
        ClientWebSocket socket,
        WaveLinkClientOptions options,
        ILogger logger,
        Action<string, JsonObject> onNotification
    )
    {
        _socket = socket;
        _options = options;
        _logger = logger;
        _onNotification = onNotification;
        Completion = Task.Run(ReceiveAsync, CancellationToken.None);
    }

    /// <summary>Gets a task that ends when the connection does, whichever side ended it. It never fails.</summary>
    public Task Completion { get; }

    public static async Task<WaveLinkConnection> OpenAsync(
        int port,
        WaveLinkClientOptions options,
        ILogger logger,
        Action<string, JsonObject> onNotification,
        CancellationToken ct
    )
    {
        ClientWebSocket socket = new();
        try
        {
            socket.Options.SetRequestHeader("Origin", options.Origin);
            using CancellationTokenSource timeout = new(
                options.RequestTimeout,
                options.TimeProvider
            );
            using var either = CancellationTokenSource.CreateLinkedTokenSource(ct, timeout.Token);
            Uri address = new UriBuilder("ws", "127.0.0.1", port).Uri;
            await socket.ConnectAsync(address, either.Token).ConfigureAwait(false);
            return new(socket, options, logger, onNotification);
        }
        catch (Exception ex)
            when (ex is WebSocketException
                || (ex is OperationCanceledException && !ct.IsCancellationRequested)
            )
        {
            socket.Dispose();
            throw new WaveLinkException(
                $"Could not connect to Wave Link on port {port.ToString(CultureInfo.InvariantCulture)}.",
                ex
            );
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    /// <summary>Sends a request.</summary>
    /// <typeparam name="TAnswer">The type of the answer.</typeparam>
    /// <param name="method">The method.</param>
    /// <param name="parameters">Its parameters, if it has any.</param>
    /// <param name="read">Reads the result on the receive loop, before any later message.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>The answer.</returns>
    public async Task<TAnswer> SendAsync<TAnswer>(
        string method,
        JsonObject? parameters,
        Func<JsonObject, TAnswer> read,
        CancellationToken ct
    )
    {
        int id = Interlocked.Increment(ref _lastId);
        TaskCompletionSource<TAnswer> answer = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        _pending[id] = new(
            method,
            result => answer.TrySetResult(read(result)),
            exception => answer.TrySetException(exception)
        );
        try
        {
            if (_hasEnded)
            {
                throw Closed(cause: null);
            }

            JsonObject request = new()
            {
                ["jsonrpc"] = "2.0",
                ["id"] = id,
                ["method"] = method,
            };
            if (parameters is not null)
            {
                request["params"] = parameters;
            }

            await WriteAsync(Encoding.UTF8.GetBytes(request.ToJsonString()), ct)
                .ConfigureAwait(false);
            return await answer
                .Task.WaitAsync(_options.RequestTimeout, _options.TimeProvider, ct)
                .ConfigureAwait(false);
        }
        catch (TimeoutException ex)
        {
            throw new WaveLinkException(
                $"Wave Link did not answer '{method}' within {_options.RequestTimeout.TotalSeconds.ToString(CultureInfo.InvariantCulture)} seconds.",
                ex
            );
        }
        finally
        {
            _ = _pending.TryRemove(id, out _);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _isDisposed, 1) is not 0)
        {
            return;
        }

        await CloseOutputAsync().ConfigureAwait(false);
        await _stop.CancelAsync().ConfigureAwait(false);
        await Completion.ConfigureAwait(false);
        _socket.Dispose();
        _stop.Dispose();
    }

    private static WaveLinkException Closed(Exception? cause) =>
        cause is null
            ? new("The connection to Wave Link closed before it answered.")
            : new("The connection to Wave Link is closed.", cause);

    [LoggerMessage(
        EventId = 2,
        Level = LogLevel.Warning,
        Message = "The connection to Wave Link was lost."
    )]
    private static partial void LogConnectionLost(ILogger logger, Exception exception);

    [LoggerMessage(
        EventId = 3,
        Level = LogLevel.Warning,
        Message = "Wave Link sent a message that cannot be read. It is ignored."
    )]
    private static partial void LogUnreadable(ILogger logger, Exception exception);

    [LoggerMessage(
        EventId = 4,
        Level = LogLevel.Debug,
        Message = "The connection to Wave Link ended without a proper close."
    )]
    private static partial void LogCloseFailed(ILogger logger, Exception exception);

    private async Task WriteAsync(ReadOnlyMemory<byte> request, CancellationToken ct)
    {
        await _sending.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            // Canceling a send that has begun would end the whole connection, so only the wait before it is canceled.
            await _socket
                .SendAsync(request, WebSocketMessageType.Text, endOfMessage: true, _stop.Token)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
            when (ex is WebSocketException or OperationCanceledException or ObjectDisposedException)
        {
            throw Closed(ex);
        }
        finally
        {
            _ = _sending.Release();
        }
    }

    private async Task CloseOutputAsync()
    {
        // Only this side's half of the close: Wave Link drops the connection instead of answering with its own
        // (RFC 6455 section 7.1.1 lets a client end the connection once it has sent its Close frame).
        if (_socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
        {
            using CancellationTokenSource timeout = new(_closeTimeout, _options.TimeProvider);
            try
            {
                await _socket
                    .CloseOutputAsync(
                        WebSocketCloseStatus.NormalClosure,
                        statusDescription: null,
                        timeout.Token
                    )
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is WebSocketException or OperationCanceledException)
            {
                LogCloseFailed(_logger, ex);
            }
        }
    }

    private async Task ReceiveAsync()
    {
        // One buffer for all messages. A stream per message (WebSocketStream) would be no faster: the kind of a message
        // is read before its content, so all of it has to be in memory.
        ArrayBufferWriter<byte> message = new();
        try
        {
            while (
                await _socket
                    .ReceiveAsync(message.GetMemory(ReadSize), _stop.Token)
                    .ConfigureAwait(false)
                    is { MessageType: not WebSocketMessageType.Close } part
            )
            {
                message.Advance(part.Count);
                if (part.EndOfMessage)
                {
                    Dispatch(message.WrittenSpan);
                    message.ResetWrittenCount();
                }
            }

            await CloseOutputAsync().ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Deliberately not logged: the client was closed.
        }
        catch (WebSocketException ex) when (_socket.State is WebSocketState.CloseSent)
        {
            LogCloseFailed(_logger, ex);
        }
        catch (WebSocketException ex)
        {
            LogConnectionLost(_logger, ex);
        }
        finally
        {
            // Set before the waiting requests are failed: a request that comes later sees it and fails itself.
            _hasEnded = true;
            foreach (PendingRequest request in _pending.Values)
            {
                request.Fail(Closed(cause: null));
            }
        }
    }

    private void Dispatch(ReadOnlySpan<byte> json)
    {
        try
        {
            if (JsonNode.Parse(json, _nodes, _strict) is not JsonObject message)
            {
                throw new JsonException("The message is no object.");
            }

            if (message["method"] is JsonValue method)
            {
                _onNotification(method.GetValue<string>(), message["params"] as JsonObject ?? []);
            }
            else if (
                message["id"] is JsonValue id
                && id.TryGetValue(out int number)
                && _pending.TryGetValue(number, out PendingRequest? request)
            )
            {
                request.Complete(message);
            }
        }
        catch (Exception ex)
            when (ex is JsonException or InvalidOperationException or FormatException)
        {
            LogUnreadable(_logger, ex);
        }
    }
}
