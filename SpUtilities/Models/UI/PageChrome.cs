using UnityEngine;
using UnityEngine.UI;

namespace SpUtilities.Models.UI
{
    internal sealed class PageChrome
    {
        private readonly Text _header;
        private readonly Text _description;

        public PageChrome(Transform pageRoot)
        {
            _header = PageParts.FindHeader(pageRoot);
            _description = PageParts.FindDescription(pageRoot);
        }

        public void SetTitle(string title)
        {
            if (_header != null && !string.IsNullOrEmpty(title))
                _header.text = title;
        }

        public void SetDescription(string description)
        {
            if (_description != null && description != null)
                _description.text = description;
        }
    }
}
