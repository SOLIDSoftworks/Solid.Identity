using System.Text;
using System.IO;
using System.Xml;
using Solid.IdentityModel.Protocols.WsAddressing;
using Solid.IdentityModel.Protocols.WsFed;
using Solid.IdentityModel.Protocols.WsPolicy;
using Solid.IdentityModel.Protocols.WsSecureConversation;
using Solid.IdentityModel.Protocols.WsSecurity;
using Xunit;

namespace Solid.IdentityModel.Protocols.WsTrust.Tests;

public class ComposableTrustSerializerTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NestedAddressingReplacementIsUsedInsideRequest(bool feb2005)
    {
        var version = feb2005 ? WsTrustConstants.TrustFeb2005 : WsTrustConstants.Trust13;
        var context = new WsSerializationContext(version);
        var serializer = CreateSerializer(new ReplacedAddressingSerializer());
        var xml = $"<t:RequestSecurityToken xmlns:t='{version.Namespace}' xmlns:wsp='{context.SecurityPolicy.Namespace}' xmlns:wsa='{context.Addressing.Namespace}'><t:RequestType>{context.TrustActions.Issue}</t:RequestType><wsp:AppliesTo><wsa:EndpointReference><wsa:Address>https://example.test/</wsa:Address></wsa:EndpointReference></wsp:AppliesTo></t:RequestSecurityToken>";
        using var reader = XmlDictionaryReader.CreateTextReader(Encoding.UTF8.GetBytes(xml), XmlDictionaryReaderQuotas.Max);
        var request = serializer.ReadEntity<WsTrustRequest>(reader, context);
        Assert.IsType<ReplacedEndpointReference>(request.AppliesTo.EndpointReference);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AggregateReadsSingleAndCollectedResponses(bool feb2005)
    {
        var version = feb2005 ? WsTrustConstants.TrustFeb2005 : WsTrustConstants.Trust13;
        var serializer = CreateSerializer();
        using var single = XmlDictionaryReader.CreateTextReader(Encoding.UTF8.GetBytes($"<t:RequestSecurityTokenResponse xmlns:t='{version.Namespace}' Context='urn:request'/>") , XmlDictionaryReaderQuotas.Max);
        var response = serializer.ReadEntity<WsTrustResponse>(single);
        Assert.Single(response.RequestSecurityTokenResponseCollection);

        using var collection = XmlDictionaryReader.CreateTextReader(Encoding.UTF8.GetBytes($"<t:RequestSecurityTokenResponseCollection xmlns:t='{version.Namespace}'><t:RequestSecurityTokenResponse Context='urn:request'/></t:RequestSecurityTokenResponseCollection>"), XmlDictionaryReaderQuotas.Max);
        Assert.Single(serializer.ReadEntity<WsTrustResponse>(collection).RequestSecurityTokenResponseCollection);
    }

    [Theory]
    [InlineData("RenewTarget")]
    [InlineData("CancelTarget")]
    [InlineData("ValidateTarget")]
    public void AggregateTokenTargetRoundTripsItsElementName(string name)
    {
        var context = new WsSerializationContext(WsTrustConstants.Trust13);
        var serializer = CreateSerializer();
        var xml = $"<t:{name} xmlns:t='{context.Trust.Namespace}'><token xmlns='urn:test:token'/></t:{name}>";
        using var reader = XmlDictionaryReader.CreateTextReader(Encoding.UTF8.GetBytes(xml), XmlDictionaryReaderQuotas.Max);
        var target = serializer.ReadEntity<TokenTarget>(reader, context);
        using var output = new MemoryStream();
        using (var writer = XmlDictionaryWriter.CreateTextWriter(output, Encoding.UTF8, false))
            serializer.WriteEntity(writer, target, context);
        using var written = XmlDictionaryReader.CreateTextReader(output.ToArray(), XmlDictionaryReaderQuotas.Max);
        Assert.True(written.IsStartElement(name, context.Trust.Namespace));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NestedFederationAndSecurityReplacementsAreUsed(bool feb2005)
    {
        var version = feb2005 ? WsTrustConstants.TrustFeb2005 : WsTrustConstants.Trust13;
        var context = new WsSerializationContext(version);
        var fed = new ReplacedFederationSerializer();
        var security = new ReplacedSecuritySerializer();
        var trust = new WsTrustSerializer();
        var serializer = new WsSerializer([trust, new WsPolicySerializer(), fed,
            new WsAddressingSerializer(), security, new WsSecurityUtilitySerializer(), new WsSecureConversationSerializer()]);
        var xml = $"<t:RequestSecurityToken xmlns:t='{version.Namespace}' xmlns:auth='{context.Federation.Authorization.Namespace}'><t:RequestType>{context.TrustActions.Issue}</t:RequestType><t:Claims Dialect='urn:claims'><auth:ClaimType Uri='urn:claim'/></t:Claims></t:RequestSecurityToken>";
        using var input = XmlDictionaryReader.CreateTextReader(Encoding.UTF8.GetBytes(xml), XmlDictionaryReaderQuotas.Max);
        Assert.IsType<ReplacedClaimType>(Assert.Single(serializer.ReadEntity<WsTrustRequest>(input, context).Claims.ClaimTypes));

        var responseXml = $"<t:RequestSecurityTokenResponse xmlns:t='{version.Namespace}' xmlns:wsse='{WsSecurityConstants.WsSecurity10.Namespace}'><t:RequestedAttachedReference><wsse:SecurityTokenReference><wsse:KeyIdentifier>key</wsse:KeyIdentifier></wsse:SecurityTokenReference></t:RequestedAttachedReference></t:RequestSecurityTokenResponse>";
        using var responseReader = XmlDictionaryReader.CreateTextReader(Encoding.UTF8.GetBytes(responseXml), XmlDictionaryReaderQuotas.Max);
        Assert.IsType<ReplacedReference>(serializer.ReadEntity<RequestSecurityTokenResponse>(responseReader, context).AttachedReference);

        using var output = new MemoryStream();
        using (var writer = XmlDictionaryWriter.CreateTextWriter(output, Encoding.UTF8, false))
            serializer.WriteEntity(writer, new RequestSecurityTokenResponse { AttachedReference = new ReplacedReference(new KeyIdentifier { Value = "key" }) }, context);
        Assert.True(security.WroteReference);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EnvelopeHooksCanReturnDerivedRequestsAndResponses(bool feb2005)
    {
        var context = new WsSerializationContext(feb2005 ? WsTrustConstants.TrustFeb2005 : WsTrustConstants.Trust13);
        var trust = new ReplacedTrustSerializer();
        var serializer = new WsSerializer([trust, new WsPolicySerializer(), new WsAddressingSerializer(),
            new WsFederationSerializer(), new WsSecuritySerializer(), new WsSecurityUtilitySerializer(), new WsSecureConversationSerializer()]);
        using var requestReader = XmlDictionaryReader.CreateTextReader(Encoding.UTF8.GetBytes($"<t:RequestSecurityToken xmlns:t='{context.Trust.Namespace}'><t:RequestType>{context.TrustActions.Issue}</t:RequestType></t:RequestSecurityToken>"), XmlDictionaryReaderQuotas.Max);
        var request = Assert.IsType<ReplacedRequest>(serializer.ReadEntity<WsTrustRequest>(requestReader, context));
        Assert.True(request.ChildRead);
        using var responseReader = XmlDictionaryReader.CreateTextReader(Encoding.UTF8.GetBytes($"<t:RequestSecurityTokenResponse xmlns:t='{context.Trust.Namespace}'><t:TokenType>urn:token</t:TokenType></t:RequestSecurityTokenResponse>"), XmlDictionaryReaderQuotas.Max);
        var response = Assert.IsType<ReplacedResponse>(serializer.ReadEntity<RequestSecurityTokenResponse>(responseReader, context));
        Assert.True(response.ChildRead);
        using var stream = new MemoryStream();
        using (var writer = XmlDictionaryWriter.CreateTextWriter(stream, Encoding.UTF8, false))
            serializer.WriteEntity(writer, (RequestSecurityTokenResponse)response, context);
        Assert.True(trust.WroteResponse);
    }

    private static WsSerializer CreateSerializer(WsAddressingSerializer addressing = null)
        => new WsSerializer([new WsTrustSerializer(), new WsPolicySerializer(), new WsFederationSerializer(),
            addressing ?? new WsAddressingSerializer(), new WsSecuritySerializer(),
            new WsSecurityUtilitySerializer(), new WsSecureConversationSerializer()]);

    private sealed class ReplacedEndpointReference : EndpointReference { }
    private sealed class ReplacedRequest : WsTrustRequest
    {
        public ReplacedRequest(string type) : base(type) { }
        public bool ChildRead { get; set; }
    }
    private sealed class ReplacedResponse : RequestSecurityTokenResponse { public bool ChildRead { get; set; } }
    private sealed class ReplacedTrustSerializer : WsTrustSerializer
    {
        public bool WroteResponse { get; private set; }
        protected override WsTrustRequest CreateWsTrustRequest(WsSerializationContext context, Microsoft.IdentityModel.Xml.XmlAttributeDescriptor[] attributes)
            => new ReplacedRequest(context.TrustActions.Issue);
        protected override RequestSecurityTokenResponse CreateRequestSecurityTokenResponse(WsSerializationContext context, Microsoft.IdentityModel.Xml.XmlAttributeDescriptor[] attributes)
            => new ReplacedResponse();
        protected override void ReadWsTrustRequestChildNodes(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, WsTrustRequest request)
        {
            ((ReplacedRequest)request).ChildRead = true;
            base.ReadWsTrustRequestChildNodes(reader, serializer, context, request);
        }
        protected override void ReadRequestSecurityTokenResponseChildNodes(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, RequestSecurityTokenResponse response)
        {
            ((ReplacedResponse)response).ChildRead = true;
            base.ReadRequestSecurityTokenResponseChildNodes(reader, serializer, context, response);
        }
        protected override void WriteRequestSecurityTokenResponse(XmlDictionaryWriter writer, RequestSecurityTokenResponse entity, WsSerializer serializer, WsSerializationContext context)
        {
            WroteResponse = true;
            base.WriteRequestSecurityTokenResponse(writer, entity, serializer, context);
        }
    }
    private sealed class ReplacedClaimType : ClaimType { }
    private sealed class ReplacedReference : SecurityTokenReference
    {
        public ReplacedReference() { }
        public ReplacedReference(KeyIdentifier identifier) : base(identifier) { }
    }

    private sealed class ReplacedFederationSerializer : WsFederationSerializer
    {
        protected override ClaimType CreateClaimType(WsSerializationContext context, Microsoft.IdentityModel.Xml.XmlAttributeDescriptor[] attributes)
        {
            var value = base.CreateClaimType(context, attributes);
            return new ReplacedClaimType { Uri = value.Uri, IsOptional = value.IsOptional };
        }
    }

    private sealed class ReplacedSecuritySerializer : WsSecuritySerializer
    {
        public bool WroteReference { get; private set; }
        protected override SecurityTokenReference CreateSecurityTokenReference(WsSerializationContext context, Microsoft.IdentityModel.Xml.XmlAttributeDescriptor[] attributes)
            => new ReplacedReference();
        protected override void WriteSecurityTokenReference(XmlDictionaryWriter writer, SecurityTokenReference entity, WsSerializer serializer, WsSerializationContext context)
        {
            WroteReference = true;
            base.WriteSecurityTokenReference(writer, entity, serializer, context);
        }
    }
    private sealed class ReplacedAddressingSerializer : WsAddressingSerializer
    {
        protected override EndpointReference CreateEndpointReference(WsSerializationContext context, Microsoft.IdentityModel.Xml.XmlAttributeDescriptor[] attributes)
            => new ReplacedEndpointReference();
    }
}
