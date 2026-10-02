using System.IO;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using Microsoft.IdentityModel.Xml;
using Solid.IdentityModel.Protocols.WsFed;
using Solid.IdentityModel.Protocols.WsFederation;
using Xunit;

namespace Solid.IdentityModel.Protocols.WsFederation.Tests;

public class ComposableFederationSerializerTests
{
    private static readonly WsSerializationContext Context = new() { Federation = WsFederationConstants.Federation12 };

    [Fact]
    public void AggregateUsesFactoriesChildHooksAndWriters()
    {
        var federation = new ExtendedFederationSerializer();
        var serializer = new WsSerializer([federation]);
        var ns = Context.Federation.Authorization.Namespace;
        using var reader = Reader($"<auth:AdditionalContext xmlns:auth='{ns}'><auth:ContextItem Name='urn:context' Scope='urn:scope'><auth:Value>data</auth:Value></auth:ContextItem><auth:Extra/></auth:AdditionalContext>");

        var additional = Assert.IsType<DerivedAdditionalContext>(serializer.ReadEntity<AdditionalContext>(reader, Context));
        Assert.True(additional.ChildRead);
        var item = Assert.IsType<DerivedContextItem>(Assert.Single(additional.Items));
        Assert.True(item.ChildRead);
        Assert.Equal("urn:context", item.Name);
        Assert.Equal("urn:scope", item.Scope);
        Assert.Equal("data", item.Value);

        using var stream = new MemoryStream();
        using (var writer = XmlDictionaryWriter.CreateTextWriter(stream, Encoding.UTF8, false))
            serializer.WriteEntity(writer, (AdditionalContext)additional, Context);
        Assert.True(federation.AdditionalContextWritten);
        Assert.True(federation.ContextItemWritten);
        stream.Position = 0;
        var output = XDocument.Load(stream);
        Assert.Equal(ns, output.Root!.Name.NamespaceName);
        Assert.Equal("data", output.Root.Element(XName.Get("ContextItem", ns))?.Element(XName.Get("Value", ns))?.Value);
    }

    [Fact]
    public void AggregateReadsWritesClaimAndStandaloneContextItem()
    {
        var federation = new ExtendedFederationSerializer();
        var serializer = new WsSerializer([federation]);
        var ns = Context.Federation.Authorization.Namespace;

        using var claimReader = Reader($"<auth:ClaimType xmlns:auth='{ns}' Uri='urn:claim' Optional='true'><auth:Value>claim-value</auth:Value><auth:Extra/></auth:ClaimType>");
        var claim = Assert.IsType<DerivedClaimType>(serializer.ReadEntity<ClaimType>(claimReader));
        Assert.True(claim.ChildRead);
        Assert.True(claim.IsOptional);
        Assert.Equal("claim-value", claim.Value);
        using var claimStream = new MemoryStream();
        using (var writer = XmlDictionaryWriter.CreateTextWriter(claimStream, Encoding.UTF8, false))
            serializer.WriteEntity(writer, (ClaimType)claim, Context);
        Assert.True(federation.ClaimTypeWritten);
        claimStream.Position = 0;
        Assert.Equal("urn:claim", XDocument.Load(claimStream).Root?.Attribute("Uri")?.Value);

        using var itemReader = Reader($"<auth:ContextItem xmlns:auth='{ns}' Name='urn:item'><auth:Value>item-value</auth:Value></auth:ContextItem>");
        Assert.Equal("item-value", serializer.ReadEntity<ContextItem>(itemReader, Context).Value);
    }

    [Fact]
    public void TryReadWithContextDoesNotConsumeAnotherElementOrNamespace()
    {
        var serializer = new WsSerializer([new WsFederationSerializer()]);
        var ns = Context.Federation.Authorization.Namespace;
        using var wrongElement = Reader($"<auth:ContextItem xmlns:auth='{ns}' Name='urn:item'/>");
        wrongElement.MoveToContent();
        Assert.False(serializer.TryReadEntity<ClaimType>(wrongElement, Context, out _));
        Assert.Equal("ContextItem", wrongElement.LocalName);
        using var wrongNamespace = Reader("<x:ClaimType xmlns:x='urn:other' Uri='urn:claim'/>");
        wrongNamespace.MoveToContent();
        Assert.False(serializer.TryReadEntity<ClaimType>(wrongNamespace, Context, out _));
        Assert.Equal("ClaimType", wrongNamespace.LocalName);
    }

    [Fact]
    public void QualifiedAttributesDoNotMatchUnqualifiedContract()
    {
        var serializer = new WsSerializer([new WsFederationSerializer()]);
        var ns = Context.Federation.Authorization.Namespace;
        using var reader = Reader($"<auth:ClaimType xmlns:auth='{ns}' xmlns:x='urn:other' x:Uri='urn:wrong' Uri='urn:right' x:Optional='true'/>");
        var claim = serializer.ReadEntity<ClaimType>(reader, Context);
        Assert.Equal("urn:right", claim.Uri);
        Assert.Null(claim.IsOptional);
    }

    private static XmlDictionaryReader Reader(string xml)
        => XmlDictionaryReader.CreateTextReader(Encoding.UTF8.GetBytes(xml), XmlDictionaryReaderQuotas.Max);

    private sealed class DerivedAdditionalContext : AdditionalContext { public bool ChildRead { get; set; } }
    private sealed class DerivedContextItem : ContextItem { public bool ChildRead { get; set; } }
    private sealed class DerivedClaimType : ClaimType { public bool ChildRead { get; set; } }

    private sealed class ExtendedFederationSerializer : WsFederationSerializer
    {
        public bool AdditionalContextWritten { get; private set; }
        public bool ContextItemWritten { get; private set; }
        public bool ClaimTypeWritten { get; private set; }

        protected override AdditionalContext CreateAdditionalContext(WsSerializationContext context, XmlAttributeDescriptor[] attributes)
            => new DerivedAdditionalContext();

        protected override ContextItem CreateContextItem(WsSerializationContext context, XmlAttributeDescriptor[] attributes)
        {
            var item = base.CreateContextItem(context, attributes);
            var derived = new DerivedContextItem { Name = item.Name };
            if (item.Scope != null) derived.Scope = item.Scope;
            return derived;
        }

        protected override ClaimType CreateClaimType(WsSerializationContext context, XmlAttributeDescriptor[] attributes)
        {
            var claim = base.CreateClaimType(context, attributes);
            return new DerivedClaimType { Uri = claim.Uri, IsOptional = claim.IsOptional };
        }

        protected override void ReadAdditionalContextChildNode(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, AdditionalContext entity)
        {
            ((DerivedAdditionalContext)entity).ChildRead = true;
            base.ReadAdditionalContextChildNode(reader, serializer, context, entity);
        }

        protected override void ReadContextItemChildNode(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, ContextItem entity)
        {
            ((DerivedContextItem)entity).ChildRead = true;
            base.ReadContextItemChildNode(reader, serializer, context, entity);
        }

        protected override void ReadClaimTypeChildNode(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, ClaimType entity)
        {
            ((DerivedClaimType)entity).ChildRead = true;
            base.ReadClaimTypeChildNode(reader, serializer, context, entity);
        }

        protected override void WriteAdditionalContext(XmlDictionaryWriter writer, AdditionalContext entity, WsSerializer serializer, WsSerializationContext context)
        {
            AdditionalContextWritten = true;
            base.WriteAdditionalContext(writer, entity, serializer, context);
        }

        protected override void WriteContextItem(XmlDictionaryWriter writer, ContextItem entity, WsSerializer serializer, WsSerializationContext context)
        {
            ContextItemWritten = true;
            base.WriteContextItem(writer, entity, serializer, context);
        }

        protected override void WriteClaimType(XmlDictionaryWriter writer, ClaimType entity, WsSerializer serializer, WsSerializationContext context)
        {
            ClaimTypeWritten = true;
            base.WriteClaimType(writer, entity, serializer, context);
        }
    }
}
