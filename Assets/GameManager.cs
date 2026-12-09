using System;
using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Tracks players tagged with "Player", updates the HUD counter when players are destroyed,
/// and displays the winner message when only one player remains alive.
/// </summary>
[RequireComponent(typeof(PhotonView))]
public class GameManager : MonoBehaviourPunCallbacks
{

    private void Awake()
    {
        SyncGameStartedFromRoom();

        if (startGameButton != null)
        {
            startGameButton.onClick.AddListener(StartOfficialMatch);
        }

        RefreshStartGameButton();
    }

    private void OnDestroy()
    {
        if (startGameButton != null)
        {
            startGameButton.onClick.RemoveListener(StartOfficialMatch);
        }
    }

    public const string GameStartedPropertyKey = "isGameStarted";
    public static bool isGameStarted = false;

    [SerializeField] private TMP_Text playersAliveText;
    [SerializeField] private Button startGameButton;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private string playerPrefabName = "PlayerPrefab";
    [SerializeField] private MapGenerator mapGenerator;
    [SerializeField] private float warmupReloadDelay = 3f;
    [SerializeField] private float returnToLobbyDelay = 5f;
    [SerializeField] private string lobbySceneName = "LobbyScene";

    private readonly List<GameObject> alivePlayers = new List<GameObject>();
    private readonly HashSet<GameObject> knownPlayers = new HashSet<GameObject>();
    private int lastDisplayedCount = -1;
    private bool lastDisplayedGameStarted;
    private bool matchHasStarted;
    private bool matchHasEnded;
    private bool hadAlivePlayers;

    private void Start()
    {
        Time.timeScale = 1f;
        SyncGameStartedFromRoom();
        SpawnLocalPlayer();
        InitializePlayers();
        UpdateMatchStartState();
        RefreshStartGameButton();
        UpdateStatusText();
    }

    private void SpawnLocalPlayer()
    {
        if (mapGenerator == null)
        {
            mapGenerator = FindFirstObjectByType<MapGenerator>();
        }

        int spawnIndex = 0;
        if (PhotonNetwork.InRoom && PhotonNetwork.LocalPlayer != null)
        {
            int index = Array.IndexOf(PhotonNetwork.PlayerList, PhotonNetwork.LocalPlayer);
            if (index >= 0)
            {
                spawnIndex = index;
            }
        }

        Vector3 spawnPosition = mapGenerator != null
            ? mapGenerator.GetSpawnPosition(spawnIndex)
            : new Vector3(1.5f, 1.5f, 0f);

        if (PhotonNetwork.InRoom)
        {
            PhotonNetwork.Instantiate(playerPrefabName, spawnPosition, Quaternion.identity);
        }
        else
        {
            GameObject playerPrefab = Resources.Load<GameObject>(playerPrefabName);
            if (playerPrefab != null)
            {
                Instantiate(playerPrefab, spawnPosition, Quaternion.identity);
            }
            else
            {
                Debug.LogError($"GameManager: Could not load '{playerPrefabName}' from Resources.");
            }
        }
    }

    private void Update()
    {
        bool changed = SyncAlivePlayers();
        bool startedNow = UpdateMatchStartState();

        if (changed || startedNow)
        {
            UpdateStatusText();
        }
    }

    private void InitializePlayers()
    {
        alivePlayers.Clear();
        knownPlayers.Clear();
        GameObject[] foundPlayers = GameObject.FindGameObjectsWithTag(playerTag);

        foreach (GameObject player in foundPlayers)
        {
            if (player != null)
            {
                alivePlayers.Add(player);
                knownPlayers.Add(player);
                hadAlivePlayers = true;
            }
        }
    }

    private bool SyncAlivePlayers()
    {
        bool changed = false;

        int expectedPlayers = PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null
            ? PhotonNetwork.CurrentRoom.PlayerCount
            : 1;

        if (!matchHasEnded && (!matchHasStarted || alivePlayers.Count < expectedPlayers))
        {
            GameObject[] foundPlayers = GameObject.FindGameObjectsWithTag(playerTag);
            foreach (GameObject player in foundPlayers)
            {
                if (player != null && !knownPlayers.Contains(player))
                {
                    knownPlayers.Add(player);
                    alivePlayers.Add(player);
                    hadAlivePlayers = true;
                    changed = true;
                }
            }
        }

        for (int i = alivePlayers.Count - 1; i >= 0; i--)
        {
            if (alivePlayers[i] == null)
            {
                alivePlayers.RemoveAt(i);
                changed = true;
            }
        }

        return changed;
    }

    private bool UpdateMatchStartState()
    {
        if (matchHasStarted)
        {
            return false;
        }

        int expectedPlayers = PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null
            ? PhotonNetwork.CurrentRoom.PlayerCount
            : 1;

        if (expectedPlayers >= 2 && alivePlayers.Count >= expectedPlayers)
        {
            matchHasStarted = true;
            return true;
        }

        return false;
    }

    private void UpdateStatusText()
    {
        if (matchHasEnded)
        {
            return;
        }

        int aliveCount = alivePlayers.Count;
        int expectedPlayers = PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null
            ? PhotonNetwork.CurrentRoom.PlayerCount
            : 1;

        bool shouldEndRound = (matchHasStarted && aliveCount <= 1) ||
                              (!isGameStarted && expectedPlayers <= 1 && hadAlivePlayers && aliveCount == 0);

        if (!shouldEndRound && aliveCount == lastDisplayedCount && isGameStarted == lastDisplayedGameStarted)
        {
            return;
        }

        lastDisplayedCount = aliveCount;
        lastDisplayedGameStarted = isGameStarted;

        if (shouldEndRound)
        {
            matchHasEnded = true;

            if (!isGameStarted)
            {
                if (playersAliveText != null)
                {
                    playersAliveText.text = "Calentamiento - Reiniciando mapa...";
                }
                else
                {
                    Debug.LogWarning("GameManager: playersAliveText is not assigned in the Inspector.");
                }

                StartCoroutine(ReloadWarmupAfterDelay());
                return;
            }

            if (playersAliveText != null)
            {
                if (aliveCount == 1)
                {
                    string winnerName = GetWinnerName();
                    playersAliveText.text = $"¡Ganador: {winnerName}!";
                }
                else
                {
                    playersAliveText.text = "¡Empate!";
                }
            }
            else
            {
                Debug.LogWarning("GameManager: playersAliveText is not assigned in the Inspector.");
            }

            Time.timeScale = 0f;
            StartCoroutine(ReturnToLobbyAfterDelay());
            return;
        }

        if (playersAliveText == null)
        {
            Debug.LogWarning("GameManager: playersAliveText is not assigned in the Inspector.");
            return;
        }

        playersAliveText.text = isGameStarted
            ? $"Jugadores vivos: {aliveCount}"
            : $"Calentamiento - Jugadores vivos: {aliveCount}";
    }

    private string GetWinnerName()
    {
        if (alivePlayers.Count != 1 || alivePlayers[0] == null)
        {
            return "Desconocido";
        }

        PhotonView winnerView = alivePlayers[0].GetComponent<PhotonView>();
        if (winnerView != null && winnerView.Owner != null && !string.IsNullOrWhiteSpace(winnerView.Owner.NickName))
        {
            return winnerView.Owner.NickName;
        }

        if (!string.IsNullOrWhiteSpace(PhotonNetwork.NickName))
        {
            return PhotonNetwork.NickName;
        }

        return alivePlayers[0].name;
    }

    public void StartOfficialMatch()
    {
        if (PhotonNetwork.InRoom)
        {
            if (!PhotonNetwork.IsMasterClient || PhotonNetwork.CurrentRoom == null || PhotonNetwork.CurrentRoom.PlayerCount < 2)
            {
                return;
            }

            ExitGames.Client.Photon.Hashtable props = new ExitGames.Client.Photon.Hashtable
            {
                { GameStartedPropertyKey, true }
            };
            PhotonNetwork.CurrentRoom.SetCustomProperties(props);

            photonView.RPC("RPC_StartOfficialMatch", RpcTarget.All);
            return;
        }

        RPC_StartOfficialMatch();
    }

    [PunRPC]
    public void RPC_StartOfficialMatch()
    {
        StopAllCoroutines();
        Time.timeScale = 1f;
        isGameStarted = true;
        matchHasEnded = false;
        RefreshStartGameButton();
        lastDisplayedCount = -1;
        UpdateStatusText();
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        RefreshStartGameButton();

        if (PhotonNetwork.CurrentRoom == null)
        {
            return;
        }

        if (!isGameStarted && !matchHasEnded && PhotonNetwork.CurrentRoom.PlayerCount >= 2)
        {
            matchHasStarted = false;
        }
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        RefreshStartGameButton();

        if (!isGameStarted && !matchHasEnded && (PhotonNetwork.CurrentRoom == null || PhotonNetwork.CurrentRoom.PlayerCount < 2))
        {
            matchHasStarted = false;
        }
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        RefreshStartGameButton();
    }

    public override void OnRoomPropertiesUpdate(ExitGames.Client.Photon.Hashtable propertiesThatChanged)
    {
        if (propertiesThatChanged != null &&
            propertiesThatChanged.TryGetValue(GameStartedPropertyKey, out object startedValue) &&
            startedValue is bool started)
        {
            isGameStarted = started;
            RefreshStartGameButton();
            lastDisplayedCount = -1;
            UpdateStatusText();
        }
    }

    private void SyncGameStartedFromRoom()
    {
        if (PhotonNetwork.InRoom &&
            PhotonNetwork.CurrentRoom != null &&
            PhotonNetwork.CurrentRoom.CustomProperties != null &&
            PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(GameStartedPropertyKey, out object startedValue) &&
            startedValue is bool started)
        {
            isGameStarted = started;
        }
    }

    private void RefreshStartGameButton()
    {
        if (startGameButton == null)
        {
            return;
        }

        bool isMasterInWarmup = !isGameStarted && PhotonNetwork.InRoom && PhotonNetwork.IsMasterClient;
        bool hasEnoughPlayers = PhotonNetwork.CurrentRoom != null && PhotonNetwork.CurrentRoom.PlayerCount >= 2;
        startGameButton.gameObject.SetActive(isMasterInWarmup);
        startGameButton.interactable = isMasterInWarmup && hasEnoughPlayers;
    }

    private void ReloadCurrentScene()
    {
        Time.timeScale = 1f;
        string currentSceneName = SceneManager.GetActiveScene().name;

        if (PhotonNetwork.InRoom)
        {
            if (PhotonNetwork.IsMasterClient)
            {
                PhotonNetwork.LoadLevel(currentSceneName);
            }
        }
        else
        {
            SceneManager.LoadScene(currentSceneName);
        }
    }

    private IEnumerator ReloadWarmupAfterDelay()
    {
        yield return new WaitForSecondsRealtime(warmupReloadDelay);

        if (!isGameStarted)
        {
            ReloadCurrentScene();
        }
    }

    private IEnumerator ReturnToLobbyAfterDelay()
    {
        yield return new WaitForSecondsRealtime(returnToLobbyDelay);
        Time.timeScale = 1f;
        isGameStarted = false;

        if (PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null && PhotonNetwork.IsMasterClient)
        {
            ExitGames.Client.Photon.Hashtable props = new ExitGames.Client.Photon.Hashtable
            {
                { GameStartedPropertyKey, false }
            };
            PhotonNetwork.CurrentRoom.SetCustomProperties(props);
        }

        if (!PhotonNetwork.InRoom || PhotonNetwork.IsMasterClient)
        {
            PhotonNetwork.LoadLevel(lobbySceneName);
        }
    }
}
