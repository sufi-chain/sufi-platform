using System;

using Shouldly;

using Volo.Abp.Domain.Entities;

using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public class HooshvarePlaygroundLoadErrorResolverTests
{
    [Fact]
    public void ResolveKey_Should_Return_Not_Found_Key_For_Missing_Definition()
    {
        HooshvarePlaygroundLoadErrorResolver.ResolveKey(new EntityNotFoundException("SufiIdentity:AdminAdvisor"))
            .ShouldBe(HooshvarePlaygroundLoadErrorResolver.NotFoundKey);
    }

    [Fact]
    public void ResolveKey_Should_Return_Generic_Key_For_Other_Failures()
    {
        HooshvarePlaygroundLoadErrorResolver.ResolveKey(new InvalidOperationException("boom"))
            .ShouldBe(HooshvarePlaygroundLoadErrorResolver.GenericKey);
    }
}
