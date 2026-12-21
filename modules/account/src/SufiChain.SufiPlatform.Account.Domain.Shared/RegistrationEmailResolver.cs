using System;

namespace SufiChain.SufiPlatform.Account;

/// <summary>
/// Register email is optional. An empty email becomes the mailbox identity
/// <c>{username}@sufichain.com</c>. A typed email stays the account email.
/// </summary>
public static class RegistrationEmailResolver
{
    public const string MailboxDomain = "sufichain.com";

    public static bool IsAssignedMailbox(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return false;
        }

        var trimmed = email.Trim();
        var at = trimmed.LastIndexOf('@');
        return at > 0 &&
               trimmed.IndexOf('@') == at &&
               string.Equals(trimmed[(at + 1)..], MailboxDomain, StringComparison.OrdinalIgnoreCase);
    }

    public static bool TryResolve(string? userName, string? email, out string resolved, out string? error)
    {
        resolved = string.Empty;
        error = null;

        if (!string.IsNullOrWhiteSpace(email))
        {
            var trimmed = email.Trim();
            if (!IsValidEmail(trimmed))
            {
                error = "InvalidEmail";
                return false;
            }

            resolved = trimmed;
            return true;
        }

        var local = userName?.Trim() ?? string.Empty;
        if (!IsValidMailboxLocalPart(local))
        {
            error = "InvalidMailboxUserName";
            return false;
        }

        resolved = local + "@" + MailboxDomain;
        return true;
    }

    public static bool IsValidEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return false;
        }

        var trimmed = email.Trim();
        var at = trimmed.IndexOf('@');
        return at > 0 &&
               at == trimmed.LastIndexOf('@') &&
               at < trimmed.Length - 1 &&
               !trimmed.StartsWith('@') &&
               !trimmed.EndsWith('@');
    }

    public static bool IsValidMailboxLocalPart(string? userName)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            return false;
        }

        var local = userName.Trim();
        if (local.Length is < 1 or > 64)
        {
            return false;
        }

        if (local.StartsWith('.') || local.EndsWith('.') || local.Contains("..", StringComparison.Ordinal))
        {
            return false;
        }

        foreach (var character in local)
        {
            if (IsAsciiLetterOrDigit(character) || character is '.' or '_' or '-')
            {
                continue;
            }

            return false;
        }

        return true;
    }

    private static bool IsAsciiLetterOrDigit(char character) =>
        character is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or (>= '0' and <= '9');
}
