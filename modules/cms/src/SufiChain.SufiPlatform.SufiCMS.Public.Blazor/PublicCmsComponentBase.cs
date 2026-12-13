using SufiChain.SufiPlatform.UI.Blazor;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor
{
    public abstract class PublicCMSComponentBase : SufiComponentBase
    {
        protected PublicCMSComponentBase()
        {
            LocalizationResource = typeof(SufiCMSResource);
        }
    }
}
