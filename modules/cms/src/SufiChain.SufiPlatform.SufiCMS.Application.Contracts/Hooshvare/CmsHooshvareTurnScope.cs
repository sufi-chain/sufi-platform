using System;
using System.Collections.Generic;
using System.Threading;

namespace SufiChain.SufiPlatform.SufiCMS.Hooshvare
{
    public class CmsHooshvareTurnContext
    {
        /// <summary>CMS conversation id; stored on pending actions as their session so the UI can find them.</summary>
        public Guid ConversationId { get; set; }

        public string HooshvareKey { get; set; } = string.Empty;
        public Guid? PageId { get; set; }
        public string? PageKind { get; set; }
        public bool IsSectionTemplate { get; set; }
        public string? Culture { get; set; }

        /// <summary>Set by cms.save_page_draft so the wizard can open the item the turn created.</summary>
        public Guid? CreatedPageId { get; set; }

        /// <summary>Section chip attached in the editor. Style proposals must target this id, not the whole page.</summary>
        public string? SelectedSectionId { get; set; }

        /// <summary>Section patches already proposed in this turn, so a later patch composes on the unsaved HTML.</summary>
        public List<CmsSectionPatchProposal> SectionPatches { get; } = new();
    }

    public sealed class CmsSectionPatchProposal
    {
        public Guid ActionId { get; set; }
        public Guid PageId { get; set; }
        public string Culture { get; set; } = string.Empty;
        public string Html { get; set; } = string.Empty;
    }

    /// <summary>
    /// Ambient context for one CMS Hooshvare turn. MCP tools run inside the runtime call, so the admin UI opens
    /// this scope around <c>IHooshvareRuntimeAppService.SendAsync</c> and proposal tools read it to link the
    /// pending action to the conversation and page. Tools must not trust model-supplied session ids.
    /// </summary>
    public static class CmsHooshvareTurnScope
    {
        private static readonly AsyncLocal<CmsHooshvareTurnContext?> CurrentContext = new AsyncLocal<CmsHooshvareTurnContext?>();

        public static CmsHooshvareTurnContext? Current => CurrentContext.Value;

        public static IDisposable Begin(CmsHooshvareTurnContext context)
        {
            var previous = CurrentContext.Value;
            CurrentContext.Value = context;
            return new Restore(previous);
        }

        private sealed class Restore : IDisposable
        {
            private readonly CmsHooshvareTurnContext? _previous;
            private bool _disposed;

            public Restore(CmsHooshvareTurnContext? previous) => _previous = previous;

            public void Dispose()
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                CurrentContext.Value = _previous;
            }
        }
    }
}
