using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the lobby UI buttons for creating/joining rooms and starting the match as MasterClient.
/// </summary>
public class LobbyUI : MonoBehaviourPunCallbacks
{
    [Header("Nickname")]
    [SerializeField] private TMP_InputField nicknameInputField;
    [SerializeField] private Button saveNicknameButton;

    [Header("Botones del Lobby")]
    [SerializeField] private Button createRoomButton;
    [SerializeField] private Button joinRoomButton;
    [SerializeField] private Button startGameButton;

    [Header("UI de Estado")]
    [SerializeField] private TMP_Text statusText;

    [Header("Configuración de Sala")]
    [SerializeField] private byte maxPlayers = 4;
    [SerializeField] private string gameSceneName = "SampleScene";

    private bool suppressNextLeftRoomStatus;

    private void Awake()
    {
        if (nicknameInputField != null)
        {
            nicknameInputField.onValueChanged.AddListener(OnNicknameChanged);
        }

        if (saveNicknameButton != null)
        {
            saveNicknameButton.onClick.AddListener(SaveNickname);
        }

        if (createRoomButton != null)
        {
            createRoomButton.onClick.AddListener(CreateRoom);
        }

        if (joinRoomButton != null)
        {
            joinRoomButton.onClick.AddListener(JoinRandomRoom);
        }

        if (startGameButton != null)
        {
            startGameButton.onClick.AddListener(StartGame);
        }
    }

    private void Start()
    {
        Time.timeScale = 1f;
        GameManager.isGameStarted = false;
        SetLobbyButtonsInteractable(false);

        if (nicknameInputField != null && !string.IsNullOrWhiteSpace(PhotonNetwork.NickName))
        {
            nicknameInputField.text = PhotonNetwork.NickName;
        }

        RefreshUI();
    }

    private void OnDestroy()
    {
        if (nicknameInputField != null)
        {
            nicknameInputField.onValueChanged.RemoveListener(OnNicknameChanged);
        }

        if (saveNicknameButton != null)
        {
            saveNicknameButton.onClick.RemoveListener(SaveNickname);
        }

        if (createRoomButton != null)
        {
            createRoomButton.onClick.RemoveListener(CreateRoom);
        }

        if (joinRoomButton != null)
        {
            joinRoomButton.onClick.RemoveListener(JoinRandomRoom);
        }

        if (startGameButton != null)
        {
            startGameButton.onClick.RemoveListener(StartGame);
        }
    }

    private void OnNicknameChanged(string newNickname)
    {
        if (PhotonNetwork.InRoom)
        {
            return;
        }

        bool hasText = !string.IsNullOrWhiteSpace(newNickname);
        SetLobbyButtonsInteractable(hasText);
    }

    public void SaveNickname()
    {
        string enteredName = nicknameInputField != null ? nicknameInputField.text.Trim() : string.Empty;
        if (string.IsNullOrEmpty(enteredName))
        {
            RefreshUI(false);
            UpdateStatus("Escribe un nombre válido antes de guardar.");
            return;
        }

        PhotonNetwork.NickName = enteredName;
        RefreshUI(false);
        UpdateStatus($"Nombre guardado: {PhotonNetwork.NickName}");
    }

    public void CreateRoom()
    {
        if (!TryEnsureValidNickname())
        {
            UpdateStatus("Debes escribir un nombre antes de crear una sala.");
            return;
        }

        if (!PhotonNetwork.IsConnectedAndReady)
        {
            UpdateStatus("Aún conectando al servidor...");
            return;
        }

        SetLobbyButtonsInteractable(false);
        string roomName = $"Sala_{Random.Range(1000, 10000)}";
        RoomOptions roomOptions = new RoomOptions
        {
            MaxPlayers = maxPlayers,
            IsVisible = true,
            IsOpen = true,
            CustomRoomProperties = new ExitGames.Client.Photon.Hashtable
            {
                { GameManager.GameStartedPropertyKey, false }
            }
        };

        UpdateStatus($"Creando sala {roomName}...");
        PhotonNetwork.CreateRoom(roomName, roomOptions);
    }

    public void JoinRandomRoom()
    {
        if (!TryEnsureValidNickname())
        {
            UpdateStatus("Debes escribir un nombre antes de unirte a una sala.");
            return;
        }

        if (!PhotonNetwork.IsConnectedAndReady)
        {
            UpdateStatus("Aún conectando al servidor...");
            return;
        }

        SetLobbyButtonsInteractable(false);
        UpdateStatus("Buscando sala aleatoria...");
        PhotonNetwork.JoinRandomRoom();
    }

    public void StartGame()
    {
        if (!PhotonNetwork.IsMasterClient || PhotonNetwork.CurrentRoom == null || PhotonNetwork.CurrentRoom.PlayerCount <= 1)
        {
            return;
        }

        if (startGameButton != null)
        {
            startGameButton.interactable = false;
        }

        GameManager.isGameStarted = true;
        ExitGames.Client.Photon.Hashtable props = new ExitGames.Client.Photon.Hashtable
        {
            { GameManager.GameStartedPropertyKey, true }
        };
        PhotonNetwork.CurrentRoom.SetCustomProperties(props);

        UpdateStatus("Iniciando partida...");
        PhotonNetwork.LoadLevel(gameSceneName);
    }

    public override void OnConnectedToMaster()
    {
        RefreshUI();
    }

    public override void OnJoinedLobby()
    {
        RefreshUI();
    }

    public override void OnJoinedRoom()
    {
        suppressNextLeftRoomStatus = false;
        GameManager.isGameStarted = false;

        if (PhotonNetwork.IsMasterClient)
        {
            if (PhotonNetwork.CurrentRoom != null)
            {
                ExitGames.Client.Photon.Hashtable props = new ExitGames.Client.Photon.Hashtable
                {
                    { GameManager.GameStartedPropertyKey, false }
                };
                PhotonNetwork.CurrentRoom.SetCustomProperties(props);
            }

            UpdateStatus("Entrando a calentamiento...");
            PhotonNetwork.LoadLevel(gameSceneName);
            return;
        }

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
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        if (suppressNextLeftRoomStatus)
        {
            suppressNextLeftRoomStatus = false;
            RefreshUI(false);
            return;
        }

        RefreshUI();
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
        RefreshUI();
        UpdateStatus($"Desconectado: {cause}");
    }

    private void RefreshUI(bool updateStatusMessage = true)
    {
        bool inRoom = PhotonNetwork.InRoom;
        bool hasNickname = HasValidNickname();
        bool canUseLobbyButtons = !inRoom && hasNickname;

        if (nicknameInputField != null)
        {
            nicknameInputField.gameObject.SetActive(!inRoom);
        }

        if (saveNicknameButton != null)
        {
            saveNicknameButton.gameObject.SetActive(!inRoom);
        }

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

        if (startGameButton != null)
        {
            bool isMasterInRoom = inRoom && PhotonNetwork.IsMasterClient;
            bool hasEnoughPlayers = PhotonNetwork.CurrentRoom != null && PhotonNetwork.CurrentRoom.PlayerCount > 1;
            startGameButton.gameObject.SetActive(isMasterInRoom);
            startGameButton.interactable = isMasterInRoom && hasEnoughPlayers;
        }

        if (!updateStatusMessage)
        {
            return;
        }

        if (inRoom)
        {
            string roomName = PhotonNetwork.CurrentRoom != null ? PhotonNetwork.CurrentRoom.Name : string.Empty;
            int playerCount = PhotonNetwork.CurrentRoom != null ? PhotonNetwork.CurrentRoom.PlayerCount : 0;
            string roleText = PhotonNetwork.IsMasterClient
                ? (playerCount > 1 ? "Anfitrión (MasterClient)" : "Anfitrión - Esperando más jugadores...")
                : "Esperando al anfitrión...";
            UpdateStatus($"En sala: {roomName} ({playerCount} jugadores) - {roleText}");
        }
        else if (PhotonNetwork.InLobby)
        {
            UpdateStatus(hasNickname
                ? $"En el lobby ({GetCurrentNicknameLabel()}). Crea o únete a una sala."
                : "Escribe tu nombre para crear o unirte a una sala.");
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

    private bool HasValidNickname()
    {
        if (nicknameInputField != null)
        {
            return !string.IsNullOrWhiteSpace(nicknameInputField.text);
        }

        return !string.IsNullOrWhiteSpace(PhotonNetwork.NickName);
    }

    private bool TryEnsureValidNickname()
    {
        if (nicknameInputField != null)
        {
            string enteredName = nicknameInputField.text.Trim();
            if (string.IsNullOrEmpty(enteredName))
            {
                return false;
            }

            PhotonNetwork.NickName = enteredName;
            return true;
        }

        return !string.IsNullOrWhiteSpace(PhotonNetwork.NickName);
    }

    private string GetCurrentNicknameLabel()
    {
        if (!string.IsNullOrWhiteSpace(PhotonNetwork.NickName))
        {
            return PhotonNetwork.NickName;
        }

        return nicknameInputField != null ? nicknameInputField.text.Trim() : string.Empty;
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
}
