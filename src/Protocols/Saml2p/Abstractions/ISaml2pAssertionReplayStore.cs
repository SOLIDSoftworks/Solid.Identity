using System;
using System.Threading;
using System.Threading.Tasks;

namespace Solid.Identity.Protocols.Saml2p.Abstractions
{
    /// <summary>Records validated assertions so they can be accepted only once.</summary>
    public interface ISaml2pAssertionReplayStore
    {
        /// <summary>
        /// Atomically records the issuer and assertion ID until <paramref name="expiresAt"/>.
        /// Returns false if the assertion is already recorded or its replay window has expired.
        /// </summary>
        ValueTask<bool> TryUseAsync(string issuer, string assertionId, DateTimeOffset expiresAt, CancellationToken cancellationToken);
    }
}
