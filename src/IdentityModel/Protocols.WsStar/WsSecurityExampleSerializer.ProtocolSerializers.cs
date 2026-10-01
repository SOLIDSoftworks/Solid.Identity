using System.Xml;
using Solid.IdentityModel.Protocols.WsSecurity;

namespace Solid.IdentityModel.Protocols.XmlEnc;

// Explicit interface entry points are kept separate from the virtual implementation hooks.
public partial class WsSecurityExampleSerializer :
    IProtocolSerializer<ExampleValueEntity>,
    IProtocolSerializer<ExampleXmlOpenEntity>,
    IProtocolSerializer<ExampleKnownChildEntity>
{
    ExampleValueEntity IProtocolSerializer<ExampleValueEntity>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
        => ReadExampleValueEntity(reader, serializer, CreateContext(reader));

    ExampleValueEntity IProtocolSerializer<ExampleValueEntity>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
        => ReadExampleValueEntity(reader, serializer, context);

    bool IProtocolSerializer<ExampleValueEntity>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out ExampleValueEntity entity)
        => TryReadExampleValueEntity(reader, serializer, CreateContext(reader), out entity);

    bool IProtocolSerializer<ExampleValueEntity>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out ExampleValueEntity entity)
        => TryReadExampleValueEntity(reader, serializer, context, out entity);

    void IProtocolSerializer<ExampleValueEntity>.WriteEntity(XmlDictionaryWriter writer, ExampleValueEntity entity, WsSerializer serializer, WsSerializationContext context)
        => WriteExampleValueEntity(writer, entity, serializer, context);

    ExampleXmlOpenEntity IProtocolSerializer<ExampleXmlOpenEntity>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
        => ReadExampleXmlOpenEntity(reader, serializer, CreateContext(reader));

    ExampleXmlOpenEntity IProtocolSerializer<ExampleXmlOpenEntity>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
        => ReadExampleXmlOpenEntity(reader, serializer, context);

    bool IProtocolSerializer<ExampleXmlOpenEntity>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out ExampleXmlOpenEntity entity)
        => TryReadExampleXmlOpenEntity(reader, serializer, CreateContext(reader), out entity);

    bool IProtocolSerializer<ExampleXmlOpenEntity>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out ExampleXmlOpenEntity entity)
        => TryReadExampleXmlOpenEntity(reader, serializer, context, out entity);

    void IProtocolSerializer<ExampleXmlOpenEntity>.WriteEntity(XmlDictionaryWriter writer, ExampleXmlOpenEntity entity, WsSerializer serializer, WsSerializationContext context)
        => WriteExampleXmlOpenEntity(writer, entity, serializer, context);

    ExampleKnownChildEntity IProtocolSerializer<ExampleKnownChildEntity>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
        => ReadExampleKnownChildEntity(reader, serializer, CreateContext(reader));

    ExampleKnownChildEntity IProtocolSerializer<ExampleKnownChildEntity>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
        => ReadExampleKnownChildEntity(reader, serializer, context);

    bool IProtocolSerializer<ExampleKnownChildEntity>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out ExampleKnownChildEntity entity)
        => TryReadExampleKnownChildEntity(reader, serializer, CreateContext(reader), out entity);

    bool IProtocolSerializer<ExampleKnownChildEntity>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out ExampleKnownChildEntity entity)
        => TryReadExampleKnownChildEntity(reader, serializer, context, out entity);

    void IProtocolSerializer<ExampleKnownChildEntity>.WriteEntity(XmlDictionaryWriter writer, ExampleKnownChildEntity entity, WsSerializer serializer, WsSerializationContext context)
        => WriteExampleKnownChildEntity(writer, entity, serializer, context);
}
