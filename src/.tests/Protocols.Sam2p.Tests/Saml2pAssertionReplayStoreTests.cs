using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Solid.Identity.Protocols.Saml2p.Abstractions;
using Xunit;

namespace Solid.Identity.Protocols.Saml2p.Tests
{
    public class Saml2pAssertionReplayStoreTests
    {
        [Fact]
        public async Task ShouldRecordExactlyOneUseAcrossConcurrentCallers()
        {
            using var services = new ServiceCollection().AddSaml2p(_ => { }).BuildServiceProvider();
            var expiresAt = DateTimeOffset.UtcNow.AddMinutes(1);
            using var start = new Barrier(8);
            var contenders = Enumerable.Range(0, start.ParticipantCount).Select(_ => Task.Factory.StartNew(() =>
            {
                Assert.True(start.SignalAndWait(TimeSpan.FromSeconds(10)));
                return services.GetRequiredService<ISaml2pAssertionReplayStore>()
                    .TryUseAsync("issuer", "assertion", expiresAt, CancellationToken.None).AsTask();
            }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default).Unwrap());

            var results = await Task.WhenAll(contenders);
            Assert.Single(results.Where(result => result));
            var store = services.GetRequiredService<ISaml2pAssertionReplayStore>();
            Assert.True(await store.TryUseAsync("other-issuer", "assertion", expiresAt, CancellationToken.None));
            Assert.False(await store.TryUseAsync("issuer", "expired", DateTimeOffset.UtcNow.AddMinutes(-1), CancellationToken.None));
        }
    }
}
