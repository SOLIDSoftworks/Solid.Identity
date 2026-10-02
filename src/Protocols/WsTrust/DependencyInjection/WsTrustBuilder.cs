using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Microsoft.IdentityModel.Tokens.Saml;
using Solid.Extensions.AspNetCore.Soap;
using Solid.Identity.Protocols.WsSecurity.Abstractions;
using Solid.Identity.Protocols.WsSecurity.Tokens;
using Solid.Identity.Protocols.WsTrust;
using Solid.Identity.Protocols.WsTrust.Abstractions;
using Solid.Identity.Protocols.WsTrust.WsTrust13;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Solid.Identity.Protocols.WsTrust.WsTrustFeb2005;
using Solid.IdentityModel.Protocols.WsAddressing;
using Solid.IdentityModel.Protocols.WsFed;
using Solid.IdentityModel.Protocols.WsPolicy;
using Solid.IdentityModel.Protocols.WsSecurity;
using Solid.IdentityModel.Protocols.WsSecureConversation;
using Solid.IdentityModel.Protocols.WsTrust;

namespace Solid.Identity.DependencyInjection
{
    public class WsTrustBuilder
    {
        internal WsTrustBuilder(IServiceCollection services)
        {
            Services = services;
        }

        public IServiceCollection Services { get; }

        public WsTrustBuilder AddWsAddressingSerializer<T>() where T : WsAddressingSerializer
        { Services.Replace(ServiceDescriptor.Transient<WsAddressingSerializer, T>()); return this; }

        public WsTrustBuilder AddWsPolicySerializer<T>() where T : WsPolicySerializer
        { Services.Replace(ServiceDescriptor.Transient<WsPolicySerializer, T>()); return this; }

        public WsTrustBuilder AddWsFederationSerializer<T>() where T : WsFederationSerializer
        { Services.Replace(ServiceDescriptor.Transient<WsFederationSerializer, T>()); return this; }

        public WsTrustBuilder AddWsSecuritySerializer<T>() where T : WsSecuritySerializer
        { Services.Replace(ServiceDescriptor.Transient<WsSecuritySerializer, T>()); return this; }

        public WsTrustBuilder AddWsSecurityUtilitySerializer<T>() where T : WsSecurityUtilitySerializer
        { Services.Replace(ServiceDescriptor.Transient<WsSecurityUtilitySerializer, T>()); return this; }

        public WsTrustBuilder AddWsSecureConversationSerializer<T>() where T : WsSecureConversationSerializer
        { Services.Replace(ServiceDescriptor.Transient<WsSecureConversationSerializer, T>()); return this; }

        public WsTrustBuilder AddWsTrustSerializer<T>() where T : WsTrustSerializer
        { Services.Replace(ServiceDescriptor.Transient<WsTrustSerializer, T>()); return this; }

        public WsTrustBuilder Configure(Action<WsTrustOptions> configureOptions)
        {
            Services.Configure(configureOptions);
            return this;
        }

        public WsTrustBuilder AddWsTrust13AsyncContract()
        {
            Services.TryAddSingleton<WsTrustService>();
            Services.AddSingletonSoapService<IWsTrust13AsyncContract>(p => p.GetService<WsTrustService>());
            return this;
        }

        public WsTrustBuilder AddWsTrust13SyncContract()
        {
            Services.TryAddSingleton<WsTrustService>();
            Services.AddSingletonSoapService<IWsTrust13SyncContract>(p => p.GetService<WsTrustService>());
            return this;
        }

        public WsTrustBuilder AddWsTrustFeb2005AsyncContract()
        {
            Services.TryAddSingleton<WsTrustService>();
            Services.AddSingletonSoapService<IWsTrustFeb2005AsyncContract>(p => p.GetService<WsTrustService>());
            return this;
        }

        public WsTrustBuilder AddWsTrustFeb2005SyncContract()
        {
            Services.TryAddSingleton<WsTrustService>();
            Services.AddSingletonSoapService<IWsTrustFeb2005SyncContract>(p => p.GetService<WsTrustService>());
            return this;
        }

        public WsTrustBuilder AddTokenValidationParametersFactory<TTokenValidationParametersFactory>(Func<IServiceProvider, TTokenValidationParametersFactory> factory)
            where TTokenValidationParametersFactory : class, ITokenValidationParametersFactory
        {
            Services.TryAddSingleton<ITokenValidationParametersFactory>(factory);
            return this;
        }

        public WsTrustBuilder AddTokenValidationParametersFactory<TTokenValidationParametersFactory>()
            where TTokenValidationParametersFactory : class, ITokenValidationParametersFactory
        {
            Services.TryAddSingleton<ITokenValidationParametersFactory, TTokenValidationParametersFactory>();
            return this;
        }

        public WsTrustBuilder AddSecurityTokenService<TSecurityTokenService>(Func<IServiceProvider, TSecurityTokenService> factory)
            where TSecurityTokenService : SecurityTokenService
        {
            Services.TryAddTransient<SecurityTokenService>(factory);
            return this;
        }

        public WsTrustBuilder AddSecurityTokenService<TSecurityTokenService>()
            where TSecurityTokenService : SecurityTokenService
        {
            Services.TryAddTransient<SecurityTokenService, TSecurityTokenService>();
            return this;
        }

        public WsTrustBuilder AddIssuedTokenStore<TStore>(Func<IServiceProvider, TStore> factory)
            where TStore : class, IIssuedTokenStore
        {
            Services.Replace(ServiceDescriptor.Singleton<IIssuedTokenStore>(factory));
            return this;
        }

        public WsTrustBuilder AddIssuedTokenStore<TStore>()
            where TStore : class, IIssuedTokenStore
        {
            Services.Replace(ServiceDescriptor.Singleton<IIssuedTokenStore, TStore>());
            return this;
        }

        public WsTrustBuilder AddPasswordValidator<TPasswordValidator>()
            where TPasswordValidator : class, IPasswordValidator
        {
            Services.TryAddSingleton<IPasswordValidator, TPasswordValidator>();
            return this;
        }

        public WsTrustBuilder AddX509Validator<TX509Validator>()
            where TX509Validator : class, IX509Validator
        {
            Services.TryAddSingleton<IX509Validator, TX509Validator>();
            return this;
        }

        public WsTrustBuilder AddRelyingPartyStore<TRelyingPartyStore>(Func<IServiceProvider, TRelyingPartyStore> factory)
            where TRelyingPartyStore : class, IRelyingPartyStore
        {
            Services.TryAddSingleton<IRelyingPartyStore>(factory);
            return this;
        }

        public WsTrustBuilder AddRelyingPartyStore<TRelyingPartyStore>()
            where TRelyingPartyStore : class, IRelyingPartyStore
        {
            Services.TryAddSingleton<IRelyingPartyStore, TRelyingPartyStore>();
            return this;
        }

        public WsTrustBuilder AddIdentityProviderStore<TIdentityProviderStore>(Func<IServiceProvider, TIdentityProviderStore> factory)
            where TIdentityProviderStore : class, IIdentityProviderStore
        {
            Services.TryAddSingleton<IIdentityProviderStore>(factory);
            return this;
        }

        public WsTrustBuilder AddIdentityProviderStore<TIdentityProviderStore>()
            where TIdentityProviderStore : class, IIdentityProviderStore
        {
            Services.TryAddSingleton<IIdentityProviderStore, TIdentityProviderStore>();
            return this;
        }

        /// <summary>Registers a shared WS-Trust exchange store using a service-provider factory.</summary>
        public WsTrustBuilder AddWsTrustExchangeStore<TExchangeStore>(Func<IServiceProvider, TExchangeStore> factory)
            where TExchangeStore : class, IWsTrustExchangeStore
        {
            Services.TryAddSingleton<IWsTrustExchangeStore>(factory);
            return this;
        }

        /// <summary>Registers a shared WS-Trust exchange store.</summary>
        public WsTrustBuilder AddWsTrustExchangeStore<TExchangeStore>()
            where TExchangeStore : class, IWsTrustExchangeStore
        {
            Services.TryAddSingleton<IWsTrustExchangeStore, TExchangeStore>();
            return this;
        }

        /// <summary>Adds a BinaryExchange processor selected by its ValueType.</summary>
        public WsTrustBuilder AddBinaryExchangeProcessor<TProcessor>()
            where TProcessor : class, IBinaryExchangeProcessor
        {
            Services.TryAddEnumerable(ServiceDescriptor.Singleton<IBinaryExchangeProcessor, TProcessor>());
            return this;
        }

        /// <summary>Adds a BinaryExchange processor using a service-provider factory.</summary>
        public WsTrustBuilder AddBinaryExchangeProcessor<TProcessor>(Func<IServiceProvider, TProcessor> factory)
            where TProcessor : class, IBinaryExchangeProcessor
        {
            Services.TryAddEnumerable(ServiceDescriptor.Singleton<IBinaryExchangeProcessor, TProcessor>(factory));
            return this;
        }

        public WsTrustBuilder AddIncomingClaimMapper<TMapper>()
            where TMapper : class, IClaimMapper
        {
            Services.TryAddEnumerable(ServiceDescriptor.Transient<IClaimMapper, TMapper>());
            return this;
        }

        public WsTrustBuilder AddIncomingClaimMapper<TMapper>(Func<IServiceProvider, TMapper> factory)
            where TMapper : class, IClaimMapper
        {
            Services.TryAddEnumerable(ServiceDescriptor.Transient<IClaimMapper, TMapper>(factory));
            return this;
        }

        public WsTrustBuilder AddRelyingPartyClaimStore<TStore>()
            where TStore : class, IRelyingPartyClaimStore
        {
            Services.TryAddEnumerable(ServiceDescriptor.Transient<IRelyingPartyClaimStore, TStore>());
            return this;
        }

        public WsTrustBuilder AddRelyingPartyClaimStore<TStore>(Func<IServiceProvider, TStore> factory)
            where TStore : class, IRelyingPartyClaimStore
        {
            Services.TryAddEnumerable(ServiceDescriptor.Transient<IRelyingPartyClaimStore, TStore>(factory));
            return this;
        }

        public WsTrustBuilder AddTokenTypeClaimStore<TStore>()
            where TStore : class, ITokenTypeClaimStore
        {
            Services.TryAddEnumerable(ServiceDescriptor.Transient<ITokenTypeClaimStore, TStore>());
            return this;
        }

        public WsTrustBuilder AddTokenTypeClaimStore<TStore>(Func<IServiceProvider, TStore> factory)
            where TStore : class, ITokenTypeClaimStore
        {
            Services.TryAddEnumerable(ServiceDescriptor.Transient<ITokenTypeClaimStore, TStore>(factory));
            return this;
        }
    }
}
