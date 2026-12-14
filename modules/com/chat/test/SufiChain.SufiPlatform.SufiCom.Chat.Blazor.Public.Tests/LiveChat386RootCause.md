# #386 LiveChat root cause (Task 1)

## Who supplies `MessengerState`?

Repo-wide search of `MessengerState=` / `ChatMessengerState` / `<ChatMessageTimeline` (this tip):

| Call site | Attributes |
| --- | --- |
| `ChatMessengerShell.razor` | `Messages="@State.Messages"` **and** `MessengerState="@State"` |
| `HooshvareChatPane.razor` / `HooshvareEditorRail.razor` | `Messages` + `MessengerState="@State"` |
| `VisitorChat.razor` | `Messages="@_messengerState.Messages"` only (private `new ChatMessengerState()`, **not** the DI scoped instance) |
| `OperatorConsole.razor` | `Messages="@_transcript.Messages"` only |
| `ChatSessionDetailPage.razor` | `Messages="Messages"` only |
| Ticketing / CMS / Playground | `Items="@…"` (presentation list), no `MessengerState` |

`SufiComChatBlazorPublicModule` registers `ChatMessengerState` as **scoped**. `ChatMessengerHostBase` injects that scoped instance. LiveChat visitor/operator pages do **not** inject it into `<ChatMessageTimeline>`.

## Timeline source bug (confirmed in code)

`ChatMessageTimeline.GetTimelineMessages()`:

```csharp
var dtoSource = MessengerState?.Messages ?? Messages ?? Enumerable.Empty<ChatMessageDto>();
```

An empty non-null `MessengerState` wins over a filled `Messages` parameter. Stage logs (`StateCount=0`, `ParameterCount` matching sends) match that shape: `MessengerState` was set and empty (`Count ?? -1` would be `-1` if null).

At **this tip**, VisitorChat/OperatorConsole do not pass `MessengerState`. So either:

1. Stage image still wraps the timeline with an empty scoped/`ChatMessengerShell` state, or
2. Another wrapper not present here supplies it.

The failing bUnit case (Messages=3, MessengerState=empty → expect 3 bubbles) pins the precedence bug regardless of which LiveChat caller supplies the empty state. Task 2 must fix precedence and ensure LiveChat passes **one** source.

## Visitor send path

`VisitorChat.SendAsync` calls `SendVisitorMessageAsync` (returns `Task`, not DTO) and does not append locally; list updates only via poll / hub. Mapping drops `Metadata` / `SenderUserId` / `IsInternal`.

## Upload / hub

- `ChatComposerUploadAppService`: class `[Authorize]`, `UploadAsync` `[AllowAnonymous]`, but `EnsureCanUploadAsync` requires a tenant session found as PublicAnonymous+Support; HTTP controller requires `ChatPermissions.Messages.Send` (anonymous denied).
- Hub join: `ChatRealtimeAccessChecker` + `__tenant` on hub URL; Task 4 covers anonymous tenant join + poll fallback.

## Task 1 deliverables

- This note
- `ChatMessageTimelineSourceTests` (harness; empty-state case skipped until Task 2)
- LiveChat anonymous round-trip: `LiveChatAnonymousCircuitTests.Anonymous_visitor_message_and_operator_reply_round_trip` already passes with the circuit tenant handler
- Upload: `ChatComposerAnonymousUpload_Tests` / `ChatComposerUploadPolicy_Tests` already cover PublicAnonymous+Support trusted upload; HTTP controller still requires `Messages.Send` (in-process Blazor path is the fix surface for Task 5 token binding)
- Hub: `ChatRealtimeAccessChecker_Tests.Participant_Should_Be_Allowed_To_Join_Session_Group` already passes for anonymous token; Task 4 covers refused-join → poll fallback on the visitor UI
