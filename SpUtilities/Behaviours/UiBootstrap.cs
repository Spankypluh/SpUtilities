using SpUtilities.Behaviours.Networking;
using SpUtilities.Pages;
using SpUtilities.Tools;
using UnityEngine;

namespace SpUtilities.Behaviours
{
    internal class UiBootstrap : MonoBehaviour
    {
        public static UiBootstrap Instance { get; private set; }

        public GameObject UiObject { get; private set; }

        private ExpandController _expand;
        private NetworkedUI _network;

        public void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        public void Start() => BuildUi();

        private void BuildUi()
        {
            GameObject prefab = ContentLoader.LoadContent<GameObject>(Constants.UiPrefabName);
            if (prefab == null)
            {
                Logging.Error($"couldn't load the '{Constants.UiPrefabName}' prefab, no UI");
                return;
            }

            UiObject = Instantiate(prefab);
            UiObject.name = Constants.UiPrefabName;
            UiObject.transform.localScale = Constants.UiScale;
            UiObject.SetActive(true);

            _expand = gameObject.AddComponent<ExpandController>();
            _expand.Initialize(UiObject);

            MessageMenu.Bind(UiObject);

            gameObject.AddComponent<VersionWarning>().Initialize(UiObject);

            gameObject.AddComponent<RingColorController>().Initialize(UiObject);

            gameObject.AddComponent<MediaBridge>();

            ModRunner runner = gameObject.AddComponent<ModRunner>();
            runner.Initialize(_expand);

            BaseHandler pages = gameObject.AddComponent<BaseHandler>();
            pages.Initialize(UiObject, _expand);

            _network = gameObject.AddComponent<NetworkedUI>();
            _network.Initialize(_expand, pages, pages.FindPage<MainPage>());
            _expand.OnStateChanged += _network.OnUiStateChanged;

            gameObject.AddComponent<DotIndicator>().Initialize(UiObject, pages);

            gameObject.AddComponent<DesktopControls>().Initialize(_expand, pages);
        }

        public void OnDestroy()
        {
            if (Instance == this)
                Instance = null;

            if (_expand != null && _network != null)
                _expand.OnStateChanged -= _network.OnUiStateChanged;

            if (UiObject != null)
                Destroy(UiObject);
        }
    }
}
