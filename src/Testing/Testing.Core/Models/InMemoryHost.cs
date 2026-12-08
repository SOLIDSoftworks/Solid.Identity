#nullable enable annotations

using Microsoft.Extensions.Configuration;
using Solid.Testing.Abstractions;
using System;
using System.Collections.Generic;
using System.Text;

namespace Solid.Testing.Models
{
    /// <summary>
    /// An in-memory hosted service wrapper.
    /// </summary>
    public class InMemoryHost : IInMemoryHost, IDisposable
    {
        private IDisposable _host;

        /// <summary>
        /// Create an in-memory host wrapper.
        /// </summary>
        /// <param name="host">The in-memory host.</param>
        /// <param name="baseAddress">The base address of the in-memory host.</param>
        public InMemoryHost(IDisposable host, Uri baseAddress)
            : this(host, baseAddress, null)
        {
        }

        /// <summary>
        /// Creates an in-memory host wrapper with its live application configuration.
        /// </summary>
        /// <param name="host">The in-memory host.</param>
        /// <param name="baseAddress">The base address of the in-memory host.</param>
        /// <param name="configuration">The running host's application configuration, if available.</param>
        public InMemoryHost(IDisposable host, Uri baseAddress, IConfiguration? configuration)
        {
            _host = host;
            BaseAddress = baseAddress;
            Configuration = configuration;
        }

        /// <summary>
        /// The running host's application configuration, if provided by the host factory.
        /// </summary>
        public IConfiguration? Configuration { get; }

        /// <summary>
        /// The base address of the in-memory host
        /// </summary>
        public Uri BaseAddress { get; }

        /// <summary>
        /// Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.
        /// </summary>
        public void Dispose()
        {
            _host.Dispose();
        }
    }
}
