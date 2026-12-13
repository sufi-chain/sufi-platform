namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Projects;

public static class HelpDeskProjectSlugNormalizer
{
    public static string FromName(string name)
    {
        return SufiChain.SufiPlatform.HelpDesk.Projects.HelpDeskProjectSlugNormalizer.Normalize(name);
    }

    public static string EnsureUnique(string slug, Func<string, bool> exists)
    {
        slug = SufiChain.SufiPlatform.HelpDesk.Projects.HelpDeskProjectSlugNormalizer.Normalize(slug);
        if (!exists(slug))
        {
            return slug;
        }

        for (var suffix = 2; suffix < 1000; suffix++)
        {
            var candidate = SufiChain.SufiPlatform.HelpDesk.Projects.HelpDeskProjectSlugNormalizer.Normalize($"{slug}-{suffix}");
            if (!exists(candidate))
            {
                return candidate;
            }
        }

        return SufiChain.SufiPlatform.HelpDesk.Projects.HelpDeskProjectSlugNormalizer.Normalize($"{slug}-{Guid.NewGuid():N}"[..8]);
    }
}
