# WS-* protocol libraries

- Keep each protocol's entities and serializers in its own `Protocols.<Protocol>` project. Do not put WS-Addressing, WS-Federation, WS-Policy, WS-Security, WS-SecureConversation, or XML Encryption implementation in `Protocols.WsTrust`.
- Keep shared XML helpers, serializer interfaces, the serialization context, and protocol constants (including element and attribute names) in `Protocols.WsStar`. Constants may live there even when their entities and serializers live in a protocol-specific project.
- Reference the project that owns an entity or serializer when composing protocols. For example, WS-Policy references WS-Addressing for endpoint references; WS-Trust references the protocol projects it consumes. Do not introduce a dependency from a protocol project back to WS-Trust or a cycle through `Protocols.WsStar`.
- Preserve existing public namespaces when moving types unless a deliberate API change is required. Align new types with their protocol namespace; WS-SecureConversation types use `Solid.IdentityModel.Protocols.WsSecureConversation`.
- Implement new XML serialization through `ProtocolSerializer` and `IProtocolSerializer<T>` where applicable. Select the namespace from `WsSerializationContext`, check element names and namespaces when reading, and write namespace-qualified attributes such as `wsu:Id` correctly. Preserve extension XML when the protocol permits open content.
- When integrating with WS-Trust, keep WS-Trust envelope and request/response serialization there; delegate child protocol tokens and elements to their owning serializer. Leave unfamiliar token XML intact when it is not a recognized protocol element.
- Give every protocol project a matching `.tests/IdentityModel.Protocols.<Protocol>.Tests` project. Test each protocol's wire format, supported versions, optional fields, invalid input, and read/write behavior independently. Add WS-Trust integration tests when a protocol element appears inside a trust message.
- Validate with `dotnet build src/Solid.Identity.sln --no-restore` and `dotnet test src/Solid.Identity.sln --no-build --no-restore` across the configured .NET target frameworks. Review the solution and project-reference graph when adding a project.

## WS-* serializer pattern

Read `Protocols.WsStar/WsSecurityExampleSerializer.cs` and its adjacent `WsSecurityExampleSerializer.ProtocolSerializers.cs` before implementing a serializer. They illustrate inner-text values, known children, open content, and the partial-class interface layout. These are non-compiled examples; adapt their placeholder entities and names to each protocol's contracts and constants.

- Derive each protocol serializer from `ProtocolSerializer`, declare it `partial`, and implement `IProtocolSerializer<T>` for every entity it supports. Override `GetProtocolConstants` to return the corresponding constants from `WsSerializationContext`, `CreateContext(string ns)` to resolve supported namespace versions and populate the applicable context constants, and `SupportedEntities` to list **all** entities exposed by the serializer. Use the owning protocol's element and attribute constants from `Protocols.WsStar` in real serializers.
- Put **only** the explicit `IProtocolSerializer<T>` entry points in an adjacent `<SerializerName>.ProtocolSerializers.cs` partial-class file: both `ReadEntity` overloads, both `TryReadEntity` overloads, and `WriteEntity` for each entity. Keep the private asserting read wrappers and the protected virtual parsing, factory, child-reading, and writing methods in the serializer implementation file (or entity-specific implementation files for large serializers). Overloads without a context derive it with `CreateContext(reader)` and delegate to the entity-specific method; context-taking overloads forward the supplied context. Keep element and namespace checks in `TryRead<Entity>`, not in a separate `CanRead` method in the interface implementation. Do not replace the per-entity hooks with generic adapters or mutable per-call serializer/context properties.
- Provide a `protected virtual TryRead<Entity>(reader, serializer, context, out entity)` extension point. Compare both `reader.LocalName` and `reader.NamespaceURI` against the expected element and the namespace from the context **before consuming the reader**; on mismatch, return `Out.False(out entity)`. On a match, call `XmlAttributeDescriptor.ReadAttributes(reader)`, construct the result with `Create<Entity>(context, attributes)`, read its contents, set the out parameter, and return `true`.
- Provide a `protected virtual Create<Entity>(context, XmlAttributeDescriptor[] attributes)` extension point for constructing and populating the entity, including support for derived entity types. Match known attributes by local name **and namespace**, using the namespace appropriate to each attribute (for example, `context.SecurityUtility.Namespace` for `wsu:Id`). Do not treat an attribute in another namespace as the known attribute.
- Provide a private `Read<Entity>(reader, serializer, context)` wrapper for `ReadEntity` that calls `AssertReader(reader, <that entity's element name>, context)` before calling `TryRead<Entity>`. `TryRead<Entity>` is the non-throwing element/namespace probe used when reading children; the asserting wrapper is for a required entity.
- For an element containing only inner text, call `ReadNode(reader, result, ReadValue)` and read its value with the XML reader method appropriate to the value's type. For an element containing children, call `ReadNode(reader, serializer, context, result, Read<Entity>ChildNode)`. Make the child-node method `protected virtual`, try each expected child in turn, and assign recognized children to the entity. Use this serializer's `TryRead<Child>` methods for children it owns; delegate children owned by another protocol serializer to `WsSerializer` where applicable.
- For a closed entity, skip unmatched child elements with `reader.Skip()` and only map attributes defined by its contract. For an `XmlOpenItem`, place attributes not recognized by their local name and namespace into `AdditionalXmlAttributes`, and handle unmatched child elements with `ReadAdditionalXmlElement(reader, entity)` so that extension XML is retained.
- Provide a `protected virtual Write<Entity>(writer, entity, serializer, context)` extension point. Call `WsUtils.ValidateParamsForWriting`, write the start element with the context's prefix and namespace, emit applicable known attributes with their correct namespaces and **values**, write known children using this serializer's `Write<Child>` methods and externally owned children via `serializer.WriteEntity`, then write the end element. Check optional values before writing them. For `XmlOpenItem`, also call `WriteXmlOpenItemAttributes` after known attributes and `WriteXmlOpenItemElements` after known children to preserve extension XML.
- Keep reading and writing symmetric for each supported version and entity shape. Test element/attribute namespaces, inner-text values, known-child handling, unknown-child behavior for closed and open entities, extension XML round trips, and optional fields in the owning protocol's test project.

### Canonical partial-class layout

The following uses WS-Security's `SecurityTokenReference` (a closed entity with a known child) to show the **shape of the contract**, not to replace the existing serializer. Use the appropriate protocol's constants and namespace. The two snippets are parts of the **same class**, in the same namespace; normal C# `using` directives for `System`, `System.Xml`, `Microsoft.IdentityModel.Xml`, and the relevant protocol types are omitted for brevity. Only one entity's implementation is shown; the other names in `SupportedEntities` require their own interfaces and methods. Implement the same five entry points for every other supported entity.

`WsSecuritySerializer.ProtocolSerializers.cs` — explicit interface entry points only:

```csharp
public partial class WsSecuritySerializer : IProtocolSerializer<SecurityTokenReference>
{
    SecurityTokenReference IProtocolSerializer<SecurityTokenReference>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
        => ReadSecurityTokenReference(reader, serializer, CreateContext(reader));

    SecurityTokenReference IProtocolSerializer<SecurityTokenReference>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
        => ReadSecurityTokenReference(reader, serializer, context);

    bool IProtocolSerializer<SecurityTokenReference>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out SecurityTokenReference entity)
        => TryReadSecurityTokenReference(reader, serializer, CreateContext(reader), out entity);

    bool IProtocolSerializer<SecurityTokenReference>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out SecurityTokenReference entity)
        => TryReadSecurityTokenReference(reader, serializer, context, out entity);

    void IProtocolSerializer<SecurityTokenReference>.WriteEntity(XmlDictionaryWriter writer, SecurityTokenReference entity, WsSerializer serializer, WsSerializationContext context)
        => WriteSecurityTokenReference(writer, entity, serializer, context);
}
```

`WsSecuritySerializer.cs` — the serializer declaration, context and supported-entity overrides, and the entity-specific implementation (showing the relevant methods only):

```csharp
public partial class WsSecuritySerializer : ProtocolSerializer
{
    protected override string[] SupportedEntities =>
        [WsSecurityElements.SecurityTokenReference, WsSecurityElements.Security, WsSecurityElements.KeyIdentifier];

    protected override WsProtocolConstants GetProtocolConstants(WsSerializationContext context) => context.Security;

    protected override WsSerializationContext CreateContext(string ns)
    {
        if (!WsSecurityConstants.KnownNamespaces.TryGetValue(ns, out var security))
            throw new System.Xml.XmlException("Unsupported WS-Security namespace: " + ns);
        return new WsSerializationContext { Security = security, SecurityUtility = WsSecurityUtilityConstants.SecurityUtility10 };
    }

    private SecurityTokenReference ReadSecurityTokenReference(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
    {
        AssertReader(reader, WsSecurityElements.SecurityTokenReference, context);
        _ = TryReadSecurityTokenReference(reader, serializer, context, out var entity);
        return entity;
    }

    protected virtual bool TryReadSecurityTokenReference(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out SecurityTokenReference entity)
    {
        if (reader == null) throw new ArgumentNullException(nameof(reader));
        if (context?.Security == null) throw new ArgumentNullException(nameof(context));
        if (reader.LocalName != WsSecurityElements.SecurityTokenReference || reader.NamespaceURI != context.Security.Namespace)
            return Out.False(out entity);

        var attributes = XmlAttributeDescriptor.ReadAttributes(reader);
        var result = CreateSecurityTokenReference(context, attributes);
        ReadNode(reader, serializer, context, result, ReadSecurityTokenReferenceChildNode);
        entity = result;
        return true;
    }

    protected virtual SecurityTokenReference CreateSecurityTokenReference(WsSerializationContext context, XmlAttributeDescriptor[] attributes)
    {
        var result = new SecurityTokenReference();
        foreach (var attribute in attributes)
        {
            // Match BOTH local name and namespace; unqualified attributes use the empty namespace.
            if (attribute.LocalName == WsSecurityUtilityAttributes.Id && attribute.NamespaceUri == context.SecurityUtility.Namespace)
                result.Id = attribute.Value;
            else if (attribute.LocalName == WsSecurityAttributes.TokenType &&
                     (attribute.NamespaceUri == WsSecurityConstants.WsSecurity11.Namespace || attribute.NamespaceUri == string.Empty))
                result.TokenType = attribute.Value;
            else if (attribute.LocalName == WsSecurityAttributes.Usage && attribute.NamespaceUri == string.Empty)
                result.Usage = attribute.Value;
        }
        return result;
    }

    protected virtual void ReadSecurityTokenReferenceChildNode(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, SecurityTokenReference entity)
    {
        if (TryReadKeyIdentifier(reader, serializer, context, out var identifier))
            entity.KeyIdentifier = identifier; // child owned by this serializer
        else
            reader.Skip(); // closed entity; an XmlOpenItem would retain the element instead
    }

    protected virtual void WriteSecurityTokenReference(XmlDictionaryWriter writer, SecurityTokenReference entity, WsSerializer serializer, WsSerializationContext context)
    {
        WsUtils.ValidateParamsForWriting(writer, context, entity, nameof(entity));
        writer.WriteStartElement(context.Security.DefaultPrefix, WsSecurityElements.SecurityTokenReference, context.Security.Namespace);
        if (entity.Id != null)
            writer.WriteAttributeString(context.SecurityUtility.DefaultPrefix, WsSecurityUtilityAttributes.Id, context.SecurityUtility.Namespace, entity.Id);
        if (entity.TokenType != null)
            writer.WriteAttributeString("wsse11", WsSecurityAttributes.TokenType, WsSecurityConstants.WsSecurity11.Namespace, entity.TokenType);
        if (entity.Usage != null)
            writer.WriteAttributeString(WsSecurityAttributes.Usage, entity.Usage);
        if (entity.KeyIdentifier != null)
            WriteKeyIdentifier(writer, entity.KeyIdentifier, serializer, context); // child owned by this serializer
        writer.WriteEndElement();
    }
}
```

For a **text-only** entity, retain the same five interface entry points, asserting read wrapper, `TryRead<Entity>`, `Create<Entity>`, and `Write<Entity>`; in `TryRead<Entity>`, call `ReadNode(reader, result, ReadValue)` and read the text directly. Do not add a child-node hook when there are no child elements. For an **`XmlOpenItem`**, collect unrecognized attributes in `AdditionalXmlAttributes` and unmatched child elements with `ReadAdditionalXmlElement`; write both back with `WriteXmlOpenItemAttributes` and `WriteXmlOpenItemElements`. For a child **owned by another protocol**, call `serializer.TryReadEntity<Child>(reader, context, out var child)` and `serializer.WriteEntity(writer, child, context)` instead of constructing or calling that protocol's serializer directly. Verify derived factories, overridden child readers and writers through `WsSerializer`, including nested WS-Trust messages in each affected version.
