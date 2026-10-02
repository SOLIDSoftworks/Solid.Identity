using System.Linq;
using System.Text;
using System.Xml;
using Microsoft.Extensions.DependencyInjection;
using Solid.IdentityModel.Protocols;
using Solid.IdentityModel.Protocols.WsAddressing;
using Solid.IdentityModel.Protocols.WsFed;
using Solid.IdentityModel.Protocols.WsPolicy;
using Solid.IdentityModel.Protocols.WsSecurity;
using Solid.IdentityModel.Protocols.WsSecureConversation;
using Solid.IdentityModel.Protocols.WsTrust;
using Xunit;

namespace Solid.Identity.Protocols.WsTrust.Tests;

public class ComposableSerializerRegistrationTests
{
    [Fact]
    public void BuilderRegistersSevenTransientProtocolSerializersAndUsesNestedReplacement()
    {
        using var services = new ServiceCollection()
            .AddWsTrust(builder => builder.AddWsAddressingSerializer<CustomAddressingSerializer>())
            .BuildServiceProvider();
        var serializers = services.GetServices<ProtocolSerializer>().ToArray();
        Assert.Equal(7, serializers.Length);
        Assert.Contains(serializers, s => s is CustomAddressingSerializer);
        Assert.Contains(serializers, s => s is WsPolicySerializer);
        Assert.Contains(serializers, s => s is WsFederationSerializer);
        Assert.Contains(serializers, s => s is WsSecuritySerializer);
        Assert.Contains(serializers, s => s is WsSecurityUtilitySerializer);
        Assert.Contains(serializers, s => s is WsSecureConversationSerializer);
        Assert.Contains(serializers, s => s is WsTrustSerializer);
        Assert.NotSame(services.GetRequiredService<WsSerializer>(), services.GetRequiredService<WsSerializer>());

        var context = new WsSerializationContext(WsTrustConstants.Trust13);
        var xml = $"<t:RequestSecurityToken xmlns:t='{context.Trust.Namespace}' xmlns:wsp='{context.SecurityPolicy.Namespace}' xmlns:wsa='{context.Addressing.Namespace}'><t:RequestType>{context.TrustActions.Issue}</t:RequestType><wsp:AppliesTo><wsa:EndpointReference><wsa:Address>https://example.test/</wsa:Address></wsa:EndpointReference></wsp:AppliesTo></t:RequestSecurityToken>";
        using var reader = XmlDictionaryReader.CreateTextReader(Encoding.UTF8.GetBytes(xml), XmlDictionaryReaderQuotas.Max);
        Assert.IsType<CustomEndpointReference>(services.GetRequiredService<WsSerializer>().ReadEntity<WsTrustRequest>(reader, context).AppliesTo.EndpointReference);
    }

    private sealed class CustomEndpointReference : EndpointReference { }
    private sealed class CustomAddressingSerializer : WsAddressingSerializer
    {
        protected override EndpointReference CreateEndpointReference(WsSerializationContext context, Microsoft.IdentityModel.Xml.XmlAttributeDescriptor[] attributes)
            => new CustomEndpointReference();
    }
}
