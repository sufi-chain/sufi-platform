using System;
using System.Collections.Generic;

namespace SufiChain.SufiPlatform.SufiCMS;

public static class CmsCustomDomainVerification
{
    public const string Prefix = "suficms-verify=";

    public static string TxtRecord(string token) => Prefix + token;

    public static bool Matches(IEnumerable<string>? records, string token)
    {
        var expected = TxtRecord(token);
        if (records == null)
        {
            return false;
        }

        foreach (var record in records)
        {
            if (record == null)
            {
                continue;
            }

            if (string.Equals(record.Trim().Trim('"'), expected, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
