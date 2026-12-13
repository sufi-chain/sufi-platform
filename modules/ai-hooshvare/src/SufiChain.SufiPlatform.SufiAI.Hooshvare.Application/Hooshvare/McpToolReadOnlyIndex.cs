using System.Reflection;
using SufiChain.SufiPlatform.SufiAI;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public static class McpToolReadOnlyIndex
{
    private static readonly Lazy<HashSet<string>> Names = new(Scan);

    public static bool IsReadOnly(string? toolName)
    {
        return !string.IsNullOrWhiteSpace(toolName) && Names.Value.Contains(toolName);
    }

    private static HashSet<string> Scan()
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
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
                    if (attribute is { ReadOnly: true } && !string.IsNullOrWhiteSpace(attribute.Name))
                    {
                        names.Add(attribute.Name);
                    }
                }
            }
        }

        return names;
    }
}
