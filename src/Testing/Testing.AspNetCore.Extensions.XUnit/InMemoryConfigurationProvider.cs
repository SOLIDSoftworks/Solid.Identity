using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Primitives;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Solid.Testing.AspNetCore.Extensions.XUnit
{
    class InMemoryConfigurationProvider : IConfigurationProvider
    {
        private readonly object _updateLock = new object();
        private bool _changed;
        private InMemoryConfigurationChangeToken _changeToken = new InMemoryConfigurationChangeToken();
        // Published dictionaries are never mutated, so readers see a complete overlay.
        private Dictionary<string, string> _data;

        public InMemoryConfigurationProvider(IDictionary<string, string> initialData = null)
        {
            _data = initialData == null ? new Dictionary<string, string>() : new Dictionary<string, string>(initialData);
        }

        public void Update(IDictionary<string, string> values, bool clear)
        {
            lock (_updateLock)
            {
                if ((clear && _data.Count != values.Count)
                    || values.Any(pair => !_data.TryGetValue(pair.Key, out var value) || value != pair.Value))
                {
                    var next = clear ? new Dictionary<string, string>() : new Dictionary<string, string>(_data);
                    foreach (var pair in values)
                        next[pair.Key] = pair.Value;
                    Volatile.Write(ref _data, next);
                    _changed = true;
                }

                Load();
            }
        }

        public void Set(string key, string value)
        {
            lock (_updateLock)
            {
                if (_data.TryGetValue(key, out var current) && current == value) return;

                var next = new Dictionary<string, string>(_data) { [key] = value };
                Volatile.Write(ref _data, next);
                _changed = true;
            }
        }

        public void Load()
        {
            lock (_updateLock)
            {
                if (!_changed) return;

                _changed = false;
                var previousToken = Interlocked.Exchange(ref _changeToken, new InMemoryConfigurationChangeToken());
                try
                {
                    previousToken.OnReload();
                }
                catch
                {
                    // The data is already published. Retry notification on the next update.
                    _changed = true;
                    throw;
                }
            }
        }

        public bool TryGet(string key, out string value) => Volatile.Read(ref _data).TryGetValue(key, out value);

        public IChangeToken GetReloadToken() => Volatile.Read(ref _changeToken);

        public virtual IEnumerable<string> GetChildKeys(
            IEnumerable<string> earlierKeys,
            string parentPath)
        {
            var prefix = parentPath == null ? string.Empty : parentPath + ConfigurationPath.KeyDelimiter;

            return Volatile.Read(ref _data)
                .Where(kv => kv.Key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                .Select(kv => Segment(kv.Key, prefix.Length))
                .Concat(earlierKeys)
                .OrderBy(k => k, ConfigurationKeyComparer.Instance);
        }

        private string Segment(string key, int prefixLength)
        {
            var indexOf = key.IndexOf(ConfigurationPath.KeyDelimiter, prefixLength, StringComparison.OrdinalIgnoreCase);
            return indexOf < 0 ? key.Substring(prefixLength) : key.Substring(prefixLength, indexOf - prefixLength);
        }
    }
}
