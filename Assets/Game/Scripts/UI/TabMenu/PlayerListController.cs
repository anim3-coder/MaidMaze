using System.Collections.Generic;
using Mirror;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

/// <summary>
/// UI-контроллер списка игроков для Tab-меню (Mirror).
/// Изначально скрыт. Открывается/закрывается по Tab (New Input System).
/// </summary>
[RequireComponent(typeof(UIDocument))]
public class PlayerListController : MonoBehaviour
{
    [Header("Assets")]
    [Tooltip("UXML одного элемента списка (PlayerEntry.uxml)")]
    [SerializeField] private VisualTreeAsset playerEntryTemplate;

    [Header("Refresh")]
    [Tooltip("Интервал поллинга, чтобы подхватывать SyncVar-имена без событий.")]
    [SerializeField, Min(0.05f)] private float refreshInterval = 0.3f;

    private VisualElement container;
    private ListView listView;
    private InputAction toggleAction;

    private readonly List<Player> players = new();
    private float nextRefreshTime;
    private bool isVisible;

    private void Awake()
    {
        var doc = GetComponent<UIDocument>();
        var root = doc.rootVisualElement;

        container = root.Q<VisualElement>("player-list-container");
        listView = root.Q<ListView>("player-list-view");

        if (listView != null)
        {
            listView.makeItem = MakeItem;
            listView.bindItem = BindItem;
            listView.itemsSource = players; // держим ссылку на свой список
        }

        SetVisible(false); // изначально скрыт

        // New Input System — создаём экшен в коде
        toggleAction = new InputAction("TogglePlayerList", InputActionType.Button);
        toggleAction.AddBinding("<Keyboard>/tab");
        toggleAction.performed += _ => Toggle();
    }

    private void OnEnable()
    {
        toggleAction?.Enable();

        NetworkClient.OnConnectedEvent += OnConnected;
        NetworkClient.OnDisconnectedEvent += OnDisconnected;
    }

    private void OnDisable()
    {
        toggleAction?.Disable();

        NetworkClient.OnConnectedEvent -= OnConnected;
        NetworkClient.OnDisconnectedEvent -= OnDisconnected;
    }

    private void OnDestroy() => toggleAction?.Dispose();

    private void Update()
    {
        // Имена приходят через SyncVar-хук, публичного события нет — поллим,
        // пока меню открыто (игроков в лобби мало, это дешево).
        if (isVisible && Time.unscaledTime >= nextRefreshTime)
        {
            nextRefreshTime = Time.unscaledTime + refreshInterval;
            Refresh();
        }
    }

    // ---------- Публичное API ----------

    public void Toggle() => SetVisible(!isVisible);
    public void Show() => SetVisible(true);
    public void Hide() => SetVisible(false);

    // ---------- Внутреннее ----------

    private void SetVisible(bool visible)
    {
        if (container == null) return;
        isVisible = visible;
        container.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        if (visible) Refresh();
    }

    private void Refresh()
    {
        if (listView == null) return;

        players.Clear();
        var all = FindObjectsByType<Player>();
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null) players.Add(all[i]);
        }
        players.Sort((a, b) => a.netId.CompareTo(b.netId));

        listView.RefreshItems();
    }

    private VisualElement MakeItem()
    {
        if (playerEntryTemplate == null)
        {
            Debug.LogError("[PlayerListController] playerEntryTemplate не назначен.", this);
            return new Label("N/A");
        }
        return playerEntryTemplate.Instantiate();
    }

    private void BindItem(VisualElement element, int index)
    {
        if (index < 0 || index >= players.Count) return;
        var p = players[index];

        var nameLabel = element.Q<Label>("player-name-label");
        var statusLabel = element.Q<Label>("player-status-label");

        if (nameLabel != null)
            nameLabel.text = string.IsNullOrEmpty(p.Name) ? $"Player {p.netId}" : p.Name;

        if (statusLabel != null)
        {
            // TODO: когда в Player появится SyncVar isReady — заменить на:
            //   statusLabel.text = p.IsReady ? "Готов" : "Не готов";
            statusLabel.text = p.isLocalPlayer ? "Вы" : "В сети";
        }
    }

    private void OnObjectSpawned(NetworkIdentity identity)
    {
        if (isVisible && identity != null && identity.GetComponent<Player>() != null)
            Refresh();
    }

    private void OnObjectDestroyed(NetworkIdentity identity)
    {
        if (identity != null && identity.GetComponent<Player>() != null)
            Refresh();
    }

    private void OnConnected() { if (isVisible) Refresh(); }
    private void OnDisconnected() { Refresh(); }
}