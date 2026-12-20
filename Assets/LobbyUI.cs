using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Controls both the main menu (nickname, skin selector, offline bots warmup, online play)
/// and the online Photon lobby panel.
/// </summary>
public class LobbyUI : MonoBehaviourPunCallbacks
{
    [Header("Paneles")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject onlineLobbyPanel;
    [SerializeField] private GameObject botSetupPanel;

    [Header("Menú Principal")]
    [SerializeField] private TMP_InputField nicknameInputField;
    [SerializeField] private Button prevSkinButton;
    [SerializeField] private Button nextSkinButton;
    [SerializeField] private TMP_Text skinText;
    [SerializeField] private Image skinPreviewImage;
    [SerializeField] private Sprite[] skinPreviewSprites = new Sprite[4];
    [SerializeField] private Button offlineBotsButton;
    [SerializeField] private Button playOnlineButton;

    [Header("Selector de Bots (Calentamiento Local)")]
    [SerializeField] private TMP_Text botCountText;
    [SerializeField] private Button decreaseBotsButton;
    [SerializeField] private Button increaseBotsButton;
    [SerializeField] private Button confirmBotsButton;
    [SerializeField] private Button cancelBotsButton;

    [Header("Botones del Lobby Online")]
    [SerializeField] private Button createRoomButton;
    [SerializeField] private Button joinRoomButton;
    [SerializeField] private Button startGameButton;
    [SerializeField] private Button backToMenuButton;

    [Header("Rellenar con Bots (Online - Solo Master)")]
    [SerializeField] private Toggle fillWithBotsToggle;
    [SerializeField] private GameObject onlineBotTargetPanel;
    [SerializeField] private TMP_Text onlineBotTargetText;
    [SerializeField] private Button decreaseOnlineBotTargetButton;
    [SerializeField] private Button increaseOnlineBotTargetButton;

    [Header("UI de Estado")]
    [SerializeField] private TMP_Text statusText;

    [Header("Configuración")]
    [SerializeField] private byte maxPlayers = NetworkManager.MaxPlayersPerRoom;
    [SerializeField] private string gameSceneName = "SampleScene";

    [Header("Audio UI")]
    [SerializeField] private AudioSource uiAudioSource;
    [SerializeField] private AudioClip clickClip;

    private bool suppressNextLeftRoomStatus;
    private bool suppressToggleCallback;

    private void Awake()
    {
        Time.timeScale = 1f;
        maxPlayers = NetworkManager.MaxPlayersPerRoom;

        if (prevSkinButton != null) prevSkinButton.onClick.AddListener(SelectPreviousSkin);
        if (nextSkinButton != null) nextSkinButton.onClick.AddListener(SelectNextSkin);
        if (offlineBotsButton != null) offlineBotsButton.onClick.AddListener(OpenBotSetup);
        if (playOnlineButton != null) playOnlineButton.onClick.AddListener(OpenOnlineLobby);

        if (decreaseBotsButton != null) decreaseBotsButton.onClick.AddListener(DecreaseBotCount);
        if (increaseBotsButton != null) increaseBotsButton.onClick.AddListener(IncreaseBotCount);
        if (confirmBotsButton != null) confirmBotsButton.onClick.AddListener(StartOfflineBotsMatch);
        if (cancelBotsButton != null) cancelBotsButton.onClick.AddListener(CloseBotSetup);

        if (createRoomButton != null) createRoomButton.onClick.AddListener(CreateRoom);
        if (joinRoomButton != null) joinRoomButton.onClick.AddListener(JoinRandomRoom);
        if (backToMenuButton != null) backToMenuButton.onClick.AddListener(BackToMainMenu);

        if (fillWithBotsToggle != null) fillWithBotsToggle.onValueChanged.AddListener(OnOnlineFillWithBotsChanged);
        if (decreaseOnlineBotTargetButton != null) decreaseOnlineBotTargetButton.onClick.AddListener(DecreaseOnlineBotTarget);
        if (increaseOnlineBotTargetButton != null) increaseOnlineBotTargetButton.onClick.AddListener(IncreaseOnlineBotTarget);
        if (nicknameInputField != null) nicknameInputField.onSelect.AddListener(OnNicknameFieldSelected);

        FindStartGameButton();
    }

    private void Start()
    {
        Time.timeScale = 1f;
        FindStartGameButton();
        HookAllButtonSounds();
        GameManager.IsOfficialMatchRunning = false;
        SetLobbyButtonsInteractable(false);

        if (nicknameInputField != null)
        {
            string initialName = !string.IsNullOrWhiteSpace(PhotonNetwork.NickName)
                ? PhotonNetwork.NickName
                : GameSession.PlayerNickname;
            nicknameInputField.text = string.IsNullOrWhiteSpace(initialName) ? "Jugador" : initialName;
        }

        UpdateSkinUI();
        UpdateBotCountUI();
        UpdateOnlineBotFillUI();

        if (PhotonNetwork.InRoom)
        {
            ShowOnlineLobbyPanel();
            RefreshUI();
        }
        else
        {
            GameSession.IsOfflineBotsMode = false;
            ShowMainMenuPanel();
        }
    }

        private void HookAllButtonSounds()
    {
        foreach (Button btn in GetComponentsInChildren<Button>(true))
        {
            if (btn == null) continue;
            btn.onClick.RemoveListener(PlayUiClick);
            btn.onClick.AddListener(PlayUiClick);
        }
    }

    private void PlayUiClick()
    {
        if (uiAudioSource != null && clickClip != null)
        {
            uiAudioSource.PlayOneShot(clickClip);
        }
    }

    private void OnDestroy()
    {
        if (prevSkinButton != null) prevSkinButton.onClick.RemoveListener(SelectPreviousSkin);
        if (nextSkinButton != null) nextSkinButton.onClick.RemoveListener(SelectNextSkin);
        if (offlineBotsButton != null) offlineBotsButton.onClick.RemoveListener(OpenBotSetup);
        if (playOnlineButton != null) playOnlineButton.onClick.RemoveListener(OpenOnlineLobby);

        if (decreaseBotsButton != null) decreaseBotsButton.onClick.RemoveListener(DecreaseBotCount);
        if (increaseBotsButton != null) increaseBotsButton.onClick.RemoveListener(IncreaseBotCount);
        if (confirmBotsButton != null) confirmBotsButton.onClick.RemoveListener(StartOfflineBotsMatch);
        if (cancelBotsButton != null) cancelBotsButton.onClick.RemoveListener(CloseBotSetup);

        if (createRoomButton != null) createRoomButton.onClick.RemoveListener(CreateRoom);
        if (joinRoomButton != null) joinRoomButton.onClick.RemoveListener(JoinRandomRoom);
        if (backToMenuButton != null) backToMenuButton.onClick.RemoveListener(BackToMainMenu);
        if (startGameButton != null) startGameButton.onClick.RemoveListener(StartGame);

        if (fillWithBotsToggle != null) fillWithBotsToggle.onValueChanged.RemoveListener(OnOnlineFillWithBotsChanged);
        if (decreaseOnlineBotTargetButton != null) decreaseOnlineBotTargetButton.onClick.RemoveListener(DecreaseOnlineBotTarget);
        if (increaseOnlineBotTargetButton != null) increaseOnlineBotTargetButton.onClick.RemoveListener(IncreaseOnlineBotTarget);
        if (nicknameInputField != null) nicknameInputField.onSelect.RemoveListener(OnNicknameFieldSelected);
    }

    private void ShowMainMenuPanel()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        if (onlineLobbyPanel != null) onlineLobbyPanel.SetActive(false);
        CloseBotSetup();
    }

    private void ShowOnlineLobbyPanel()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (botSetupPanel != null) botSetupPanel.SetActive(false);
        if (onlineLobbyPanel != null) onlineLobbyPanel.SetActive(true);
        UpdateOnlineBotFillUI();
    }

    public void SelectPreviousSkin()
    {
        GameSession.SetSelectedSkinIndex(GameSession.SelectedSkinIndex - 1);
        UpdateSkinUI();
    }

    public void SelectNextSkin()
    {
        GameSession.SetSelectedSkinIndex(GameSession.SelectedSkinIndex + 1);
        UpdateSkinUI();
    }

    private void UpdateSkinUI()
    {
        int index = GameSession.NormalizeSkinIndex(GameSession.SelectedSkinIndex);
        if (skinText != null)
        {
            string[] animalNames = { "Gato", "Zorro", "Mapache", "Pajaro" };
            int nameIndex = Mathf.Clamp(index, 0, animalNames.Length - 1);
            skinText.text = $"Personaje: {animalNames[nameIndex]}";
        }

        if (skinPreviewImage != null)
        {
            if (skinPreviewSprites != null && index >= 0 && index < skinPreviewSprites.Length && skinPreviewSprites[index] != null)
            {
                skinPreviewImage.sprite = skinPreviewSprites[index];
                skinPreviewImage.color = Color.white;
                skinPreviewImage.preserveAspect = true;
            }
            else
            {
                skinPreviewImage.color = GameSession.GetSkinColor(index);
            }
        }
    }

    public void OpenBotSetup()
    {
        SaveNicknameFromInput();
        if (botSetupPanel != null) botSetupPanel.SetActive(true);
        if (offlineBotsButton != null) offlineBotsButton.gameObject.SetActive(false);
        if (playOnlineButton != null) playOnlineButton.gameObject.SetActive(false);
        UpdateBotCountUI();
    }

    public void CloseBotSetup()
    {
        if (botSetupPanel != null) botSetupPanel.SetActive(false);
        if (offlineBotsButton != null) offlineBotsButton.gameObject.SetActive(true);
        if (playOnlineButton != null) playOnlineButton.gameObject.SetActive(true);
    }

    public void DecreaseBotCount()
    {
        GameSession.SetOfflineBotCount(GameSession.OfflineBotCount - 1);
        UpdateBotCountUI();
    }

    public void IncreaseBotCount()
    {
        GameSession.SetOfflineBotCount(GameSession.OfflineBotCount + 1);
        UpdateBotCountUI();
    }

    private void UpdateBotCountUI()
    {
        int botCount = Mathf.Clamp(GameSession.OfflineBotCount, 0, 3);
        GameSession.SetOfflineBotCount(botCount);

        if (botCountText != null)
        {
            botCountText.text = $"Bots totales: {botCount}";
        }

        if (decreaseBotsButton != null)
        {
            decreaseBotsButton.interactable = botCount > 0;
        }

        if (increaseBotsButton != null)
        {
            increaseBotsButton.interactable = botCount < 3;
        }
    }

    public void OnOnlineFillWithBotsChanged(bool isOn)
    {
        if (suppressToggleCallback)
        {
            return;
        }
        PlayUiClick();

        GameSession.SetOnlineFillWithBots(isOn);
        SyncOnlineBotConfigToRoom();
        UpdateOnlineBotFillUI();
        UpdateStartGameButtonState();
    }

    public void DecreaseOnlineBotTarget()
    {
        GameSession.SetOnlineBotTargetPlayers(GameSession.OnlineBotTargetPlayers - 1);
        SyncOnlineBotConfigToRoom();
        UpdateOnlineBotFillUI();
        UpdateStartGameButtonState();
    }

    public void IncreaseOnlineBotTarget()
    {
        GameSession.SetOnlineBotTargetPlayers(GameSession.OnlineBotTargetPlayers + 1);
        SyncOnlineBotConfigToRoom();
        UpdateOnlineBotFillUI();
        UpdateStartGameButtonState();
    }

    private void SyncOnlineBotConfigToRoom()
    {
        if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient || PhotonNetwork.CurrentRoom == null)
        {
            return;
        }

        Hashtable props = new Hashtable
        {
            { GameManager.FillWithBotsPropertyKey, GameSession.OnlineFillWithBots },
            { GameManager.BotTargetPlayersPropertyKey, GameSession.OnlineBotTargetPlayers }
        };
        PhotonNetwork.CurrentRoom.SetCustomProperties(props);
    }

    private void UpdateOnlineBotFillUI()
    {
        bool inRoom = PhotonNetwork.InRoom;
        bool isOnlinePanelOpen = onlineLobbyPanel == null || onlineLobbyPanel.activeSelf;
        bool showMasterBotControls = isOnlinePanelOpen && (!inRoom || PhotonNetwork.IsMasterClient);

        if (fillWithBotsToggle != null)
        {
            fillWithBotsToggle.gameObject.SetActive(showMasterBotControls);
            fillWithBotsToggle.interactable = showMasterBotControls;
            suppressToggleCallback = true;
            fillWithBotsToggle.isOn = GameSession.OnlineFillWithBots;
            suppressToggleCallback = false;
        }

        if (onlineBotTargetPanel != null)
        {
            onlineBotTargetPanel.SetActive(showMasterBotControls);
        }

        int target = Mathf.Clamp(GameSession.OnlineBotTargetPlayers, 2, 4);
        if (onlineBotTargetText != null)
        {
            onlineBotTargetText.text = $"Total: {target}";
        }

        if (decreaseOnlineBotTargetButton != null)
        {
            decreaseOnlineBotTargetButton.interactable = showMasterBotControls && target > 2;
        }

        if (increaseOnlineBotTargetButton != null)
        {
            increaseOnlineBotTargetButton.interactable = showMasterBotControls && target < 4;
        }
    }

    public void StartOfflineBotsMatch()
    {
        SaveNicknameFromInput();
        GameSession.IsOfflineBotsMode = true;

        if (PhotonNetwork.IsConnected)
        {
            PhotonNetwork.Disconnect();
        }

        SceneManager.LoadScene(gameSceneName);
    }

    public void OpenOnlineLobby()
    {
        SaveNicknameFromInput();
        GameSession.IsOfflineBotsMode = false;

        ShowOnlineLobbyPanel();

        if (NetworkManager.Instance != null)
        {
            NetworkManager.Instance.ConnectToPhoton();
        }
        else if (!PhotonNetwork.IsConnected)
        {
            PhotonNetwork.AutomaticallySyncScene = true;
            PhotonNetwork.ConnectUsingSettings();
        }

        RefreshUI();
    }

    public void BackToMainMenu()
    {
        if (PhotonNetwork.InRoom)
        {
            PhotonNetwork.LeaveRoom();
        }

        GameSession.IsOfflineBotsMode = false;
        ShowMainMenuPanel();
    }

    private void SaveNicknameFromInput()
    {
        string texto = nicknameInputField != null ? nicknameInputField.text.Trim() : string.Empty;
        if (string.IsNullOrEmpty(texto))
        {
            texto = "Jugador";
        }

        GameSession.SetPlayerNickname(texto);
        PhotonNetwork.NickName = GameSession.PlayerNickname;
    }

    public void CreateRoom()
    {
        SaveNicknameFromInput();

        if (!PhotonNetwork.IsConnectedAndReady)
        {
            UpdateStatus("Aún conectando al servidor...");
            return;
        }

        SetLobbyButtonsInteractable(false);
        string roomName = $"Sala_{Random.Range(1000, 10000)}";
        RoomOptions roomOptions = new RoomOptions
        {
            MaxPlayers = NetworkManager.MaxPlayersPerRoom,
            IsVisible = true,
            IsOpen = true,
            CustomRoomProperties = new Hashtable
            {
                { GameManager.GameStartedPropertyKey, false },
                { GameManager.FillWithBotsPropertyKey, GameSession.OnlineFillWithBots },
                { GameManager.BotTargetPlayersPropertyKey, GameSession.OnlineBotTargetPlayers }
            }
        };

        UpdateStatus($"Creando sala {roomName}...");
        PhotonNetwork.CreateRoom(roomName, roomOptions);
    }

    public void JoinRandomRoom()
    {
        SaveNicknameFromInput();

        if (!PhotonNetwork.IsConnectedAndReady)
        {
            UpdateStatus("Aún conectando al servidor...");
            return;
        }

        SetLobbyButtonsInteractable(false);
        UpdateStatus("Buscando sala aleatoria...");
        PhotonNetwork.JoinRandomRoom();
    }

    public void FindStartGameButton()
    {
        if (startGameButton == null)
        {
            Button[] childButtons = GetComponentsInChildren<Button>(true);
            startGameButton = MatchStartGameButton(childButtons);

            if (startGameButton == null)
            {
                Button[] sceneButtons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                startGameButton = MatchStartGameButton(sceneButtons);
            }
        }

        if (startGameButton != null)
        {
            startGameButton.onClick.RemoveListener(StartGame);
            startGameButton.onClick.AddListener(StartGame);
        }
    }

    private Button MatchStartGameButton(Button[] candidates)
    {
        if (candidates == null)
        {
            return null;
        }

        foreach (Button candidate in candidates)
        {
            if (candidate == null ||
                candidate == createRoomButton ||
                candidate == joinRoomButton ||
                candidate == offlineBotsButton ||
                candidate == playOnlineButton ||
                candidate == confirmBotsButton)
            {
                continue;
            }

            string buttonName = candidate.gameObject.name;
            if (buttonName.IndexOf("StartGame", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                buttonName.IndexOf("Iniciar", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return candidate;
            }

            TMP_Text label = candidate.GetComponentInChildren<TMP_Text>(true);
            if (label != null && !string.IsNullOrEmpty(label.text) &&
                (label.text.IndexOf("Iniciar", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                 label.text.IndexOf("Start", System.StringComparison.OrdinalIgnoreCase) >= 0))
            {
                return candidate;
            }
        }

        return null;
    }

    private int GetConfiguredTotalOnlinePlayers()
    {
        if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom == null)
        {
            return 0;
        }

        int humans = PhotonNetwork.CurrentRoom.PlayerCount;
        int bots = GameSession.CalculateOnlineBotCount(humans);
        return Mathf.Clamp(humans + bots, 0, NetworkManager.MaxPlayersPerRoom);
    }

    public void StartGame()
    {
        if (!PhotonNetwork.InRoom ||
        PhotonNetwork.NetworkClientState != Photon.Realtime.ClientState.Joined ||
        !PhotonNetwork.IsMasterClient ||
        PhotonNetwork.CurrentRoom == null ||
        GetConfiguredTotalOnlinePlayers() < 2)
        {
            return;
        }

        if (startGameButton != null)
        {
            startGameButton.interactable = false;
        }

        Hashtable props = new Hashtable
        {
            { GameManager.GameStartedPropertyKey, true },
            { GameManager.FillWithBotsPropertyKey, GameSession.OnlineFillWithBots },
            { GameManager.BotTargetPlayersPropertyKey, GameSession.OnlineBotTargetPlayers }
        };
        PhotonNetwork.CurrentRoom.SetCustomProperties(props);

        UpdateStatus("Iniciando partida...");
        GameManager gameManager = FindFirstObjectByType<GameManager>();
        if (gameManager != null)
        {
            gameManager.StartOfficialMatch();
            return;
        }

        PhotonNetwork.LoadLevel(gameSceneName);
    }

    public override void OnConnectedToMaster()
    {
        if (GameSession.IsOfflineBotsMode) return;
        RefreshUI();
    }

    public override void OnJoinedLobby()
    {
        if (GameSession.IsOfflineBotsMode) return;
        RefreshUI();
    }

    public override void OnJoinedRoom()
    {
        suppressNextLeftRoomStatus = false;

        if (PhotonNetwork.InRoom && PhotonNetwork.IsMasterClient && PhotonNetwork.CurrentRoom != null)
        {
            GameManager.IsOfficialMatchRunning = false;
            Hashtable props = new Hashtable
            {
                { GameManager.GameStartedPropertyKey, false },
                { GameManager.FillWithBotsPropertyKey, GameSession.OnlineFillWithBots },
                { GameManager.BotTargetPlayersPropertyKey, GameSession.OnlineBotTargetPlayers }
            };
            PhotonNetwork.CurrentRoom.SetCustomProperties(props);

            UpdateStatus("Entrando a calentamiento...");
            PhotonNetwork.LoadLevel(gameSceneName);
            return;
        }

        if (PhotonNetwork.CurrentRoom != null && PhotonNetwork.CurrentRoom.CustomProperties != null)
        {
            Hashtable roomProps = PhotonNetwork.CurrentRoom.CustomProperties;
            if (roomProps.TryGetValue(GameManager.GameStartedPropertyKey, out object startedObj) && startedObj is bool started)
            {
                GameManager.IsOfficialMatchRunning = started;
            }
            else
            {
                GameManager.IsOfficialMatchRunning = false;
            }

            if (roomProps.TryGetValue(GameManager.FillWithBotsPropertyKey, out object fillObj) && fillObj is bool fill)
            {
                GameSession.SetOnlineFillWithBots(fill);
            }

            if (roomProps.TryGetValue(GameManager.BotTargetPlayersPropertyKey, out object targetObj) && targetObj is int target)
            {
                GameSession.SetOnlineBotTargetPlayers(target);
            }
        }

        UpdateStatus(GameManager.IsOfficialMatchRunning ? "Entrando como espectador..." : "Entrando a calentamiento...");
        RefreshUI();
    }

    public override void OnLeftRoom()
    {
        suppressNextLeftRoomStatus = false;
        RefreshUI();
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        RefreshUI();
        UpdateStartGameButtonState();
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        if (suppressNextLeftRoomStatus)
        {
            suppressNextLeftRoomStatus = false;
            RefreshUI(false);
            UpdateStartGameButtonState();
            return;
        }

        RefreshUI();
        UpdateStartGameButtonState();
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        suppressNextLeftRoomStatus = true;
        RefreshUI(false);
        string masterName = newMasterClient != null && !string.IsNullOrWhiteSpace(newMasterClient.NickName)
            ? newMasterClient.NickName
            : "Desconocido";
        UpdateStatus($"El nuevo Master es: {masterName}");
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        Debug.LogWarning($"LobbyUI: Error al crear sala ({returnCode}): {message}");
        RefreshUI();
        UpdateStatus($"Error al crear sala: {message}");
    }

    public override void OnJoinRandomFailed(short returnCode, string message)
    {
        Debug.LogWarning($"LobbyUI: No se encontró sala ({returnCode}): {message}");
        RefreshUI();
        UpdateStatus("No hay salas disponibles. ¡Crea una!");
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        if (cause == DisconnectCause.ApplicationQuit) return;
        if (GameSession.IsOfflineBotsMode) return;

        RefreshUI();
        UpdateStatus($"Desconectado: {cause}");
    }

    private void RefreshUI(bool updateStatusMessage = true)
    {
        bool inRoom = PhotonNetwork.InRoom;
        bool canUseLobbyButtons = !inRoom && PhotonNetwork.IsConnectedAndReady;

        if (createRoomButton != null)
        {
            createRoomButton.gameObject.SetActive(!inRoom);
            createRoomButton.interactable = canUseLobbyButtons;
        }

        if (joinRoomButton != null)
        {
            joinRoomButton.gameObject.SetActive(!inRoom);
            joinRoomButton.interactable = canUseLobbyButtons;
        }

        if (backToMenuButton != null)
        {
            backToMenuButton.gameObject.SetActive(!inRoom);
        }

        UpdateOnlineBotFillUI();
        UpdateStartGameButtonState();

        if (!updateStatusMessage)
        {
            return;
        }

        if (inRoom)
        {
            string roomName = PhotonNetwork.CurrentRoom != null ? PhotonNetwork.CurrentRoom.Name : string.Empty;
            int playerCount = PhotonNetwork.CurrentRoom != null ? PhotonNetwork.CurrentRoom.PlayerCount : 0;
            int totalWithBots = GetConfiguredTotalOnlinePlayers();
            string roleText = PhotonNetwork.IsMasterClient
                ? (totalWithBots >= 2 ? "Anfitrión (MasterClient)" : "Anfitrión - Esperando más jugadores...")
                : "Esperando al anfitrión...";
            UpdateStatus($"En sala: {roomName} ({playerCount} humanos / {totalWithBots} total) - {roleText}");
        }
        else if (PhotonNetwork.InLobby)
        {
            UpdateStatus($"En el lobby ({GetCurrentNicknameLabel()}). Crea o únete a una sala.");
        }
        else if (PhotonNetwork.IsConnectedAndReady)
        {
            UpdateStatus("Conectado. Uniéndose al lobby...");
        }
        else
        {
            UpdateStatus("Conectando a Photon...");
        }
    }

    private void UpdateStartGameButtonState()
    {
        if (startGameButton == null)
        {
            FindStartGameButton();
        }

        if (startGameButton == null)
        {
            return;
        }

        bool canStart = PhotonNetwork.InRoom
            && PhotonNetwork.IsMasterClient
            && PhotonNetwork.CurrentRoom != null
            && GetConfiguredTotalOnlinePlayers() >= 2;

        startGameButton.gameObject.SetActive(canStart);
        startGameButton.interactable = canStart;
    }

    private string GetCurrentNicknameLabel()
    {
        if (!string.IsNullOrWhiteSpace(PhotonNetwork.NickName))
        {
            return PhotonNetwork.NickName;
        }

        string input = nicknameInputField != null ? nicknameInputField.text.Trim() : string.Empty;
        return string.IsNullOrEmpty(input) ? GameSession.PlayerNickname : input;
    }

    private void SetLobbyButtonsInteractable(bool interactable)
    {
        if (createRoomButton != null)
        {
            createRoomButton.interactable = interactable;
        }

        if (joinRoomButton != null)
        {
            joinRoomButton.interactable = interactable;
        }
    }

    private void UpdateStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
    }

    private void OnNicknameFieldSelected(string currentText)
    {
        PlayUiClick();
    }
}
