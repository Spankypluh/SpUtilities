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
        private static Sprite[] _allSprites;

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

        public static Sprite FindSprite(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;

            if (Cache.TryGetValue(name, out UnityEngine.Object cached) && cached is Sprite cachedSprite)
                return cachedSprite;

            EnsureAllSprites();

            for (int i = 0; i < _allSprites.Length; i++)
            {
                Sprite candidate = _allSprites[i];
                if (candidate == null || !NamesMatch(candidate.name, name)) continue;

                Cache[name] = candidate;
                return candidate;
            }

            return null;
        }

        private static void EnsureAllSprites()
        {
            if (_allSprites != null) return;

            if (!EnsureBundle())
            {
                _allSprites = Array.Empty<Sprite>();
                return;
            }

            _allSprites = _bundle.LoadAllAssets<Sprite>();
        }

        private static bool NamesMatch(string assetName, string requested)
        {
            if (string.Equals(assetName, requested, StringComparison.OrdinalIgnoreCase)) return true;
            return string.Equals(Normalize(assetName), Normalize(requested), StringComparison.OrdinalIgnoreCase);
        }

        private static string Normalize(string value) =>
            value.Replace(" ", string.Empty).Replace("_", string.Empty).Replace("-", string.Empty);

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
