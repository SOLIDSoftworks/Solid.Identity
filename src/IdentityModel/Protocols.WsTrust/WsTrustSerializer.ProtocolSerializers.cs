using System.Xml;

namespace Solid.IdentityModel.Protocols.WsTrust;

public partial class WsTrustSerializer :
    IProtocolSerializer<WsTrustRequest>,
    IProtocolSerializer<RequestSecurityTokenResponse>,
    IProtocolSerializer<WsTrustResponse>,
    IProtocolSerializer<Claims>,
    IProtocolSerializer<RequestedSecurityToken>,
    IProtocolSerializer<BinarySecret>,
    IProtocolSerializer<BinaryExchange>,
    IProtocolSerializer<Entropy>,
    IProtocolSerializer<Lifetime>,
    IProtocolSerializer<RequestedProofToken>,
    IProtocolSerializer<UseKey>,
    IProtocolSerializer<SecurityTokenElement>,
    IProtocolSerializer<TokenTarget>,
    IProtocolSerializer<Authenticator>,
    IProtocolSerializer<TrustStatus>,
    IProtocolSerializer<Renewing>
{
    WsTrustRequest IProtocolSerializer<WsTrustRequest>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
        => ReadWsTrustRequest(reader, serializer, CreateContext(reader));
    WsTrustRequest IProtocolSerializer<WsTrustRequest>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
        => ReadWsTrustRequest(reader, serializer, context);
    bool IProtocolSerializer<WsTrustRequest>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out WsTrustRequest entity)
        => TryReadWsTrustRequest(reader, serializer, CreateContext(reader), out entity);
    bool IProtocolSerializer<WsTrustRequest>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out WsTrustRequest entity)
        => TryReadWsTrustRequest(reader, serializer, context, out entity);
    void IProtocolSerializer<WsTrustRequest>.WriteEntity(XmlDictionaryWriter writer, WsTrustRequest entity, WsSerializer serializer, WsSerializationContext context)
        => WriteWsTrustRequest(writer, entity, serializer, context);

    RequestSecurityTokenResponse IProtocolSerializer<RequestSecurityTokenResponse>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
        => ReadRequestSecurityTokenResponse(reader, serializer, CreateContext(reader));
    RequestSecurityTokenResponse IProtocolSerializer<RequestSecurityTokenResponse>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
        => ReadRequestSecurityTokenResponse(reader, serializer, context);
    bool IProtocolSerializer<RequestSecurityTokenResponse>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out RequestSecurityTokenResponse entity)
        => TryReadRequestSecurityTokenResponse(reader, serializer, CreateContext(reader), out entity);
    bool IProtocolSerializer<RequestSecurityTokenResponse>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out RequestSecurityTokenResponse entity)
        => TryReadRequestSecurityTokenResponse(reader, serializer, context, out entity);
    void IProtocolSerializer<RequestSecurityTokenResponse>.WriteEntity(XmlDictionaryWriter writer, RequestSecurityTokenResponse entity, WsSerializer serializer, WsSerializationContext context)
        => WriteRequestSecurityTokenResponse(writer, entity, serializer, context);

    WsTrustResponse IProtocolSerializer<WsTrustResponse>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
        => ReadWsTrustResponse(reader, serializer, CreateContext(reader));
    WsTrustResponse IProtocolSerializer<WsTrustResponse>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
        => ReadWsTrustResponse(reader, serializer, context);
    bool IProtocolSerializer<WsTrustResponse>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out WsTrustResponse entity)
        => TryReadWsTrustResponse(reader, serializer, CreateContext(reader), out entity);
    bool IProtocolSerializer<WsTrustResponse>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out WsTrustResponse entity)
        => TryReadWsTrustResponse(reader, serializer, context, out entity);
    void IProtocolSerializer<WsTrustResponse>.WriteEntity(XmlDictionaryWriter writer, WsTrustResponse entity, WsSerializer serializer, WsSerializationContext context)
        => WriteWsTrustResponse(writer, entity, serializer, context);

    Claims IProtocolSerializer<Claims>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
        => ReadClaims(reader, serializer, CreateContext(reader));
    Claims IProtocolSerializer<Claims>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
        => ReadClaims(reader, serializer, context);
    bool IProtocolSerializer<Claims>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out Claims entity)
        => TryReadClaims(reader, serializer, CreateContext(reader), out entity);
    bool IProtocolSerializer<Claims>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out Claims entity)
        => TryReadClaims(reader, serializer, context, out entity);
    void IProtocolSerializer<Claims>.WriteEntity(XmlDictionaryWriter writer, Claims entity, WsSerializer serializer, WsSerializationContext context)
        => WriteClaims(writer, entity, serializer, context);

    RequestedSecurityToken IProtocolSerializer<RequestedSecurityToken>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
        => ReadRequestedSecurityToken(reader, serializer, CreateContext(reader));
    RequestedSecurityToken IProtocolSerializer<RequestedSecurityToken>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
        => ReadRequestedSecurityToken(reader, serializer, context);
    bool IProtocolSerializer<RequestedSecurityToken>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out RequestedSecurityToken entity)
        => TryReadRequestedSecurityToken(reader, serializer, CreateContext(reader), out entity);
    bool IProtocolSerializer<RequestedSecurityToken>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out RequestedSecurityToken entity)
        => TryReadRequestedSecurityToken(reader, serializer, context, out entity);
    void IProtocolSerializer<RequestedSecurityToken>.WriteEntity(XmlDictionaryWriter writer, RequestedSecurityToken entity, WsSerializer serializer, WsSerializationContext context)
        => WriteRequestedSecurityToken(writer, entity, serializer, context);

    BinarySecret IProtocolSerializer<BinarySecret>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
        => ReadBinarySecret(reader, serializer, CreateContext(reader));
    BinarySecret IProtocolSerializer<BinarySecret>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
        => ReadBinarySecret(reader, serializer, context);
    bool IProtocolSerializer<BinarySecret>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out BinarySecret entity)
        => TryReadBinarySecret(reader, serializer, CreateContext(reader), out entity);
    bool IProtocolSerializer<BinarySecret>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out BinarySecret entity)
        => TryReadBinarySecret(reader, serializer, context, out entity);
    void IProtocolSerializer<BinarySecret>.WriteEntity(XmlDictionaryWriter writer, BinarySecret entity, WsSerializer serializer, WsSerializationContext context)
        => WriteBinarySecret(writer, entity, serializer, context);

    BinaryExchange IProtocolSerializer<BinaryExchange>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
        => ReadBinaryExchange(reader, serializer, CreateContext(reader));
    BinaryExchange IProtocolSerializer<BinaryExchange>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
        => ReadBinaryExchange(reader, serializer, context);
    bool IProtocolSerializer<BinaryExchange>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out BinaryExchange entity)
        => TryReadBinaryExchange(reader, serializer, CreateContext(reader), out entity);
    bool IProtocolSerializer<BinaryExchange>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out BinaryExchange entity)
        => TryReadBinaryExchange(reader, serializer, context, out entity);
    void IProtocolSerializer<BinaryExchange>.WriteEntity(XmlDictionaryWriter writer, BinaryExchange entity, WsSerializer serializer, WsSerializationContext context)
        => WriteBinaryExchange(writer, entity, serializer, context);

    Entropy IProtocolSerializer<Entropy>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
        => ReadEntropy(reader, serializer, CreateContext(reader));
    Entropy IProtocolSerializer<Entropy>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
        => ReadEntropy(reader, serializer, context);
    bool IProtocolSerializer<Entropy>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out Entropy entity)
        => TryReadEntropy(reader, serializer, CreateContext(reader), out entity);
    bool IProtocolSerializer<Entropy>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out Entropy entity)
        => TryReadEntropy(reader, serializer, context, out entity);
    void IProtocolSerializer<Entropy>.WriteEntity(XmlDictionaryWriter writer, Entropy entity, WsSerializer serializer, WsSerializationContext context)
        => WriteEntropy(writer, entity, serializer, context);

    Lifetime IProtocolSerializer<Lifetime>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
        => ReadLifetime(reader, serializer, CreateContext(reader));
    Lifetime IProtocolSerializer<Lifetime>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
        => ReadLifetime(reader, serializer, context);
    bool IProtocolSerializer<Lifetime>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out Lifetime entity)
        => TryReadLifetime(reader, serializer, CreateContext(reader), out entity);
    bool IProtocolSerializer<Lifetime>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out Lifetime entity)
        => TryReadLifetime(reader, serializer, context, out entity);
    void IProtocolSerializer<Lifetime>.WriteEntity(XmlDictionaryWriter writer, Lifetime entity, WsSerializer serializer, WsSerializationContext context)
        => WriteLifetime(writer, entity, serializer, context);

    RequestedProofToken IProtocolSerializer<RequestedProofToken>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
        => ReadRequestedProofToken(reader, serializer, CreateContext(reader));
    RequestedProofToken IProtocolSerializer<RequestedProofToken>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
        => ReadRequestedProofToken(reader, serializer, context);
    bool IProtocolSerializer<RequestedProofToken>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out RequestedProofToken entity)
        => TryReadRequestedProofToken(reader, serializer, CreateContext(reader), out entity);
    bool IProtocolSerializer<RequestedProofToken>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out RequestedProofToken entity)
        => TryReadRequestedProofToken(reader, serializer, context, out entity);
    void IProtocolSerializer<RequestedProofToken>.WriteEntity(XmlDictionaryWriter writer, RequestedProofToken entity, WsSerializer serializer, WsSerializationContext context)
        => WriteRequestedProofToken(writer, entity, serializer, context);

    UseKey IProtocolSerializer<UseKey>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
        => ReadUseKey(reader, serializer, CreateContext(reader));
    UseKey IProtocolSerializer<UseKey>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
        => ReadUseKey(reader, serializer, context);
    bool IProtocolSerializer<UseKey>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out UseKey entity)
        => TryReadUseKey(reader, serializer, CreateContext(reader), out entity);
    bool IProtocolSerializer<UseKey>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out UseKey entity)
        => TryReadUseKey(reader, serializer, context, out entity);
    void IProtocolSerializer<UseKey>.WriteEntity(XmlDictionaryWriter writer, UseKey entity, WsSerializer serializer, WsSerializationContext context)
        => WriteUseKey(writer, entity, serializer, context);

    SecurityTokenElement IProtocolSerializer<SecurityTokenElement>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
        => ReadSecurityTokenElement(reader, serializer, CreateContext(reader));
    SecurityTokenElement IProtocolSerializer<SecurityTokenElement>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
        => ReadSecurityTokenElement(reader, serializer, context);
    bool IProtocolSerializer<SecurityTokenElement>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out SecurityTokenElement entity)
        => TryReadSecurityTokenElement(reader, serializer, CreateContext(reader), out entity);
    bool IProtocolSerializer<SecurityTokenElement>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out SecurityTokenElement entity)
        => TryReadSecurityTokenElement(reader, serializer, context, out entity);
    void IProtocolSerializer<SecurityTokenElement>.WriteEntity(XmlDictionaryWriter writer, SecurityTokenElement entity, WsSerializer serializer, WsSerializationContext context)
        => WriteSecurityTokenElement(writer, entity, serializer, context);

    TokenTarget IProtocolSerializer<TokenTarget>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
        => ReadTokenTarget(reader, serializer, CreateContext(reader));
    TokenTarget IProtocolSerializer<TokenTarget>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
        => ReadTokenTarget(reader, serializer, context);
    bool IProtocolSerializer<TokenTarget>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out TokenTarget entity)
        => TryReadTokenTarget(reader, serializer, CreateContext(reader), out entity);
    bool IProtocolSerializer<TokenTarget>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out TokenTarget entity)
        => TryReadTokenTarget(reader, serializer, context, out entity);
    void IProtocolSerializer<TokenTarget>.WriteEntity(XmlDictionaryWriter writer, TokenTarget entity, WsSerializer serializer, WsSerializationContext context)
        => WriteTokenTarget(writer, entity, serializer, context);

    Authenticator IProtocolSerializer<Authenticator>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
        => ReadAuthenticator(reader, serializer, CreateContext(reader));
    Authenticator IProtocolSerializer<Authenticator>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
        => ReadAuthenticator(reader, serializer, context);
    bool IProtocolSerializer<Authenticator>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out Authenticator entity)
        => TryReadAuthenticator(reader, serializer, CreateContext(reader), out entity);
    bool IProtocolSerializer<Authenticator>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out Authenticator entity)
        => TryReadAuthenticator(reader, serializer, context, out entity);
    void IProtocolSerializer<Authenticator>.WriteEntity(XmlDictionaryWriter writer, Authenticator entity, WsSerializer serializer, WsSerializationContext context)
        => WriteAuthenticator(writer, entity, serializer, context);

    TrustStatus IProtocolSerializer<TrustStatus>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
        => ReadTrustStatus(reader, serializer, CreateContext(reader));
    TrustStatus IProtocolSerializer<TrustStatus>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
        => ReadTrustStatus(reader, serializer, context);
    bool IProtocolSerializer<TrustStatus>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out TrustStatus entity)
        => TryReadTrustStatus(reader, serializer, CreateContext(reader), out entity);
    bool IProtocolSerializer<TrustStatus>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out TrustStatus entity)
        => TryReadTrustStatus(reader, serializer, context, out entity);
    void IProtocolSerializer<TrustStatus>.WriteEntity(XmlDictionaryWriter writer, TrustStatus entity, WsSerializer serializer, WsSerializationContext context)
        => WriteTrustStatus(writer, entity, serializer, context);

    Renewing IProtocolSerializer<Renewing>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
        => ReadRenewing(reader, serializer, CreateContext(reader));
    Renewing IProtocolSerializer<Renewing>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
        => ReadRenewing(reader, serializer, context);
    bool IProtocolSerializer<Renewing>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out Renewing entity)
        => TryReadRenewing(reader, serializer, CreateContext(reader), out entity);
    bool IProtocolSerializer<Renewing>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out Renewing entity)
        => TryReadRenewing(reader, serializer, context, out entity);
    void IProtocolSerializer<Renewing>.WriteEntity(XmlDictionaryWriter writer, Renewing entity, WsSerializer serializer, WsSerializationContext context)
        => WriteRenewing(writer, entity, serializer, context);
}
