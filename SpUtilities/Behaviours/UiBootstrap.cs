using UnityEngine;

namespace SpUtilities;

public class UiBootstrap : MonoBehaviour
{
    public static UiBootstrap Instance { get; private set; }

    public GameObject UiObject { get; private set; }

    private ExpandController _expand;
    private UINetworkManager _network;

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
            Logging.Error($"Could not load the '{Constants.UiPrefabName}' prefab, so no forearm UI was created.");
            return;
        }

        UiObject = Instantiate(prefab);
        UiObject.name = Constants.UiPrefabName;
        UiObject.transform.localScale = Constants.UiScale;
        UiObject.SetActive(true);

        _expand = gameObject.AddComponent<ExpandController>();
        _expand.Initialize(UiObject);

        _network = gameObject.AddComponent<UINetworkManager>();
        _network.Initialize(_expand);
        _expand.OnStateChanged += _network.OnUiStateChanged;

        gameObject.AddComponent<RingColorController>().Initialize(UiObject);

        gameObject.AddComponent<MediaBridge>();

        ModRunner runner = gameObject.AddComponent<ModRunner>();
        runner.Initialize(_expand);

        PageSystem pages = gameObject.AddComponent<PageSystem>();
        pages.Initialize(UiObject, _expand);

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
