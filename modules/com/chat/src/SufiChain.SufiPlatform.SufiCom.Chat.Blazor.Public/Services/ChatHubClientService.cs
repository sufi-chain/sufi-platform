using Microsoft.Extensions.Logging;

using Microsoft.AspNetCore.SignalR.Client;

using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;

using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

using SufiChain.SufiPlatform.SufiCom.Chat.Usage;

using Volo.Abp.DependencyInjection;

using Microsoft.AspNetCore.SignalR;



namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;



public class ChatHubClientService : IChatHubClientService, IScopedDependency

{

    public static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(8);

    protected IChatHubUrlResolver HubUrlResolver { get; }



    protected IChatHubConnectionAccessTokenProvider AccessTokenProvider { get; }



    protected ILogger<ChatHubClientService> Logger { get; }



    private HubConnection? _connection;



    private readonly SemaphoreSlim _connectionLock = new(1, 1);



    public HubConnectionState ConnectionState =>

        _connection?.State ?? HubConnectionState.Disconnected;



    public event Func<ChatMessageDto, Task>? MessageReceived;



    public event Func<ChatSessionDto, Task>? SessionUpdated;



    public event Func<ChatUsageCheckResultDto, Task>? UsageLimitExceeded;



    public event Func<ChatAssistantProgressDto, Task>? AssistantProgress;



    public event Func<Task>? QueueChanged;

    public event Func<ChatTypingDto, Task>? TypingChanged;

    public event Func<ChatTypingDto, Task>? VisitorTypingChanged;

    public event Func<Exception?, Task>? ConnectionClosed;



    public event Func<string?, Task>? Reconnected;



    public ChatHubClientService(

        IChatHubUrlResolver hubUrlResolver,

        IChatHubConnectionAccessTokenProvider accessTokenProvider,

        ILogger<ChatHubClientService> logger)

    {

        HubUrlResolver = hubUrlResolver;

        AccessTokenProvider = accessTokenProvider;

        Logger = logger;

    }



    public async Task EnsureConnectedAsync(CancellationToken cancellationToken = default)

    {

        Logger.LogDebug("Ensuring chat hub connection");

        try
        {
            await _connectionLock.WaitAsync(cancellationToken);
        }
        catch (ObjectDisposedException)
        {
            Logger.LogDebug("Chat hub client was already disposed. Skipping reconnect on this circuit.");
            return;
        }

        try

        {

            if (_connection is { State: HubConnectionState.Connected or HubConnectionState.Connecting or HubConnectionState.Reconnecting })

            {

                Logger.LogDebug("Chat hub connection already active. State={State}", _connection.State);

                return;

            }



            Logger.LogDebug("Creating chat hub connection");

            if (_connection is not null)

            {

                await _connection.DisposeAsync();

                _connection = null;

            }



            var hubUrl = HubUrlResolver.GetHubUrl();

            _connection = new HubConnectionBuilder()

                .WithUrl(hubUrl, options =>

                {

                    options.AccessTokenProvider = async () =>

                        await AccessTokenProvider.GetAccessTokenAsync() ?? string.Empty;

                })

                .WithAutomaticReconnect()

                .Build();



            _connection.Reconnecting += async error =>

            {

                Logger.LogDebug(error, "Chat hub connection lost. Reconnecting.");

                if (ConnectionClosed != null)

                {

                    await DispatchAsync(ConnectionClosed, error);

                }

            };



            _connection.Closed += async error =>

            {

                if (ConnectionClosed != null)

                {

                    await DispatchAsync(ConnectionClosed, error);

                }

            };



            _connection.Reconnected += async connectionId =>

            {

                if (Reconnected != null)

                {

                    await DispatchAsync(Reconnected, connectionId);
                }

            };



            _connection.On<ChatMessageDto>(ChatRealtimeClientEvents.MessageReceived, async message =>

            {

                Logger.LogDebug(

                    "Chat hub message received. MessageId={MessageId}, SessionId={SessionId}, SenderKind={SenderKind}",

                    message.Id,

                    message.SessionId,

                    message.SenderKind);



                if (MessageReceived != null)

                {

                    await DispatchAsync(MessageReceived, message);

                }

                else

                {

                    Logger.LogDebug("Chat hub message received with no subscribers");

                }

            });



            _connection.On<ChatSessionDto>(ChatRealtimeClientEvents.SessionUpdated, async session =>

            {

                if (SessionUpdated != null)

                {

                    await DispatchAsync(SessionUpdated, session);

                }

            });



           _connection.On<ChatUsageCheckResultDto>(ChatRealtimeClientEvents.UsageLimitExceeded, async result =>

           {

               if (UsageLimitExceeded != null)

               {

                   await DispatchAsync(UsageLimitExceeded, result);

               }

           });



            _connection.On<ChatAssistantProgressDto>(ChatRealtimeClientEvents.AssistantProgress, async progress =>

            {

                Logger.LogDebug(

                    "Chat hub assistant progress received. SessionId={SessionId}, TurnId={TurnId}, Stage={Stage}, Status={Status}, ToolName={ToolName}",
                    progress.SessionId,
                    progress.TurnId,
                    progress.Stage,

                    progress.Status,

                    progress.ToolName);



                if (AssistantProgress != null)

                {

                    await DispatchAsync(AssistantProgress, progress);
                }

            });



            _connection.On<ChatTypingDto>(ChatRealtimeClientEvents.TypingChanged, async typing =>
            {
                if (TypingChanged != null)
                {
                    await DispatchAsync(TypingChanged, typing);
                }
            });

            _connection.On<ChatTypingDto>(ChatRealtimeClientEvents.VisitorTypingChanged, async typing =>
            {
                if (VisitorTypingChanged != null)
                {
                    await DispatchAsync(VisitorTypingChanged, typing);
                }
            });

            _connection.On(ChatRealtimeClientEvents.OperatorQueueChanged, async () =>

            {

                Logger.LogDebug("Chat hub OperatorQueueChanged received");

                if (QueueChanged != null)

                {

                    await DispatchAsync(QueueChanged);

                }

            });



            using var connectTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

            connectTimeout.CancelAfter(ConnectTimeout);

            try

            {

                await _connection.StartAsync(connectTimeout.Token);

            }

            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)

            {

                Logger.LogWarning(

                    "Chat hub connection timed out after {TimeoutSeconds} seconds. HubUrl={HubUrl}",

                    ConnectTimeout.TotalSeconds,

                    hubUrl);

                throw new TimeoutException(

                    $"The chat hub connection timed out after {ConnectTimeout.TotalSeconds:0} seconds.");

            }



            Logger.LogDebug("Chat hub connection started. State={State}", _connection.State);

        }

        finally

        {

            _connectionLock.Release();

        }

    }



    private async Task DispatchAsync<T>(Func<T, Task> handlers, T value)
    {
        foreach (Func<T, Task> handler in handlers.GetInvocationList())
        {
            try { await handler(value); }
            catch (Exception exception) { Logger.LogWarning(exception, "Chat hub subscriber failed."); }
        }
    }

    private async Task DispatchAsync(Func<Task> handlers)
    {
        foreach (Func<Task> handler in handlers.GetInvocationList())
        {
            try { await handler(); }
            catch (Exception exception) { Logger.LogWarning(exception, "Chat hub subscriber failed."); }
        }
    }

    public async Task JoinHooshvareTurnAsync(Guid turnId, CancellationToken cancellationToken = default)
    {
        await EnsureConnectedAsync(cancellationToken);
        if (_connection is not { State: HubConnectionState.Connected })
            throw new InvalidOperationException("The chat progress connection is unavailable.");

        await _connection.InvokeAsync("JoinHooshvareTurnGroupAsync", turnId, cancellationToken);
        Logger.LogDebug("Joined hooshvare progress turn. TurnId={TurnId}", turnId);
    }

    public async Task LeaveHooshvareTurnAsync(Guid turnId, CancellationToken cancellationToken = default)
    {
        if (_connection is { State: HubConnectionState.Connected })
            await _connection.InvokeAsync("LeaveHooshvareTurnGroupAsync", turnId, cancellationToken);
    }

    public async Task<bool> JoinSessionAsync(
        Guid sessionId,

        string? anonymousVisitorId = null,

        CancellationToken cancellationToken = default)

    {

        Logger.LogDebug("Joining chat hub session. SessionId={SessionId}", sessionId);

        await EnsureConnectedAsync(cancellationToken);



        if (_connection == null)

        {

            Logger.LogWarning("Cannot join chat hub session because connection is null. SessionId={SessionId}", sessionId);

            return false;

        }



        try

        {

            await _connection.InvokeAsync(

                "JoinSessionGroupAsync",

                sessionId,

                anonymousVisitorId,

                cancellationToken);

            return true;

        }

        catch (HubException ex)

        {

            // The hub denies joins the current connection cannot access. Callers must see the

            // refusal. Swallowing it left admin-started visitor sessions looking joined after

            // sign-out, so operator replies never arrived and the page did not fall back.

            Logger.LogWarning(

                "Denied chat hub session join. SessionId={SessionId}, Reason={Message}",

                sessionId,

                ex.Message);

            return false;

        }

    }



    public async Task LeaveSessionAsync(Guid sessionId, CancellationToken cancellationToken = default)

    {

        if (_connection == null || _connection.State != HubConnectionState.Connected)

        {

            return;

        }



       await _connection.InvokeAsync(

           "LeaveSessionGroupAsync",

           sessionId,

           cancellationToken);

       // sufi-chain#548: leaving a conversation leaves both groups. The operator-only group is absent for
       // a visitor, where this is a harmless no-op.
       await _connection.InvokeAsync("LeaveOperatorSessionGroupAsync", sessionId, cancellationToken);

   }



   public async Task JoinOperatorsAsync(CancellationToken cancellationToken = default)

   {

       await EnsureConnectedAsync(cancellationToken);



       if (_connection == null)

       {

           return;

       }



       Logger.LogDebug("Joining chat hub operators group");

       await _connection.InvokeAsync("JoinOperatorsAsync", cancellationToken);

       Logger.LogDebug("Joined chat hub operators group");

   }



   public async Task LeaveOperatorsAsync(CancellationToken cancellationToken = default)

   {

       if (_connection == null || _connection.State != HubConnectionState.Connected)

       {

           return;

       }



       await _connection.InvokeAsync("LeaveOperatorsAsync", cancellationToken);

   }

   public async Task NotifyTypingAsync(Guid sessionId, bool isTyping, CancellationToken cancellationToken = default)
   {
       await EnsureConnectedAsync(cancellationToken);
       if (_connection == null || _connection.State != HubConnectionState.Connected)
       {
           return;
       }

       await _connection.InvokeAsync("NotifyTypingAsync", sessionId, isTyping, cancellationToken);
   }

   public async Task NotifyVisitorTypingAsync(
       Guid sessionId,
       bool isTyping,
       string? anonymousVisitorId = null,
       CancellationToken cancellationToken = default)
   {
       await EnsureConnectedAsync(cancellationToken);
       if (_connection == null || _connection.State != HubConnectionState.Connected)
       {
           return;
       }

       await _connection.InvokeAsync(
           "NotifyVisitorTypingAsync",
           sessionId,
           isTyping,
           anonymousVisitorId,
           cancellationToken);
   }

   /// <summary>
   /// sufi-chain#548: joins the operator-only twin of a session group, which receives internal notes. The
   /// hub refuses it unless the connection passed the operator guard, so the visitor widget can never
   /// subscribe to notes even if a future call site asked for it.
   /// </summary>
   public async Task JoinOperatorSessionAsync(Guid sessionId, CancellationToken cancellationToken = default)
   {
       await EnsureConnectedAsync(cancellationToken);

       if (_connection == null)
       {
           Logger.LogWarning("Cannot join the operator session group because connection is null. SessionId={SessionId}", sessionId);
           return;
       }

       try
       {
           await _connection.InvokeAsync("JoinOperatorSessionGroupAsync", sessionId, cancellationToken);
       }
       catch (HubException ex)
       {
           Logger.LogWarning(
               "Denied chat hub operator session join. SessionId={SessionId}, Reason={Message}",
               sessionId,
               ex.Message);
       }
   }

   public async Task LeaveOperatorSessionAsync(Guid sessionId, CancellationToken cancellationToken = default)
   {
       if (_connection == null || _connection.State != HubConnectionState.Connected)
       {
           return;
       }

       await _connection.InvokeAsync("LeaveOperatorSessionGroupAsync", sessionId, cancellationToken);
   }



   public async ValueTask DisposeAsync()

    {

        await _connectionLock.WaitAsync();

        try

        {

            if (_connection != null)

            {

                await _connection.DisposeAsync();

                _connection = null;

            }

        }

        finally

        {

            _connectionLock.Release();

            _connectionLock.Dispose();

        }

    }

}

