using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

/// <summary>
/// Manages the Photon PUN 2 master server connection and lobby joining.
/// </summary>
public class NetworkManager : MonoBehaviourPunCallbacks
{
    public const byte MaxPlayersPerRoom = 4;

    public static NetworkManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        PhotonNetwork.AutomaticallySyncScene = true;
    }

    private void Start()
    {
        PhotonNetwork.AutomaticallySyncScene = true;
    }

    public void ConnectToPhoton()
    {
        PhotonNetwork.AutomaticallySyncScene = true;

        if (!PhotonNetwork.IsConnected)
        {
            PhotonNetwork.ConnectUsingSettings();
        }
        else if (PhotonNetwork.IsConnectedAndReady && !PhotonNetwork.InLobby && !PhotonNetwork.InRoom)
        {
            PhotonNetwork.JoinLobby();
        }
    }

    public override void OnConnectedToMaster()
    {
        if (GameSession.IsOfflineBotsMode)
        {
            return;
        }

        Debug.Log("NetworkManager: Conectado al servidor maestro de Photon. Uniéndose al lobby...");
        PhotonNetwork.JoinLobby();
    }

    public override void OnJoinedLobby()
    {
        Debug.Log("NetworkManager: Unido al lobby de Photon.");
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        Debug.LogWarning($"NetworkManager: Desconectado de Photon ({cause}).");
    }
}
