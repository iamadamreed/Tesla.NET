using System.Net;
using Microsoft.Extensions.Time.Testing;
using Tesla.Abstractions.Auth;
using Tesla.Abstractions.Errors;
using Tesla.Auth;
using Tesla.Testing;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace Tesla.Auth.Tests;

public sealed class TeslaAuthClientTests
{
    [Test]
    public async Task Authorization_Url_Includes_Pkce_And_ReadOnly_Scopes()
    {
        TeslaAuthClient client = CreateClient(new FakeHttpMessageHandler());
        PkceChallenge pkce = Pkce.Create();
        Uri url = client.CreateAuthorizationUrl(pkce, new AuthorizationRequestOptions { Locale = "en-US", Prompt = "login" });

        await Assert.That(url.Host).IsEqualTo("auth.tesla.com");
        await Assert.That(url.Query).Contains("code_challenge_method=S256");
        await Assert.That(url.Query).Contains("offline_access");
        await Assert.That(url.Query).Contains("vehicle_device_data");
        await Assert.That(url.Query).DoesNotContain("vehicle_cmds");
    }

    [Test]
    public async Task Partner_Token_Uses_Client_Credentials_And_Regional_Audience()
    {
        FakeHttpMessageHandler handler = new();
        handler.Enqueue(_ =>
        {
            string body = handler.RequestBodies[^1];
            if (!body.Contains("grant_type=client_credentials", StringComparison.Ordinal) ||
                !body.Contains("fleet-api.prd.na.vn.cloud.tesla.com", StringComparison.Ordinal))
            {
                return new HttpResponseMessage(HttpStatusCode.BadRequest);
            }

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(RecordedFixtures.PartnerTokenJson),
            };
        });

        TeslaAuthClient client = CreateClient(handler);
        TokenSet tokens = await client.GetPartnerTokenAsync().ConfigureAwait(false);
        await Assert.That(tokens.AccessToken).IsEqualTo("partner-access-token");
        await Assert.That(handler.Requests[0].RequestUri!.Host).IsEqualTo("fleet-auth.prd.vn.cloud.tesla.com");
    }

    [Test]
    public async Task Authorization_Code_Exchange_Sends_Verifier()
    {
        FakeHttpMessageHandler handler = new();
        handler.Enqueue(_ =>
        {
            string body = handler.RequestBodies[^1];
            if (!body.Contains("code_verifier=verifier-1", StringComparison.Ordinal))
            {
                return new HttpResponseMessage(HttpStatusCode.BadRequest)
                {
                    Content = new StringContent("""{"error":"invalid_request"}"""),
                };
            }

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(RecordedFixtures.ThirdPartyTokenJson),
            };
        });

        TeslaAuthClient client = CreateClient(handler);
        TokenSet tokens = await client.ExchangeAuthorizationCodeAsync("code-1", "verifier-1").ConfigureAwait(false);
        await Assert.That(tokens.RefreshToken).IsEqualTo("user-refresh-token");
    }

    [Test]
    public async Task Failed_Token_Request_Throws_AuthenticationException()
    {
        FakeHttpMessageHandler handler = new FakeHttpMessageHandler()
            .EnqueueJson(HttpStatusCode.Unauthorized, """{"error":"login_required","error_description":"refresh token reused"}""");
        TeslaAuthClient client = CreateClient(handler);
        await Assert.That(async () => await client.RefreshAsync("old-refresh").ConfigureAwait(false))
            .Throws<TeslaAuthenticationException>();
    }

    [Test]
    public async Task Stored_Provider_Refreshes_When_Within_One_Minute_Of_Expiry()
    {
        FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero));
        InMemoryTokenStore store = new();
        await store.SetAsync("default", new TokenSet
        {
            AccessToken = "old",
            RefreshToken = "refresh",
            ExpiresIn = 30,
            ExpiresAtUtc = clock.GetUtcNow().AddSeconds(30),
        }).ConfigureAwait(false);

        FakeHttpMessageHandler handler = new FakeHttpMessageHandler()
            .EnqueueJson(HttpStatusCode.OK, RecordedFixtures.ThirdPartyTokenJson);
        TeslaAuthOptions options = CreateOptions();
        TeslaAuthClient auth = new(new HttpClient(handler), options, clock);
        StoredAccessTokenProvider provider = new(auth, store, options, clock);

        string token = await provider.GetAccessTokenAsync().ConfigureAwait(false);
        await Assert.That(token).IsEqualTo("user-access-token");
        TokenSet? stored = await store.GetAsync("default").ConfigureAwait(false);
        await Assert.That(stored!.RefreshToken).IsEqualTo("user-refresh-token");
    }

    private static TeslaAuthClient CreateClient(FakeHttpMessageHandler handler) =>
        new(new HttpClient(handler), CreateOptions());

    private static TeslaAuthOptions CreateOptions() => new()
    {
        ClientId = "client-id",
        ClientSecret = "client-secret",
        RedirectUri = "https://example.com/callback",
    };
}
