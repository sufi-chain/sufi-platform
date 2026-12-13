using System;

using System.Threading;

using System.Threading.Tasks;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare

{

    /// <summary>

    /// Resolves the AI workspace that owns the RAG embeddings of a bound project for a document source.

    /// Authorization stays with <see cref="HooshvareRagProjectBinding"/> plus the <c>projectId</c> vector filter;

    /// this resolver only tells the runtime which workspace to search so a consumer hooshvare can chat through

    /// a different workspace than the one that indexed the project.

    /// The owning product module (for example HelpDesk) replaces the Null default.

    /// </summary>

    public interface IHooshvareRagIndexingWorkspaceResolver

    {

        /// <summary>

        /// Returns the indexing workspace for the project, or <c>null</c> when the source is not handled

        /// or the project has no ready indexing workspace.

        /// </summary>

        Task<HooshvareRagIndexingWorkspace?> ResolveAsync(

            Guid projectId,

            string sourceName,

            CancellationToken cancellationToken = default);

    }



    public class HooshvareRagIndexingWorkspace

    {

        public Guid ProjectId { get; set; }



        public string SourceName { get; set; } = string.Empty;



        public Guid WorkspaceId { get; set; }



        public string WorkspaceName { get; set; } = string.Empty;



        /// <summary>Hooshvare whose workspace assignment owns the project's embeddings.</summary>

        public Guid? IndexingHooshvareId { get; set; }

    }

}

