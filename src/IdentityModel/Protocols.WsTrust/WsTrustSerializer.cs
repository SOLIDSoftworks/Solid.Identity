using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.ServiceModel.Security;
using System.Text;
using System.Xml;
using Microsoft.IdentityModel.Logging;
using Solid.IdentityModel.Protocols.WsFed;
using Solid.IdentityModel.Protocols.WsSecurity;
using Solid.IdentityModel.Protocols.WsFederation;
using Microsoft.IdentityModel.Tokens;
using Microsoft.IdentityModel.Tokens.Saml;
using Microsoft.IdentityModel.Tokens.Saml2;
using Microsoft.IdentityModel.Xml;

namespace Solid.IdentityModel.Protocols.WsTrust
{
    /// <summary>
    /// Reads and writes WS-Trust requests and responses.
    /// <para>see: http://docs.oasis-open.org/ws-sx/ws-trust/200512/ws-trust-1.3-os.html </para>
    /// </summary>
    public partial class WsTrustSerializer : ProtocolSerializer
    {
        private const int MaxBinaryExchangeBytes = 4096;
        private const BindingFlags getPropertyFlags = BindingFlags.GetProperty | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags invokeMethodFlags = BindingFlags.Instance | BindingFlags.InvokeMethod | BindingFlags.Public | BindingFlags.NonPublic;

        private static Type _saml2AssertionType = typeof(Saml2Assertion);
        private static Type _samlAssertionType = typeof(SamlAssertion);
        private static Type _xmlTokenStreamType;
        private static WsSerializationContext ReferenceContext(WsSerializationContext context)
            => new WsSerializationContext(context.Trust)
            {
                Security = WsSecurityConstants.WsSecurity10,
                Addressing = context.Addressing,
                Federation = context.Federation,
                SecurityPolicy = context.SecurityPolicy,
                SecurityUtility = context.SecurityUtility,
                SecureConversation = context.SecureConversation,
                TrustActions = context.TrustActions,
                TrustKeyTypes = context.TrustKeyTypes
            };

        private static WsSerializationContext PolicyContext(WsSerializationContext context, string ns)
            => context.SecurityPolicy.Namespace == ns ? context : new WsSerializationContext(context.Trust)
            {
                Addressing = context.Addressing,
                Federation = context.Federation,
                Security = context.Security,
                SecurityPolicy = WsSecurityPolicyConstants.KnownNamespaces[ns],
                SecurityUtility = context.SecurityUtility,
                SecureConversation = context.SecureConversation,
                TrustActions = context.TrustActions,
                TrustKeyTypes = context.TrustKeyTypes
            };

        protected override string[] SupportedEntities => [
            WsTrustElements.RequestSecurityToken, WsTrustElements.RequestSecurityTokenResponse,
            WsTrustElements.RequestSecurityTokenResponseCollection, WsTrustElements.Claims,
            WsTrustElements.RequestedSecurityToken, WsTrustElements.BinarySecret,
            WsTrustElements.BinaryExchange, WsTrustElements.Entropy, WsTrustElements.Lifetime,
            WsTrustElements.RequestedProofToken, WsTrustElements.UseKey, WsTrustElements.OnBehalfOf,
            WsTrustElements.RenewTarget, WsTrustElements.CancelTarget, WsTrustElements.ValidateTarget,
            WsTrustElements.Authenticator, WsTrustElements.Status, WsTrustElements.Renewing
        ];

        protected override WsProtocolConstants GetProtocolConstants(WsSerializationContext context) => context.Trust;

        protected override WsSerializationContext CreateContext(string ns)
        {
            if (!WsTrustConstants.KnownNamespaces.TryGetValue(ns, out var version))
                throw new XmlReadException("Unsupported WS-Trust namespace: " + ns);
            return CreateSerializationContext(version);
        }


        internal const string GeneratedDateTimeFormat = "yyyy-MM-ddTHH:mm:ss.fffffZ";

        /// <summary>
        /// Creates an instance of <see cref="WsTrustSerializer"/>.
        /// <para>Reads and writes Ws-Trust elements using <see cref="XmlDictionaryReader"/> and <see cref="XmlDictionaryWriter"/>.</para>
        /// <para>see: http://docs.oasis-open.org/ws-sx/ws-trust/200512/ws-trust-1.3-os.html </para>
        /// </summary>
        public WsTrustSerializer()
        {
            SecurityTokenHandlers = new Collection<SecurityTokenHandler>
            {
                new SamlSecurityTokenHandler(),
                new Saml2SecurityTokenHandler()
            };
        }

        private static WsSerializer RequireSerializer(WsSerializer serializer)
            => serializer ?? throw new ArgumentNullException(nameof(serializer));

        private static bool ReadBooleanElement(XmlDictionaryReader reader) => XmlConvert.ToBoolean(reader.ReadElementContentAsString());

        protected virtual WsSerializationContext CreateSerializationContext(WsTrustConstants version)
            => new WsSerializationContext(version);

        private void ReadRequestChildNode(XmlDictionaryReader reader, WsTrustRequest trustRequest, WsSerializer serializer, WsSerializationContext serializationContext, bool secondary = false)
        {
                if (reader.IsStartElement(WsTrustElements.RequestType, serializationContext.Trust.Namespace))
                {
                    if (secondary) throw XmlUtil.LogReadException("RequestType is not allowed in SecondaryParameters.");
                    trustRequest.RequestType = WsUtils.ReadStringElement(reader);
                }
                else if (reader.IsStartElement(WsTrustElements.OnBehalfOf, serializationContext.Trust.Namespace))
                {
                    trustRequest.OnBehalfOf = ReadSecurityTokenElement(reader, serializer, serializationContext);
                }
                else if (reader.IsStartElement(WsTrustElements.TokenType, serializationContext.Trust.Namespace))
                {
                    trustRequest.TokenType = WsUtils.ReadStringElement(reader);
                }
                else if (reader.IsStartElement(WsTrustElements.KeyType, serializationContext.Trust.Namespace))
                {
                    trustRequest.KeyType = WsUtils.ReadStringElement(reader);
                }
                else if (reader.IsStartElement(WsTrustElements.KeySize, serializationContext.Trust.Namespace))
                {
                    trustRequest.KeySizeInBits = WsUtils.ReadIntElement(reader);
                }
                else if (reader.IsStartElement(WsTrustElements.CanonicalizationAlgorithm, serializationContext.Trust.Namespace))
                {
                    trustRequest.CanonicalizationAlgorithm = WsUtils.ReadStringElement(reader);
                }
                else if (reader.IsStartElement(WsTrustElements.EncryptionAlgorithm, serializationContext.Trust.Namespace))
                {
                    trustRequest.EncryptionAlgorithm = WsUtils.ReadStringElement(reader);
                }
                else if (reader.IsStartElement(WsTrustElements.EncryptWith, serializationContext.Trust.Namespace))
                {
                    trustRequest.EncryptWith = WsUtils.ReadStringElement(reader);
                }
                else if (reader.IsStartElement(WsTrustElements.SignWith, serializationContext.Trust.Namespace))
                {
                    trustRequest.SignWith = WsUtils.ReadStringElement(reader);
                }
                else if (reader.IsStartElement(WsTrustElements.ComputedKeyAlgorithm, serializationContext.Trust.Namespace))
                {
                    trustRequest.ComputedKeyAlgorithm = WsUtils.ReadStringElement(reader);
                }
                else if (reader.IsStartElement(WsTrustElements.Lifetime, serializationContext.Trust.Namespace))
                    trustRequest.Lifetime = ReadLifetime(reader, serializer, serializationContext);
                else if (reader.IsStartElement(WsTrustElements.Entropy, serializationContext.Trust.Namespace))
                    trustRequest.Entropy = ReadEntropy(reader, serializer, serializationContext);
                else if (reader.IsStartElement(WsTrustElements.BinaryExchange, serializationContext.Trust.Namespace))
                    trustRequest.BinaryExchange = ReadBinaryExchange(reader, serializer, serializationContext);
                else if (reader.IsStartElement(WsTrustElements.AuthenticationType, serializationContext.Trust.Namespace))
                    trustRequest.AuthenticationType = WsUtils.ReadStringElement(reader);
                else if (reader.IsStartElement(WsTrustElements.SignatureAlgorithm, serializationContext.Trust.Namespace))
                    trustRequest.SignatureAlgorithm = WsUtils.ReadStringElement(reader);
                else if (reader.IsStartElement(WsTrustElements.KeyWrapAlgorithm, serializationContext.Trust.Namespace))
                    trustRequest.KeyWrapAlgorithm = WsUtils.ReadStringElement(reader);
                else if (reader.IsStartElement(WsTrustElements.Forwardable, serializationContext.Trust.Namespace))
                    trustRequest.Forwardable = ReadBooleanElement(reader);
                else if (reader.IsStartElement(WsTrustElements.Delegatable, serializationContext.Trust.Namespace))
                    trustRequest.Delegatable = ReadBooleanElement(reader);
                else if (reader.IsStartElement(WsTrustElements.AllowPostdating, serializationContext.Trust.Namespace))
                {
                    if (reader.ReadElementContentAsString().Length != 0)
                        throw XmlUtil.LogReadException("AllowPostdating must be empty.");
                    trustRequest.AllowPostdating = true;
                }
                else if (reader.IsStartElement(WsTrustElements.Renewing, serializationContext.Trust.Namespace))
                    trustRequest.Renewing = ReadRenewing(reader, serializer, serializationContext);
                else if (reader.IsStartElement(WsTrustElements.RenewTarget, serializationContext.Trust.Namespace))
                    trustRequest.RenewTarget = ReadTokenTarget(reader, serializer, serializationContext);
                else if (reader.IsStartElement(WsTrustElements.CancelTarget, serializationContext.Trust.Namespace))
                    trustRequest.CancelTarget = ReadTokenTarget(reader, serializer, serializationContext);
                else if (reader.IsStartElement(WsTrustElements.ValidateTarget, serializationContext.Trust.Namespace))
                    trustRequest.ValidateTarget = ReadTokenTarget(reader, serializer, serializationContext);
                else if (reader.IsStartElement(WsTrustElements.Issuer, serializationContext.Trust.Namespace) || reader.IsStartElement(WsTrustElements.Participants, serializationContext.Trust.Namespace) || reader.IsStartElement(WsTrustElements.ActAs, serializationContext.Trust.Namespace) || reader.IsStartElement(WsTrustElements.DelegateTo, serializationContext.Trust.Namespace))
                    throw XmlUtil.LogReadException("Unsupported WS-Trust request parameter: " + reader.LocalName);
                else if (reader.IsStartElement(WsTrustElements.Encryption, serializationContext.Trust.Namespace) ||
                         reader.IsStartElement(WsTrustElements.ProofEncryption, serializationContext.Trust.Namespace))
                    throw XmlUtil.LogReadException("Unsupported WS-Trust request parameter: " + reader.LocalName);
                else if (reader.IsStartElement(WsTrustElements.SecondaryParameters, serializationContext.Trust.Namespace))
                {
                    if (secondary || serializationContext.Trust == WsTrustConstants.TrustFeb2005 || trustRequest.SecondaryParameters != null || reader.IsEmptyElement)
                        throw XmlUtil.LogReadException("Unsupported or empty SecondaryParameters.");
                    reader.ReadStartElement();
                    var secondaryRequest = CreateSecondaryParameters(serializationContext, trustRequest);
                    while (reader.IsStartElement())
                        ReadSecondaryParametersChildNodes(reader, serializer, serializationContext, secondaryRequest);
                    reader.ReadEndElement();
                    trustRequest.SecondaryParameters = secondaryRequest;
                }
                else if (reader.IsStartElement(WsTrustElements.UseKey, serializationContext.Trust.Namespace))
                {
                    trustRequest.UseKey = ReadUseKey(reader, serializer, serializationContext);
                }
                else if (reader.IsStartElement(WsTrustElements.Claims, serializationContext.Trust.Namespace))
                {
                    trustRequest.Claims = ReadClaims(reader, serializer, serializationContext);
                }
                else
                {
                    if (reader.NamespaceURI == serializationContext.Trust.Namespace)
                        throw XmlUtil.LogReadException("Unsupported WS-Trust request element: " + reader.LocalName);
                    ReadExternalRequestChildNode(reader, serializer, serializationContext, trustRequest);
                }
        }

        private void ReadResponseChildNode(XmlDictionaryReader reader, RequestSecurityTokenResponse tokenResponse, WsSerializer serializer, WsSerializationContext serializationContext)
        {
                if (reader.IsStartElement(WsTrustElements.TokenType, serializationContext.Trust.Namespace))
                    {
                        tokenResponse.TokenType = WsUtils.ReadStringElement(reader);
                    }
                    else if (reader.IsStartElement(WsTrustElements.Lifetime, serializationContext.Trust.Namespace))
                    {
                        tokenResponse.Lifetime = ReadLifetime(reader, serializer, serializationContext);
                    }
                    else if (reader.IsStartElement(WsTrustElements.KeySize, serializationContext.Trust.Namespace))
                    {
                        tokenResponse.KeySizeInBits = WsUtils.ReadIntElement(reader);
                    }
                    else if (reader.IsStartElement(WsTrustElements.KeyType, serializationContext.Trust.Namespace))
                    {
                        tokenResponse.KeyType = WsUtils.ReadStringElement(reader);
                    }
                    else if (reader.IsStartElement(WsTrustElements.RequestedSecurityToken, serializationContext.Trust.Namespace))
                    {
                        tokenResponse.RequestedSecurityToken = ReadRequestedSecurityToken(reader, serializer, serializationContext);
                    }
                    else if (reader.IsStartElement(WsTrustElements.RequestedAttachedReference, serializationContext.Trust.Namespace))
                    {
                        tokenResponse.AttachedReference = ReadRequestedAttachedReference(reader, serializer, serializationContext);
                    }
                    else if (reader.IsStartElement(WsTrustElements.RequestedUnattachedReference, serializationContext.Trust.Namespace))
                    {
                        tokenResponse.UnattachedReference = ReadRequestedUnattachedReference(reader, serializer, serializationContext);
                    }
                    else if (reader.IsStartElement(WsTrustElements.RequestedProofToken, serializationContext.Trust.Namespace))
                    {
                        tokenResponse.RequestedProofToken = ReadRequestedProofToken(reader, serializer, serializationContext);
                    }
                    else if (reader.IsStartElement(WsTrustElements.Entropy, serializationContext.Trust.Namespace))
                    {
                        tokenResponse.Entropy = ReadEntropy(reader, serializer, serializationContext);
                    }
                    else if (reader.IsStartElement(WsTrustElements.Status, serializationContext.Trust.Namespace))
                        tokenResponse.Status = ReadTrustStatus(reader, serializer, serializationContext);
                    else if (reader.IsStartElement(WsTrustElements.RequestedTokenCancelled, serializationContext.Trust.Namespace))
                    {
                        if (reader.ReadElementContentAsString().Length != 0)
                            throw XmlUtil.LogReadException("RequestedTokenCancelled must be empty.");
                        tokenResponse.RequestedTokenCancelled = true;
                    }
                    else if (reader.IsStartElement(WsTrustElements.BinaryExchange, serializationContext.Trust.Namespace))
                        tokenResponse.BinaryExchange = ReadBinaryExchange(reader, serializer, serializationContext);
                    else if (reader.IsStartElement(WsTrustElements.SignatureAlgorithm, serializationContext.Trust.Namespace))
                        tokenResponse.SignatureAlgorithm = WsUtils.ReadStringElement(reader);
                    else if (reader.IsStartElement(WsTrustElements.KeyWrapAlgorithm, serializationContext.Trust.Namespace))
                        tokenResponse.KeyWrapAlgorithm = WsUtils.ReadStringElement(reader);
                    else if (reader.IsStartElement(WsTrustElements.EncryptionAlgorithm, serializationContext.Trust.Namespace))
                        tokenResponse.EncryptionAlgorithm = WsUtils.ReadStringElement(reader);
                    else if (reader.IsStartElement(WsTrustElements.Authenticator, serializationContext.Trust.Namespace))
                    {
                        tokenResponse.Authenticator = ReadAuthenticator(reader, serializer, serializationContext);
                    }
                    else
                    {
                        if (reader.NamespaceURI == serializationContext.Trust.Namespace)
                            throw XmlUtil.LogReadException("Unsupported WS-Trust response element: " + reader.LocalName);
                        ReadExternalResponseChildNode(reader, serializer, serializationContext, tokenResponse);
                    }
        }

        internal static XmlElement CreateXmlElement(XmlReader reader)
        {
            string elementName = reader.LocalName;
            string elementNs = reader.NamespaceURI;
            reader.MoveToContent();
            using (MemoryStream ms = new MemoryStream())
            {
                using (XmlWriter writer = XmlDictionaryWriter.CreateTextWriter(ms, Encoding.UTF8, false))
                {
                    writer.WriteNode(reader, true);
                    writer.Flush();
                }

                ms.Seek(0, SeekOrigin.Begin);
                using (XmlDictionaryReader memoryReader = XmlDictionaryReader.CreateTextReader(ms, Encoding.UTF8, XmlDictionaryReaderQuotas.Max, null))
                {
                    XmlDocument dom = new XmlDocument
                    {
                        PreserveWhitespace = true
                    };

                    dom.Load(memoryReader);
                    return dom.DocumentElement;
                }
            }
        }


        /// <summary>
        /// Gets the collection of <see cref="SecurityTokenHandler"/> to serialize <see cref="SecurityToken"/>.
        /// </summary>
        /// <remarks>Users expecting custom or additional types of SecurityTokens should add <see cref="SecurityTokenHandler"/>.</remarks>
        public ICollection<SecurityTokenHandler> SecurityTokenHandlers { get; private set; }

        private static void WriteBinaryExchange(XmlDictionaryWriter writer, WsSerializationContext serializationContext, BinaryExchange binaryExchange)
        {
            //  <t:BinaryExchange ValueType="..." EncodingType="...">
            //      ...
            //  </t:BinaryExchange>
            
            WsUtils.ValidateParamsForWriting(writer, serializationContext, binaryExchange, nameof(binaryExchange));
            
            try
            {
                writer.WriteStartElement(serializationContext.Trust.DefaultPrefix, WsTrustElements.BinaryExchange, serializationContext.Trust.Namespace);
                if (!string.IsNullOrEmpty(binaryExchange.ValueType))
                    writer.WriteAttributeString(WsTrustAttributes.ValueType, serializationContext.Trust.Namespace, binaryExchange.ValueType);
                if (!string.IsNullOrEmpty(binaryExchange.EncodingType))
                    writer.WriteAttributeString(WsTrustAttributes.EncodingType, serializationContext.Trust.Namespace, binaryExchange.EncodingType);

                
                if (binaryExchange.EncodingType == serializationContext.Security.EncodingTypes.Base64)
                    writer.WriteBase64(binaryExchange.Data, 0, binaryExchange.Data.Length);
                else if(binaryExchange.EncodingType == serializationContext.Security.EncodingTypes.HexBinary)
                    writer.WriteBinHex(binaryExchange.Data, 0, binaryExchange.Data.Length);
                else
                    throw XmlUtil.LogWriteException("Unsupported BinaryExchange encoding.");
                writer.WriteEndElement();
            }
            catch (Exception ex)
            {
                if (ex is XmlWriteException)
                    throw;

                throw XmlUtil.LogWriteException(LogMessages.IDX15407, ex, WsTrustElements.BinaryExchange, ex);
            }
        }
        
        private static void WriteBinarySecret(XmlDictionaryWriter writer, WsSerializationContext serializationContext, BinarySecret binarySecret)
        {
            //  <t:BinarySecret Type="...">
            //      ...
            //  </t:BinarySecret>

            WsUtils.ValidateParamsForWriting(writer, serializationContext, binarySecret, nameof(binarySecret));

            try
            {
                writer.WriteStartElement(serializationContext.Trust.DefaultPrefix, WsTrustElements.BinarySecret, serializationContext.Trust.Namespace);
                if (!string.IsNullOrEmpty(binarySecret.Type))
                    writer.WriteAttributeString(WsTrustAttributes.Type, serializationContext.Trust.Namespace, binarySecret.Type);

                // WS-Trust BinarySecret/@Type describes the kind of secret, not its encoding.
                // The element content is always base64-encoded octets (WS-Trust 1.3 §3.3).
                writer.WriteBase64(binarySecret.Data, 0, binarySecret.Data.Length);
                writer.WriteEndElement();
            }
            catch (Exception ex)
            {
                if (ex is XmlWriteException)
                    throw;

                throw XmlUtil.LogWriteException(LogMessages.IDX15407, ex, WsTrustElements.BinarySecret, ex);
            }
        }

        private void WriteOnBehalfOfToken(XmlDictionaryWriter writer, SecurityToken securityToken)
        {
            if (securityToken is Saml2SecurityToken saml2 && TryWriteSourceData(writer, saml2.Assertion, _saml2AssertionType)) return;
            if (securityToken is SamlSecurityToken saml && TryWriteSourceData(writer, saml.Assertion, _samlAssertionType)) return;
            foreach (var handler in SecurityTokenHandlers)
                if (handler.TokenType == securityToken.GetType())
                {
                    handler.WriteToken(writer, securityToken);
                    return;
                }
        }

        /// <summary>
        /// A method like this should be added to the token handlers, when the original data is needed.
        /// </summary>
        /// <param name="writer"></param>
        /// <param name="assertion"></param>
        /// <param name="assertionType"></param>
        /// <returns></returns>
        private static bool TryWriteSourceData(XmlDictionaryWriter writer, object assertion, Type assertionType)
        {
            try
            {
                object xmlTokenStream = assertionType.InvokeMember("XmlTokenStream", getPropertyFlags, null, assertion, null, CultureInfo.InvariantCulture);
                if (xmlTokenStream == null)
                    return false;

                if (_xmlTokenStreamType == null)
                    _xmlTokenStreamType = xmlTokenStream.GetType();

                _xmlTokenStreamType.InvokeMember("WriteTo", invokeMethodFlags, null, xmlTokenStream, new object[] { writer }, CultureInfo.InvariantCulture);
                return true;
            }
            catch(Exception)
            {
            }

            return false;
        }

        private void WriteRequestContents(XmlDictionaryWriter writer, WsTrustRequest trustRequest, WsSerializer serializer, WsSerializationContext serializationContext, bool secondary)
        {

            if (trustRequest.ActAs != null || trustRequest.DelegateTo != null || trustRequest.Issuer != null || trustRequest.Participants != null || trustRequest.Encryption != null)
                throw XmlUtil.LogWriteException("Unsupported WS-Trust request parameter (ActAs, DelegateTo, Issuer, Participants or Encryption).");
            if (secondary && (trustRequest.Context != null || trustRequest.AdditionalXmlAttributes.Count > 0))
                throw XmlUtil.LogWriteException("SecondaryParameters cannot contain request attributes.");

            try
            {
                if (!secondary)
                {
                    writer.WriteStartElement(serializationContext.Trust.DefaultPrefix, WsTrustElements.RequestSecurityToken, serializationContext.Trust.Namespace);
                    if (!string.IsNullOrEmpty(trustRequest.Context))
                        writer.WriteAttributeString(WsTrustAttributes.Context, trustRequest.Context);
                    WriteXmlOpenItemAttributes(writer, serializationContext, trustRequest);
                }

                if (!secondary)
                    writer.WriteElementString(serializationContext.Trust.DefaultPrefix, WsTrustElements.RequestType, serializationContext.Trust.Namespace, trustRequest.RequestType);

                if (!string.IsNullOrEmpty(trustRequest.TokenType))
                    writer.WriteElementString(serializationContext.Trust.DefaultPrefix, WsTrustElements.TokenType, serializationContext.Trust.Namespace, trustRequest.TokenType);

                if (!string.IsNullOrEmpty(trustRequest.KeyType))
                    writer.WriteElementString(serializationContext.Trust.DefaultPrefix, WsTrustElements.KeyType, serializationContext.Trust.Namespace, trustRequest.KeyType);

                if (trustRequest.KeySizeInBits.HasValue)
                {
                    writer.WriteStartElement(serializationContext.Trust.DefaultPrefix, WsTrustElements.KeySize, serializationContext.Trust.Namespace);
                    writer.WriteValue(trustRequest.KeySizeInBits.Value);
                    writer.WriteEndElement();
                }
                
                if (trustRequest.BinaryExchange != null)
                    WriteBinaryExchange(writer, trustRequest.BinaryExchange, serializer, serializationContext);

                if (!string.IsNullOrEmpty(trustRequest.CanonicalizationAlgorithm))
                    writer.WriteElementString(serializationContext.Trust.DefaultPrefix, WsTrustElements.CanonicalizationAlgorithm, serializationContext.Trust.Namespace, trustRequest.CanonicalizationAlgorithm);

                if (!string.IsNullOrEmpty(trustRequest.EncryptionAlgorithm))
                    writer.WriteElementString(serializationContext.Trust.DefaultPrefix, WsTrustElements.EncryptionAlgorithm, serializationContext.Trust.Namespace, trustRequest.EncryptionAlgorithm);

                if (!string.IsNullOrEmpty(trustRequest.EncryptWith))
                    writer.WriteElementString(serializationContext.Trust.DefaultPrefix, WsTrustElements.EncryptWith, serializationContext.Trust.Namespace, trustRequest.EncryptWith);

                if (!string.IsNullOrEmpty(trustRequest.SignWith))
                    writer.WriteElementString(serializationContext.Trust.DefaultPrefix, WsTrustElements.SignWith, serializationContext.Trust.Namespace, trustRequest.SignWith);

                if (!string.IsNullOrEmpty(trustRequest.ComputedKeyAlgorithm))
                    writer.WriteElementString(serializationContext.Trust.DefaultPrefix, WsTrustElements.ComputedKeyAlgorithm, serializationContext.Trust.Namespace, trustRequest.ComputedKeyAlgorithm);

                if (trustRequest.OnBehalfOf != null)
                    WriteSecurityTokenElement(writer, trustRequest.OnBehalfOf, serializer, serializationContext);

                WriteRequestExternalChildren(writer, trustRequest, serializer, serializationContext);

                if (trustRequest.Claims != null)
                    WriteClaims(writer, trustRequest.Claims, serializer, serializationContext);

                WritePolicyReferenceChild(writer, trustRequest, serializer, serializationContext);

                if (trustRequest.ProofEncryption != null)
                    WriteProofEncryption(writer, trustRequest.ProofEncryption, serializer, serializationContext);

                if (trustRequest.UseKey != null)
                    WriteUseKey(writer, trustRequest.UseKey, serializer, serializationContext);

                if (trustRequest.Entropy != null)
                    WriteEntropy(writer, trustRequest.Entropy, serializer, serializationContext);

                if (trustRequest.Lifetime != null) WriteLifetime(writer, trustRequest.Lifetime, serializer, serializationContext);
                if (trustRequest.AuthenticationType != null) writer.WriteElementString(serializationContext.Trust.DefaultPrefix, WsTrustElements.AuthenticationType, serializationContext.Trust.Namespace, trustRequest.AuthenticationType);
                if (trustRequest.SignatureAlgorithm != null) writer.WriteElementString(serializationContext.Trust.DefaultPrefix, WsTrustElements.SignatureAlgorithm, serializationContext.Trust.Namespace, trustRequest.SignatureAlgorithm);
                if (trustRequest.KeyWrapAlgorithm != null) writer.WriteElementString(serializationContext.Trust.DefaultPrefix, WsTrustElements.KeyWrapAlgorithm, serializationContext.Trust.Namespace, trustRequest.KeyWrapAlgorithm);
                if (trustRequest.Forwardable.HasValue) writer.WriteElementString(serializationContext.Trust.DefaultPrefix, WsTrustElements.Forwardable, serializationContext.Trust.Namespace, XmlConvert.ToString(trustRequest.Forwardable.Value));
                if (trustRequest.Delegatable.HasValue) writer.WriteElementString(serializationContext.Trust.DefaultPrefix, WsTrustElements.Delegatable, serializationContext.Trust.Namespace, XmlConvert.ToString(trustRequest.Delegatable.Value));
                if (trustRequest.AllowPostdating == true) writer.WriteElementString(serializationContext.Trust.DefaultPrefix, WsTrustElements.AllowPostdating, serializationContext.Trust.Namespace, "");
                if (trustRequest.Renewing != null) WriteRenewing(writer, trustRequest.Renewing, serializer, serializationContext);
                if (trustRequest.RenewTarget != null) WriteTokenTarget(writer, trustRequest.RenewTarget, WsTrustElements.RenewTarget, serializer, serializationContext);
                if (trustRequest.CancelTarget != null) WriteTokenTarget(writer, trustRequest.CancelTarget, WsTrustElements.CancelTarget, serializer, serializationContext);
                if (trustRequest.ValidateTarget != null) WriteTokenTarget(writer, trustRequest.ValidateTarget, WsTrustElements.ValidateTarget, serializer, serializationContext);
                if (trustRequest.SecondaryParameters != null)
                {
                    if (secondary || serializationContext.Trust == WsTrustConstants.TrustFeb2005) throw XmlUtil.LogWriteException("SecondaryParameters requires WS-Trust 1.3 and cannot be nested.");
                    writer.WriteStartElement(serializationContext.Trust.DefaultPrefix, WsTrustElements.SecondaryParameters, serializationContext.Trust.Namespace);
                    WriteRequestContents(writer, trustRequest.SecondaryParameters, serializer, serializationContext, true);
                    writer.WriteEndElement();
                }

                WriteXmlOpenItemElements(writer, serializationContext, trustRequest);

                if (!secondary) writer.WriteEndElement();
            }
            catch (Exception ex)
            {
                if (ex is XmlWriteException)
                    throw;

                throw XmlUtil.LogWriteException(LogMessages.IDX15407, ex, WsTrustElements.RequestSecurityToken, ex);
            }
        }

        private void WriteResponseContents(XmlDictionaryWriter writer, RequestSecurityTokenResponse requestSecurityTokenResponse, WsSerializer serializer, WsSerializationContext serializationContext)
        {
            try
            {
                // <RequestSecurityTokenResponse>
                writer.WriteStartElement(serializationContext.Trust.DefaultPrefix, WsTrustElements.RequestSecurityTokenResponse, serializationContext.Trust.Namespace);

                //  @Context="..."
                if (!string.IsNullOrEmpty(requestSecurityTokenResponse.Context))
                    writer.WriteAttributeString(WsTrustAttributes.Context, requestSecurityTokenResponse.Context);

                //  <Lifetime>
                if (requestSecurityTokenResponse.Lifetime != null)
                    WriteLifetime(writer, requestSecurityTokenResponse.Lifetime, serializer, serializationContext);

                //  <TokenType>
                if (!string.IsNullOrEmpty(requestSecurityTokenResponse.TokenType))
                    writer.WriteElementString(serializationContext.Trust.DefaultPrefix, WsTrustElements.TokenType, serializationContext.Trust.Namespace, requestSecurityTokenResponse.TokenType);

                //  <RequestedSecurityToken>
                if (requestSecurityTokenResponse.RequestedSecurityToken != null)
                    WriteRequestedSecurityToken(writer, requestSecurityTokenResponse.RequestedSecurityToken, serializer, serializationContext);

                // <KeySize>
                if (requestSecurityTokenResponse.KeySizeInBits.HasValue)
                {
                    writer.WriteStartElement(serializationContext.Trust.DefaultPrefix, WsTrustElements.KeySize, serializationContext.Trust.Namespace);
                    writer.WriteValue(requestSecurityTokenResponse.KeySizeInBits.Value);
                    writer.WriteEndElement();
                }

                // <KeyType>
                if (!string.IsNullOrEmpty(requestSecurityTokenResponse.KeyType))
                    writer.WriteElementString(serializationContext.Trust.DefaultPrefix, WsTrustElements.KeyType, serializationContext.Trust.Namespace, requestSecurityTokenResponse.KeyType);

                // <AppliesTo>
                WriteResponseExternalChildren(writer, requestSecurityTokenResponse, serializer, serializationContext);

                // <Entropy>
                if (requestSecurityTokenResponse.Entropy != null)
                    WriteEntropy(writer, requestSecurityTokenResponse.Entropy, serializer, serializationContext);

                // <RequestedProofToken>
                if (requestSecurityTokenResponse.RequestedProofToken != null)
                    WriteRequestedProofToken(writer, requestSecurityTokenResponse.RequestedProofToken, serializer, serializationContext);

                // <RequestedAttachedReference>
                if (requestSecurityTokenResponse.AttachedReference != null)
                    WriteRequestedAttachedReference(writer, requestSecurityTokenResponse.AttachedReference, serializer, serializationContext);

                // <RequestedUnattachedReference>
                if (requestSecurityTokenResponse.UnattachedReference != null)
                    WriteRequestedUnattachedReference(writer, requestSecurityTokenResponse.UnattachedReference, serializer, serializationContext);

                if (requestSecurityTokenResponse.Authenticator != null)
                    WriteAuthenticator(writer, requestSecurityTokenResponse.Authenticator, serializer, serializationContext);

                if (requestSecurityTokenResponse.Status != null) WriteTrustStatus(writer, requestSecurityTokenResponse.Status, serializer, serializationContext);
                if (requestSecurityTokenResponse.RequestedTokenCancelled)
                    writer.WriteElementString(serializationContext.Trust.DefaultPrefix, WsTrustElements.RequestedTokenCancelled, serializationContext.Trust.Namespace, "");
                if (requestSecurityTokenResponse.BinaryExchange != null) WriteBinaryExchange(writer, requestSecurityTokenResponse.BinaryExchange, serializer, serializationContext);
                if (requestSecurityTokenResponse.SignatureAlgorithm != null) writer.WriteElementString(serializationContext.Trust.DefaultPrefix, WsTrustElements.SignatureAlgorithm, serializationContext.Trust.Namespace, requestSecurityTokenResponse.SignatureAlgorithm);
                if (requestSecurityTokenResponse.KeyWrapAlgorithm != null) writer.WriteElementString(serializationContext.Trust.DefaultPrefix, WsTrustElements.KeyWrapAlgorithm, serializationContext.Trust.Namespace, requestSecurityTokenResponse.KeyWrapAlgorithm);
                if (requestSecurityTokenResponse.EncryptionAlgorithm != null) writer.WriteElementString(serializationContext.Trust.DefaultPrefix, WsTrustElements.EncryptionAlgorithm, serializationContext.Trust.Namespace, requestSecurityTokenResponse.EncryptionAlgorithm);
                WriteXmlOpenItemElements(writer, serializationContext, requestSecurityTokenResponse);

                // </RequestSecurityTokenResponse>
                writer.WriteEndElement();
            }
            catch (Exception ex)
            {
                if (ex is XmlWriteException)
                    throw;

                throw XmlUtil.LogWriteException(LogMessages.IDX15407, ex, WsTrustElements.RequestSecurityTokenResponse, ex);
            }
        }


    }
}
