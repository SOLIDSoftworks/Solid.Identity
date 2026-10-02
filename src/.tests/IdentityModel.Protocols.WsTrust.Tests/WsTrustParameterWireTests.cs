using System;
using System.IO;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using Microsoft.IdentityModel.Xml;
using Solid.IdentityModel.Protocols.WsSecurity;
using Xunit;

namespace Solid.IdentityModel.Protocols.WsTrust.Tests;

public class WsTrustParameterWireTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LifecycleTargetsAndStatusRoundTrip(bool feb2005)
    {
        var version = feb2005 ? WsTrustConstants.TrustFeb2005 : WsTrustConstants.Trust13;
        var serializer = WsTrustSerializerComposition.Create();
        var token = new XmlDocument();
        token.LoadXml("<Assertion xmlns='urn:example:token' ID='a1'/>");
        foreach (var kind in new[] { WsTrustElements.RenewTarget, WsTrustElements.CancelTarget, WsTrustElements.ValidateTarget })
        {
            var request = new WsTrustRequest(version.Actions.Renew) { Context = "request-123", Lifetime = new Lifetime(DateTime.UtcNow, DateTime.UtcNow.AddMinutes(5)) };
            var target = new TokenTarget(token.DocumentElement);
            if (kind == WsTrustElements.RenewTarget) request.RenewTarget = target;
            if (kind == WsTrustElements.CancelTarget) request.CancelTarget = target;
            if (kind == WsTrustElements.ValidateTarget) request.ValidateTarget = target;
            using var stream = new MemoryStream();
            using (var writer = XmlDictionaryWriter.CreateTextWriter(stream, Encoding.UTF8, false))
                serializer.WriteEntity(writer, request, new WsSerializationContext(version));
            stream.Position = 0;
            using var reader = XmlDictionaryReader.CreateTextReader(stream, XmlDictionaryReaderQuotas.Max);
            var result = serializer.ReadEntity<WsTrustRequest>(reader);
            var actual = kind == WsTrustElements.RenewTarget ? result.RenewTarget : kind == WsTrustElements.CancelTarget ? result.CancelTarget : result.ValidateTarget;
            Assert.Equal("a1", actual?.TokenElement?.GetAttribute("ID"));
            Assert.NotNull(result.Lifetime);
            Assert.Equal("request-123", result.Context);
        }

        var response = new WsTrustResponse(new RequestSecurityTokenResponse { Context = "first", Status = new TrustStatus("urn:valid", "ok"), RequestedTokenCancelled = true });
        response.RequestSecurityTokenResponseCollection.Add(new RequestSecurityTokenResponse { Context = "second", Status = new TrustStatus("urn:invalid") });
        using var output = new MemoryStream();
        using (var writer = XmlDictionaryWriter.CreateTextWriter(output, Encoding.UTF8, false))
            serializer.WriteEntity(writer, response, new WsSerializationContext(version));
        output.Position = 0;
        using var responseReader = XmlDictionaryReader.CreateTextReader(output, XmlDictionaryReaderQuotas.Max);
        var roundTrip = serializer.ReadEntity<WsTrustResponse>(responseReader);
        Assert.Equal("first", roundTrip.RequestSecurityTokenResponseCollection[0].Context);
        Assert.Equal("second", roundTrip.RequestSecurityTokenResponseCollection[1].Context);
        Assert.Equal("urn:valid", roundTrip.RequestSecurityTokenResponseCollection[0].Status?.Code);
        Assert.Equal("ok", roundTrip.RequestSecurityTokenResponseCollection[0].Status?.Reason);
        Assert.True(roundTrip.RequestSecurityTokenResponseCollection[0].RequestedTokenCancelled);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RequestParametersRoundTrip(bool feb2005)
    {
        var version = feb2005 ? WsTrustConstants.TrustFeb2005 : WsTrustConstants.Trust13;
        var serializer = WsTrustSerializerComposition.Create();
        var request = new WsTrustRequest(version.Actions.Issue)
        {
            AuthenticationType = "urn:auth", SignatureAlgorithm = "urn:signature", KeyWrapAlgorithm = "urn:wrap",
            Renewing = new Renewing { Allow = false, RenewAfterExpiration = true },
            Forwardable = true, Delegatable = false, AllowPostdating = true
        };
        if (!feb2005) request.SecondaryParameters = new WsTrustRequest(version.Actions.Issue) { TokenType = "urn:secondary" };
        using var stream = new MemoryStream();
        using (var writer = XmlDictionaryWriter.CreateTextWriter(stream, Encoding.UTF8, false))
            serializer.WriteEntity(writer, request, new WsSerializationContext(version));
        stream.Position = 0;
        using var reader = XmlDictionaryReader.CreateTextReader(stream, XmlDictionaryReaderQuotas.Max);
        var result = serializer.ReadEntity<WsTrustRequest>(reader);
        Assert.Equal("urn:auth", result.AuthenticationType);
        Assert.Equal("urn:signature", result.SignatureAlgorithm);
        Assert.Equal("urn:wrap", result.KeyWrapAlgorithm);
        Assert.False(result.Renewing.Allow);
        Assert.True(result.Renewing.RenewAfterExpiration);
        Assert.True(result.Forwardable);
        Assert.False(result.Delegatable);
        Assert.True(result.AllowPostdating);
        if (!feb2005) Assert.Equal("urn:secondary", result.SecondaryParameters.TokenType);
        Assert.Null(result.TokenType); // secondary values do not overwrite explicit primary parameters
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MalformedKnownElementsAreRejected(bool feb2005)
    {
        var version = feb2005 ? WsTrustConstants.TrustFeb2005 : WsTrustConstants.Trust13;
        var serializer = WsTrustSerializerComposition.Create();
        foreach (var child in new[] { "<t:ValidateTarget/>", "<t:SecondaryParameters><t:SecondaryParameters/></t:SecondaryParameters>", "<t:RequestedTokenCancelled/>", "<t:Renewing Allow='maybe'/>" })
        {
            var xml = $"<t:RequestSecurityToken xmlns:t='{version.Namespace}'><t:RequestType>{version.Actions.Issue}</t:RequestType>{child}</t:RequestSecurityToken>";
            using var reader = XmlDictionaryReader.CreateTextReader(Encoding.UTF8.GetBytes(xml), XmlDictionaryReaderQuotas.Max);
            Assert.ThrowsAny<Exception>(() => serializer.ReadEntity<WsTrustRequest>(reader));
        }
        var responseXml = $"<t:RequestSecurityTokenResponse xmlns:t='{version.Namespace}'><t:Status><t:Reason>missing code</t:Reason></t:Status></t:RequestSecurityTokenResponse>";
        using var responseReader = XmlDictionaryReader.CreateTextReader(Encoding.UTF8.GetBytes(responseXml), XmlDictionaryReaderQuotas.Max);
        Assert.ThrowsAny<Exception>(() => serializer.ReadEntity<RequestSecurityTokenResponse>(responseReader, new WsSerializationContext(version)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TargetReferenceAndResponseExtensionsSurvive(bool feb2005)
    {
        var version = feb2005 ? WsTrustConstants.TrustFeb2005 : WsTrustConstants.Trust13;
        var xml = $"<t:RequestSecurityToken xmlns:t='{version.Namespace}' xmlns:s='http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-secext-1.0.xsd'><t:RequestType>{version.Actions.Validate}</t:RequestType><t:ValidateTarget><s:SecurityTokenReference><s:KeyIdentifier ValueType='urn:key'>abc</s:KeyIdentifier></s:SecurityTokenReference></t:ValidateTarget></t:RequestSecurityToken>";
        var serializer = WsTrustSerializerComposition.Create();
        using var input = XmlDictionaryReader.CreateTextReader(Encoding.UTF8.GetBytes(xml), XmlDictionaryReaderQuotas.Max);
        var request = serializer.ReadEntity<WsTrustRequest>(input);
        Assert.Equal("abc", request.ValidateTarget.Reference?.KeyIdentifier?.Value);
        using var stream = new MemoryStream();
        using (var writer = XmlDictionaryWriter.CreateTextWriter(stream, Encoding.UTF8, false)) serializer.WriteEntity(writer, request, new WsSerializationContext(version));
        stream.Position = 0;
        using var output = XmlDictionaryReader.CreateTextReader(stream, XmlDictionaryReaderQuotas.Max);
        Assert.Equal("abc", serializer.ReadEntity<WsTrustRequest>(output).ValidateTarget.Reference.KeyIdentifier.Value);

        var responseXml = $"<t:RequestSecurityTokenResponse xmlns:t='{version.Namespace}' xmlns:e='urn:extension' Context='ctx'><e:Custom value='retained'/></t:RequestSecurityTokenResponse>";
        using var responseReader = XmlDictionaryReader.CreateTextReader(Encoding.UTF8.GetBytes(responseXml), XmlDictionaryReaderQuotas.Max);
        var response = serializer.ReadEntity<RequestSecurityTokenResponse>(responseReader, new WsSerializationContext(version));
        Assert.Equal("retained", Assert.Single(response.AdditionalXmlElements).GetAttribute("value"));
        using var responseStream = new MemoryStream();
        using (var writer = XmlDictionaryWriter.CreateTextWriter(responseStream, Encoding.UTF8, false)) serializer.WriteEntity(writer, response, new WsSerializationContext(version));
        responseStream.Position = 0;
        Assert.Equal("retained", (string)XDocument.Load(responseStream).Root?.Element(XName.Get("Custom", "urn:extension"))?.Attribute("value"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ProofEncryptionIsRejectedInsteadOfSilentlyDiscarded(bool feb2005)
    {
        var version = feb2005 ? WsTrustConstants.TrustFeb2005 : WsTrustConstants.Trust13;
        var xml = $"<t:RequestSecurityToken xmlns:t='{version.Namespace}'><t:RequestType>{version.Actions.Issue}</t:RequestType><t:ProofEncryption/><t:TokenType>urn:token</t:TokenType></t:RequestSecurityToken>";
        using var reader = XmlDictionaryReader.CreateTextReader(Encoding.UTF8.GetBytes(xml), XmlDictionaryReaderQuotas.Max);

        Assert.Throws<XmlReadException>(() => WsTrustSerializerComposition.Create().ReadEntity<WsTrustRequest>(reader));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void UnsupportedAppliesToAfterKnownOneIsRetained(bool feb2005)
    {
        var version = feb2005 ? WsTrustConstants.TrustFeb2005 : WsTrustConstants.Trust13;
        var xml = $"<t:RequestSecurityTokenResponse xmlns:t='{version.Namespace}' xmlns:wsp='http://schemas.xmlsoap.org/ws/2004/09/policy' xmlns:wsa='http://www.w3.org/2005/08/addressing' xmlns:ext='urn:extension'><wsp:AppliesTo><wsa:EndpointReference><wsa:Address>urn:known</wsa:Address></wsa:EndpointReference></wsp:AppliesTo><ext:AppliesTo><ext:Value>retained</ext:Value></ext:AppliesTo></t:RequestSecurityTokenResponse>";
        using var reader = XmlDictionaryReader.CreateTextReader(Encoding.UTF8.GetBytes(xml), XmlDictionaryReaderQuotas.Max);

        var result = WsTrustSerializerComposition.Create().ReadEntity<RequestSecurityTokenResponse>(reader, new WsSerializationContext(version));
        Assert.Equal("urn:known", result.AppliesTo.EndpointReference.Uri);
        var extension = Assert.Single(result.AdditionalXmlElements);
        Assert.Equal("urn:extension", extension.NamespaceURI);
        Assert.Equal("retained", extension.InnerText);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExpandedEmptyRenewingAndAllowPostdatingAreAccepted(bool feb2005)
    {
        var version = feb2005 ? WsTrustConstants.TrustFeb2005 : WsTrustConstants.Trust13;
        var xml = $"<t:RequestSecurityToken xmlns:t='{version.Namespace}'><t:RequestType>{version.Actions.Issue}</t:RequestType><t:Renewing Allow='true' OK='false'></t:Renewing><t:AllowPostdating></t:AllowPostdating></t:RequestSecurityToken>";
        using var reader = XmlDictionaryReader.CreateTextReader(Encoding.UTF8.GetBytes(xml), XmlDictionaryReaderQuotas.Max);

        var result = WsTrustSerializerComposition.Create().ReadEntity<WsTrustRequest>(reader);
        Assert.True(result.Renewing.Allow);
        Assert.False(result.Renewing.RenewAfterExpiration);
        Assert.True(result.AllowPostdating);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RenewingAndAllowPostdatingRejectNonemptyContent(bool feb2005)
    {
        var version = feb2005 ? WsTrustConstants.TrustFeb2005 : WsTrustConstants.Trust13;
        foreach (var child in new[]
        {
            "<t:Renewing Allow='true'>content</t:Renewing>",
            "<t:Renewing Allow='true'><t:TokenType>urn:token</t:TokenType></t:Renewing>",
            "<t:AllowPostdating>content</t:AllowPostdating>",
            "<t:AllowPostdating><t:TokenType>urn:token</t:TokenType></t:AllowPostdating>"
        })
        {
            var xml = $"<t:RequestSecurityToken xmlns:t='{version.Namespace}'><t:RequestType>{version.Actions.Issue}</t:RequestType>{child}</t:RequestSecurityToken>";
            using var reader = XmlDictionaryReader.CreateTextReader(Encoding.UTF8.GetBytes(xml), XmlDictionaryReaderQuotas.Max);
            Assert.Throws<XmlReadException>(() => WsTrustSerializerComposition.Create().ReadEntity<WsTrustRequest>(reader));
        }
    }
}
