using System;
using System.IO;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Tests;

/// <summary>
/// sufi-chain#479: the File Manager showed the cms-media folder as "Website media" in fa because the structure was
/// never mapped to the SufiCMS resource its names are seeded under.
/// </summary>
public class CmsMediaStructureLocalizationSourceTests
{
    [Fact]
    public void Cms_media_structure_resolves_its_names_from_the_SufiCMS_resource()
    {
        var module = Read("modules/cms/src/SufiChain.SufiPlatform.SufiCMS.Application/SufiCMSApplicationModule.cs");
        var seed = Read("modules/cms/src/SufiChain.SufiPlatform.SufiCMS.Application/Media/CmsMediaStructureSeedContributor.cs");

        Assert.Contains("FileStructureLocalizationRegistry.Register(CMSConsts.MediaStructureKey, CmsMediaStructureSeedContributor.ResourceName)", module);
        Assert.Contains("public const string ResourceName = \"SufiCMS\";", seed);
        Assert.Contains("[\"fa\"] = \"رسانه‌های وب‌سایت\"", seed);
    }

    private static string Read(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, relative.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }
}
