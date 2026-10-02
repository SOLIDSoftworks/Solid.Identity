using Microsoft.Extensions.Options;
using Solid.Extensions.AspNetCore.Soap;
using Solid.Identity.Protocols.WsTrust.WsTrust13;
using System;
using System.Collections.Generic;
using System.ServiceModel.Channels;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Solid.IdentityModel.Protocols.WsTrust;
using Solid.Identity.Protocols.WsTrust.Exceptions;
using System.Security.Claims;
using Microsoft.Extensions.Logging;
using Solid.Identity.Protocols.WsTrust.Logging;
using Solid.Identity.Protocols.WsTrust.Abstractions;

namespace Solid.Identity.Protocols.WsTrust
{
    public partial class WsTrustService
    {
        private ILogger _logger;
        private SecurityTokenServiceFactory _stsFactory;
        private ISoapContextAccessor _soapContextAccessor;
        private WsTrustSerializerFactory _serializerFactory;
        private WsTrustOptions _options;

        public WsTrustService(
            ILogger<WsTrustService> logger,
            SecurityTokenServiceFactory stsFactory,
            ISoapContextAccessor soapContextAccessor,
            WsTrustSerializerFactory serializerFactory,
            IOptionsMonitor<WsTrustOptions> monitor
        ) : this(logger as ILogger, stsFactory, soapContextAccessor, serializerFactory, monitor) { }

        protected WsTrustService(
            ILogger logger,
            SecurityTokenServiceFactory stsFactory,
            ISoapContextAccessor soapContextAccessor,
            WsTrustSerializerFactory serializerFactory,
            IOptionsMonitor<WsTrustOptions> monitor
        )
        {
            _logger = logger;
            _stsFactory = stsFactory;
            _soapContextAccessor = soapContextAccessor;
            _serializerFactory = serializerFactory;
            _options = monitor.CurrentValue;
        }

        protected virtual async ValueTask<Message> ProcessCoreAsync(Message requestMessage, string requestAction, string responseAction, WsTrustConstants version)
        {
            using var coreActivity = Tracing.WsTrust.Base.StartActivity($"{GetType().Name}.{nameof(ProcessCoreAsync)}");
            using var activity = Tracing.WsTrust.Base.StartActivity($"{GetType().Name}.{requestAction}");
            var constants = GetWsTrustConstants(version);

            var trace = new WsTrustMessageInformation
            {
                RequestAction = requestAction,
                ResponseAction = responseAction,
                WsTrustVersion = version,
                TrustNamespace = constants.Namespace
            };
            WsTrustLogMessages.WsTrustMessage(_logger, trace, null);

            var context = await CreateDispatchContextAsync(requestMessage, requestAction, responseAction, constants);
            await ValidateDispatchContextAsync(context);
            await DispatchRequestAsync(context, constants);
            var serializer = _serializerFactory.Create();
            _logger.LogInformation($"Serializing response for '{context.ResponseAction}'.");
            var response = Message.CreateMessage(context.MessageVersion, context.ResponseAction, context.ResponseMessage,
                new WsTrustResponseObjectSerializer(version, serializer,
                    version == WsTrustConstants.Trust13 && context.ResponseAction == version.Actions.IssueResponse,
                    _serializerFactory.CreateContext(version)));
            return response;
        }

        protected virtual WsTrustConstants GetWsTrustConstants(WsTrustConstants version)
        {
            if (version == WsTrustConstants.TrustFeb2005) return WsTrustConstants.TrustFeb2005;
            if (version == WsTrustConstants.Trust13) return WsTrustConstants.Trust13;
            if (version == WsTrustConstants.Trust14) return WsTrustConstants.Trust14;

            throw new NotSupportedException("Trust version not supported.");
        }

        protected virtual ValueTask ValidateDispatchContextAsync(DispatchContext context)
        {
            // TODO: validate dispatch context
            // write this with tests
            return new ValueTask();
        }

        /// <summary>
        /// Processes a WS-Trust request message, and optionally determines the appropriate
        /// response message and the WS-Addressing action for the response message.
        /// </summary>
        /// <param name="dispatchContext">Defines the request parameters to process and exposes properties
        /// that determine the response message and action.</param>
        protected virtual async ValueTask DispatchRequestAsync(DispatchContext dispatchContext, WsTrustConstants constants)
        {
            using var activity = Tracing.WsTrust.Base.StartActivity($"{GetType().Name}.{nameof(DispatchRequestAsync)}");
            var request = dispatchContext.RequestMessage as WsTrustRequest;
            var action = dispatchContext.RequestAction;
            var sts = dispatchContext.SecurityTokenService;

            if (action == constants.Actions.IssueResponse && constants == WsTrustConstants.Trust13)
            {
                var result = await _soapContextAccessor.SoapContext.HttpContext.RequestServices
                    .GetRequiredService<WsTrustBinaryExchangeProcessor>()
                    .CompleteExchangeAsync(dispatchContext.Principal, dispatchContext.IncomingResponse, sts, dispatchContext.CancellationToken);
                dispatchContext.ResponseMessage = result.Response;
                if (!result.IsComplete)
                    dispatchContext.ResponseAction = constants.Actions.IssueResponse;
                return;
            }

            if (request == null) throw new InvalidRequestException(ErrorMessages.ID3022);

            if (action == constants.Actions.IssueRequest && request.BinaryExchange != null)
            {
                if (constants != WsTrustConstants.Trust13)
                    throw new InvalidRequestException("Binary challenge negotiation requires WS-Trust 1.3.");
                dispatchContext.ResponseMessage = _soapContextAccessor.SoapContext.HttpContext.RequestServices
                    .GetRequiredService<WsTrustBinaryExchangeProcessor>()
                    .Begin(dispatchContext.Principal, request);
                dispatchContext.ResponseAction = constants.Actions.IssueResponse;
                return;
            }

            if (action == constants.Actions.CancelRequest)
                dispatchContext.ResponseMessage = await sts.CancelAsync(dispatchContext.Principal, request, dispatchContext.CancellationToken);
            else if (action == constants.Actions.IssueRequest)
                dispatchContext.ResponseMessage = await sts.IssueAsync(dispatchContext.Principal, request, dispatchContext.CancellationToken);
            else if (action == constants.Actions.RenewRequest)
                dispatchContext.ResponseMessage = await sts.RenewAsync(dispatchContext.Principal, request, dispatchContext.CancellationToken);
            else if (action == constants.Actions.ValidateRequest)
                dispatchContext.ResponseMessage = await sts.ValidateAsync(dispatchContext.Principal, request, dispatchContext.CancellationToken);
            else
                throw new InvalidRequestException(ErrorMessages.ID3112, request.RequestType);
        }

        protected virtual ValueTask<DispatchContext> CreateDispatchContextAsync(Message requestMessage, string requestAction, string responseAction, WsTrustConstants constants)
        {
            // Apply a message quota before ReadRequest/ReadResponse can materialize strings or extension DOMs.
            // This also bounds the response-action path, including RSTR collections.
            if (constants == WsTrustConstants.Trust13 &&
                (requestAction == constants.Actions.IssueRequest || requestAction == constants.Actions.IssueResponse))
            {
                using var bounded = requestMessage.CreateBufferedCopy(32768);
                requestMessage = bounded.CreateMessage();
            }
            var serializer = _serializerFactory.Create();
            var serializationContext = _serializerFactory.CreateContext(constants);
            var soapContext = _soapContextAccessor.SoapContext;
            var context = new  DispatchContext
            {
                Principal = soapContext.User,
                RequestAction = requestAction,
                ResponseAction = responseAction,
                TrustNamespace = constants.Namespace,
                SecurityTokenService = _stsFactory.Create(constants),
                MessageVersion = soapContext.MessageVersion,
                CancellationToken = soapContext.CancellationToken
            };

            using(var reader = requestMessage.GetReaderAtBodyContents())
            {
                if (requestAction != constants.Actions.IssueResponse && reader.IsStartElement(WsTrustElements.RequestSecurityToken, constants.Namespace))
                    context.RequestMessage = serializer.ReadEntity<WsTrustRequest>(reader, serializationContext);
                else if (requestAction == constants.Actions.IssueResponse &&
                    (reader.IsStartElement(WsTrustElements.RequestSecurityTokenResponse, constants.Namespace) ||
                     reader.IsStartElement(WsTrustElements.RequestSecurityTokenResponseCollection, constants.Namespace)))
                    context.IncomingResponse = serializer.ReadEntity<WsTrustResponse>(reader, serializationContext);
                else
                    throw new InvalidRequestException(ErrorMessages.ID3114);
            }

            return new ValueTask<DispatchContext>(context);
        }
    }
}
