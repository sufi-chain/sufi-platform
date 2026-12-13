using System;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Tests;

/// <summary>sufi-chain#341: RAG project resolution degrades instead of failing the turn.</summary>
public class HooshvareRagProjectResolverTests
{
    private static readonly Guid A = Guid.NewGuid();
    private static readonly Guid B = Guid.NewGuid();

    [Fact]
    public void Ticket_without_project_and_one_bound_project_uses_that_project()
    {
        var result = HooshvareRagProjectResolver.Resolve([A], [], null);
        Assert.Equal(A, result.ProjectId);
        Assert.False(result.ShouldSkipSearch);
    }

    [Fact]
    public void Ticket_without_project_and_several_bound_projects_skips_search_instead_of_throwing()
    {
        var result = HooshvareRagProjectResolver.Resolve([A, B], [], null);
        Assert.Null(result.ProjectId);
        Assert.Equal(HooshvareRagProjectResolver.ProjectSelectionRequired, result.SkipReasonCode);
    }

    [Fact]
    public void No_bound_project_skips_search_instead_of_throwing()
    {
        var result = HooshvareRagProjectResolver.Resolve([], [], null);
        Assert.Equal(HooshvareRagProjectResolver.NoProjectBound, result.SkipReasonCode);
    }

    [Fact]
    public void Requested_project_that_is_bound_is_used()
    {
        var result = HooshvareRagProjectResolver.Resolve([A, B], [], B);
        Assert.Equal(B, result.ProjectId);
    }

    [Fact]
    public void Requested_project_that_is_not_bound_never_falls_back_to_another_project()
    {
        var result = HooshvareRagProjectResolver.Resolve([A], [], B);
        Assert.Null(result.ProjectId);
        Assert.Equal(HooshvareRagProjectResolver.ProjectNotBound, result.SkipReasonCode);
    }

    [Fact]
    public void Configured_projects_narrow_the_bound_set_and_report_rejected_ids()
    {
        var c = Guid.NewGuid();
        var result = HooshvareRagProjectResolver.Resolve([A, B], [B, c], null);
        Assert.Equal(B, result.ProjectId);
        Assert.Equal(new[] { c }, result.RejectedProjectIds);
    }

    [Fact]
    public void Empty_guid_project_id_is_treated_as_no_project()
    {
        var result = HooshvareRagProjectResolver.Resolve([A], [], Guid.Empty);
        Assert.Equal(A, result.ProjectId);
    }
}