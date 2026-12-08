using System;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.IdentityModel.Tokens.Saml2;
using Solid.Identity.Protocols.Saml2p.Abstractions;
using Solid.Identity.Protocols.Saml2p.Cache;
using Solid.Identity.Protocols.Saml2p.Factories;
using Solid.Identity.Protocols.Saml2p.Middleware.Idp;
using Solid.Identity.Protocols.Saml2p.Models.Protocol;
using Solid.Identity.Protocols.Saml2p.Options;
using Solid.Identity.Protocols.Saml2p.Providers;
using Solid.Identity.Protocols.Saml2p.Serialization;
using Solid.Identity.Protocols.Saml2p.Services;
using Xunit;

namespace Solid.Identity.Protocols.Saml2p.Tests
{
    public class Saml2pAssertionIssuanceTests
    {
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        [InlineData(null)]
        public async Task ShouldIssueAssertionsOnlyWhenActivityIsConfirmed(bool? isActive)
        {
            using var rsa = RSA.Create(2048);
            var principal = new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.NameIdentifier, "test-subject") }, "test"));
            SamlResponse response = null;
            var calls = 0;
            var collection = new ServiceCollection();
            collection.AddLogging();
            collection.AddSingleton(TimeProvider.System);
            collection.AddSingleton<IAuthenticationService>(new TestAuthenticationService(principal));
            collection.AddSaml2p(options =>
            {
                options.DefaultIssuer = "https://idp.example";
                options.AddServiceProvider("https://sp.example", sp =>
                {
                    sp.BaseUrl = new Uri("https://sp.example");
                    sp.AssertionConsumerServiceEndpoint = "/finish";
                    sp.AssertionSigningKey = new RsaSecurityKey(rsa);
                });
                if (isActive.HasValue)
                    options.IsUserActiveAsync = (services, subject) =>
                    {
                        Assert.Same(principal, subject);
                        calls++;
                        return new ValueTask<bool>(isActive.Value);
                    };
                options.IdentityProviderEvents.OnCompleteSso = (_, result) =>
                {
                    response = result.Response;
                    return new ValueTask();
                };
            });

            using var root = collection.BuildServiceProvider();
            using var scope = root.CreateScope();
            var provider = scope.ServiceProvider;
            var cache = provider.GetRequiredService<Saml2pCache>();
            await cache.CacheRequestAsync("request", new AuthnRequest
            {
                Id = "_request",
                Issuer = "https://sp.example",
                ProtocolBinding = Saml2pConstants.Bindings.Redirect
            });

            var middleware = new CompleteSsoEndpointMiddleware(
                null, provider.GetRequiredService<Saml2SecurityTokenHandler>(),
                provider.GetRequiredService<ISecurityTokenDescriptorFactory>(), provider.GetRequiredService<SamlResponseFactory>(),
                provider.GetRequiredService<Saml2pSerializer>(), cache, provider.GetRequiredService<Saml2pPartnerProvider>(),
                provider.GetRequiredService<Saml2pEncodingService>(), provider.GetRequiredService<IOptionsMonitor<Saml2pOptions>>(),
                provider.GetRequiredService<ILoggerFactory>(), _ => Task.CompletedTask);
            var context = new DefaultHttpContext { RequestServices = provider };
            context.Request.QueryString = new QueryString("?id=request");

            await middleware.InvokeAsync(context);

            Assert.Equal(isActive.HasValue ? 1 : 0, calls);
            Assert.NotNull(response);
            if (isActive == true)
            {
                Assert.Equal(Saml2pConstants.Statuses.Success, response.Status.StatusCode.Value);
                Assert.NotNull(response.SecurityToken);
            }
            else
            {
                Assert.Equal(Saml2pConstants.Statuses.AuthnFailed, response.Status.StatusCode.SubCode.Value);
                Assert.Null(response.SecurityToken);
            }
        }

        private sealed class TestAuthenticationService : IAuthenticationService
        {
            private readonly ClaimsPrincipal _principal;

            public TestAuthenticationService(ClaimsPrincipal principal) => _principal = principal;

            public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string scheme) =>
                Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(_principal, "test")));

            public Task ChallengeAsync(HttpContext context, string scheme, AuthenticationProperties properties) => throw new NotSupportedException();
            public Task ForbidAsync(HttpContext context, string scheme, AuthenticationProperties properties) => throw new NotSupportedException();
            public Task SignInAsync(HttpContext context, string scheme, ClaimsPrincipal principal, AuthenticationProperties properties) => throw new NotSupportedException();
            public Task SignOutAsync(HttpContext context, string scheme, AuthenticationProperties properties) => throw new NotSupportedException();
        }
    }
}
