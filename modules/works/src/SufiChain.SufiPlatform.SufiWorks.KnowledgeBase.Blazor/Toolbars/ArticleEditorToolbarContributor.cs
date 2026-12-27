using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SufiChain.SufiBlazor.Contracts.Editors;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Localization;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Toolbars;

public class ArticleEditorToolbarContributor : IEditorToolbarContributor
{
    public int Order => 85;

    public string? Scope => "kb-article";

    private readonly IStringLocalizer<KnowledgeBaseResource> _localizer;

    public ArticleEditorToolbarContributor(IStringLocalizer<KnowledgeBaseResource> localizer)
    {
        _localizer = localizer;
    }

    public Task ConfigureAsync(EditorToolbarContext context)
    {
        context.HiddenItemIds.Add("image");

        context.Items.Add(new EditorToolbarItem
        {
            Id = "kb-article-publish",
            Group = "custom",
            Order = -10,
            IconName = "send",
            Label = _localizer["Publish"],
            Tooltip = _localizer["KnowledgeBase:PublishRequiresPermission"],
            IsVisible = _ => context.ServiceProvider.GetService<ArticleEditorToolbarActionService>()?.PublishDenied == true,
            IsEnabled = _ => false
        });

        context.Items.Add(new EditorToolbarItem
        {
            Id = "kb-article-import",
            Group = "custom",
            Order = 0,
            IconName = "upload",
            Tooltip = _localizer["KnowledgeBase:ImportMarkdown"],
            IsVisible = _ => context.ServiceProvider.GetService<ArticleEditorToolbarActionService>()?.CanImport == true,
            IsEnabled = _ => context.ServiceProvider.GetService<ArticleEditorToolbarActionService>()?.CanImport == true,
            OnClickAsync = async actionContext =>
            {
                var service = actionContext.ServiceProvider.GetService<ArticleEditorToolbarActionService>();
                if (service?.CanImport == true)
                {
                    await service.RequestImportAsync();
                }
            }
        });

        context.Items.Add(new EditorToolbarItem
        {
            Id = "kb-article-media",
            Group = "insert",
            Order = 20,
            IconName = "folder",
            Tooltip = _localizer["KnowledgeBase:ArticleFiles"],
            IsVisible = _ => context.ServiceProvider.GetService<ArticleEditorToolbarActionService>()?.CanUseMedia == true,
            IsEnabled = _ => context.ServiceProvider.GetService<ArticleEditorToolbarActionService>()?.CanUseMedia == true,
            OnClickAsync = async actionContext =>
            {
                var service = actionContext.ServiceProvider.GetService<ArticleEditorToolbarActionService>();
                if (service?.CanUseMedia == true)
                {
                    await service.RequestMediaAsync();
                }
            }
        });

        context.Items.Add(new EditorToolbarItem
        {
            Id = "kb-article-versions",
            Group = "custom",
            Order = 30,
            IconName = "history",
            Tooltip = _localizer["KnowledgeBase:Versions"],
            IsVisible = _ => context.ServiceProvider.GetService<ArticleEditorToolbarActionService>()?.CanViewVersions == true,
            IsEnabled = _ => context.ServiceProvider.GetService<ArticleEditorToolbarActionService>()?.CanViewVersions == true,
            OnClickAsync = async actionContext =>
            {
                var service = actionContext.ServiceProvider.GetService<ArticleEditorToolbarActionService>();
                if (service?.CanViewVersions == true)
                {
                    await service.RequestVersionsAsync();
                }
            }
        });

        return Task.CompletedTask;
    }
}
