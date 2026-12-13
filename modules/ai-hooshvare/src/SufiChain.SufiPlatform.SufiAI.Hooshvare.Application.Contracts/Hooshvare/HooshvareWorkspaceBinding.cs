using System;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare

{
    public class HooshvareWorkspaceBinding
    {
        public Guid WorkspaceId { get; set; }

        public string WorkspaceName { get; set; } = string.Empty;

        public bool IsActive { get; set; }

        public bool IsReady { get; set; }

        public bool UseWebSearch { get; set; } = true;
    }
}

