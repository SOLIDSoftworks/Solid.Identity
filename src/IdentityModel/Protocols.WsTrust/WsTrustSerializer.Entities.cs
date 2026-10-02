using System;
using System.Xml;
using Microsoft.IdentityModel.Logging;
using Microsoft.IdentityModel.Xml;
using Solid.IdentityModel.Protocols.WsFed;
using Solid.IdentityModel.Protocols.WsFederation;
using Solid.IdentityModel.Protocols.WsPolicy;
using Solid.IdentityModel.Protocols.WsSecurity;
using Solid.IdentityModel.Protocols.WsSecureConversation;

namespace Solid.IdentityModel.Protocols.WsTrust;

public partial class WsTrustSerializer
{
    private static SecurityTokenReference ReadReference(XmlDictionaryReader reader, string elementName, WsSerializer serializer, WsSerializationContext context)
    {
        WsUtils.CheckReaderOnEntry(reader, elementName, context);
        if (reader.IsEmptyElement) throw XmlUtil.LogReadException(elementName + " requires a reference.");
        reader.ReadStartElement();
        var reference = RequireSerializer(serializer).ReadEntity<SecurityTokenReference>(reader, ReferenceContext(context));
        reader.ReadEndElement();
        return reference;
    }

    protected virtual SecurityTokenReference ReadRequestedAttachedReference(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
        => ReadReference(reader, WsTrustElements.RequestedAttachedReference, serializer, context);

    protected virtual SecurityTokenReference ReadRequestedUnattachedReference(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
        => ReadReference(reader, WsTrustElements.RequestedUnattachedReference, serializer, context);

    protected virtual void WriteRequestedAttachedReference(XmlDictionaryWriter writer, SecurityTokenReference reference, WsSerializer serializer, WsSerializationContext context)
        => WriteRequestedReference(writer, reference, WsTrustElements.RequestedAttachedReference, serializer, context);

    protected virtual void WriteRequestedUnattachedReference(XmlDictionaryWriter writer, SecurityTokenReference reference, WsSerializer serializer, WsSerializationContext context)
        => WriteRequestedReference(writer, reference, WsTrustElements.RequestedUnattachedReference, serializer, context);

    private static void WriteRequestedReference(XmlDictionaryWriter writer, SecurityTokenReference reference, string element, WsSerializer serializer, WsSerializationContext context)
    {
        WsUtils.ValidateParamsForWriting(writer, context, reference, nameof(reference));
        writer.WriteStartElement(context.Trust.DefaultPrefix, element, context.Trust.Namespace);
        RequireSerializer(serializer).WriteEntity(writer, reference, ReferenceContext(context));
        writer.WriteEndElement();
    }

    private WsTrustRequest ReadWsTrustRequest(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
    {
        AssertReader(reader, WsTrustElements.RequestSecurityToken, context);
        _ = TryReadWsTrustRequest(reader, serializer, context, out var entity);
        return entity;
    }

    protected virtual bool TryReadWsTrustRequest(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out WsTrustRequest entity)
    {
        if (reader == null) throw LogHelper.LogArgumentNullException(nameof(reader));
        if (context?.Trust == null) throw LogHelper.LogArgumentNullException(nameof(context));
        if (reader.LocalName != WsTrustElements.RequestSecurityToken || reader.NamespaceURI != context.Trust.Namespace)
            return Out.False(out entity);

        try
        {
            var result = CreateWsTrustRequest(context, XmlAttributeDescriptor.ReadAttributes(reader));
            var empty = reader.IsEmptyElement;
            reader.ReadStartElement();
            if (!empty)
            {
                while (reader.IsStartElement())
                    ReadWsTrustRequestChildNodes(reader, serializer, context, result);
                reader.ReadEndElement();
            }
            entity = result;
            return true;
        }
        catch (System.Xml.XmlException ex)
        {
            throw XmlUtil.LogReadException(LogMessages.IDX15017, ex, WsTrustElements.RequestSecurityToken, ex);
        }
    }

    protected virtual WsTrustRequest CreateWsTrustRequest(WsSerializationContext context, XmlAttributeDescriptor[] attributes)
    {
        var request = new WsTrustRequest(context.TrustActions.Issue);
        foreach (var attribute in attributes)
        {
            if (attribute.LocalName == WsTrustAttributes.Context && attribute.NamespaceUri == string.Empty && !string.IsNullOrEmpty(attribute.Value))
                request.Context = attribute.Value;
            else
                request.AdditionalXmlAttributes.Add(attribute);
        }
        return request;
    }

    protected virtual WsTrustRequest CreateSecondaryParameters(WsSerializationContext context, WsTrustRequest parent)
        => new(parent.RequestType);

    protected virtual void ReadSecondaryParametersChildNode(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, WsTrustRequest secondary)
        => ReadRequestChildNode(reader, secondary, serializer, context, true);

    protected virtual void ReadSecondaryParametersChildNodes(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, WsTrustRequest secondary)
        => ReadSecondaryParametersChildNode(reader, serializer, context, secondary);

    protected virtual void ReadWsTrustRequestChildNodes(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, WsTrustRequest request)
        => ReadRequestChildNode(reader, request, serializer, context);

    protected virtual void ReadExternalRequestChildNode(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, WsTrustRequest request)
    {
        if (reader.LocalName == WsSecurityPolicyElements.AppliesTo && WsSecurityPolicyConstants.KnownNamespaces.ContainsKey(reader.NamespaceURI))
            request.AppliesTo = RequireSerializer(serializer).ReadEntity<AppliesTo>(reader, PolicyContext(context, reader.NamespaceURI));
        else if (reader.LocalName == WsSecurityPolicyElements.PolicyReference && WsSecurityPolicyConstants.KnownNamespaces.ContainsKey(reader.NamespaceURI))
            request.PolicyReference = RequireSerializer(serializer).ReadEntity<PolicyReference>(reader, PolicyContext(context, reader.NamespaceURI));
        else if (reader.LocalName == WsFedElements.AdditionalContext && reader.NamespaceURI == context.Federation.Authorization.Namespace)
            request.AdditionalContext = RequireSerializer(serializer).ReadEntity<AdditionalContext>(reader, context);
        else
            ReadAdditionalXmlElement(reader, request);
    }

    protected virtual void WriteWsTrustRequest(XmlDictionaryWriter writer, WsTrustRequest entity, WsSerializer serializer, WsSerializationContext context)
        => WriteRequestContents(writer, entity, serializer, context, false);

    protected virtual void WriteRequestExternalChildren(XmlDictionaryWriter writer, WsTrustRequest request, WsSerializer serializer, WsSerializationContext context)
    {
        if (request.AppliesTo != null) RequireSerializer(serializer).WriteEntity(writer, request.AppliesTo, context);
        if (request.AdditionalContext != null) RequireSerializer(serializer).WriteEntity(writer, request.AdditionalContext, context);
    }

    protected virtual void WritePolicyReferenceChild(XmlDictionaryWriter writer, WsTrustRequest request, WsSerializer serializer, WsSerializationContext context)
    {
        if (request.PolicyReference != null) RequireSerializer(serializer).WriteEntity(writer, request.PolicyReference, context);
    }

    private RequestSecurityTokenResponse ReadRequestSecurityTokenResponse(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
    {
        AssertReader(reader, WsTrustElements.RequestSecurityTokenResponse, context);
        _ = TryReadRequestSecurityTokenResponse(reader, serializer, context, out var entity);
        return entity;
    }

    protected virtual bool TryReadRequestSecurityTokenResponse(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out RequestSecurityTokenResponse entity)
    {
        if (reader == null) throw LogHelper.LogArgumentNullException(nameof(reader));
        if (context?.Trust == null) throw LogHelper.LogArgumentNullException(nameof(context));
        if (reader.LocalName != WsTrustElements.RequestSecurityTokenResponse || reader.NamespaceURI != context.Trust.Namespace)
            return Out.False(out entity);

        var result = CreateRequestSecurityTokenResponse(context, XmlAttributeDescriptor.ReadAttributes(reader));
        ReadNode(reader, serializer, context, result, ReadRequestSecurityTokenResponseChildNodes);
        entity = result;
        return true;
    }

    protected virtual RequestSecurityTokenResponse CreateRequestSecurityTokenResponse(WsSerializationContext context, XmlAttributeDescriptor[] attributes)
    {
        var response = new RequestSecurityTokenResponse();
        foreach (var attribute in attributes)
        {
            if (attribute.LocalName == WsTrustAttributes.Context && attribute.NamespaceUri == string.Empty && !string.IsNullOrEmpty(attribute.Value))
                response.Context = attribute.Value;
            else
                response.AdditionalXmlAttributes.Add(attribute);
        }
        return response;
    }

    protected virtual void ReadRequestSecurityTokenResponseChildNodes(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, RequestSecurityTokenResponse response)
        => ReadResponseChildNode(reader, response, serializer, context);

    protected virtual void ReadExternalResponseChildNode(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, RequestSecurityTokenResponse response)
    {
        if (reader.LocalName == WsSecurityPolicyElements.AppliesTo && WsSecurityPolicyConstants.KnownNamespaces.ContainsKey(reader.NamespaceURI))
            response.AppliesTo = RequireSerializer(serializer).ReadEntity<AppliesTo>(reader, PolicyContext(context, reader.NamespaceURI));
        else
            response.AdditionalXmlElements.Add(CreateXmlElement(reader));
    }

    protected virtual void WriteRequestSecurityTokenResponse(XmlDictionaryWriter writer, RequestSecurityTokenResponse entity, WsSerializer serializer, WsSerializationContext context)
        => WriteResponseContents(writer, entity, serializer, context);

    protected virtual void WriteResponseExternalChildren(XmlDictionaryWriter writer, RequestSecurityTokenResponse response, WsSerializer serializer, WsSerializationContext context)
    {
        if (response.AppliesTo != null) RequireSerializer(serializer).WriteEntity(writer, response.AppliesTo, context);
    }

    private WsTrustResponse ReadWsTrustResponse(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
    {
        if (reader == null) throw LogHelper.LogArgumentNullException(nameof(reader));
        if (context?.Trust == null) throw LogHelper.LogArgumentNullException(nameof(context));
        reader.MoveToContent();
        if (reader.LocalName != WsTrustElements.RequestSecurityTokenResponseCollection && reader.LocalName != WsTrustElements.RequestSecurityTokenResponse)
            AssertReader(reader, WsTrustElements.RequestSecurityTokenResponseCollection, context);
        else
            AssertReader(reader, reader.LocalName, context);
        _ = TryReadWsTrustResponse(reader, serializer, context, out var entity);
        return entity;
    }

    protected virtual bool TryReadWsTrustResponse(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out WsTrustResponse entity)
    {
        if (reader == null) throw LogHelper.LogArgumentNullException(nameof(reader));
        if (context?.Trust == null) throw LogHelper.LogArgumentNullException(nameof(context));
        if (reader.NamespaceURI != context.Trust.Namespace ||
            (reader.LocalName != WsTrustElements.RequestSecurityTokenResponseCollection && reader.LocalName != WsTrustElements.RequestSecurityTokenResponse))
            return Out.False(out entity);

        var result = CreateWsTrustResponse(context, XmlAttributeDescriptor.ReadAttributes(reader));
        if (reader.LocalName == WsTrustElements.RequestSecurityTokenResponse)
            result.RequestSecurityTokenResponseCollection.Add(ReadRequestSecurityTokenResponse(reader, serializer, context));
        else
            ReadNode(reader, serializer, context, result, ReadWsTrustResponseChildNodes);
        entity = result;
        return true;
    }

    protected virtual WsTrustResponse CreateWsTrustResponse(WsSerializationContext context, XmlAttributeDescriptor[] attributes) => new();

    protected virtual void ReadWsTrustResponseChildNode(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, WsTrustResponse response)
    {
        if (TryReadRequestSecurityTokenResponse(reader, serializer, context, out var child))
            response.RequestSecurityTokenResponseCollection.Add(child);
        else
            throw XmlUtil.LogReadException("Unexpected element in response collection: " + reader.LocalName);
    }

    protected virtual void ReadWsTrustResponseChildNodes(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, WsTrustResponse response)
        => ReadWsTrustResponseChildNode(reader, serializer, context, response);

    protected virtual void WriteWsTrustResponse(XmlDictionaryWriter writer, WsTrustResponse entity, WsSerializer serializer, WsSerializationContext context)
    {
        WsUtils.ValidateParamsForWriting(writer, context, entity, nameof(entity));
        writer.WriteStartElement(context.Trust.DefaultPrefix, WsTrustElements.RequestSecurityTokenResponseCollection, context.Trust.Namespace);
        foreach (var response in entity.RequestSecurityTokenResponseCollection)
            WriteRequestSecurityTokenResponse(writer, response, serializer, context);
        writer.WriteEndElement();
    }

    private Claims ReadClaims(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
    {
        AssertReader(reader, WsTrustElements.Claims, context);
        _ = TryReadClaims(reader, serializer, context, out var entity);
        return entity;
    }

    protected virtual bool TryReadClaims(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out Claims entity)
    {
        if (reader == null) throw LogHelper.LogArgumentNullException(nameof(reader));
        if (context?.Trust == null) throw LogHelper.LogArgumentNullException(nameof(context));
        if (reader.LocalName != WsTrustElements.Claims || reader.NamespaceURI != context.Trust.Namespace)
            return Out.False(out entity);
        var result = CreateClaims(context, XmlAttributeDescriptor.ReadAttributes(reader));
        ReadNode(reader, serializer, context, result, ReadClaimsChildNode);
        entity = result;
        return true;
    }

    protected virtual Claims CreateClaims(WsSerializationContext context, XmlAttributeDescriptor[] attributes)
    {
        string dialect = null;
        foreach (var attribute in attributes)
            if (attribute.LocalName == WsTrustAttributes.Dialect && attribute.NamespaceUri == string.Empty)
                dialect = attribute.Value;
        return new Claims { Dialect = dialect };
    }

    protected virtual void ReadClaimsChildNode(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, Claims claims)
    {
        if (reader.LocalName == WsFedElements.ClaimType && reader.NamespaceURI == context.Federation.Authorization.Namespace &&
            serializer.TryReadEntity<ClaimType>(reader, context, out var claim))
            claims.ClaimTypes.Add(claim);
        else
            reader.Skip();
    }

    protected virtual void WriteClaims(XmlDictionaryWriter writer, Claims entity, WsSerializer serializer, WsSerializationContext context)
    {
        WsUtils.ValidateParamsForWriting(writer, context, entity, nameof(entity));
        writer.WriteStartElement(context.Trust.DefaultPrefix, WsTrustElements.Claims, context.Trust.Namespace);
        if (!string.IsNullOrEmpty(entity.Dialect)) writer.WriteAttributeString(WsTrustAttributes.Dialect, entity.Dialect);
        foreach (var claim in entity.ClaimTypes)
            serializer.WriteEntity(writer, claim, context);
        writer.WriteEndElement();
    }

    private RequestedProofToken ReadRequestedProofToken(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
    {
        AssertReader(reader, WsTrustElements.RequestedProofToken, context);
        var token = CreateRequestedProofToken(context, XmlAttributeDescriptor.ReadAttributes(reader));
        ReadNode(reader, serializer, context, token, ReadRequestedProofTokenChildNode);
        return token;
    }

    protected virtual RequestedProofToken CreateRequestedProofToken(WsSerializationContext context, XmlAttributeDescriptor[] attributes)
        => new RequestedProofToken();

    protected virtual void ReadRequestedProofTokenChildNode(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, RequestedProofToken token)
    {
        if (reader.IsStartElement(WsTrustElements.BinarySecret, context.Trust.Namespace))
            token.BinarySecret = ReadBinarySecret(reader, serializer, context);
        else if (reader.IsStartElement(WsTrustElements.ComputedKey, context.Trust.Namespace))
            token.ComputedKeyAlgorithm = WsUtils.ReadStringElement(reader);
        else
            reader.Skip();
    }

    protected virtual void WriteTokenTarget(XmlDictionaryWriter writer, TokenTarget target, string elementName, WsSerializer serializer, WsSerializationContext context)
    {
        WsUtils.ValidateParamsForWriting(writer, context, target, nameof(target));
        writer.WriteStartElement(context.Trust.DefaultPrefix, elementName, context.Trust.Namespace);
        if (target.Reference != null) RequireSerializer(serializer).WriteEntity(writer, target.Reference, ReferenceContext(context));
        else if (target.TokenElement != null) target.TokenElement.WriteTo(writer);
        else throw XmlUtil.LogWriteException("Target requires a token or reference.");
        writer.WriteEndElement();
    }

    protected virtual void WriteUseKey(XmlDictionaryWriter writer, UseKey useKey, WsSerializer serializer, WsSerializationContext context)
    {
        WsUtils.ValidateParamsForWriting(writer, context, useKey, nameof(useKey));
        writer.WriteStartElement(context.Trust.DefaultPrefix, WsTrustElements.UseKey, context.Trust.Namespace);
        if (!string.IsNullOrEmpty(useKey.SignatureId)) writer.WriteAttributeString(WsTrustAttributes.Sig, useKey.SignatureId);
        if (useKey.SecurityTokenElement?.SecurityTokenReference != null)
            RequireSerializer(serializer).WriteEntity(writer, useKey.SecurityTokenElement.SecurityTokenReference, ReferenceContext(context));
        writer.WriteEndElement();
    }

    private RequestedSecurityToken ReadRequestedSecurityToken(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
    {
        AssertReader(reader, WsTrustElements.RequestedSecurityToken, context);
        _ = TryReadRequestedSecurityToken(reader, serializer, context, out var entity);
        return entity;
    }

    protected virtual bool TryReadRequestedSecurityToken(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out RequestedSecurityToken entity)
    {
        if (reader == null) throw LogHelper.LogArgumentNullException(nameof(reader));
        if (context?.Trust == null) throw LogHelper.LogArgumentNullException(nameof(context));
        if (reader.LocalName != WsTrustElements.RequestedSecurityToken || reader.NamespaceURI != context.Trust.Namespace)
            return Out.False(out entity);
        var result = CreateRequestedSecurityToken(context, XmlAttributeDescriptor.ReadAttributes(reader));
        if (reader.IsEmptyElement) throw XmlUtil.LogReadException("RequestedSecurityToken requires a token.");
        ReadNode(reader, serializer, context, result, ReadRequestedSecurityTokenChildNode);
        entity = result;
        return true;
    }

    protected virtual RequestedSecurityToken CreateRequestedSecurityToken(WsSerializationContext context, XmlAttributeDescriptor[] attributes) => new();

    protected virtual void ReadRequestedSecurityTokenChildNode(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, RequestedSecurityToken token)
    {
        if (reader.LocalName == WsSecureConversationElements.SecurityContextToken && reader.NamespaceURI == context.SecureConversation.Namespace &&
            serializer.TryReadEntity<SecurityContextToken>(reader, context, out var securityContext))
            token.SecurityContextToken = securityContext;
        else
            token.TokenElement = CreateXmlElement(reader);
    }

    protected virtual void WriteRequestedSecurityToken(XmlDictionaryWriter writer, RequestedSecurityToken entity, WsSerializer serializer, WsSerializationContext context)
    {
        WsUtils.ValidateParamsForWriting(writer, context, entity, nameof(entity));
        writer.WriteStartElement(context.Trust.DefaultPrefix, WsTrustElements.RequestedSecurityToken, context.Trust.Namespace);
        if (entity.TokenElement != null) entity.TokenElement.WriteTo(writer);
        else if (entity.SecurityContextToken != null) RequireSerializer(serializer).WriteEntity(writer, entity.SecurityContextToken, context);
        else if (entity.SecurityToken != null) WriteOnBehalfOfToken(writer, entity.SecurityToken);
        writer.WriteEndElement();
    }

    private BinarySecret ReadBinarySecret(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
    {
        AssertReader(reader, WsTrustElements.BinarySecret, context);
        _ = TryReadBinarySecret(reader, serializer, context, out var entity);
        return entity;
    }

    protected virtual bool TryReadBinarySecret(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out BinarySecret entity)
    {
        if (reader == null) throw LogHelper.LogArgumentNullException(nameof(reader));
        if (context?.Trust == null) throw LogHelper.LogArgumentNullException(nameof(context));
        if (reader.LocalName != WsTrustElements.BinarySecret || reader.NamespaceURI != context.Trust.Namespace)
            return Out.False(out entity);
        try
        {
            var result = CreateBinarySecret(context, XmlAttributeDescriptor.ReadAttributes(reader));
            if (reader.IsEmptyElement)
                reader.ReadStartElement();
            else
            {
                reader.ReadStartElement();
                result.Data = reader.ReadContentAsBase64();
                reader.ReadEndElement();
            }
            entity = result;
            return true;
        }
        catch (Exception ex)
        {
            if (ex is XmlReadException) throw;
            throw XmlUtil.LogReadException(LogMessages.IDX15017, ex, WsTrustElements.BinarySecret, ex);
        }
    }

    protected virtual BinarySecret CreateBinarySecret(WsSerializationContext context, XmlAttributeDescriptor[] attributes)
    {
        var secret = new BinarySecret();
        foreach (var attribute in attributes)
            if (attribute.LocalName == WsTrustAttributes.Type &&
                (attribute.NamespaceUri == string.Empty || attribute.NamespaceUri == context.Trust.Namespace) &&
                !string.IsNullOrEmpty(attribute.Value)) secret.Type = attribute.Value;
        return secret;
    }

    protected virtual void WriteBinarySecret(XmlDictionaryWriter writer, BinarySecret entity, WsSerializer serializer, WsSerializationContext context)
        => WriteBinarySecret(writer, context, entity);

    private BinaryExchange ReadBinaryExchange(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
    {
        AssertReader(reader, WsTrustElements.BinaryExchange, context);
        _ = TryReadBinaryExchange(reader, serializer, context, out var entity);
        return entity;
    }

    protected virtual bool TryReadBinaryExchange(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out BinaryExchange entity)
    {
        if (reader == null) throw LogHelper.LogArgumentNullException(nameof(reader));
        if (context?.Trust == null) throw LogHelper.LogArgumentNullException(nameof(context));
        if (reader.LocalName != WsTrustElements.BinaryExchange || reader.NamespaceURI != context.Trust.Namespace)
            return Out.False(out entity);
        var attributes = XmlAttributeDescriptor.ReadAttributes(reader);
        var result = CreateBinaryExchange(context, attributes);
        ReadBinaryExchangeValue(reader, result, context);
        entity = result;
        return true;
    }

    protected virtual BinaryExchange CreateBinaryExchange(WsSerializationContext context, XmlAttributeDescriptor[] attributes)
    {
        var exchange = new BinaryExchange();
        foreach (var attribute in attributes)
        {
            if (attribute.NamespaceUri != string.Empty && attribute.NamespaceUri != context.Trust.Namespace) continue;
            if (attribute.LocalName == WsTrustAttributes.EncodingType && !string.IsNullOrEmpty(attribute.Value)) exchange.EncodingType = attribute.Value;
            else if (attribute.LocalName == WsTrustAttributes.ValueType && !string.IsNullOrEmpty(attribute.Value)) exchange.ValueType = attribute.Value;
        }
        return exchange;
    }

    private static void ReadBinaryExchangeValue(XmlDictionaryReader reader, BinaryExchange exchange, WsSerializationContext context)
    {
        try
        {
            if (reader.IsEmptyElement || string.IsNullOrEmpty(exchange.ValueType) || string.IsNullOrEmpty(exchange.EncodingType))
                throw XmlUtil.LogReadException("BinaryExchange requires ValueType, EncodingType, and data.");
            if (exchange.EncodingType != context.Security.EncodingTypes.HexBinary && exchange.EncodingType != context.Security.EncodingTypes.Base64)
                throw XmlUtil.LogReadException("Unsupported BinaryExchange encoding: " + exchange.EncodingType);

            reader.ReadStartElement();
            var buffer = new byte[MaxBinaryExchangeBytes + 1];
            var count = 0;
            int read;
            do
            {
                read = exchange.EncodingType == context.Security.EncodingTypes.HexBinary
                    ? reader.ReadContentAsBinHex(buffer, count, buffer.Length - count)
                    : reader.ReadContentAsBase64(buffer, count, buffer.Length - count);
                count += read;
                if (count > MaxBinaryExchangeBytes)
                    throw XmlUtil.LogReadException("BinaryExchange exceeds the 4096-byte limit.");
            } while (read != 0);
            if (count == 0) throw XmlUtil.LogReadException("BinaryExchange requires data.");
            exchange.Data = buffer.AsSpan(0, count).ToArray();
            reader.ReadEndElement();
        }
        catch (Exception ex)
        {
            if (ex is XmlReadException) throw;
            throw XmlUtil.LogReadException(LogMessages.IDX15017, ex, WsTrustElements.BinaryExchange, ex);
        }
    }

    protected virtual void WriteBinaryExchange(XmlDictionaryWriter writer, BinaryExchange entity, WsSerializer serializer, WsSerializationContext context)
        => WriteBinaryExchange(writer, context, entity);

    private Entropy ReadEntropy(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
    {
        AssertReader(reader, WsTrustElements.Entropy, context);
        _ = TryReadEntropy(reader, serializer, context, out var entity);
        return entity;
    }

    protected virtual bool TryReadEntropy(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out Entropy entity)
    {
        if (reader == null) throw LogHelper.LogArgumentNullException(nameof(reader));
        if (context?.Trust == null) throw LogHelper.LogArgumentNullException(nameof(context));
        if (reader.LocalName != WsTrustElements.Entropy || reader.NamespaceURI != context.Trust.Namespace)
            return Out.False(out entity);
        var result = CreateEntropy(context, XmlAttributeDescriptor.ReadAttributes(reader));
        ReadNode(reader, serializer, context, result, ReadEntropyChildNode);
        entity = result;
        return true;
    }

    protected virtual Entropy CreateEntropy(WsSerializationContext context, XmlAttributeDescriptor[] attributes)
        => new Entropy();

    protected virtual void ReadEntropyChildNode(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, Entropy entity)
    {
        if (TryReadBinarySecret(reader, serializer, context, out var secret)) entity.BinarySecret = secret;
        else reader.Skip();
    }

    protected virtual void WriteEntropy(XmlDictionaryWriter writer, Entropy entity, WsSerializer serializer, WsSerializationContext context)
    {
        WsUtils.ValidateParamsForWriting(writer, context, entity, nameof(entity));
        writer.WriteStartElement(context.Trust.DefaultPrefix, WsTrustElements.Entropy, context.Trust.Namespace);
        if (entity.BinarySecret != null) WriteBinarySecret(writer, entity.BinarySecret, serializer, context);
        writer.WriteEndElement();
    }

    private Lifetime ReadLifetime(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
    {
        AssertReader(reader, WsTrustElements.Lifetime, context);
        _ = TryReadLifetime(reader, serializer, context, out var entity);
        return entity;
    }

    protected virtual bool TryReadLifetime(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out Lifetime entity)
    {
        if (reader == null) throw LogHelper.LogArgumentNullException(nameof(reader));
        if (context?.Trust == null) throw LogHelper.LogArgumentNullException(nameof(context));
        if (reader.LocalName != WsTrustElements.Lifetime || reader.NamespaceURI != context.Trust.Namespace)
            return Out.False(out entity);
        try
        {
            var result = CreateLifetime(context, XmlAttributeDescriptor.ReadAttributes(reader));
            ReadNode(reader, serializer, context, result, ReadLifetimeChildNode);
            entity = result;
            return true;
        }
        catch (Exception ex)
        {
            if (ex is XmlReadException) throw;
            throw XmlUtil.LogReadException(LogMessages.IDX15017, ex, WsTrustElements.Lifetime, ex);
        }
    }

    protected virtual Lifetime CreateLifetime(WsSerializationContext context, XmlAttributeDescriptor[] attributes)
        => new Lifetime(null, null);

    protected virtual void ReadLifetimeChildNode(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, Lifetime entity)
    {
        if (reader.IsStartElement(WsSecurityUtilityElements.Created, context.SecurityUtility.Namespace))
            entity.Created = XmlConvert.ToDateTime(reader.ReadElementContentAsString(), XmlDateTimeSerializationMode.Utc);
        else if (reader.IsStartElement(WsSecurityUtilityElements.Expires, context.SecurityUtility.Namespace))
            entity.Expires = XmlConvert.ToDateTime(reader.ReadElementContentAsString(), XmlDateTimeSerializationMode.Utc);
        else reader.Skip();
    }

    protected virtual void WriteLifetime(XmlDictionaryWriter writer, Lifetime entity, WsSerializer serializer, WsSerializationContext context)
    {
        WsUtils.ValidateParamsForWriting(writer, context, entity, nameof(entity));
        writer.WriteStartElement(context.Trust.DefaultPrefix, WsTrustElements.Lifetime, context.Trust.Namespace);
        var utility = context.SecurityUtility;
        if (entity.Created.HasValue)
            writer.WriteElementString(utility.DefaultPrefix, WsSecurityUtilityElements.Created, utility.Namespace,
                XmlConvert.ToString(entity.Created.Value.ToUniversalTime(), GeneratedDateTimeFormat));
        if (entity.Expires.HasValue)
            writer.WriteElementString(utility.DefaultPrefix, WsSecurityUtilityElements.Expires, utility.Namespace,
                XmlConvert.ToString(entity.Expires.Value.ToUniversalTime(), GeneratedDateTimeFormat));
        writer.WriteEndElement();
    }

    protected virtual bool TryReadRequestedProofToken(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out RequestedProofToken entity)
    {
        if (reader == null) throw LogHelper.LogArgumentNullException(nameof(reader));
        if (context?.Trust == null) throw LogHelper.LogArgumentNullException(nameof(context));
        if (reader.LocalName != WsTrustElements.RequestedProofToken || reader.NamespaceURI != context.Trust.Namespace)
            return Out.False(out entity);
        entity = ReadRequestedProofToken(reader, serializer, context);
        return true;
    }

    protected virtual void WriteRequestedProofToken(XmlDictionaryWriter writer, RequestedProofToken entity, WsSerializer serializer, WsSerializationContext context)
    {
        WsUtils.ValidateParamsForWriting(writer, context, entity, nameof(entity));
        writer.WriteStartElement(context.Trust.DefaultPrefix, WsTrustElements.RequestedProofToken, context.Trust.Namespace);
        if (entity.BinarySecret != null) WriteBinarySecret(writer, entity.BinarySecret, serializer, context);
        if (!string.IsNullOrEmpty(entity.ComputedKeyAlgorithm))
            writer.WriteElementString(context.Trust.DefaultPrefix, WsTrustElements.ComputedKey, context.Trust.Namespace, entity.ComputedKeyAlgorithm);
        writer.WriteEndElement();
    }

    private UseKey ReadUseKey(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
    {
        AssertReader(reader, WsTrustElements.UseKey, context);
        _ = TryReadUseKey(reader, serializer, context, out var entity);
        return entity;
    }

    protected virtual bool TryReadUseKey(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out UseKey entity)
    {
        if (reader == null) throw LogHelper.LogArgumentNullException(nameof(reader));
        if (context?.Trust == null) throw LogHelper.LogArgumentNullException(nameof(context));
        if (reader.LocalName != WsTrustElements.UseKey || reader.NamespaceURI != context.Trust.Namespace)
            return Out.False(out entity);
        var attributes = XmlAttributeDescriptor.ReadAttributes(reader);
        var result = CreateUseKey(context, attributes);
        ReadNode(reader, serializer, context, result, ReadUseKeyChildNodes);
        entity = result;
        return true;
    }

    protected virtual UseKey CreateUseKey(WsSerializationContext context, XmlAttributeDescriptor[] attributes)
    {
        var useKey = new UseKey();
        foreach (var attribute in attributes)
            if (attribute.LocalName == WsTrustAttributes.Sig && attribute.NamespaceUri == string.Empty && !string.IsNullOrEmpty(attribute.Value))
                useKey.SignatureId = attribute.Value;
        return useKey;
    }

    protected virtual void ReadUseKeyChildNode(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, UseKey useKey)
    {
        if (reader.LocalName == WsSecurityElements.SecurityTokenReference && reader.NamespaceURI == WsSecurityConstants.WsSecurity10.Namespace &&
            serializer.TryReadEntity<SecurityTokenReference>(reader, ReferenceContext(context), out var reference))
            useKey.SecurityTokenElement = new SecurityTokenElement(reference);
        else reader.Skip();
    }

    protected virtual void ReadUseKeyChildNodes(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, UseKey useKey)
        => ReadUseKeyChildNode(reader, serializer, context, useKey);

    private SecurityTokenElement ReadSecurityTokenElement(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
    {
        AssertReader(reader, WsTrustElements.OnBehalfOf, context);
        _ = TryReadSecurityTokenElement(reader, serializer, context, out var entity);
        return entity;
    }

    protected virtual bool TryReadSecurityTokenElement(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out SecurityTokenElement entity)
    {
        if (reader == null) throw LogHelper.LogArgumentNullException(nameof(reader));
        if (context?.Trust == null) throw LogHelper.LogArgumentNullException(nameof(context));
        if (reader.LocalName != WsTrustElements.OnBehalfOf || reader.NamespaceURI != context.Trust.Namespace)
            return Out.False(out entity);
        var attributes = XmlAttributeDescriptor.ReadAttributes(reader);
        var empty = reader.IsEmptyElement;
        reader.ReadStartElement();
        if (empty) throw XmlUtil.LogReadException("OnBehalfOf requires a token or reference.");
        entity = CreateSecurityTokenElement(reader, serializer, context, attributes);
        reader.ReadEndElement();
        return true;
    }

    protected virtual SecurityTokenElement CreateSecurityTokenElement(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, XmlAttributeDescriptor[] attributes)
    {
        if (reader.IsStartElement(WsSecurityElements.SecurityTokenReference, WsSecurityConstants.WsSecurity10.Namespace))
            return new SecurityTokenElement(serializer.ReadEntity<SecurityTokenReference>(reader, ReferenceContext(context)));
        foreach (var handler in SecurityTokenHandlers)
            if (handler.CanReadToken(reader)) return new SecurityTokenElement(handler.ReadToken(reader));
        throw XmlUtil.LogReadException(LogMessages.IDX15101, reader.ReadOuterXml());
    }

    protected virtual void WriteSecurityTokenElement(XmlDictionaryWriter writer, SecurityTokenElement entity, WsSerializer serializer, WsSerializationContext context)
    {
        WsUtils.ValidateParamsForWriting(writer, context, entity, nameof(entity));
        writer.WriteStartElement(context.Trust.DefaultPrefix, WsTrustElements.OnBehalfOf, context.Trust.Namespace);
        if (entity.SecurityTokenReference != null)
            RequireSerializer(serializer).WriteEntity(writer, entity.SecurityTokenReference, ReferenceContext(context));
        else if (entity.SecurityToken != null)
            WriteOnBehalfOfToken(writer, entity.SecurityToken);
        writer.WriteEndElement();
    }

    protected virtual void WriteProofEncryption(XmlDictionaryWriter writer, SecurityTokenElement entity, WsSerializer serializer, WsSerializationContext context)
    {
        WsUtils.ValidateParamsForWriting(writer, context, entity, nameof(entity));
        writer.WriteStartElement(context.Trust.DefaultPrefix, WsTrustElements.ProofEncryption, context.Trust.Namespace);
        // The existing writer did not serialize the proof encryption key.
        writer.WriteEndElement();
    }

    private TokenTarget ReadTokenTarget(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
    {
        if (reader == null) throw LogHelper.LogArgumentNullException(nameof(reader));
        reader.MoveToContent();
        if (reader.LocalName != WsTrustElements.RenewTarget && reader.LocalName != WsTrustElements.CancelTarget && reader.LocalName != WsTrustElements.ValidateTarget)
            AssertReader(reader, WsTrustElements.ValidateTarget, context);
        else AssertReader(reader, reader.LocalName, context);
        _ = TryReadTokenTarget(reader, serializer, context, out var entity);
        return entity;
    }

    protected virtual bool TryReadTokenTarget(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out TokenTarget entity)
    {
        if (reader == null) throw LogHelper.LogArgumentNullException(nameof(reader));
        if (context?.Trust == null) throw LogHelper.LogArgumentNullException(nameof(context));
        if (reader.NamespaceURI != context.Trust.Namespace ||
            (reader.LocalName != WsTrustElements.RenewTarget && reader.LocalName != WsTrustElements.CancelTarget && reader.LocalName != WsTrustElements.ValidateTarget))
            return Out.False(out entity);
        var name = reader.LocalName;
        var result = CreateTokenTarget(context, XmlAttributeDescriptor.ReadAttributes(reader));
        result.ElementName = name;
        if (reader.IsEmptyElement) throw XmlUtil.LogReadException(name + " requires a token or reference.");
        reader.ReadStartElement();
        if (!reader.IsStartElement()) throw XmlUtil.LogReadException(name + " requires a token or reference.");
        ReadTokenTargetChildNode(reader, serializer, context, result);
        reader.MoveToContent();
        if (reader.NodeType != XmlNodeType.EndElement || reader.LocalName != name || reader.NamespaceURI != context.Trust.Namespace)
            throw XmlUtil.LogReadException(name + " requires exactly one token or reference.");
        reader.ReadEndElement();
        entity = result;
        return true;
    }

    protected virtual TokenTarget CreateTokenTarget(WsSerializationContext context, XmlAttributeDescriptor[] attributes)
        => new TokenTarget();

    protected virtual void ReadTokenTargetChildNode(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, TokenTarget target)
    {
        if (reader.IsStartElement(WsSecurityElements.SecurityTokenReference, WsSecurityConstants.WsSecurity10.Namespace))
            target.Reference = RequireSerializer(serializer).ReadEntity<SecurityTokenReference>(reader, ReferenceContext(context));
        else if (reader.NamespaceURI == context.Trust.Namespace)
            throw XmlUtil.LogReadException("Unexpected WS-Trust element in token target.");
        else target.TokenElement = CreateXmlElement(reader);
    }

    protected virtual void WriteTokenTarget(XmlDictionaryWriter writer, TokenTarget entity, WsSerializer serializer, WsSerializationContext context)
        => WriteTokenTarget(writer, entity, entity.ElementName, serializer, context);

    private Authenticator ReadAuthenticator(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
    {
        AssertReader(reader, WsTrustElements.Authenticator, context);
        _ = TryReadAuthenticator(reader, serializer, context, out var entity);
        return entity;
    }

    protected virtual bool TryReadAuthenticator(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out Authenticator entity)
    {
        if (reader == null) throw LogHelper.LogArgumentNullException(nameof(reader));
        if (context?.Trust == null) throw LogHelper.LogArgumentNullException(nameof(context));
        if (reader.LocalName != WsTrustElements.Authenticator || reader.NamespaceURI != context.Trust.Namespace)
            return Out.False(out entity);
        var result = CreateAuthenticator(context, XmlAttributeDescriptor.ReadAttributes(reader));
        ReadNode(reader, serializer, context, result, ReadAuthenticatorChildNodes);
        entity = result;
        return true;
    }

    protected virtual Authenticator CreateAuthenticator(WsSerializationContext context, XmlAttributeDescriptor[] attributes)
        => new Authenticator();

    protected virtual void ReadAuthenticatorChildNode(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, Authenticator entity)
    {
        if (reader.IsStartElement(WsTrustElements.CombinedHash, context.Trust.Namespace))
            entity.CombinedHash = new CombinedHash { Value = reader.ReadElementContentAsString() };
        else reader.Skip();
    }

    protected virtual void ReadAuthenticatorChildNodes(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, Authenticator entity)
        => ReadAuthenticatorChildNode(reader, serializer, context, entity);

    protected virtual void WriteAuthenticator(XmlDictionaryWriter writer, Authenticator entity, WsSerializer serializer, WsSerializationContext context)
    {
        WsUtils.ValidateParamsForWriting(writer, context, entity, nameof(entity));
        writer.WriteStartElement(context.Trust.DefaultPrefix, WsTrustElements.Authenticator, context.Trust.Namespace);
        if (entity.CombinedHash != null)
            writer.WriteElementString(context.Trust.DefaultPrefix, WsTrustElements.CombinedHash, context.Trust.Namespace, entity.CombinedHash.Value);
        writer.WriteEndElement();
    }

    private TrustStatus ReadTrustStatus(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
    {
        AssertReader(reader, WsTrustElements.Status, context);
        _ = TryReadTrustStatus(reader, serializer, context, out var entity);
        return entity;
    }

    protected virtual bool TryReadTrustStatus(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out TrustStatus entity)
    {
        if (reader == null) throw LogHelper.LogArgumentNullException(nameof(reader));
        if (context?.Trust == null) throw LogHelper.LogArgumentNullException(nameof(context));
        if (reader.LocalName != WsTrustElements.Status || reader.NamespaceURI != context.Trust.Namespace)
            return Out.False(out entity);
        if (reader.IsEmptyElement) throw XmlUtil.LogReadException("Status requires Code.");
        reader.ReadStartElement();
        if (!reader.IsStartElement(WsTrustElements.Code, context.Trust.Namespace)) throw XmlUtil.LogReadException("Status requires Code.");
        var code = reader.ReadElementContentAsString();
        string reason = null;
        if (reader.IsStartElement(WsTrustElements.Reason, context.Trust.Namespace)) reason = reader.ReadElementContentAsString();
        reader.ReadEndElement();
        entity = CreateTrustStatus(context, XmlAttributeDescriptor.EmptyArray, code, reason);
        return true;
    }

    protected virtual TrustStatus CreateTrustStatus(WsSerializationContext context, XmlAttributeDescriptor[] attributes, string code, string reason)
        => new TrustStatus(code, reason);

    protected virtual void WriteTrustStatus(XmlDictionaryWriter writer, TrustStatus entity, WsSerializer serializer, WsSerializationContext context)
    {
        WsUtils.ValidateParamsForWriting(writer, context, entity, nameof(entity));
        writer.WriteStartElement(context.Trust.DefaultPrefix, WsTrustElements.Status, context.Trust.Namespace);
        writer.WriteElementString(context.Trust.DefaultPrefix, WsTrustElements.Code, context.Trust.Namespace, entity.Code);
        if (entity.Reason != null)
            writer.WriteElementString(context.Trust.DefaultPrefix, WsTrustElements.Reason, context.Trust.Namespace, entity.Reason);
        writer.WriteEndElement();
    }

    private Renewing ReadRenewing(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
    {
        AssertReader(reader, WsTrustElements.Renewing, context);
        _ = TryReadRenewing(reader, serializer, context, out var entity);
        return entity;
    }

    protected virtual bool TryReadRenewing(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out Renewing entity)
    {
        if (reader == null) throw LogHelper.LogArgumentNullException(nameof(reader));
        if (context?.Trust == null) throw LogHelper.LogArgumentNullException(nameof(context));
        if (reader.LocalName != WsTrustElements.Renewing || reader.NamespaceURI != context.Trust.Namespace)
            return Out.False(out entity);
        var result = CreateRenewing(context, XmlAttributeDescriptor.ReadAttributes(reader));
        if (reader.ReadElementContentAsString().Length != 0) throw XmlUtil.LogReadException("Renewing must be empty.");
        entity = result;
        return true;
    }

    protected virtual Renewing CreateRenewing(WsSerializationContext context, XmlAttributeDescriptor[] attributes)
    {
        var result = new Renewing();
        foreach (var attribute in attributes)
        {
            if (attribute.NamespaceUri != string.Empty) continue;
            if (attribute.LocalName == "Allow") result.Allow = XmlConvert.ToBoolean(attribute.Value);
            else if (attribute.LocalName == "OK") result.RenewAfterExpiration = XmlConvert.ToBoolean(attribute.Value);
        }
        return result;
    }

    protected virtual void WriteRenewing(XmlDictionaryWriter writer, Renewing entity, WsSerializer serializer, WsSerializationContext context)
    {
        WsUtils.ValidateParamsForWriting(writer, context, entity, nameof(entity));
        writer.WriteStartElement(context.Trust.DefaultPrefix, WsTrustElements.Renewing, context.Trust.Namespace);
        writer.WriteAttributeString("Allow", XmlConvert.ToString(entity.Allow));
        writer.WriteAttributeString("OK", XmlConvert.ToString(entity.RenewAfterExpiration));
        writer.WriteEndElement();
    }
}
