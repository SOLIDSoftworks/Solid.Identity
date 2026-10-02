using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Solid.Identity.DependencyInjection;
using Solid.Identity.Protocols.WsSecurity.Abstractions;
using Solid.Identity.Protocols.WsSecurity.Authentication;
using Solid.Identity.Protocols.WsSecurity.Tokens;
using Solid.Identity.Protocols.WsTrust;
using Solid.Identity.Protocols.WsTrust.Abstractions;
using Solid.Identity.Protocols.WsTrust.WsTrust13;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using Solid.IdentityModel.Protocols;
using Solid.IdentityModel.Protocols.WsAddressing;
using Solid.IdentityModel.Protocols.WsFed;
using Solid.IdentityModel.Protocols.WsPolicy;
using Solid.IdentityModel.Protocols.WsSecurity;
using Solid.IdentityModel.Protocols.WsSecureConversation;
using Solid.IdentityModel.Protocols.WsTrust;

namespace Microsoft.Extensions.DependencyInjection
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection ConfigureWsTrust(this IServiceCollection services, Action<WsTrustOptions> configureOptions)
            => services.Configure(configureOptions);

        public static IServiceCollection AddWsTrust(this IServiceCollection services, Action<WsTrustBuilder> configure)
        {
            var authentication = services
                .AddAuthentication()
                .AddScheme<AuthenticationSchemeOptions, WsSecurityAuthenticationHandler>(
                    $"WS-Security",
                    _ => { }
                )
            ;
            var builder = new WsTrustBuilder(services);
            configure(builder);
            services.TryAddTransient<WsAddressingSerializer>();
            services.TryAddTransient<WsPolicySerializer>();
            services.TryAddTransient<WsFederationSerializer>();
            services.TryAddTransient<WsSecuritySerializer>();
            services.TryAddTransient<WsSecurityUtilitySerializer>();
            services.TryAddTransient<WsSecureConversationSerializer>();
            services.TryAddTransient<WsTrustSerializer>();
            services.AddTransient<ProtocolSerializer>(p => p.GetRequiredService<WsAddressingSerializer>());
            services.AddTransient<ProtocolSerializer>(p => p.GetRequiredService<WsPolicySerializer>());
            services.AddTransient<ProtocolSerializer>(p => p.GetRequiredService<WsFederationSerializer>());
            services.AddTransient<ProtocolSerializer>(p => p.GetRequiredService<WsSecuritySerializer>());
            services.AddTransient<ProtocolSerializer>(p => p.GetRequiredService<WsSecurityUtilitySerializer>());
            services.AddTransient<ProtocolSerializer>(p => p.GetRequiredService<WsSecureConversationSerializer>());
            services.AddTransient<ProtocolSerializer>(p => p.GetRequiredService<WsTrustSerializer>());
            services.TryAddTransient<WsSerializer>();
            builder.AddSecurityTokenService<SecurityTokenService>();
            builder.AddWsTrustExchangeStore<WsTrustExchangeStore>();
            builder.AddBinaryExchangeProcessor<EchoBinaryExchangeProcessor>();
            builder.AddTokenValidationParametersFactory<WsTrustTokenValidationParametersFactory>();
            builder.AddTokenTypeClaimStore<SamlClaimStore>();
            builder.Services.AddSaml2EncryptedSecurityTokenHandler<WsSecuritySaml2SecurityTokenHandler>();

            services.PostConfigure<WsTrustOptions>(options =>
            {
                options.AddIdentityProvider(options.Issuer, idp =>
                {
                    idp.RestrictRelyingParties = false;
                    idp.Name = options.Name ?? "Local authority";
                });

                foreach (var idp in options.IdentityProviders.Values.OfType<IdentityProvider>())
                {
                    idp.AllowedRelyingParties = ((List<string>)idp.AllowedRelyingParties).AsReadOnly();
                    idp.SecurityKeys = ((List<SecurityKey>)idp.SecurityKeys).AsReadOnly();
                }

                foreach (var party in options.RelyingParties.Values.OfType<RelyingParty>())
                {
                    party.RequiredClaims = ((List<string>)party.RequiredClaims).AsReadOnly();
                    party.OptionalClaims = ((List<string>)party.OptionalClaims).AsReadOnly();
                    party.SupportedTokenTypes = ((List<string>)party.SupportedTokenTypes).AsReadOnly();
                }
            });

            services.AddCustomCryptoProvider();
            services.TryAddTransient<IncomingClaimsMapper>();
            services.TryAddTransient<OutgoingSubjectFactory>();
            services.TryAddSingleton<RelyingPartyProvider>();
            services.TryAddSingleton<IdentityProviderProvider>();
            services.TryAddTransient<WsTrustSerializerFactory>();
            services.TryAddSingleton<SecurityTokenServiceFactory>();
            services.TryAddSingleton<IssuedTokenRegistry>();
            services.TryAddSingleton<IIssuedTokenStore, InMemoryIssuedTokenStore>();
            services.TryAddSingleton(TimeProvider.System);
            services.TryAddSingleton<WsTrustBinaryExchangeProcessor>();
            services.TryAddSingleton<SecurityTokenHandlerProvider>();
            services.TryAddSingleton<UserNameSecurityTokenHandler>();
            services.TryAddSingleton<X509SecurityTokenHandler>();

            return services;
        }
    }
}
