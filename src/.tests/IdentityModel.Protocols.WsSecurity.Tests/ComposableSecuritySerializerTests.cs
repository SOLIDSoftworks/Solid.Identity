using System;
using System.IO;
using System.Text;
using System.Xml;
using Microsoft.IdentityModel.Xml;
using Xunit;

namespace Solid.IdentityModel.Protocols.WsSecurity.Tests;

public class ComposableSecuritySerializerTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AggregateUsesDerivedModelsAndNestedUtilityHooks(bool security11)
    {
        var security = new CustomSecuritySerializer();
        var utility = new CustomUtilitySerializer();
        var aggregate = new WsSerializer([security, utility]);
        var context = new WsSerializationContext
        {
            Security = security11 ? WsSecurityConstants.WsSecurity11 : WsSecurityConstants.WsSecurity10,
            SecurityUtility = WsSecurityUtilityConstants.SecurityUtility10
        };
        var xml = $"<wsse:Security xmlns:wsse='{context.Security.Namespace}' xmlns:wsu='{context.SecurityUtility.Namespace}' xmlns:x='urn:ext' x:flag='yes'><wsu:Timestamp wsu:Id='stamp'><wsu:Created>2024-01-01T00:00:00Z</wsu:Created><wsu:Expires>2024-01-01T01:00:00Z</wsu:Expires></wsu:Timestamp><x:Extra/></wsse:Security>";
        using var reader = Reader(xml);

        var header = Assert.IsType<DerivedSecurityHeader>(aggregate.ReadEntity<SecurityHeader>(reader, context));
        Assert.True(security.TryReadHeaderCalled);
        Assert.True(utility.TryReadTimestampCalled);
        Assert.True(header.ChildHookCalled);
        Assert.Equal("yes", Assert.Single(header.AdditionalXmlAttributes).Value);
        Assert.Single(header.AdditionalXmlElements);
        var timestamp = Assert.IsType<DerivedTimestamp>(header.Timestamp);
        Assert.True(timestamp.ChildHookCalled);
        Assert.Equal("stamp", timestamp.Id);
        Assert.Equal(new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc), timestamp.Created);

        using var stream = new MemoryStream();
        using (var writer = XmlDictionaryWriter.CreateTextWriter(stream, Encoding.UTF8, false))
            aggregate.WriteEntity(writer, (SecurityHeader)header, context);
        Assert.True(security.HeaderWriterCalled);
        Assert.True(utility.TimestampWriterCalled);
        stream.Position = 0;
        using var roundTrip = XmlDictionaryReader.CreateTextReader(stream, XmlDictionaryReaderQuotas.Max);
        Assert.Equal(timestamp.Id, aggregate.ReadEntity<SecurityHeader>(roundTrip, context).Timestamp.Id);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AggregateUsesReferenceAndValueHooks(bool security11)
    {
        var security = new CustomSecuritySerializer();
        var aggregate = new WsSerializer([security]);
        var context = new WsSerializationContext
        {
            Security = security11 ? WsSecurityConstants.WsSecurity11 : WsSecurityConstants.WsSecurity10,
            SecurityUtility = WsSecurityUtilityConstants.SecurityUtility10
        };
        var xml = $"<wsse:SecurityTokenReference xmlns:wsse='{context.Security.Namespace}' xmlns:wsu='{context.SecurityUtility.Namespace}' wsu:Id='ref'><wsse:KeyIdentifier wsu:Id='key' ValueType='urn:type'>value</wsse:KeyIdentifier></wsse:SecurityTokenReference>";
        using var reader = Reader(xml);

        var reference = Assert.IsType<DerivedSecurityTokenReference>(aggregate.ReadEntity<SecurityTokenReference>(reader, context));
        Assert.True(security.TryReadReferenceCalled);
        Assert.True(security.TryReadIdentifierCalled);
        Assert.True(reference.ChildHookCalled);
        Assert.Equal("ref", reference.Id);
        var identifier = Assert.IsType<DerivedKeyIdentifier>(reference.KeyIdentifier);
        Assert.Equal("key", identifier.Id);
        Assert.Equal("value", identifier.Value);

        using var stream = new MemoryStream();
        using (var writer = XmlDictionaryWriter.CreateTextWriter(stream, Encoding.UTF8, false))
            aggregate.WriteEntity(writer, (SecurityTokenReference)reference, context);
        Assert.True(security.ReferenceWriterCalled);
        Assert.True(security.IdentifierWriterCalled);
    }

    [Fact]
    public void ContextFreeInterfaceTryReadDelegatesToVirtualHook()
    {
        var security = new CustomSecuritySerializer();
        var aggregate = new WsSerializer([security]);
        using var reader = Reader($"<wsse:KeyIdentifier xmlns:wsse='{WsSecurityConstants.WsSecurity10.Namespace}'>value</wsse:KeyIdentifier>");
        Assert.True(((IProtocolSerializer<KeyIdentifier>)security).TryReadEntity(reader, aggregate, out var identifier));
        Assert.True(security.TryReadIdentifierCalled);
        Assert.Equal("value", identifier.Value);

        var utility = new CustomUtilitySerializer();
        aggregate = new WsSerializer([utility]);
        using var timestampReader = Reader($"<wsu:Timestamp xmlns:wsu='{WsSecurityUtilityConstants.SecurityUtility10.Namespace}'/>");
        Assert.True(((IProtocolSerializer<Timestamp>)utility).TryReadEntity(timestampReader, aggregate, out _));
        Assert.True(utility.TryReadTimestampCalled);
    }

    private static XmlDictionaryReader Reader(string xml)
        => XmlDictionaryReader.CreateTextReader(Encoding.UTF8.GetBytes(xml), XmlDictionaryReaderQuotas.Max);

    private sealed class DerivedSecurityHeader : SecurityHeader { public bool ChildHookCalled { get; set; } }
    private sealed class DerivedSecurityTokenReference : SecurityTokenReference { public bool ChildHookCalled { get; set; } }
    private sealed class DerivedKeyIdentifier : KeyIdentifier { }
    private sealed class DerivedTimestamp : Timestamp { public bool ChildHookCalled { get; set; } }

    private sealed class CustomSecuritySerializer : WsSecuritySerializer
    {
        public bool TryReadReferenceCalled { get; private set; }
        public bool TryReadHeaderCalled { get; private set; }
        public bool TryReadIdentifierCalled { get; private set; }
        public bool HeaderWriterCalled { get; private set; }
        public bool ReferenceWriterCalled { get; private set; }
        public bool IdentifierWriterCalled { get; private set; }

        protected override bool TryReadSecurityTokenReference(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out SecurityTokenReference reference)
        {
            TryReadReferenceCalled = true;
            return base.TryReadSecurityTokenReference(reader, serializer, context, out reference);
        }

        protected override bool TryReadSecurityHeader(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out SecurityHeader header)
        {
            TryReadHeaderCalled = true;
            return base.TryReadSecurityHeader(reader, serializer, context, out header);
        }

        protected override bool TryReadKeyIdentifier(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out KeyIdentifier identifier)
        {
            TryReadIdentifierCalled = true;
            return base.TryReadKeyIdentifier(reader, serializer, context, out identifier);
        }

        protected override SecurityHeader CreateSecurityHeader(WsSerializationContext context, XmlAttributeDescriptor[] attributes)
        {
            var header = new DerivedSecurityHeader();
            foreach (var attribute in attributes) header.AdditionalXmlAttributes.Add(attribute);
            return header;
        }

        protected override SecurityTokenReference CreateSecurityTokenReference(WsSerializationContext context, XmlAttributeDescriptor[] attributes)
        {
            var original = base.CreateSecurityTokenReference(context, attributes);
            return new DerivedSecurityTokenReference { Id = original.Id, TokenType = original.TokenType, Usage = original.Usage };
        }

        protected override KeyIdentifier CreateKeyIdentifier(WsSerializationContext context, XmlAttributeDescriptor[] attributes)
        {
            var original = base.CreateKeyIdentifier(context, attributes);
            return new DerivedKeyIdentifier { Id = original.Id, ValueType = original.ValueType, EncodingType = original.EncodingType };
        }

        protected override void ReadSecurityHeaderChildNode(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, SecurityHeader header)
        {
            ((DerivedSecurityHeader)header).ChildHookCalled = true;
            base.ReadSecurityHeaderChildNode(reader, serializer, context, header);
        }

        protected override void ReadSecurityTokenReferenceChildNode(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, SecurityTokenReference reference)
        {
            ((DerivedSecurityTokenReference)reference).ChildHookCalled = true;
            base.ReadSecurityTokenReferenceChildNode(reader, serializer, context, reference);
        }

        protected override void WriteSecurityHeader(XmlDictionaryWriter writer, SecurityHeader entity, WsSerializer serializer, WsSerializationContext context)
        {
            HeaderWriterCalled = true;
            base.WriteSecurityHeader(writer, entity, serializer, context);
        }

        protected override void WriteSecurityTokenReference(XmlDictionaryWriter writer, SecurityTokenReference entity, WsSerializer serializer, WsSerializationContext context)
        {
            ReferenceWriterCalled = true;
            base.WriteSecurityTokenReference(writer, entity, serializer, context);
        }

        protected override void WriteKeyIdentifier(XmlDictionaryWriter writer, KeyIdentifier entity, WsSerializer serializer, WsSerializationContext context)
        {
            IdentifierWriterCalled = true;
            base.WriteKeyIdentifier(writer, entity, serializer, context);
        }
    }

    private sealed class CustomUtilitySerializer : WsSecurityUtilitySerializer
    {
        public bool TryReadTimestampCalled { get; private set; }
        public bool TimestampWriterCalled { get; private set; }

        protected override bool TryReadTimestamp(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out Timestamp timestamp)
        {
            TryReadTimestampCalled = true;
            return base.TryReadTimestamp(reader, serializer, context, out timestamp);
        }

        protected override Timestamp CreateTimestamp(WsSerializationContext context, XmlAttributeDescriptor[] attributes)
            => new DerivedTimestamp { Id = base.CreateTimestamp(context, attributes).Id };

        protected override void ReadTimestampChildNode(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, Timestamp timestamp)
        {
            ((DerivedTimestamp)timestamp).ChildHookCalled = true;
            base.ReadTimestampChildNode(reader, serializer, context, timestamp);
        }

        protected override void WriteTimestamp(XmlDictionaryWriter writer, Timestamp entity, WsSerializer serializer, WsSerializationContext context)
        {
            TimestampWriterCalled = true;
            base.WriteTimestamp(writer, entity, serializer, context);
        }
    }
}
