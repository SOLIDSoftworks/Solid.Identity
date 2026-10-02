using Solid.IdentityModel.Protocols.WsAddressing;
using Solid.IdentityModel.Protocols.WsFed;
using Solid.IdentityModel.Protocols.WsPolicy;
using Solid.IdentityModel.Protocols.WsSecureConversation;
using Solid.IdentityModel.Protocols.WsSecurity;

namespace Solid.IdentityModel.Protocols.WsTrust.Tests;

internal static class WsTrustSerializerComposition
{
    public static WsSerializer Create(WsTrustSerializer trust = null)
        => new WsSerializer([trust ?? new WsTrustSerializer(), new WsPolicySerializer(),
            new WsFederationSerializer(), new WsAddressingSerializer(), new WsSecuritySerializer(),
            new WsSecurityUtilitySerializer(), new WsSecureConversationSerializer()]);
}
