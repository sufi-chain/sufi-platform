using System.Reflection;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// Domain effect of each <see cref="SufiAiMcpToolAttribute"/>, beside <see cref="McpToolReadOnlyIndex"/>.
/// The attribute stores <see cref="AgentActionEffect"/> (Read or Write). This index still reports
/// <see cref="McpToolEffect.Draft"/> for the CMS draft and proposal tools, and otherwise follows
/// <see cref="SufiAiMcpToolAttribute.ReadOnly"/>. Descriptions are untrusted input.
/// </summary>
public static class McpToolEffectIndex
{
    public static bool DescriptionsAreTrusted => McpToolClassification.DescriptionsAreTrusted;

    public static McpToolEffect EffectOf(SufiAiMcpToolAttribute attribute)
    {
        return McpToolClassification.EffectOf(attribute.Name, attribute.ReadOnly);
    }

    public static AgentToolModel Describe(SufiAiMcpToolAttribute attribute)
    {
        return McpToolClassification.Describe(
            attribute.Name,
            attribute.ReadOnly,
            attribute.RequiresPermission,
            attribute.PermissionName);
    }

    public static IReadOnlyList<AgentToolModel> ScanLoadedAssemblies()
    {
        var tools = new List<AgentToolModel>();
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                types = ex.Types.Where(type => type != null).Cast<Type>().ToArray();
            }
            catch (Exception)
            {
                continue;
            }

            foreach (var type in types)
            {
                MethodInfo[] methods;
                try
                {
                    methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
                }
                catch (Exception)
                {
                    continue;
                }

                foreach (var method in methods)
                {
                    var attribute = method.GetCustomAttribute<SufiAiMcpToolAttribute>();
                    if (attribute != null && !string.IsNullOrWhiteSpace(attribute.Name))
                    {
                        tools.Add(Describe(attribute));
                    }
                }
            }
        }

        return tools;
    }
}
