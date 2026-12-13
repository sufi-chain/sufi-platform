using System.Collections;
using System.Globalization;
using System.Reflection;

namespace SufiChain.SufiPlatform.HelpDesk.Projects;

/// <summary>
/// Detects a unique-index collision on a project access grant.
/// Provider exceptions stay out of the application project references.
/// </summary>
internal static class HelpDeskProjectAccessGrantConflicts
{
    public static bool IsUniqueViolation(Exception exception)
    {
        for (var current = exception; current != null; current = current.InnerException)
        {
            if (HasDuplicateCode(current) || MessageIndicatesDuplicate(current.Message))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasDuplicateCode(Exception exception)
    {
        if (ReadInt32(exception, "Number") is 2601 or 2627)
        {
            return true;
        }

        if (ReadInt32(exception, "SqliteExtendedErrorCode") == 2067)
        {
            return true;
        }

        if (ReadInt32(exception, "Code") == 11000)
        {
            return true;
        }

        if (exception.GetType().GetProperty("WriteError")?.GetValue(exception) is { } writeError
            && ReadInt32(writeError, "Code") == 11000)
        {
            return true;
        }

        if (exception.GetType().GetProperty("WriteErrors")?.GetValue(exception) is IEnumerable errors)
        {
            foreach (var error in errors)
            {
                if (error != null && ReadInt32(error, "Code") == 11000)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool MessageIndicatesDuplicate(string? message)
    {
        if (string.IsNullOrEmpty(message))
        {
            return false;
        }

        return message.Contains("UNIQUE constraint failed", StringComparison.OrdinalIgnoreCase)
            || message.Contains("Cannot insert duplicate key", StringComparison.OrdinalIgnoreCase)
            || message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase)
            || message.Contains("E11000", StringComparison.Ordinal);
    }

    private static int? ReadInt32(object instance, string propertyName)
    {
        var property = instance.GetType().GetProperty(propertyName);
        if (property == null)
        {
            return null;
        }

        return property.GetValue(instance) switch
        {
            int number => number,
            Enum enumeration => Convert.ToInt32(enumeration, CultureInfo.InvariantCulture),
            _ => null
        };
    }
}
