using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Analytics;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

[Collection("cms-analytics-capture")]
public class PublicAnalyticsCaptureTests
{
    private const string CaptureUrl = "/api/cms/public/analytics/capture";

    private readonly AnalyticsCaptureTestHost _host;

    public PublicAnalyticsCaptureTests(AnalyticsCaptureHostFixture fixture)
    {
        _host = fixture.Host;
        AnalyticsCaptureTestHost.Recorder.Events.Clear();
    }

    [Fact]
    public async Task Page_view_from_the_public_tracker_is_recorded()
    {
        var response = await PostAsync(TrackerView(pageId: "3fa85f64-5717-4562-b3fc-2c963f66afa6", culture: "en", sessionKey: "abc"));

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var recorded = AnalyticsCaptureTestHost.Recorder.Events.ShouldHaveSingleItem();
        recorded.Route.ShouldBe("/");
        recorded.Type.ShouldBe(AnalyticsEventType.View);
        recorded.PageId.ShouldBe(Guid.Parse("3fa85f64-5717-4562-b3fc-2c963f66afa6"));
        recorded.Culture.ShouldBe("en");
        recorded.SessionKey.ShouldBe("abc");
    }

    [Fact]
    public async Task Null_optional_fields_are_accepted()
    {
        var response = await PostAsync("""
            {"pageId":null,"route":"/pricing","type":0,"culture":null,"referrer":null,"sessionKey":null}
            """);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var recorded = AnalyticsCaptureTestHost.Recorder.Events.ShouldHaveSingleItem();
        recorded.Route.ShouldBe("/pricing");
        recorded.PageId.ShouldBeNull();
        recorded.Culture.ShouldBeNull();
        recorded.Referrer.ShouldBeNull();
        recorded.SessionKey.ShouldBeNull();
    }

    [Fact]
    public async Task Xsrf_cookie_without_a_request_token_still_records_the_view()
    {
        var response = await PostAsync(TrackerView(), cookie: "XSRF-TOKEN=stale-token");

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        AnalyticsCaptureTestHost.Recorder.Events.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Identity_cookie_without_a_request_token_still_records_the_view()
    {
        var response = await PostAsync(TrackerView(), cookie: ".AspNetCore.Identity.Application=fake-auth");

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        AnalyticsCaptureTestHost.Recorder.Events.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Blank_route_is_a_validation_error_and_is_not_recorded()
    {
        var response = await PostAsync("""{"route":"   ","type":0}""");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        AnalyticsCaptureTestHost.Recorder.Events.ShouldBeEmpty();
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldContain("route", Case.Insensitive);
    }

    [Fact]
    public async Task Missing_route_is_a_validation_error_and_is_not_recorded()
    {
        var response = await PostAsync("""{"type":0}""");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        AnalyticsCaptureTestHost.Recorder.Events.ShouldBeEmpty();
    }

    [Fact]
    public async Task Oversized_route_is_a_validation_error_and_is_not_recorded()
    {
        var route = "/" + new string('a', CMSConsts.MaxRouteLength);
        var response = await PostAsync($$"""{"route":"{{route}}","type":0}""");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        AnalyticsCaptureTestHost.Recorder.Events.ShouldBeEmpty();
    }

    [Fact]
    public async Task Text_plain_body_is_rejected_and_is_not_recorded()
    {
        var response = await PostAsync(TrackerView(), mediaType: "text/plain");

        response.StatusCode.ShouldBe(HttpStatusCode.UnsupportedMediaType);
        AnalyticsCaptureTestHost.Recorder.Events.ShouldBeEmpty();
    }

    [Fact]
    public async Task Scroll_depth_outside_0_to_100_is_a_validation_error()
    {
        var response = await PostAsync("""{"route":"/","type":2,"scrollDepth":140}""");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        AnalyticsCaptureTestHost.Recorder.Events.ShouldBeEmpty();
    }

    [Fact]
    public async Task Undefined_event_type_is_a_validation_error()
    {
        var response = await PostAsync("""{"route":"/","type":9}""");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        AnalyticsCaptureTestHost.Recorder.Events.ShouldBeEmpty();
    }

    [Fact]
    public async Task Body_over_the_capture_limit_is_rejected()
    {
        var padding = new string(' ', CMSConsts.MaxAnalyticsCaptureBodyBytes);
        var response = await PostAsync("{\"route\":\"/\",\"type\":0}" + padding);

        response.StatusCode.ShouldBe(HttpStatusCode.RequestEntityTooLarge);
        AnalyticsCaptureTestHost.Recorder.Events.ShouldBeEmpty();
    }

    private async Task<HttpResponseMessage> PostAsync(string json, string? cookie = null, string mediaType = "application/json")
    {
        var request = new HttpRequestMessage(HttpMethod.Post, CaptureUrl)
        {
            Content = new StringContent(json, Encoding.UTF8, mediaType)
        };
        if (cookie != null)
        {
            request.Headers.TryAddWithoutValidation("Cookie", cookie);
        }

        // A 413 closes the connection before the oversized body is read. Reusing that
        // connection makes the next request fail with "response ended prematurely".
        request.Headers.ConnectionClose = true;

        var response = await _host.Client.SendAsync(request);
        if (response.StatusCode is not (HttpStatusCode.NoContent or HttpStatusCode.BadRequest or HttpStatusCode.UnsupportedMediaType or HttpStatusCode.RequestEntityTooLarge))
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new Xunit.Sdk.XunitException($"Unexpected {(int)response.StatusCode} {response.StatusCode}: {body}");
        }

        return response;
    }

    private static string TrackerView(string? pageId = null, string? culture = "en", string? sessionKey = "session")
    {
        var page = pageId == null ? "null" : $"\"{pageId}\"";
        var cultureJson = culture == null ? "null" : $"\"{culture}\"";
        var sessionJson = sessionKey == null ? "null" : $"\"{sessionKey}\"";
        return $$"""{"pageId":{{page}},"route":"/","type":0,"culture":{{cultureJson}},"referrer":null,"sessionKey":{{sessionJson}}}""";
    }
}

public sealed class AnalyticsCaptureHostFixture : IAsyncLifetime
{
    public AnalyticsCaptureTestHost Host { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        Host = await AnalyticsCaptureTestHost.StartAsync();
    }

    public async Task DisposeAsync()
    {
        await Host.DisposeAsync();
    }
}

[CollectionDefinition("cms-analytics-capture")]
public sealed class AnalyticsCaptureCollection : ICollectionFixture<AnalyticsCaptureHostFixture>
{
}
