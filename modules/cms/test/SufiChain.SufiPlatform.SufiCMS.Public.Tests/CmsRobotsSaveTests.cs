using System;
using System.Threading.Tasks;
using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Pages;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Tests;

public class CmsRobotsSaveTests
{
    [Fact]
    public async Task Save_reads_the_editor_before_the_stored_body_and_persists_that_text()
    {
        var session = new CmsRobotsSaveSession();
        var bound = "User-agent: *\nAllow: /\n";
        var editor = "User-agent: *\nAllow: /\nDisallow: /draft\n";
        string? updated = null;

        var saved = await session.SaveAsync(
            () => Task.FromResult(editor),
            body =>
            {
                body.ShouldBe(editor);
                body.ShouldNotBe(bound);
                updated = body;
                return Task.FromResult(body);
            });

        saved.ShouldBeTrue();
        session.Updated.ShouldBeTrue();
        session.ErrorKey.ShouldBeNull();
        updated.ShouldBe(editor);
        session.StoredBody.ShouldBe(editor);
    }

    [Fact]
    public async Task Save_reports_a_read_failure_and_does_not_call_the_store()
    {
        var session = new CmsRobotsSaveSession();
        var called = false;

        var saved = await session.SaveAsync(
            () => Task.FromException<string>(new InvalidOperationException("editor")),
            body =>
            {
                called = true;
                return Task.FromResult(body);
            });

        saved.ShouldBeFalse();
        called.ShouldBeFalse();
        session.Updated.ShouldBeFalse();
        session.ErrorKey.ShouldBe(CmsRobotsSaveSession.ReadFailedKey);
    }
}
