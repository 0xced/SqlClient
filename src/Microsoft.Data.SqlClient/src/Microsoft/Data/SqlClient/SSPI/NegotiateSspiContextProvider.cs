#if NET

using System;
using System.Buffers;
using System.Net;
using System.Net.Security;

#nullable enable

namespace Microsoft.Data.SqlClient
{
    internal sealed class NegotiateSspiContextProvider : SspiContextProvider
    {
        private NegotiateAuthentication? _negotiateAuth = null;

        protected override bool GenerateSspiClientContext(ReadOnlySpan<byte> incomingBlob, IBufferWriter<byte> outgoingBlobWriter, SspiAuthenticationParameters authParams)
        {
            NegotiateAuthenticationStatusCode statusCode = NegotiateAuthenticationStatusCode.UnknownCredentials;

            _negotiateAuth ??= new(CreateOptions(authParams));
            var sendBuff = _negotiateAuth.GetOutgoingBlob(incomingBlob, out statusCode)!;

            // Log session id, status code and the actual SPN used in the negotiation
            SqlClientEventSource.Log.TryTraceEvent("{0}.{1} | Info | Session Id {2}, StatusCode={3}, SPN={4}", nameof(NegotiateSspiContextProvider),
                nameof(GenerateSspiClientContext), _physicalStateObj.SessionId, statusCode, _negotiateAuth.TargetName);

            if (statusCode == NegotiateAuthenticationStatusCode.Completed || statusCode == NegotiateAuthenticationStatusCode.ContinueNeeded)
            {
                outgoingBlobWriter.Write(sendBuff);
                return true;
            }

            return false;
        }

        private NegotiateAuthenticationClientOptions CreateOptions(SspiAuthenticationParameters authParams)
        {
            var parts = authParams.UserId?.Split('\\');
            if (parts?.Length == 2 && !string.IsNullOrEmpty(authParams.Password))
            {
                var credential = new NetworkCredential(userName: parts[1], password: authParams.Password, domain: parts[0]);
                return new NegotiateAuthenticationClientOptions { Package = "NTLM", Credential = credential, TargetName = authParams.Resource };
            }

            return new NegotiateAuthenticationClientOptions { Package = "Negotiate", TargetName = authParams.Resource };
        }
    }
}
#endif
