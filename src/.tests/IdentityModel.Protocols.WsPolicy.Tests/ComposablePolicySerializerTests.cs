using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using Microsoft.IdentityModel.Xml;
using Solid.IdentityModel.Protocols.WsAddressing;
using Solid.IdentityModel.Protocols.WsSecurity;
using Xunit;

namespace Solid.IdentityModel.Protocols.WsPolicy.Tests;

public class ComposablePolicySerializerTests
{
    [Theory]
    [InlineData("http://schemas.xmlsoap.org/ws/2004/09/policy")]
    [InlineData("http://www.w3.org/ns/ws-policy")]
    public void AggregateUsesDerivedPolicyHooksAndReplacedAddressingSerializer(string policyNamespace)
    {
        var policy = new ExtendedPolicySerializer();
        var addressing = new ExtendedAddressingSerializer();
        var serializer = new WsSerializer([policy, addressing]);
        var context = new WsSerializationContext
        {
            SecurityPolicy = WsSecurityPolicyConstants.KnownNamespaces[policyNamespace],
            Addressing = WsAddressingConstants.Addressing10
        };
        var xml = $"<wsp:AppliesTo xmlns:wsp='{policyNamespace}' xmlns:wsa='{context.Addressing.Namespace}'><wsa:EndpointReference><wsa:Address>https://example.test/</wsa:Address></wsa:EndpointReference></wsp:AppliesTo>";

        using var input = Reader(xml);
        var appliesTo = Assert.IsType<DerivedAppliesTo>(serializer.ReadEntity<AppliesTo>(input, context));
        Assert.True(appliesTo.ChildHookCalled);
        Assert.Equal("https://example.test/", appliesTo.EndpointReference.Uri);
        Assert.True(addressing.ReaderCalled);

        using var output = new MemoryStream();
        using (var writer = XmlDictionaryWriter.CreateTextWriter(output, Encoding.UTF8, false))
            serializer.WriteEntity(writer, (AppliesTo)appliesTo, context);
        Assert.True(policy.AppliesToWriterCalled);
        Assert.True(addressing.WriterCalled);
        output.Position = 0;
        var document = XDocument.Load(output);
        Assert.Equal(policyNamespace, document.Root!.Name.NamespaceName);
        Assert.Equal(context.Addressing.Namespace, document.Root.Elements().Single().Name.NamespaceName);
    }

    [Theory]
    [InlineData("http://schemas.xmlsoap.org/ws/2004/09/policy")]
    [InlineData("http://www.w3.org/ns/ws-policy")]
    public void PolicyReferenceUsesQualifiedAttributesAndDerivedHooks(string ns)
    {
        var policy = new ExtendedPolicySerializer();
        var serializer = new WsSerializer([policy]);
        var context = new WsSerializationContext { SecurityPolicy = WsSecurityPolicyConstants.KnownNamespaces[ns] };
        using var input = Reader($"<wsp:PolicyReference xmlns:wsp='{ns}' xmlns:x='urn:other' URI='urn:original' Digest='abc' DigestAlgorithm='urn:hash' x:URI='urn:wrong'/>");
        var reference = Assert.IsType<DerivedPolicyReference>(serializer.ReadEntity<PolicyReference>(input, context));
        Assert.Equal("urn:original", reference.Uri);
        Assert.Equal("abc", reference.Digest);
        Assert.Equal("urn:hash", reference.DigestAlgorithm);

        using var output = new MemoryStream();
        using (var writer = XmlDictionaryWriter.CreateTextWriter(output, Encoding.UTF8, false))
            serializer.WriteEntity(writer, (PolicyReference)reference, context);
        Assert.True(policy.PolicyReferenceWriterCalled);
        output.Position = 0;
        var element = XDocument.Load(output).Root!;
        Assert.Equal(ns, element.Name.NamespaceName);
        Assert.Equal("urn:original", element.Attribute("URI")?.Value);
        Assert.Null(element.Attribute(XName.Get("URI", "urn:other")));
    }

    [Theory]
    [InlineData("http://schemas.xmlsoap.org/ws/2004/09/policy")]
    [InlineData("http://www.w3.org/ns/ws-policy")]
    public void AggregateReadsWithoutContextAndRejectsMismatchedElementWithoutConsumingIt(string ns)
    {
        var serializer = new WsSerializer([new WsPolicySerializer(), new WsAddressingSerializer()]);
        using var input = Reader($"<wsp:PolicyReference xmlns:wsp='{ns}' URI='urn:policy'/>");
        Assert.Equal("urn:policy", serializer.ReadEntity<PolicyReference>(input).Uri);

        using var mismatch = Reader($"<wsp:AppliesTo xmlns:wsp='{ns}'/>");
        mismatch.MoveToContent();
        var context = new WsSerializationContext { SecurityPolicy = WsSecurityPolicyConstants.KnownNamespaces[ns] };
        Assert.False(serializer.TryReadEntity<PolicyReference>(mismatch, context, out _));
        Assert.Equal("AppliesTo", mismatch.LocalName);
    }

    [Fact]
    public void EmptyAndUnknownAppliesToChildrenAreHandled()
    {
        var context = new WsSerializationContext { SecurityPolicy = WsSecurityPolicyConstants.SecurityPolicy15, Addressing = WsAddressingConstants.Addressing10 };
        var serializer = new WsSerializer([new WsPolicySerializer(), new WsAddressingSerializer()]);
        using var empty = Reader($"<wsp:AppliesTo xmlns:wsp='{context.SecurityPolicy.Namespace}'/>");
        Assert.Null(serializer.ReadEntity<AppliesTo>(empty, context).EndpointReference);
        using var unknown = Reader($"<wsp:AppliesTo xmlns:wsp='{context.SecurityPolicy.Namespace}' xmlns:x='urn:ext'><x:Extra/><wsa:EndpointReference xmlns:wsa='{context.Addressing.Namespace}'><wsa:Address>https://example.test/</wsa:Address></wsa:EndpointReference></wsp:AppliesTo>");
        Assert.Equal("https://example.test/", serializer.ReadEntity<AppliesTo>(unknown, context).EndpointReference.Uri);

        using var inferred = Reader($"<wsp:AppliesTo xmlns:wsp='{context.SecurityPolicy.Namespace}' xmlns:x='urn:ext' xmlns:wsa='{context.Addressing.Namespace}'><x:Extra/><wsa:EndpointReference><wsa:Address>https://example.test/</wsa:Address></wsa:EndpointReference></wsp:AppliesTo>");
        Assert.Equal("https://example.test/", serializer.ReadEntity<AppliesTo>(inferred).EndpointReference.Uri);
    }

    private static XmlDictionaryReader Reader(string xml)
        => XmlDictionaryReader.CreateTextReader(Encoding.UTF8.GetBytes(xml), XmlDictionaryReaderQuotas.Max);

    private sealed class DerivedAppliesTo : AppliesTo { public bool ChildHookCalled { get; set; } }
    private sealed class DerivedPolicyReference : PolicyReference { }

    private sealed class ExtendedPolicySerializer : WsPolicySerializer
    {
        public bool AppliesToWriterCalled { get; private set; }
        public bool PolicyReferenceWriterCalled { get; private set; }

        protected override AppliesTo CreateAppliesTo(WsSerializationContext context, XmlAttributeDescriptor[] attributes)
            => new DerivedAppliesTo();

        protected override PolicyReference CreatePolicyReference(WsSerializationContext context, XmlAttributeDescriptor[] attributes)
        {
            var result = base.CreatePolicyReference(context, attributes);
            return new DerivedPolicyReference { Uri = result.Uri, Digest = result.Digest, DigestAlgorithm = result.DigestAlgorithm };
        }

        protected override void ReadAppliesToChildNode(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, AppliesTo appliesTo)
        {
            ((DerivedAppliesTo)appliesTo).ChildHookCalled = true;
            base.ReadAppliesToChildNode(reader, serializer, context, appliesTo);
        }

        protected override void WriteAppliesTo(XmlDictionaryWriter writer, AppliesTo entity, WsSerializer serializer, WsSerializationContext context)
        {
            AppliesToWriterCalled = true;
            base.WriteAppliesTo(writer, entity, serializer, context);
        }

        protected override void WritePolicyReference(XmlDictionaryWriter writer, PolicyReference entity, WsSerializer serializer, WsSerializationContext context)
        {
            PolicyReferenceWriterCalled = true;
            base.WritePolicyReference(writer, entity, serializer, context);
        }
    }

    private sealed class ExtendedAddressingSerializer : WsAddressingSerializer
    {
        public bool ReaderCalled { get; private set; }
        public bool WriterCalled { get; private set; }

        protected override bool TryReadEndpointReference(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out EndpointReference entity)
        {
            ReaderCalled = true;
            return base.TryReadEndpointReference(reader, serializer, context, out entity);
        }

        protected override void WriteEndpointReference(XmlDictionaryWriter writer, EndpointReference entity, WsSerializer serializer, WsSerializationContext context)
        {
            WriterCalled = true;
            base.WriteEndpointReference(writer, entity, serializer, context);
        }
    }
}
