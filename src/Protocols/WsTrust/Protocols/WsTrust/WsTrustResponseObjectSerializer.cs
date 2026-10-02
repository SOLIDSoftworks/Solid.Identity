using Solid.IdentityModel.Protocols.WsTrust;
using Solid.IdentityModel.Protocols;
using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Text;
using System.Xml;

namespace Solid.Identity.Protocols.WsTrust
{
    internal class WsTrustResponseObjectSerializer : XmlObjectSerializer
    {
        private WsSerializer _inner;
        private readonly WsSerializationContext _context;
        private readonly bool _intermediate;

        public WsTrustResponseObjectSerializer(WsTrustConstants version, WsSerializer inner, bool intermediate = false, WsSerializationContext context = null)
        {
            _inner = inner;
            _context = context ?? new WsSerializationContext(version);
            _intermediate = intermediate;
        }
        public override bool IsStartObject(XmlDictionaryReader reader) => throw new NotSupportedException();

        public override object ReadObject(XmlDictionaryReader reader, bool verifyObjectName) => throw new NotSupportedException();

        public override void WriteEndObject(XmlDictionaryWriter writer)
        {
        }

        public override void WriteObjectContent(XmlDictionaryWriter writer, object graph)
        {
            var response = graph as WsTrustResponse;
            if (response == null)
                throw new ArgumentException($"Cannot serialize {graph?.GetType().Name ?? "null"} using WsTrustResponseSerializer.");

            if (_intermediate)
            {
                if (response.RequestSecurityTokenResponseCollection.Count != 1)
                    throw new InvalidOperationException("An intermediate response must contain exactly one RSTR.");
                _inner.WriteEntity(writer, response.RequestSecurityTokenResponseCollection[0], _context);
            }
            else
                _inner.WriteEntity(writer, response, _context);
        }

        public override void WriteStartObject(XmlDictionaryWriter writer, object graph)
        {
        }
    }
}
