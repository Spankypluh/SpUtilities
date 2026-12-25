using SpUtilities.Tools;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace SpUtilities.Models.UI
{
    internal sealed class FriendRow
    {
        private readonly GameObject _root;
        private readonly Text _name;
        private readonly Text _status;
        private string _nameValue;
        private string _statusValue;
        private Color _statusColor;
        private bool _active;

        public FriendRow(Transform root)
        {
            _root = root.gameObject;
            _name = ResolveText(root, "Name");
            _status = ResolveText(root, "Status");
            _active = _root.activeSelf;
        }

        public void SetName(string value)
        {
            if (_name == null) return;
            if (string.Equals(_nameValue, value, StringComparison.Ordinal)) return;

            _nameValue = value;
            _name.text = value;
        }

        public void SetStatus(string value, Color color)
        {
            if (_status == null) return;

            if (!string.Equals(_statusValue, value, StringComparison.Ordinal))
            {
                _statusValue = value;
                _status.text = value;
            }

            if (_statusColor != color)
            {
                _statusColor = color;
                _status.color = color;
            }
        }

        public void SetActive(bool active)
        {
            if (_active == active) return;
            _active = active;
            _root.SetActive(active);
        }

        private static Text ResolveText(Transform root, string name)
        {
            Transform node = NameUtils.FindChildRecursive(root, name);
            if (node == null) return null;

            Text text = node.GetComponent<Text>();
            if (text != null) return text;

            return node.GetComponentInChildren<Text>(true);
        }
    }
}
