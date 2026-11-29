using TriInspector;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(PanelRenderer))]
public class UIMenu : MonoBehaviour
{
    [SerializeField, RequiredGet(IncludeSelf = true)] private PanelRenderer doc;
    [SerializeField] private UISettings settings;
    [SerializeField] private UIPlayMenu menu;
    private VisualElement ui;

    private Button playButton;
    private Button tutorialButton;
    private Button settingsButton;
    private Button quitButton;

    private static string _defaultOnlineScene;
    private static int _defaultMaxConnections = -1;

    private void OnEnable()
    {
        doc.RegisterUIReloadCallback(OnUIReload);
    }

    private void OnDisable()
    {
        doc.UnregisterUIReloadCallback(OnUIReload);
    }

    private void OnUIReload(PanelRenderer renderer, VisualElement rootElement, int v)
    {
        if (NetGame.singleton != null)
        {
            if (string.IsNullOrEmpty(_defaultOnlineScene))
                _defaultOnlineScene = NetGame.singleton.onlineScene;
            else
                NetGame.singleton.onlineScene = _defaultOnlineScene;

            if (_defaultMaxConnections < 0)
                _defaultMaxConnections = NetGame.singleton.maxConnections;
            else
                NetGame.singleton.maxConnections = _defaultMaxConnections;
        }

        ui = rootElement;
        playButton = ui.Q<Button>("Play");
        tutorialButton = ui.Q<Button>("Tutorial");
        settingsButton = ui.Q<Button>("Settings");
        quitButton = ui.Q<Button>("Quit");

        playButton.clicked += OnPlay;
        if (tutorialButton != null) tutorialButton.clicked += OnTutorial;
        settingsButton.clicked += OnSettings;
        quitButton.clicked += OnQuit;
    }

    private void OnDestroy()
    {
        if (playButton != null) playButton.clicked -= OnPlay;
        if (tutorialButton != null) tutorialButton.clicked -= OnTutorial;
        if (settingsButton != null) settingsButton.clicked -= OnSettings;
        if (quitButton != null) quitButton.clicked -= OnQuit;
    }

    private void OnPlay()
    {
        menu.SetEnable(true);
    }

    private void OnTutorial()
    {
        if (NetGame.singleton == null) return;

        if (NetGame.IsInitLRM && NetGame.LRM != null)
        {
            NetGame.LRM.serverName = "Tutorial";
            NetGame.LRM.maxServerPlayers = 1;
            NetGame.LRM.isPublicServer = false;
        }

        NetGame.singleton.maxConnections = 1;
        NetGame.singleton.onlineScene = "Tutorial";
        NetGame.singleton.StartHost();
    }

    private void OnSettings()
    {
        settings.SetEnable(true);
    }

    private void OnQuit()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}