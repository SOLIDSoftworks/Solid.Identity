using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Solid.Http;
using Solid.Testing.AspNetCore.Extensions.XUnit;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Net.Http.Headers;
using Microsoft.Extensions.Primitives;
using TestApplication;
using Xunit;
using Xunit.Abstractions;
using Xunit.Sdk;

namespace Solid.Testing.AspNetCore.Tests
{
    public class HostTests : IClassFixture<TestingServerFixture<Startup>>
    {
        private TestingServerFixture<Startup> _fixture;

        public HostTests(TestingServerFixture<Startup> fixture, ITestOutputHelper output)
        {
            fixture.SetOutput(output);
            fixture.UpdateConfiguration(builder =>
            {
                builder
                    .SetDefaultLogLevel(LogLevel.Debug)
                    .SetLogLevel("Solid", LogLevel.Trace)
                ;
            });
            _fixture = fixture;
        }

        [Fact]
        public async Task LoggingTest()
        {
            var traceparent = $"00-{ActivityTraceId.CreateRandom().ToHexString()}-{ActivitySpanId.CreateRandom().ToHexString()}-00";
            
            var created = await _fixture
                .TestingServer
                .PostAsync("backgroundtasks")
                .WithHeader(HeaderNames.TraceParent, traceparent)
            ;
            var id = await created.Content.ReadAsStringAsync();

            var complete = false;
            while (!complete)
            {
                await Task.Delay(700);
                var poll = await _fixture
                    .TestingServer
                    .GetAsync("backgroundtasks/{id}")
                    .WithNamedParameter("id", id)
                    .WithHeader(HeaderNames.TraceParent, traceparent);

                if (poll.StatusCode == HttpStatusCode.NotFound) 
                    Assert.True(false);

                var content = await poll.Content.ReadAsStringAsync();
                if (bool.TryParse(content, out var parsed))
                    complete = parsed;
            }
        }

        [Theory]
        [InlineData("custom-value")]
        [InlineData("other-value")]
        public async Task ShouldReadOptionsFromInMemorySource(string value)
        {
            _fixture.UpdateConfiguration(builder =>
            {
                builder.Add("Options", section => section.Add("Value", value));
            });

            var response = await _fixture.TestingServer.GetAsync("Options");
            var text = await response.Content.ReadAsStringAsync();
            Assert.Equal(value, text);
        }

        [Theory]
        [InlineData("custom-value")]
        [InlineData("other-value")]
        public async Task ShouldReadJsonConfigFromInMemorySource(string value)
        {
            var configuration = _fixture.TestingServer.Configuration;

            _fixture.UpdateConfiguration(builder =>
            {
                builder.Add("ShouldReadConfigFromInMemorySource", section => section.Add("Value", value));
            });

            var response = await _fixture.TestingServer.GetAsync("ShouldReadConfigFromInMemorySource");
            var text = await response.Content.ReadAsStringAsync();
            Assert.Equal(value, text);
            Assert.Equal(value, configuration["ShouldReadConfigFromInMemorySource:Value"]);
        }

        [Fact]
        public void ShouldReloadOnlyWhenReplacingTheOverlayChangesIt()
        {
            using var fixture = new TestingServerFixture<Startup>();
            var configuration = fixture.TestingServer.Configuration;
            const string key = "ShouldReadJsonConfigFromTestFolder:Value";
            var value = configuration[key];
            Assert.Equal("overridden", value);

            var reloads = 0;
            using var registration = ChangeToken.OnChange(configuration.GetReloadToken, () => reloads++);

            var overlay = new Dictionary<string, string> { [key] = value };
            fixture.UpdateConfiguration(overlay, clear: true);
            Assert.Equal(1, reloads); // The overlay changed even though the effective value did not.
            fixture.UpdateConfiguration(overlay, clear: true);
            Assert.Equal(1, reloads);

            fixture.UpdateConfiguration(new Dictionary<string, string>(), clear: true);
            Assert.Equal(2, reloads);
            Assert.Equal(value, configuration[key]);
        }

        [Fact]
        public void ShouldRetryAnUnchangedUpdateAfterAReloadCallbackFails()
        {
            using var fixture = new TestingServerFixture<Startup>();
            var configuration = fixture.TestingServer.Configuration;
            var reloads = 0;
            using var registration = ChangeToken.OnChange(configuration.GetReloadToken, () =>
            {
                if (++reloads == 1) throw new InvalidOperationException("Test reload failure");
            });

            var overlay = new Dictionary<string, string> { ["FixtureProbe"] = "updated" };
            var error = Assert.Throws<AggregateException>(() => fixture.UpdateConfiguration(overlay, clear: true));
            Assert.IsType<InvalidOperationException>(Assert.Single(error.Flatten().InnerExceptions));
            Assert.Equal("updated", configuration["FixtureProbe"]);

            fixture.UpdateConfiguration(overlay, clear: true);
            fixture.UpdateConfiguration(overlay, clear: true);
            Assert.Equal(2, reloads);
        }

        [Fact]
        public void ShouldApplyAndDeduplicateNamedServerUpdates()
        {
            using var fixture = new MultipleTestingServerFixture<Startup>();
            var configuration = fixture.GetTestingServer("first").Configuration;
            var other = fixture.GetTestingServer("second").Configuration;
            var reloads = 0;
            using var registration = ChangeToken.OnChange(configuration.GetReloadToken, () => reloads++);

            var overlay = new Dictionary<string, string> { ["FixtureProbe"] = "updated" };
            fixture.UpdateConfiguration("first", overlay, clear: true);
            fixture.UpdateConfiguration("first", overlay, clear: true);
            Assert.Equal("updated", configuration["FixtureProbe"]);
            Assert.Null(other["FixtureProbe"]);
            Assert.Equal(1, reloads);
        }

        [Fact]
        public async Task ShouldReadJsonConfigFromApplicationFolder()
        {
            var response = await _fixture.TestingServer.GetAsync("ShouldReadJsonConfigFromApplicationFolder");
            var text = await response.Content.ReadAsStringAsync();
            Assert.Equal("external", text);
        }

        [Fact]
        public async Task ShouldReadJsonConfigFromTestFolder()
        {
            var response = await _fixture.TestingServer.GetAsync("ShouldReadJsonConfigFromTestFolder");
            var text = await response.Content.ReadAsStringAsync();
            Assert.Equal("overridden", text);
            Assert.Equal(text, _fixture.TestingServer.Configuration["ShouldReadJsonConfigFromTestFolder:Value"]);
        }

        [Fact]
        public async Task ShouldRunMultipleAssertions()
        {
            var asserted1 = false;
            var assertion1 = new Action<HttpResponseMessage>(_ => asserted1 = true);
            var asserted2 = false;
            var assertion2 = new Action<HttpResponseMessage>(_ => asserted2 = true);

            var response = await _fixture.TestingServer
                .GetAsync("ShouldReadJsonConfigFromTestFolder")
                .Should(assertion1)
                .Should(assertion2)
            ;

            Assert.True(asserted1);
            Assert.True(asserted2);
        }

        [Fact]
        public async Task ShouldFailOnSingleFailedAssertion()
        {
            var assertion = new Action<HttpResponseMessage>(_ => { });

            var exception = null as Exception;
            try
            {
                await _fixture.TestingServer
                    .GetAsync("ShouldReadJsonConfigFromTestFolder")
                    .Should(_ => Assert.True(false))
                    .Should(assertion)
                ;
            }
            catch (TrueException ex)
            {
                exception = ex;
            }
            Assert.NotNull(exception);
        }

        [Theory]
        [InlineData(LogLevel.None)]
        [InlineData(LogLevel.Trace)]
        [InlineData(LogLevel.Debug)]
        [InlineData(LogLevel.Information)]
        [InlineData(LogLevel.Warning)]
        [InlineData(LogLevel.Error)]
        [InlineData(LogLevel.Critical)]
        // make sure logging doesn't interfere
        public async Task ShouldWorkOnAllLogLevels(LogLevel level)
        {
            _fixture.UpdateConfiguration(builder => builder.SetDefaultLogLevel(level), clear: true);
            await _fixture.TestingServer
                .GetAsync("ShouldReadJsonConfigFromTestFolder")
                .ShouldRespondSuccessfully()
            ;
        }
    }
}
