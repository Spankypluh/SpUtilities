using SpUtilities.Tools;
using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace SpUtilities.Behaviours
{
    internal sealed class VersionWarning : MonoBehaviour
    {
        private const string LatestVersionUrl = "https://raw.githubusercontent.com/Spankypluh/SpUtilities/main/LatestVersion.txt";
        private const string ReleasesUrl = "https://github.com/Spankypluh/SpUtilities/releases/tag/v";

        public static bool Showing { get; private set; }

        private GameObject _root;
        private Text _version;
        private TextMeshProUGUI _versionTmp;
        private Text _github;
        private TextMeshProUGUI _githubTmp;

        public void Initialize(GameObject uiObject)
        {
            Transform root = NameUtils.FindChildRecursive(uiObject != null ? uiObject.transform : null, "WrongVersion");
            if (root == null)
            {
                Logging.Warning("no 'WrongVersion' under the UI, version check off");
                return;
            }

            _root = root.gameObject;
            BindText(root, "Version", out _version, out _versionTmp);
            BindText(root, "Github", out _github, out _githubTmp);
            _root.SetActive(false);

            if ((_version == null && _versionTmp == null) || (_github == null && _githubTmp == null))
                Logging.Warning("'WrongVersion' is missing its Version or Github text");

            StartCoroutine(CheckVersion());
        }

        public static void Hide(Transform uiRoot)
        {
            Transform found = NameUtils.FindChildRecursive(uiRoot, "WrongVersion");
            if (found != null)
                found.gameObject.SetActive(false);
        }

        private IEnumerator CheckVersion()
        {
            using UnityWebRequest request = UnityWebRequest.Get(LatestVersionUrl);
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Logging.Warning($"version check failed: {request.error}");
                yield break;
            }

            string latest = request.downloadHandler.text.Trim();
            if (latest.StartsWith("v", StringComparison.OrdinalIgnoreCase))
                latest = latest.Substring(1);

            if (!Version.TryParse(latest, out Version latestVersion))
            {
                Logging.Warning($"version check could not parse '{latest}'");
                yield break;
            }

            if (!Version.TryParse(PluginInfo.Version, out Version installed) || latestVersion <= installed)
                yield break;

            Warn(latest);
        }

        private void Warn(string latest)
        {
            SetPair(_version, _versionTmp, $"<color=#FF0000>{PluginInfo.Version}</color> > <color=#00FF00>{latest}</color>");
            SetPair(_github, _githubTmp, ReleasesUrl + latest);

            Showing = true;

            if (_root != null)
                _root.SetActive(true);
        }

        private static void BindText(Transform root, string childName, out Text text, out TextMeshProUGUI tmp)
        {
            Transform found = NameUtils.FindChildRecursive(root, childName);
            text = null;
            tmp = null;

            if (found == null) return;

            text = found.GetComponent<Text>() ?? found.GetComponentInChildren<Text>(true);
            if (text == null)
                tmp = found.GetComponent<TextMeshProUGUI>() ?? found.GetComponentInChildren<TextMeshProUGUI>(true);
        }

        private static void SetPair(Text text, TextMeshProUGUI tmp, string value)
        {
            if (text != null)
            {
                text.text = value;
                return;
            }

            if (tmp != null)
                tmp.text = value;
        }
    }
}
