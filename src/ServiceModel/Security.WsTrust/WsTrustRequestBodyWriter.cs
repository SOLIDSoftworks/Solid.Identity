using Solid.IdentityModel.Protocols.WsTrust;
using Solid.IdentityModel.Protocols;
using System;
using System.Collections.Generic;
using System.ServiceModel.Channels;
using System.Text;
using System.Xml;

namespace Solid.ServiceModel.Security
{
    class WsTrustRequestBodyWriter : BodyWriter
    {
        private WsTrustConstants _version;
        private WsTrustRequest _request;
        private WsSerializer _serializer;

        public WsTrustRequestBodyWriter(WsTrustConstants version, WsSerializer serializer, WsTrustRequest request)
            : base(true)
        {
            _version = version;
            _request = request;
            _serializer = serializer;
        }

        protected override void OnWriteBodyContents(XmlDictionaryWriter writer) => _serializer.WriteEntity(writer, _request, new WsSerializationContext(_version));
    }
}
