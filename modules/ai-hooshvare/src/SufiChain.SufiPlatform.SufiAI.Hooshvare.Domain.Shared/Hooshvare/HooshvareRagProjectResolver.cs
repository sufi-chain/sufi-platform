using System;
using System.Collections.Generic;
using System.Linq;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// Picks the HelpDesk KB project a Hooshvare turn searches (sufi-chain#341, G-174 / G-313).
/// It never throws: when no single bound project applies, the turn continues without
/// knowledge-base search and <see cref="Result.SkipReasonCode"/> says why.
/// </summary>
public static class HooshvareRagProjectResolver
{
    public const string NoProjectBound = "SufiAIHooshvare:RagProjectBindingRequired";
    public const string ProjectNotBound = "SufiAIHooshvare:UnboundRagProject";
    public const string ProjectSelectionRequired = "SufiAIHooshvare:RagProjectSelectionRequired";

    public sealed class Result
    {
        public Result(Guid? projectId, List<Guid> rejectedProjectIds, string? skipReasonCode)
        {
            ProjectId = projectId;
            RejectedProjectIds = rejectedProjectIds;
            SkipReasonCode = skipReasonCode;
        }

        public Guid? ProjectId { get; }

        public List<Guid> RejectedProjectIds { get; }

        public string? SkipReasonCode { get; }

        public bool ShouldSkipSearch => SkipReasonCode != null;
    }

    public static Result Resolve(
        IEnumerable<Guid> enabledBoundProjectIds,
        IReadOnlyCollection<Guid> configuredProjectIds,
        Guid? requestedProjectId)
    {
        var bound = enabledBoundProjectIds.ToHashSet();
        var rejected = configuredProjectIds.Count == 0
            ? new List<Guid>()
            : configuredProjectIds.Where(id => !bound.Contains(id)).Distinct().ToList();
        if (configuredProjectIds.Count > 0)
        {
            bound.IntersectWith(configuredProjectIds);
        }

        if (requestedProjectId is { } requested && requested != Guid.Empty)
        {
            return bound.Contains(requested)
                ? new Result(requested, rejected, null)
                : new Result(null, rejected, ProjectNotBound);
        }

        return bound.Count switch
        {
            1 => new Result(bound.Single(), rejected, null),
            0 => new Result(null, rejected, NoProjectBound),
            // A ticket without a project and several bound projects: don't guess across projects.
            _ => new Result(null, rejected, ProjectSelectionRequired)
        };
    }
}