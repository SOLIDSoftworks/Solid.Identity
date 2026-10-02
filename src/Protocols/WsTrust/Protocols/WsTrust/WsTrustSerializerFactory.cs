using Microsoft.Extensions.Options;
using Solid.IdentityModel.Protocols.WsTrust;
using System;
using System.Collections.Generic;
using System.Text;
using Solid.IdentityModel.Protocols;
using Microsoft.Extensions.DependencyInjection;
using System.Linq;

namespace Solid.Identity.Protocols.WsTrust
{
    public class WsTrustSerializerFactory
    {
        private readonly IServiceProvider _services;

        public WsTrustSerializerFactory(SecurityTokenHandlerProvider provider, IServiceProvider services)
        {
            SecurityTokenHandlerProvider = provider;
            _services = services;
        }

        protected SecurityTokenHandlerProvider SecurityTokenHandlerProvider { get; }

        public WsSerializer Create()
        {
            var serializer = _services.GetRequiredService<WsTrustSerializer>();
            serializer.SecurityTokenHandlers.Clear();
            var handlers = SecurityTokenHandlerProvider.GetAllSecurityTokenHandlers();
            foreach (var handler in handlers)
                serializer.SecurityTokenHandlers.Add(handler);
            return new WsSerializer(_services.GetServices<ProtocolSerializer>()
                .Where(protocol => protocol is not WsTrustSerializer).Append(serializer));
        }

        public WsSerializationContext CreateContext(WsTrustConstants version)
        {
            var defaults = new WsSerializationContext(version);
            var options = WsTrustContractOptions.Current.Value;
            if (options == null) return defaults;
            return new WsSerializationContext(version)
            {
                Trust = options.TrustConstants ?? defaults.Trust,
                TrustActions = options.TrustActions ?? defaults.TrustActions,
                TrustKeyTypes = options.TrustKeyTypes ?? defaults.TrustKeyTypes,
                Addressing = options.AddressingConstants ?? defaults.Addressing,
                Federation = options.FedConstants ?? defaults.Federation,
                Security = options.SecurityConstants ?? defaults.Security,
                SecurityPolicy = options.PolicyConstants ?? defaults.SecurityPolicy
            };
        }

    }
}
