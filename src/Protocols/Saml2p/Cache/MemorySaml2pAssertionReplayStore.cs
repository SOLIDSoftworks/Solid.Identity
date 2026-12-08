using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Solid.Identity.Protocols.Saml2p.Abstractions;

namespace Solid.Identity.Protocols.Saml2p.Cache
{
    internal sealed class MemorySaml2pAssertionReplayStore : ISaml2pAssertionReplayStore, IDisposable
    {
        private readonly MemoryCache _entries = new MemoryCache(new MemoryCacheOptions());
        private readonly object _lock = new object();

        public ValueTask<bool> TryUseAsync(string issuer, string assertionId, DateTimeOffset expiresAt, CancellationToken cancellationToken)
        {
            lock (_lock)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var key = (issuer, assertionId);
                if (expiresAt <= DateTimeOffset.UtcNow || _entries.TryGetValue(key, out _))
                    return new ValueTask<bool>(false);

                _entries.Set(key, true, expiresAt);
                return new ValueTask<bool>(true);
            }
        }

        public void Dispose() => _entries.Dispose();
    }
}
