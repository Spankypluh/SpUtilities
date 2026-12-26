using Photon.Pun;
using SpUtilities.Models;
using SpUtilities.Models.UI;
using SpUtilities.Pages;
using SpUtilities.Tools;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace SpUtilities.Behaviours
{
    internal class BaseHandler : MonoBehaviour
    {
        private static readonly List<PageEntry> PageList =
        [
            new PageEntry("Main", "Main", "Created by Spanky (0m3rta_.)", typeof(MainPage)),
            new PageEntry("Scoreboard", "Scoreboard", "Players in this room.", typeof(Scoreboard)),
            new PageEntry("Media", "Media", "Controls the system media player: now playing, timeline and transport.", typeof(MediaPage), "Scoreboard"),
            new PageEntry("Friends", "Friends", "Your Gorilla Tag friends.", typeof(FriendsPage)),
        ];

        private readonly List<Transform> _roots = [];
        private readonly List<IUIPage> _pages = [];

        private readonly PressDetector _moveDown = new();
        private readonly PressDetector _moveUp = new();
        private readonly PressDetector _select = new();
        private readonly PressDetector _cyclePage = new();
        private readonly PressDetector _roomInfo = new();

        private ExpandController _expand;
        private Transform _overlayRoot;
        private RoomInfo _overlayPage;
        private int _current;
        private int _scoreboardIndex = -1;
        private bool _frozen;
        private bool _overlayShown;

        public int CurrentPage => _current;
        public int PageCount => _roots.Count;

        public void Initialize(GameObject uiObject, ExpandController expand)
        {
            _expand = expand;
            if (uiObject == null) return;

            Transform canvas = NameUtils.FindChildRecursive(uiObject.transform, Constants.CanvasName);
            if (canvas == null)
            {
                Logging.Warning($"no '{Constants.CanvasName}' under the UI, pages won't show");
                return;
            }

            for (int i = 0; i < PageList.Count; i++)
                RegisterPage(uiObject, canvas, PageList[i]);

            RegisterOverlay(uiObject, canvas);
            HideStrayRoots(canvas);
            SetPage(0);
        }

        private void RegisterOverlay(GameObject uiObject, Transform canvas)
        {
            Transform root = NameUtils.FindChildRecursive(canvas, "RoomInfo");
            if (root == null || _roots.Contains(root)) return;

            _overlayRoot = root;
            _overlayPage = root.GetComponent<RoomInfo>() ?? root.gameObject.AddComponent<RoomInfo>();
            _overlayPage.Initialize(uiObject, _expand);
            root.gameObject.SetActive(false);
        }

        public T FindPage<T>() where T : Component
        {
            for (int i = 0; i < _roots.Count; i++)
            {
                Transform root = _roots[i];
                if (root == null) continue;

                T found = root.GetComponentInChildren<T>(true);
                if (found != null) return found;
            }

            return null;
        }

        public void SetPage(int index)
        {
            int count = _roots.Count;
            if (count == 0) return;

            _overlayShown = false;
            _current = ((index % count) + count) % count;
            ApplyActiveStates();
        }

        private void ApplyActiveStates()
        {
            bool showOverlay = _overlayShown && _current == _scoreboardIndex && PhotonNetwork.InRoom;

            for (int i = 0; i < _roots.Count; i++)
            {
                if (_roots[i] != null)
                {
                    bool active = !_frozen && i == _current && !(showOverlay && i == _scoreboardIndex);
                    _roots[i].gameObject.SetActive(active);
                }
            }

            if (_overlayRoot != null)
                _overlayRoot.gameObject.SetActive(!_frozen && showOverlay);
        }

        private void CycleNext()
        {
            if (_roots.Count < 2) return;
            SetPage(_current + 1);
        }

        private void Update()
        {
            bool freeze = MessageMenu.Blocked && _expand != null && !_expand.IsMirror;
            if (freeze != _frozen)
            {
                _frozen = freeze;
                ApplyActiveStates();
            }

            if (_expand == null || _expand.IsMirror || !_expand.IsOpen || MessageMenu.Blocked)
            {
                _moveDown.Release();
                _moveUp.Release();
                _select.Release();
                _cyclePage.Release();
                _roomInfo.Release();
                return;
            }

            bool infoKey = ControllerInput.SecondaryHeld(XRNode.LeftHand) || DesktopKeys.Pressed(KeyCode.R);
            if (_roomInfo.Pressed(infoKey) && _current == _scoreboardIndex && _overlayRoot != null)
            {
                if (_overlayShown || PhotonNetwork.InRoom)
                {
                    _overlayShown = !_overlayShown;
                    ApplyActiveStates();
                }
            }

            if (_overlayShown && !PhotonNetwork.InRoom)
            {
                _overlayShown = false;
                ApplyActiveStates();
            }

            if (_cyclePage.Pressed(ControllerInput.TriggerHeld(XRNode.LeftHand)))
                CycleNext();

            if (_moveDown.Pressed(ControllerInput.GripHeld(XRNode.RightHand)))
                CurrentPageComponent()?.Move(1);

            if (_moveUp.Pressed(ControllerInput.GripHeld(XRNode.LeftHand)))
                CurrentPageComponent()?.Move(-1);

            if (_select.Pressed(ControllerInput.TriggerHeld(XRNode.RightHand)))
                CurrentPageComponent()?.Activate();
        }

        private IUIPage CurrentPageComponent() =>
            _current >= 0 && _current < _pages.Count ? _pages[_current] : null;

        private void RegisterPage(GameObject uiObject, Transform canvas, PageEntry entry)
        {
            Transform root = NameUtils.FindChildRecursive(canvas, entry.Root)
                ?? CreatePageRoot(canvas, entry);

            if (_roots.Contains(root)) return;

            _roots.Add(root);

            if (entry.Type == typeof(Scoreboard)) _scoreboardIndex = _roots.Count - 1;

            Component page = root.GetComponent(entry.Type) ?? root.gameObject.AddComponent(entry.Type);
            if (page is IUIPage uiPage)
            {
                uiPage.Initialize(uiObject, _expand);
                _pages.Add(uiPage);
            }
            else
            {
                _pages.Add(null);
                Logging.Warning($"'{entry.Type.Name}' is not an IUIPage, skipping input");
            }

            PageChrome chrome = new PageChrome(root);
            chrome.SetTitle(entry.Title);

            if (entry.Description != null)
                chrome.SetDescription(entry.Description);
        }

        private static Transform CreatePageRoot(Transform canvas, PageEntry entry)
        {
            Transform template = string.IsNullOrEmpty(entry.Template)
                ? null
                : NameUtils.FindChildRecursive(canvas, entry.Template);

            if (template != null)
                return ClonePage(canvas, entry.Root, template);

            Transform created = new GameObject(entry.Root, typeof(RectTransform)).transform;
            created.SetParent(canvas, false);

            Transform sibling = FindSiblingPage(canvas);
            if (sibling != null && sibling is RectTransform siblingRect && created is RectTransform createdRect)
            {
                createdRect.anchorMin = siblingRect.anchorMin;
                createdRect.anchorMax = siblingRect.anchorMax;
                createdRect.pivot = siblingRect.pivot;
                createdRect.sizeDelta = siblingRect.sizeDelta;
                createdRect.anchoredPosition = siblingRect.anchoredPosition;
            }

            return created;
        }

        private static Transform ClonePage(Transform canvas, string name, Transform template)
        {
            GameObject clone = Instantiate(template.gameObject, canvas);
            clone.name = name;

            foreach (MonoBehaviour behaviour in clone.GetComponents<MonoBehaviour>())
            {
                if (behaviour is IUIPage)
                    DestroyImmediate(behaviour);
            }

            return clone.transform;
        }

        private static Transform FindSiblingPage(Transform canvas)
        {
            for (int i = 0; i < canvas.childCount; i++)
            {
                Transform child = canvas.GetChild(i);
                if (child is RectTransform) return child;
            }

            return null;
        }

        private void HideStrayRoots(Transform canvas)
        {
            for (int i = 0; i < canvas.childCount; i++)
            {
                Transform child = canvas.GetChild(i);
                if (child != null && !_roots.Contains(child))
                    child.gameObject.SetActive(false);
            }
        }
    }
}
