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
    [Header("Botones del Lobby")]
    [SerializeField] private Button createRoomButton;
    [SerializeField] private Button joinRoomButton;
    [SerializeField] private Button startGameButton;

    [Header("UI de Estado")]
    [SerializeField] private TMP_Text statusText;

    [Header("Configuración de Sala")]
    [SerializeField] private byte maxPlayers = 4;
    [SerializeField] private string gameSceneName = "SampleScene";

    private void Awake()
    {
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
        RefreshUI();
    }

    private void OnDestroy()
    {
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

    public void CreateRoom()
    {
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
            IsOpen = true
        };

        UpdateStatus($"Creando sala {roomName}...");
        PhotonNetwork.CreateRoom(roomName, roomOptions);
    }

    public void JoinRandomRoom()
    {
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
        if (!PhotonNetwork.IsMasterClient)
        {
            return;
        }

        if (startGameButton != null)
        {
            startGameButton.interactable = false;
        }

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
        RefreshUI();
    }

    public override void OnLeftRoom()
    {
        RefreshUI();
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        RefreshUI();
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        RefreshUI();
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        RefreshUI();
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

    private void RefreshUI()
    {
        bool inRoom = PhotonNetwork.InRoom;
        bool readyForMatchmaking = PhotonNetwork.InLobby && !inRoom;

        if (createRoomButton != null)
        {
            createRoomButton.gameObject.SetActive(!inRoom);
            createRoomButton.interactable = readyForMatchmaking;
        }

        if (joinRoomButton != null)
        {
            joinRoomButton.gameObject.SetActive(!inRoom);
            joinRoomButton.interactable = readyForMatchmaking;
        }

        if (startGameButton != null)
        {
            bool showStartButton = inRoom && PhotonNetwork.IsMasterClient;
            startGameButton.gameObject.SetActive(showStartButton);
            startGameButton.interactable = showStartButton;
        }

        if (inRoom)
        {
            string roleText = PhotonNetwork.IsMasterClient ? "Anfitrión (MasterClient)" : "Esperando al anfitrión...";
            string roomName = PhotonNetwork.CurrentRoom != null ? PhotonNetwork.CurrentRoom.Name : string.Empty;
            int playerCount = PhotonNetwork.CurrentRoom != null ? PhotonNetwork.CurrentRoom.PlayerCount : 0;
            UpdateStatus($"En sala: {roomName} ({playerCount} jugadores) - {roleText}");
        }
        else if (PhotonNetwork.InLobby)
        {
            UpdateStatus("En el lobby. Crea o únete a una sala.");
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
