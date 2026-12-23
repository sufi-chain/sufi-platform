using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class CmsMongoSoftDeleteLookupTests
{
    [Theory]
    [InlineData("Seo/MongoRedirectRuleRepository.cs", "FindByFromPathAsync")]
    [InlineData("Seo/MongoRedirectRuleRepository.cs", "GetActiveListAsync")]
    [InlineData("Seo/MongoRobotsTxtRepository.cs", "GetAsync")]
    [InlineData("Engagement/MongoEngagementRepositories.cs", "FindByTargetAsync")]
    [InlineData("Engagement/MongoEngagementRepositories.cs", "FindByKindAsync")]
    [InlineData("Engagement/MongoEngagementRepositories.cs", "FindByUserAsync")]
    [InlineData("Engagement/MongoEngagementRepositories.cs", "GetListByPageAsync")]
    public void Mongo_collection_lookups_skip_soft_deleted_rows(string relativePath, string methodName)
    {
        var source = File.ReadAllText(FindMongoSource(relativePath));
        var methods = ExtractMethods(source, methodName);
        methods.ShouldNotBeEmpty();
        foreach (var method in methods)
        {
            method.ShouldContain("IsDeleted");
        }
    }

    private static string FindMongoSource(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            var candidate = Path.Combine(
                directory.FullName,
                "src",
                "SufiChain.SufiPlatform.SufiCMS.MongoDB",
                relativePath.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(candidate))
            {
                return candidate;
            }

            candidate = Path.Combine(
                directory.FullName,
                "modules",
                "cms",
                "src",
                "SufiChain.SufiPlatform.SufiCMS.MongoDB",
                relativePath.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(relativePath);
    }

    private static List<string> ExtractMethods(string source, string methodName)
    {
        var methods = new List<string>();
        var searchFrom = 0;
        while (true)
        {
            var start = source.IndexOf(methodName + "(", searchFrom, StringComparison.Ordinal);
            if (start < 0)
            {
                return methods;
            }

            var brace = source.IndexOf('{', start);
            brace.ShouldBeGreaterThanOrEqualTo(0);
            var depth = 0;
            var closed = false;
            for (var i = brace; i < source.Length; i++)
            {
                if (source[i] == '{')
                {
                    depth++;
                }
                else if (source[i] == '}')
                {
                    depth--;
                    if (depth == 0)
                    {
                        methods.Add(source.Substring(brace, i - brace + 1));
                        searchFrom = i + 1;
                        closed = true;
                        break;
                    }
                }
            }

            if (!closed)
            {
                throw new InvalidOperationException(methodName);
            }
        }
    }
}
