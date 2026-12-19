using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace SpUtilities.Tools
{
    internal static class ContentLoader
    {
        private static readonly Dictionary<string, UnityEngine.Object> Cache =
            new Dictionary<string, UnityEngine.Object>(StringComparer.OrdinalIgnoreCase);

        private static AssetBundle _bundle;
        private static Stream _bundleStream;
        private static bool _loadAttempted;

        public static T LoadContent<T>(string contentName) where T : UnityEngine.Object
        {
            if (string.IsNullOrWhiteSpace(contentName)) return null;

            if (Cache.TryGetValue(contentName, out UnityEngine.Object cached))
                return cached as T;

            if (!EnsureBundle()) return null;

            T asset = _bundle.LoadAsset<T>(contentName);
            if (asset == null)
            {
                Logging.Warning($"Bundle '{Constants.BundlePath}' has no asset named '{contentName}'.");
                return null;
            }

            Cache[contentName] = asset;
            return asset;
        }

        private static bool EnsureBundle()
        {
            if (_bundle != null) return true;
            if (_loadAttempted) return false;
            _loadAttempted = true;

            _bundleStream = Assembly.GetExecutingAssembly().GetManifestResourceStream(Constants.BundlePath);
            if (_bundleStream == null)
            {
                Logging.Error($"embedded resource '{Constants.BundlePath}' missing, forearm UI won't load");
                return false;
            }

            _bundle = AssetBundle.LoadFromStream(_bundleStream);
            if (_bundle == null)
            {
                Logging.Error($"Failed to open asset bundle '{Constants.BundlePath}'.");
                _bundleStream.Dispose();
                _bundleStream = null;
                return false;
            }

            return true;
        }
    }
}
