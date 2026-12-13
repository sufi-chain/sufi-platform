using System.Text.RegularExpressions;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Playground.Tests;

/// <summary>
/// #531 (prod 9.0.0, Arian group): the playground session list called the owned-session check for every state, so one
/// session the user did not own failed the whole page. The list now skips such sessions; opening one is still denied.
/// </summary>
public class PlaygroundSessionListTests
{
    private static readonly Guid Mine1 = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly Guid NotMine = Guid.Parse("00000000-0000-0000-0000-000000000002");
    private static readonly Guid Mine2 = Guid.Parse("00000000-0000-0000-0000-000000000003");
    private static readonly Guid Deleted = Guid.Parse("00000000-0000-0000-0000-000000000004");
    private static readonly Guid Mine3 = Guid.Parse("00000000-0000-0000-0000-000000000005");

    // Same rule as ChatIntegrationService.GetCurrentUserOwnedSessionAsync: not the creator -> AbpAuthorizationException.
    private static Task<string> GetOwnedSessionAsync(Guid id)
    {
        if (id == NotMine)
        {
            throw new AbpAuthorizationException();
        }

        if (id == Deleted)
        {
            throw new EntityNotFoundException(typeof(object), id);
        }

        return Task.FromResult(id.ToString("N")[^1..]);
    }

    [Fact]
    public async Task The_list_skips_a_session_the_user_does_not_own_and_returns_the_rest()
    {
        var skipped = new List<(Guid Id, Exception Error)>();

        var sessions = await HooshvarePlaygroundOwnedSessionList.CollectAsync(
            [Mine1, NotMine, Mine2, Deleted, Mine3],
            50,
            GetOwnedSessionAsync,
            (id, error) => skipped.Add((id, error)));

        Assert.Equal(["1", "3", "5"], sessions);
        Assert.Equal([NotMine, Deleted], skipped.Select(item => item.Id));
        Assert.IsType<AbpAuthorizationException>(skipped[0].Error);
        Assert.IsType<EntityNotFoundException>(skipped[1].Error);
    }

    [Fact]
    public async Task MaxResultCount_counts_owned_sessions_only()
    {
        var sessions = await HooshvarePlaygroundOwnedSessionList.CollectAsync(
            [NotMine, Mine1, Deleted, Mine2, Mine3],
            2,
            GetOwnedSessionAsync);

        Assert.Equal(["1", "3"], sessions);
    }

    [Fact]
    public async Task Other_errors_still_fail_the_list()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => HooshvarePlaygroundOwnedSessionList.CollectAsync<string>(
            [Mine1],
            50,
            _ => throw new InvalidOperationException("database down")));
    }

    [Fact]
    public async Task Opening_a_session_the_user_does_not_own_is_still_denied()
    {
        // The ownership check itself is unchanged; only the list catches it.
        await Assert.ThrowsAsync<AbpAuthorizationException>(() => GetOwnedSessionAsync(NotMine));

        // And the single-session paths of the playground service still call it directly, with no catch around them.
        var source = await File.ReadAllTextAsync(FindServiceSource());
        var getSession = MethodBody(source, "public virtual async Task<HooshvarePlaygroundSessionDetailDto> GetSessionAsync(Guid sessionId)");
        Assert.Contains("ChatIntegrationService.GetOwnedSessionAsync(sessionId)", getSession);
        Assert.DoesNotContain("catch", getSession);
        Assert.DoesNotContain("HooshvarePlaygroundOwnedSessionList", getSession);

        var getList = MethodBody(source, "public virtual async Task<List<HooshvarePlaygroundSessionDto>> GetListAsync(");
        Assert.Contains("HooshvarePlaygroundOwnedSessionList.CollectAsync(", getList);
    }

    private static string MethodBody(string source, string signature)
    {
        var start = source.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(start >= 0, $"Signature not found: {signature}");
        var next = Regex.Match(source[(start + signature.Length)..], @"\n\s*(public|protected|private|internal) ");
        return next.Success ? source.Substring(start, signature.Length + next.Index) : source[start..];
    }

    private static string FindServiceSource()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "modules", "ai-hooshvare", "src",
                "SufiChain.SufiPlatform.SufiAI.Hooshvare.Application", "Hooshvare", "HooshvarePlaygroundAppService.cs");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("HooshvarePlaygroundAppService.cs not found above " + AppContext.BaseDirectory);
    }
}