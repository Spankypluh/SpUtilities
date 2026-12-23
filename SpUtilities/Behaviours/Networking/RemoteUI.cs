using Photon.Realtime;
using SpUtilities.Tools;
using UnityEngine;

namespace SpUtilities.Behaviours.Networking
{
    internal class RemoteUI : MonoBehaviour
    {
        private ExpandController _expand;
        private BaseHandler _pages;
        private MirrorInfo _info;

        public static RemoteUI Create(Transform forearm, Player owner, bool isOpen)
        {
            GameObject prefab = ContentLoader.LoadContent<GameObject>(Constants.UiPrefabName);
            if (prefab == null || forearm == null || owner == null) return null;

            GameObject instance = Instantiate(prefab);
            instance.name = "SpUI_Mirror";
            instance.SetActive(true);

            RemoteUI ui = instance.AddComponent<RemoteUI>();
            ui.Initialize(forearm, owner, isOpen);
            return ui;
        }

        private void Initialize(Transform forearm, Player owner, bool isOpen)
        {
            _info = new MirrorInfo { Owner = owner };

            _expand = gameObject.AddComponent<ExpandController>();
            _expand.InitializeMirror(gameObject, forearm, _info, isOpen);

            _pages = gameObject.AddComponent<BaseHandler>();
            _pages.Initialize(gameObject, _expand);

            gameObject.AddComponent<DotIndicator>().Initialize(gameObject, _pages);
            gameObject.AddComponent<RingColorController>().InitializeMirror(gameObject, owner);

            MessageMenu.Hide(transform);
            VersionWarning.Hide(transform);
        }

        public void SetOpen(bool open) => _expand?.SetOpen(open);

        public void ApplyPage(int page)
        {
            _info.Page = page;
            _pages?.SetPage(page);
        }

        public void ApplySelection(int modIndex) => _info.SelectedMod = modIndex;

        public void ApplyModOn(bool modOn) => _info.SelectedModOn = modOn;

        internal void ApplyMedia(MediaBridge.Session session) => _info.Media = session;
    }
}
