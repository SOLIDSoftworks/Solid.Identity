using System;
using System.Xml;
using Microsoft.IdentityModel.Logging;
using Microsoft.IdentityModel.Xml;
using Solid.IdentityModel.Protocols.WsFederation;

#pragma warning disable 1591

namespace Solid.IdentityModel.Protocols.WsFed
{
    /// <summary>Reads and writes the supported WS-Federation 1.2 authorization elements.</summary>
    public partial class WsFederationSerializer : ProtocolSerializer
    {
        protected override string[] SupportedEntities => [WsFedElements.AdditionalContext, WsFedElements.ContextItem, WsFedElements.ClaimType];

        protected override WsProtocolConstants GetProtocolConstants(WsSerializationContext context)
            => context.Federation?.Authorization ?? throw new ArgumentNullException(nameof(context.Federation));

        protected override WsSerializationContext CreateContext(string ns)
        {
            if (!WsFederationAuthorizationConstants.KnownNamespaces.ContainsKey(ns))
                throw new XmlReadException("Unsupported WS-Federation authorization namespace: " + ns);

            return new WsSerializationContext { Federation = WsFederationConstants.Federation12 };
        }

        // Legacy entry points used by WS-Trust until it uses aggregate dispatch.
        public virtual AdditionalContext ReadAdditionalContext(XmlDictionaryReader reader, string @namespace)
            => ReadAdditionalContext(reader, new WsSerializer([this]), CreateContext(@namespace));

        public virtual ContextItem ReadContextItem(XmlDictionaryReader reader, string @namespace)
            => ReadContextItem(reader, new WsSerializer([this]), CreateContext(@namespace));

        public virtual ClaimType ReadClaimType(XmlDictionaryReader reader, string @namespace)
            => ReadClaimType(reader, new WsSerializer([this]), CreateContext(@namespace));

        public static void WriteAdditionalContext(XmlDictionaryWriter writer, WsSerializationContext context, AdditionalContext entity)
            => new WsSerializer([new WsFederationSerializer()]).WriteEntity(writer, entity, context);

        public static void WriteClaimType(XmlDictionaryWriter writer, WsSerializationContext context, ClaimType entity)
            => new WsSerializer([new WsFederationSerializer()]).WriteEntity(writer, entity, context);

        private AdditionalContext ReadAdditionalContext(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
        {
            AssertReader(reader, WsFedElements.AdditionalContext, context);
            _ = TryReadAdditionalContext(reader, serializer, context, out var entity);
            return entity;
        }

        protected virtual bool TryReadAdditionalContext(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out AdditionalContext entity)
        {
            if (reader == null) throw LogHelper.LogArgumentNullException(nameof(reader));
            if (context?.Federation?.Authorization == null) throw LogHelper.LogArgumentNullException(nameof(context));
            if (reader.LocalName != WsFedElements.AdditionalContext || reader.NamespaceURI != context.Federation.Authorization.Namespace)
                return Out.False(out entity);

            var result = CreateAdditionalContext(context, XmlAttributeDescriptor.ReadAttributes(reader));
            ReadNode(reader, serializer, context, result, ReadAdditionalContextChildNode);
            entity = result;
            return true;
        }

        protected virtual AdditionalContext CreateAdditionalContext(WsSerializationContext context, XmlAttributeDescriptor[] attributes)
            => new AdditionalContext();

        protected virtual void ReadAdditionalContextChildNode(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, AdditionalContext entity)
        {
            if (TryReadContextItem(reader, serializer, context, out var item))
                entity.Items.Add(item);
            else
                reader.Skip();
        }

        protected virtual void WriteAdditionalContext(XmlDictionaryWriter writer, AdditionalContext entity, WsSerializer serializer, WsSerializationContext context)
        {
            WsUtils.ValidateParamsForWriting(writer, context, entity, nameof(entity));
            var constants = context.Federation.Authorization;
            writer.WriteStartElement(constants.DefaultPrefix, WsFedElements.AdditionalContext, constants.Namespace);
            foreach (var item in entity.Items)
                WriteContextItem(writer, item, serializer, context);
            writer.WriteEndElement();
        }

        private ContextItem ReadContextItem(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
        {
            AssertReader(reader, WsFedElements.ContextItem, context);
            _ = TryReadContextItem(reader, serializer, context, out var entity);
            return entity;
        }

        protected virtual bool TryReadContextItem(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out ContextItem entity)
        {
            if (reader == null) throw LogHelper.LogArgumentNullException(nameof(reader));
            if (context?.Federation?.Authorization == null) throw LogHelper.LogArgumentNullException(nameof(context));
            if (reader.LocalName != WsFedElements.ContextItem || reader.NamespaceURI != context.Federation.Authorization.Namespace)
                return Out.False(out entity);

            var result = CreateContextItem(context, XmlAttributeDescriptor.ReadAttributes(reader));
            if (string.IsNullOrEmpty(result.Name))
                throw LogHelper.LogExceptionMessage(new XmlReadException(LogHelper.FormatInvariant(LogMessages.IDX15013, WsFedElements.ContextItem, WsFedAttributes.Name)));
            ReadNode(reader, serializer, context, result, ReadContextItemChildNode);
            entity = result;
            return true;
        }

        protected virtual ContextItem CreateContextItem(WsSerializationContext context, XmlAttributeDescriptor[] attributes)
        {
            var item = new ContextItem();
            foreach (var attribute in attributes)
            {
                if (attribute.NamespaceUri != string.Empty) continue;
                if (attribute.LocalName == WsFedAttributes.Name && !string.IsNullOrEmpty(attribute.Value)) item.Name = attribute.Value;
                else if (attribute.LocalName == WsFedAttributes.Scope && !string.IsNullOrEmpty(attribute.Value)) item.Scope = attribute.Value;
            }
            return item;
        }

        protected virtual void ReadContextItemChildNode(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, ContextItem entity)
        {
            if (reader.LocalName == WsFedElements.Value && reader.NamespaceURI == context.Federation.Authorization.Namespace)
            {
                var value = reader.ReadElementContentAsString();
                if (!string.IsNullOrEmpty(value)) entity.Value = value;
            }
            else
                reader.Skip();
        }

        protected virtual void WriteContextItem(XmlDictionaryWriter writer, ContextItem entity, WsSerializer serializer, WsSerializationContext context)
        {
            WsUtils.ValidateParamsForWriting(writer, context, entity, nameof(entity));
            var constants = context.Federation.Authorization;
            writer.WriteStartElement(constants.DefaultPrefix, WsFedElements.ContextItem, constants.Namespace);
            writer.WriteAttributeString(WsFedAttributes.Name, entity.Name);
            if (entity.Scope != null) writer.WriteAttributeString(WsFedAttributes.Scope, entity.Scope);
            if (entity.Value != null)
                writer.WriteElementString(constants.DefaultPrefix, WsFedElements.Value, constants.Namespace, entity.Value);
            writer.WriteEndElement();
        }

        private ClaimType ReadClaimType(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
        {
            AssertReader(reader, WsFedElements.ClaimType, context);
            _ = TryReadClaimType(reader, serializer, context, out var entity);
            return entity;
        }

        protected virtual bool TryReadClaimType(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out ClaimType entity)
        {
            if (reader == null) throw LogHelper.LogArgumentNullException(nameof(reader));
            if (context?.Federation?.Authorization == null) throw LogHelper.LogArgumentNullException(nameof(context));
            if (reader.LocalName != WsFedElements.ClaimType || reader.NamespaceURI != context.Federation.Authorization.Namespace)
                return Out.False(out entity);

            var result = CreateClaimType(context, XmlAttributeDescriptor.ReadAttributes(reader));
            if (string.IsNullOrEmpty(result.Uri))
                throw LogHelper.LogExceptionMessage(new XmlReadException(LogHelper.FormatInvariant(LogMessages.IDX15013, WsFedElements.ClaimType, WsFedAttributes.Uri)));
            ReadNode(reader, serializer, context, result, ReadClaimTypeChildNode);
            entity = result;
            return true;
        }

        protected virtual ClaimType CreateClaimType(WsSerializationContext context, XmlAttributeDescriptor[] attributes)
        {
            var claim = new ClaimType();
            foreach (var attribute in attributes)
            {
                if (attribute.NamespaceUri != string.Empty) continue;
                if (attribute.LocalName == WsFedAttributes.Uri && !string.IsNullOrEmpty(attribute.Value)) claim.Uri = attribute.Value;
                else if (attribute.LocalName == WsFedAttributes.Optional && !string.IsNullOrEmpty(attribute.Value))
                    claim.IsOptional = XmlConvert.ToBoolean(attribute.Value);
            }
            return claim;
        }

        protected virtual void ReadClaimTypeChildNode(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, ClaimType entity)
        {
            if (reader.LocalName == WsFedElements.Value && reader.NamespaceURI == context.Federation.Authorization.Namespace)
            {
                var value = reader.ReadElementContentAsString();
                if (!string.IsNullOrEmpty(value)) entity.Value = value;
            }
            else
                reader.Skip();
        }

        protected virtual void WriteClaimType(XmlDictionaryWriter writer, ClaimType entity, WsSerializer serializer, WsSerializationContext context)
        {
            WsUtils.ValidateParamsForWriting(writer, context, entity, nameof(entity));
            var constants = context.Federation.Authorization;
            writer.WriteStartElement(constants.DefaultPrefix, WsFedElements.ClaimType, constants.Namespace);
            writer.WriteAttributeString(WsFedAttributes.Uri, entity.Uri);
            if (entity.IsOptional.HasValue)
                writer.WriteAttributeString(WsFedAttributes.Optional, XmlConvert.ToString(entity.IsOptional.Value));
            if (entity.Value != null)
                writer.WriteElementString(constants.DefaultPrefix, WsFedElements.Value, constants.Namespace, entity.Value);
            writer.WriteEndElement();
        }
    }
}
