using System.Text.Json;
using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.Projects;

public static class HelpDeskProjectKnowledgeBaseExtensions
{
    public static bool GetIsKnowledgeBasePublic(this HelpDeskProject project)
    {
        Check.NotNull(project, nameof(project));

        if (!project.ExtraProperties.TryGetValue(HelpDeskConsts.ProjectIsKnowledgeBasePublicPropertyName, out var value)
            || value == null)
        {
            return HelpDeskConsts.DefaultIsKnowledgeBasePublic;
        }

        return TryReadBoolean(value, out var isPublic)
            ? isPublic
            : HelpDeskConsts.DefaultIsKnowledgeBasePublic;
    }

    public static void SetIsKnowledgeBasePublic(this HelpDeskProject project, bool isPublic)
    {
        Check.NotNull(project, nameof(project));
        project.ExtraProperties[HelpDeskConsts.ProjectIsKnowledgeBasePublicPropertyName] = isPublic;
    }

    public static bool IsPublicKnowledgeBase(this HelpDeskProject project)
    {
        return project.IsActive && project.GetIsKnowledgeBasePublic();
    }

    private static bool TryReadBoolean(object value, out bool isPublic)
    {
        switch (value)
        {
            case bool boolean:
                isPublic = boolean;
                return true;
            case JsonElement element:
                return TryReadJsonElement(element, out isPublic);
            case string text when bool.TryParse(text, out isPublic):
                return true;
            case string text when text == "1":
                isPublic = true;
                return true;
            case string text when text == "0":
                isPublic = false;
                return true;
            case byte or sbyte or short or ushort or int or uint or long or ulong:
                isPublic = Convert.ToInt64(value) != 0;
                return true;
            default:
                isPublic = false;
                return false;
        }
    }

    private static bool TryReadJsonElement(JsonElement element, out bool isPublic)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.True:
                isPublic = true;
                return true;
            case JsonValueKind.False:
                isPublic = false;
                return true;
            case JsonValueKind.String when bool.TryParse(element.GetString(), out isPublic):
                return true;
            case JsonValueKind.Number when element.TryGetInt64(out var number):
                isPublic = number != 0;
                return true;
            default:
                isPublic = false;
                return false;
        }
    }
}
