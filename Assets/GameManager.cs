using System;
using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Hashtable = ExitGames.Client.Photon.Hashtable;

/// <summary>
/// Manages warmup and official match lifecycle, online bots (MasterClient-owned),
/// late-joiner spectators, HUD status, and synchronized round resets in SampleScene.
/// </summary>
[RequireComponent(typeof(PhotonView))]
public class GameManager : MonoBehaviourPunCallbacks
{
    public const string GameStartedPropertyKey = "isGameStarted";
    public const string FillWithBotsPropertyKey = "fillBots";
    public const string BotTargetPlayersPropertyKey = "botTarget";
    public const string RoundIdPropertyKey = "roundId";
    public const string ActiveActorsPropertyKey = "activeActors";
    public const string PlayerSpectatorPropertyKey = "isSpectator";
    public const string MatchEndedPropertyKey = "matchEnded";
    public const string WinnerNamePropertyKey = "winnerName";
    public const string EndMessagePropertyKey = "endMessage";

    public static bool isGameStarted = false;

    public static bool IsOfficialMatchRunning
    {
        get => isGameStarted;
        set => isGameStarted = value;
    }

    [Header("HUD y Controles")]
    [SerializeField] private TMP_Text playersAliveText;
    [SerializeField] private Button startGameButton;
    [SerializeField] private Button leaveButton;

    [SerializeField] private Toggle fillWithBotsToggle;
    [SerializeField] private GameObject botTargetSelectorRoot;
    [SerializeField] private TMP_Text botTargetCountText;
    [SerializeField] private Button decreaseBotTargetButton;
    [SerializeField] private Button increaseBotTargetButton;

    [Header("Configuración de Partida")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private string playerPrefabName = "PlayerPrefab";
    [SerializeField] private MapGenerator mapGenerator;
    [SerializeField] private float warmupReloadDelay = 3f;
    [SerializeField] private float returnToLobbyDelay = 5f;
    [SerializeField] private string lobbySceneName = "LobbyScene";

    [Header("Audio")]
    [SerializeField] private AudioClip victoryClip;
    [SerializeField] private float victoryVolume = 0.8f;

    private readonly List<GameObject> alivePlayers = new List<GameObject>();
    private readonly HashSet<GameObject> knownPlayers = new HashSet<GameObject>();
    private readonly List<int> activeRoundActorNumbers = new List<int>();

    private int currentRoundId = 1;
    private int spawnedForRoundId = -1;
    private int lastDisplayedCount = -1;
    private bool lastDisplayedGameStarted;
    private bool lastDisplayedSpectator;
    private bool isLocalSpectator;
    private bool matchHasStarted;
    private bool matchHasEnded;
    private bool hadAlivePlayers;
    private bool hasResetMapForSecondPlayer;
    private bool suppressToggleCallback;
    private bool pendingReturnToLobby;

    private void Awake()
    {
        Time.timeScale = 1f;

        if (mapGenerator == null)
        {
            mapGenerator = FindFirstObjectByType<MapGenerator>();
        }

        IsOfficialMatchRunning = false;
        if (!GameSession.IsOfflineBotsMode)
        {
            SyncStateFromRoomProperties();
        }

        if (startGameButton != null)
        {
            startGameButton.onClick.AddListener(StartOfficialMatch);
        }

        if (leaveButton != null)
        {
            leaveButton.gameObject.SetActive(true);
            leaveButton.interactable = true;
            leaveButton.onClick.AddListener(LeaveToMenu);
        }

        if (fillWithBotsToggle != null)
        {
            fillWithBotsToggle.onValueChanged.AddListener(OnFillWithBotsToggleChanged);
        }

        if (decreaseBotTargetButton != null)
        {
            decreaseBotTargetButton.onClick.AddListener(DecreaseOnlineBotTarget);
        }

        if (increaseBotTargetButton != null)
        {
            increaseBotTargetButton.onClick.AddListener(IncreaseOnlineBotTarget);
        }

        RefreshOnlineUI();
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;

        if (startGameButton != null)
        {
            startGameButton.onClick.RemoveListener(StartOfficialMatch);
        }

        if (leaveButton != null)
        {
            leaveButton.onClick.RemoveListener(LeaveToMenu);
        }

        if (fillWithBotsToggle != null)
        {
            fillWithBotsToggle.onValueChanged.RemoveListener(OnFillWithBotsToggleChanged);
        }

        if (decreaseBotTargetButton != null)
        {
            decreaseBotTargetButton.onClick.RemoveListener(DecreaseOnlineBotTarget);
        }

        if (increaseBotTargetButton != null)
        {
            increaseBotTargetButton.onClick.RemoveListener(IncreaseOnlineBotTarget);
        }
    }

    private void Start()
    {
        Time.timeScale = 1f;

        if (GameSession.IsOfflineBotsMode)
        {
            IsOfficialMatchRunning = false;
            isLocalSpectator = false;
            SpawnOfflinePlayers();
        }
        else if (PhotonNetwork.InRoom)
        {
            SyncStateFromRoomProperties();
            currentRoundId = Mathf.Max(1, GetRoomRoundId());

            if (IsOfficialMatchRunning)
            {
                // Joining mid-official match: enter as spectator without spawning a player character.
                isLocalSpectator = true;
                SetLocalSpectatorProperty(true);
                matchHasStarted = true;
            }
            else
            {
                isLocalSpectator = false;
                SetLocalSpectatorProperty(false);

                if (PhotonNetwork.IsMasterClient)
                {
                    hasResetMapForSecondPlayer = PhotonNetwork.CurrentRoom != null && PhotonNetwork.CurrentRoom.PlayerCount >= 2;
                    PopulateActiveActorsFromRoom();
                    PushWarmupRoomMetadata();
                }

                SpawnLocalPlayer(currentRoundId);

                if (PhotonNetwork.IsMasterClient)
                {
                    SyncWarmupBots();
                }
            }
        }
        else
        {
            isLocalSpectator = false;
            SpawnLocalPlayer(0);
        }

        InitializePlayers();
        UpdateMatchStartState();
        RefreshOnlineUI();
        UpdateStatusText();
    }

    private void Update()
    {
        if (Time.timeScale == 0f && PhotonNetwork.InRoom)
        {
            PhotonNetwork.NetworkingClient.Service();

        }

        bool changed = SyncAlivePlayers();
        bool startedNow = UpdateMatchStartState();

        if (changed || startedNow)
        {
            UpdateStatusText();
        }
    }

    public void OnFillWithBotsToggleChanged(bool isOn)
    {
        if (suppressToggleCallback)
        {
            return;
        }

        GameSession.SetOnlineFillWithBots(isOn);

        if (!GameSession.IsOfflineBotsMode && PhotonNetwork.InRoom && PhotonNetwork.IsMasterClient)
        {
            PushBotConfigToRoom();
            if (!IsOfficialMatchRunning && !matchHasEnded)
            {
                SyncWarmupBots();
            }
        }

        RefreshOnlineUI();
        UpdateStatusText();
    }

    public void DecreaseOnlineBotTarget()
    {
        SetOnlineBotTarget(GameSession.OnlineBotTargetPlayers - 1);
    }

    public void IncreaseOnlineBotTarget()
    {
        SetOnlineBotTarget(GameSession.OnlineBotTargetPlayers + 1);
    }

    private void SetOnlineBotTarget(int newTarget)
    {
        GameSession.SetOnlineBotTargetPlayers(newTarget);

        if (!GameSession.IsOfflineBotsMode && PhotonNetwork.InRoom && PhotonNetwork.IsMasterClient)
        {
            PushBotConfigToRoom();
            if (!IsOfficialMatchRunning && !matchHasEnded)
            {
                SyncWarmupBots();
            }
        }

        RefreshOnlineUI();
        UpdateStatusText();
    }

    public void StartOfficialMatch()
    {
        if (GameSession.IsOfflineBotsMode)
        {
            return;
        }

        if (PhotonNetwork.InRoom)
        {
            if (!PhotonNetwork.IsMasterClient || PhotonNetwork.CurrentRoom == null || !CanStartOfficialMatch())
            {
                return;
            }

            StartNewRoundSynchronized(true);
            return;
        }

        RPC_StartRound(currentRoundId + 1, true, Array.Empty<int>());
    }

    public void LeaveToMenu()
    {
        Time.timeScale = 1f;
        IsOfficialMatchRunning = false;
        GameSession.IsOfflineBotsMode = false;

        if (PhotonNetwork.InRoom && PhotonNetwork.NetworkClientState != Photon.Realtime.ClientState.Leaving)
        {
            pendingReturnToLobby = true;
            PhotonNetwork.LeaveRoom();
            return;
        }

        pendingReturnToLobby = false;
        UnityEngine.SceneManagement.SceneManager.LoadScene(string.IsNullOrEmpty(lobbySceneName) ? "LobbyScene" : lobbySceneName);
    }

    public override void OnLeftRoom()
    {
        base.OnLeftRoom();
        Time.timeScale = 1f;
        IsOfficialMatchRunning = false;
        GameSession.IsOfflineBotsMode = false;

        if (pendingReturnToLobby)
        {
            pendingReturnToLobby = false;
            UnityEngine.SceneManagement.SceneManager.LoadScene(string.IsNullOrEmpty(lobbySceneName) ? "LobbyScene" : lobbySceneName);
        }
    }

    private static bool CanSyncRoomProperties()
    {
        return PhotonNetwork.InRoom
            && PhotonNetwork.NetworkClientState == Photon.Realtime.ClientState.Joined
            && PhotonNetwork.CurrentRoom != null;
    }

    [PunRPC]
    public void RPC_StartOfficialMatch()
    {
        if (PhotonNetwork.InRoom && PhotonNetwork.IsMasterClient)
        {
            StartNewRoundSynchronized(true);
            return;
        }

        StopAllCoroutines();
        Time.timeScale = 1f;
        IsOfficialMatchRunning = true;
        matchHasEnded = false;
        RefreshOnlineUI();
        lastDisplayedCount = -1;
        UpdateStatusText();
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        RefreshOnlineUI();

        if (PhotonNetwork.CurrentRoom == null)
        {
            return;
        }

        if (IsOfficialMatchRunning)
        {
            // Late joiners during an official match become spectators; do not reset or alter the match.
            return;
        }

        if (!PhotonNetwork.IsMasterClient)
        {
            return;
        }

        if (newPlayer != null && !activeRoundActorNumbers.Contains(newPlayer.ActorNumber))
        {
            activeRoundActorNumbers.Add(newPlayer.ActorNumber);
        }

        if (PhotonNetwork.CurrentRoom.PlayerCount == 2 && !hasResetMapForSecondPlayer)
        {
            hasResetMapForSecondPlayer = true;
            StopAllCoroutines();
            StartNewRoundSynchronized(false);
            return;
        }

        if (!matchHasEnded)
        {
            PushWarmupRoomMetadata();
            SyncWarmupBots();
            matchHasStarted = false;
            UpdateMatchStartState();
            UpdateStatusText();
        }
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        if (otherPlayer != null)
        {
            activeRoundActorNumbers.Remove(otherPlayer.ActorNumber);
        }

        RefreshOnlineUI();

        if (!PhotonNetwork.IsMasterClient)
        {
            return;
        }

        if (!IsOfficialMatchRunning && !matchHasEnded)
        {
            if (PhotonNetwork.CurrentRoom == null || PhotonNetwork.CurrentRoom.PlayerCount < 2)
            {
                hasResetMapForSecondPlayer = false;
            }

            SyncWarmupBots();
            ReevaluateMatchStartedAfterRosterChange();
            UpdateStatusText();
        }
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        RefreshOnlineUI();

        if (!PhotonNetwork.IsMasterClient)
        {
            return;
        }

        if (matchHasEnded)
        {
            StopAllCoroutines();
            if (IsOfficialMatchRunning)
            {
                StartCoroutine(RestartToWarmupAfterOfficialDelay());
            }
            else
            {
                StartCoroutine(ReloadWarmupAfterDelay());
            }
            return;
        }

        if (!IsOfficialMatchRunning)
        {
            PopulateActiveActorsFromRoom();
            SyncWarmupBots();
            UpdateMatchStartState();
            UpdateStatusText();
        }
    }

    public override void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged)
    {

        Debug.Log($"[GM] RoomProps {(PhotonNetwork.IsMasterClient ? "MASTER" : "CLIENT")} keys={string.Join(",", propertiesThatChanged.Keys)} timeScale={Time.timeScale} matchHasEnded={matchHasEnded}"); // Borrarrrrrrrr

        if (propertiesThatChanged == null)
        {
            return;
        }

        bool stateChanged = false;

        if (propertiesThatChanged.TryGetValue(FillWithBotsPropertyKey, out object fillObj) && fillObj is bool fill)
        {
            GameSession.SetOnlineFillWithBots(fill);
            stateChanged = true;
        }

        if (propertiesThatChanged.TryGetValue(BotTargetPlayersPropertyKey, out object targetObj) && targetObj is int target)
        {
            GameSession.SetOnlineBotTargetPlayers(target);
            stateChanged = true;
        }

        if (propertiesThatChanged.TryGetValue(ActiveActorsPropertyKey, out object actorsObj) && actorsObj is int[] actors)
        {
            activeRoundActorNumbers.Clear();
            activeRoundActorNumbers.AddRange(actors);
            stateChanged = true;
        }

        if (propertiesThatChanged.TryGetValue(RoundIdPropertyKey, out object roundObj) && roundObj is int roundId)
        {
            Debug.Log($"[GM] RPC_StartRound {(PhotonNetwork.IsMasterClient ? "MASTER" : "CLIENT")} round={roundId} timeScaleAntes={Time.timeScale} matchHasEndedAntes={matchHasEnded}"); // Borrarrrrrrrrrrrr

            currentRoundId = Mathf.Max(1, roundId);

            // Si cambia la ronda, desbloqueamos cualquier estado de fin de ronda anterior
            if (matchHasEnded)
            {
                matchHasEnded = false;
                Time.timeScale = 1f;
                lastDisplayedCount = -1;
                stateChanged = true;
            }
        }

        if (propertiesThatChanged.TryGetValue(GameStartedPropertyKey, out object startedValue) && startedValue is bool started)
        {
            IsOfficialMatchRunning = started;
            stateChanged = true;
        }

        if (propertiesThatChanged.TryGetValue(MatchEndedPropertyKey, out object endedObj) && endedObj is bool ended)
        {
            if (ended)
            {
                matchHasEnded = true;

                if (IsOfficialMatchRunning)
                {
                    Time.timeScale = 0f;
                }

                string endMsg = propertiesThatChanged.TryGetValue(EndMessagePropertyKey, out object msgObj)
                    ? msgObj as string
                    : string.Empty;

                if (playersAliveText != null && !string.IsNullOrEmpty(endMsg))
                {
                    playersAliveText.text = endMsg;
                }

                RefreshOnlineUI();
            }
            else
            {
                // Al limpiarse MatchEnded (nueva ronda/warmup), desbloqueamos y restauramos el tiempo
                if (matchHasEnded)
                {
                    Debug.Log($"[GM] MatchEnded=false recibido {(PhotonNetwork.IsMasterClient ? "MASTER" : "CLIENT")} matchHasEnded={matchHasEnded} timeScale={Time.timeScale}"); // Borrarrrrrrrrrr
                    matchHasEnded = false;
                    Debug.Log($"[GM] MatchEnded=false recibido {(PhotonNetwork.IsMasterClient ? "MASTER" : "CLIENT")} matchHasEnded={matchHasEnded} timeScale={Time.timeScale}"); // Borrarrrrrrrrrr
                    Time.timeScale = 1f;
                    lastDisplayedCount = -1;
                    UpdateStatusText();
                }
            }

            stateChanged = true;
        }

        if (stateChanged)
        {
            RefreshOnlineUI();
            lastDisplayedCount = -1;
            UpdateStatusText();
        }
    }

    private void SpawnLocalPlayer(int roundId)
    {
        if (mapGenerator == null)
        {
            mapGenerator = FindFirstObjectByType<MapGenerator>();
        }

        if (GameSession.IsOfflineBotsMode)
        {
            SpawnOfflinePlayers();
            return;
        }

        if (PhotonNetwork.InRoom)
        {
            if (isLocalSpectator || spawnedForRoundId == roundId)
            {
                return;
            }

            int spawnIndex = GetLocalOnlineSpawnIndex();
            Vector3 spawnPosition = mapGenerator != null
                ? mapGenerator.GetSpawnPosition(spawnIndex)
                : new Vector3(1.5f, 1.5f, 0f);

            string localNick = !string.IsNullOrWhiteSpace(PhotonNetwork.NickName)
                ? PhotonNetwork.NickName
                : GameSession.PlayerNickname;

            object[] instantiationData =
            {
                GameSession.SelectedSkinIndex,
                false,
                localNick,
                roundId
            };

            GameObject playerGo = PhotonNetwork.Instantiate(playerPrefabName, spawnPosition, Quaternion.identity, 0, instantiationData);
            if (playerGo != null)
            {
                PlayerController controller = playerGo.GetComponent<PlayerController>();
                if (controller != null)
                {
                    controller.SetAsBot(false, localNick);
                    controller.SetRoundId(roundId);
                }
            }

            spawnedForRoundId = roundId;
            return;
        }

        GameObject playerPrefab = Resources.Load<GameObject>(playerPrefabName);
        if (playerPrefab != null)
        {
            Vector3 spawnPosition = mapGenerator != null
                ? mapGenerator.GetSpawnPosition(0)
                : new Vector3(1.5f, 1.5f, 0f);

            GameObject instance = Instantiate(playerPrefab, spawnPosition, Quaternion.identity);
            PlayerController controller = instance.GetComponent<PlayerController>();
            if (controller != null)
            {
                controller.SetAsBot(false, GameSession.PlayerNickname);
                controller.ApplySkin(GameSession.SelectedSkinIndex);
                controller.SetRoundId(roundId);
            }
        }
        else
        {
            Debug.LogError($"GameManager: Could not load '{playerPrefabName}' from Resources.");
        }
    }

    private void SpawnOfflinePlayers()
    {
        GameObject playerPrefab = Resources.Load<GameObject>(playerPrefabName);
        if (playerPrefab == null)
        {
            Debug.LogError($"GameManager: Could not load '{playerPrefabName}' from Resources.");
            return;
        }

        Vector3 localSpawnPosition = mapGenerator != null
            ? mapGenerator.GetSpawnPosition(0)
            : new Vector3(1.5f, 1.5f, 0f);

        GameObject localPlayerGo = Instantiate(playerPrefab, localSpawnPosition, Quaternion.identity);
        PlayerController localController = localPlayerGo.GetComponent<PlayerController>();
        if (localController != null)
        {
            localController.SetAsBot(false, GameSession.PlayerNickname);
            localController.ApplySkin(GameSession.SelectedSkinIndex);
        }

        int botCount = Mathf.Clamp(GameSession.OfflineBotCount, 0, 3);
        for (int i = 1; i <= botCount; i++)
        {
            Vector3 botSpawnPosition = mapGenerator != null
                ? mapGenerator.GetSpawnPosition(i)
                : new Vector3(1.5f, 1.5f, 0f);

            GameObject botGo = Instantiate(playerPrefab, botSpawnPosition, Quaternion.identity);
            PlayerController botController = botGo.GetComponent<PlayerController>();
            if (botController != null)
            {
                botController.SetAsBot(true, $"Bot {i}");
                botController.ApplySkin(GameSession.SelectedSkinIndex + i);
            }

            if (botGo.GetComponent<BotController>() == null)
            {
                botGo.AddComponent<BotController>();
            }
        }
    }

    private void SpawnOnlineBotsForRound(int roundId)
    {
        if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient || PhotonNetwork.CurrentRoom == null)
        {
            return;
        }

        int activeHumanCount = GetActiveHumanCount();
        int desiredBots = GameSession.CalculateOnlineBotCount(activeHumanCount);
        for (int i = 0; i < desiredBots; i++)
        {
            int spawnIndex = Mathf.Clamp(activeHumanCount + i, 0, 3);
            SpawnSingleOnlineBot(i + 1, spawnIndex, roundId);
        }
    }

    private void SyncWarmupBots()
    {
        if (GameSession.IsOfflineBotsMode || !PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient || IsOfficialMatchRunning || matchHasEnded)
        {
            return;
        }

        int activeHumanCount = GetActiveHumanCount();
        int desiredBots = GameSession.CalculateOnlineBotCount(activeHumanCount);

        List<PlayerController> currentBots = new List<PlayerController>();
        foreach (PlayerController pc in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
        {
            if (pc != null && pc.IsBot && pc.CompareTag(playerTag) && (pc.RoundId == 0 || pc.RoundId == currentRoundId))
            {
                currentBots.Add(pc);
            }
        }

        if (currentBots.Count > desiredBots)
        {
            int toRemove = currentBots.Count - desiredBots;
            for (int i = currentBots.Count - 1; i >= 0 && toRemove > 0; i--)
            {
                PlayerController bot = currentBots[i];
                if (bot != null && bot.photonView != null && bot.photonView.IsMine)
                {
                    bot.gameObject.tag = "Untagged";
                    alivePlayers.Remove(bot.gameObject);
                    knownPlayers.Remove(bot.gameObject);
                    bot.gameObject.SetActive(false);
                    PhotonNetwork.Destroy(bot.gameObject);
                    toRemove--;
                }
            }
        }
        else if (currentBots.Count < desiredBots)
        {
            for (int i = currentBots.Count; i < desiredBots; i++)
            {
                int spawnIndex = Mathf.Clamp(activeHumanCount + i, 0, 3);
                SpawnSingleOnlineBot(i + 1, spawnIndex, currentRoundId);
            }
        }

        if (GetExpectedActivePlayerCount() < 2)
        {
            matchHasStarted = false;
        }
        else
        {
            SyncAlivePlayers();
            UpdateMatchStartState();
        }

        RefreshOnlineUI();
        lastDisplayedCount = -1;
    }

    private void SpawnSingleOnlineBot(int botNumber, int spawnIndex, int roundId)
    {
        if (mapGenerator == null)
        {
            mapGenerator = FindFirstObjectByType<MapGenerator>();
        }

        Vector3 botSpawnPosition = mapGenerator != null
            ? mapGenerator.GetSpawnPosition(spawnIndex)
            : new Vector3(1.5f, 1.5f, 0f);

        int skinIndex = GameSession.NormalizeSkinIndex(GameSession.SelectedSkinIndex + botNumber);
        string botName = $"Bot {botNumber}";
        object[] botData = { skinIndex, true, botName, roundId };

        GameObject botGo = PhotonNetwork.InstantiateRoomObject(playerPrefabName, botSpawnPosition, Quaternion.identity, 0, botData);
        if (botGo != null)
        {
            PlayerController botController = botGo.GetComponent<PlayerController>();
            if (botController != null)
            {
                botController.ApplySkin(skinIndex);
                botController.SetAsBot(true, botName);
                botController.SetRoundId(roundId);
            }

            if (botGo.GetComponent<BotController>() == null)
            {
                botGo.AddComponent<BotController>();
            }
        }
    }

    private void InitializePlayers()
    {
        alivePlayers.Clear();
        knownPlayers.Clear();
        GameObject[] foundPlayers = GameObject.FindGameObjectsWithTag(playerTag);

        foreach (GameObject player in foundPlayers)
        {
            if (!IsPlayerFromCurrentRound(player))
            {
                continue;
            }

            alivePlayers.Add(player);
            knownPlayers.Add(player);
            hadAlivePlayers = true;
        }
    }

    private bool SyncAlivePlayers()
    {
        bool changed = false;
        int expectedPlayers = GetExpectedActivePlayerCount();

        if (!matchHasEnded && (!matchHasStarted || alivePlayers.Count < expectedPlayers))
        {
            GameObject[] foundPlayers = GameObject.FindGameObjectsWithTag(playerTag);
            foreach (GameObject player in foundPlayers)
            {
                if (IsPlayerFromCurrentRound(player) && !knownPlayers.Contains(player))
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

    private bool IsPlayerFromCurrentRound(GameObject player)
    {
        if (player == null)
        {
            return false;
        }

        if (GameSession.IsOfflineBotsMode || !PhotonNetwork.InRoom)
        {
            return true;
        }

        PlayerController pc = player.GetComponent<PlayerController>();
        return pc == null || pc.RoundId == 0 || pc.RoundId == currentRoundId;
    }

    private bool UpdateMatchStartState()
    {
        if (matchHasStarted || matchHasEnded)
        {
            return false;
        }

        int expectedPlayers = GetExpectedActivePlayerCount();
        if (expectedPlayers >= 2 && alivePlayers.Count >= expectedPlayers)
        {
            matchHasStarted = true;
            return true;
        }

        return false;
    }

    private void ReevaluateMatchStartedAfterRosterChange()
    {
        if (IsOfficialMatchRunning || matchHasEnded)
        {
            return;
        }

        int expectedPlayers = GetExpectedActivePlayerCount();
        if (expectedPlayers < 2)
        {
            matchHasStarted = false;
        }
        else if (alivePlayers.Count >= expectedPlayers)
        {
            matchHasStarted = true;
        }
    }

    private void UpdateStatusText()
    {
        if (matchHasEnded)
        {
            return;
        }

        int aliveCount = alivePlayers.Count;
        int expectedPlayers = GetExpectedActivePlayerCount();

        bool multiPlayerRoundEnded = matchHasStarted && aliveCount <= 1;
        bool soloWarmupSuicide = !IsOfficialMatchRunning && expectedPlayers <= 1 && hadAlivePlayers && aliveCount == 0;
        bool shouldEndRound = multiPlayerRoundEnded || soloWarmupSuicide;

        if (!shouldEndRound &&
            aliveCount == lastDisplayedCount &&
            IsOfficialMatchRunning == lastDisplayedGameStarted &&
            isLocalSpectator == lastDisplayedSpectator)
        {
            return;
        }

        lastDisplayedCount = aliveCount;
        lastDisplayedGameStarted = IsOfficialMatchRunning;
        lastDisplayedSpectator = isLocalSpectator;

        if (shouldEndRound)
        {
            if (!GameSession.IsOfflineBotsMode && PhotonNetwork.InRoom)
            {
                if (!PhotonNetwork.IsMasterClient)
                {
                    return;
                }

                matchHasEnded = true;

                string endMessage = !IsOfficialMatchRunning
                    ? BuildOnlineWarmupEndMessage(aliveCount, expectedPlayers)
                    : (aliveCount == 1 ? $"¡Ganador: {GetWinnerName()}!" : "¡Empate!");

                Debug.Log($"[GM] EndRound online {(PhotonNetwork.IsMasterClient ? "MASTER" : "CLIENT")} official={IsOfficialMatchRunning} msg={endMessage}"); // Borrarrrrrrr

                Hashtable props = new Hashtable
            {
                { MatchEndedPropertyKey, true },
                { WinnerNamePropertyKey, aliveCount == 1 ? GetWinnerName() : string.Empty },
                { EndMessagePropertyKey, endMessage }
            };
                PhotonNetwork.CurrentRoom.SetCustomProperties(props);

                if (playersAliveText != null)
                {
                    playersAliveText.text = endMessage;
                }

                if (IsOfficialMatchRunning)
                {
                    Time.timeScale = 0f;
                }

                StopAllCoroutines();
                if (IsOfficialMatchRunning)
                {
                    StartCoroutine(RestartToWarmupAfterOfficialDelay());
                }
                else
                {
                    StartCoroutine(ReloadWarmupAfterDelay());
                }

                return;
            }

            // Offline / standalone fallback
            matchHasEnded = true;

            if (!IsOfficialMatchRunning)
            {
                if (playersAliveText != null)
                {
                    if (GameSession.IsOfflineBotsMode && expectedPlayers >= 2)
                    {
                        playersAliveText.text = aliveCount == 1
                            ? $"MODO CALENTAMIENTO - ¡Ganador: {GetWinnerName()}! Reiniciando..."
                            : "MODO CALENTAMIENTO - ¡Empate! Reiniciando...";
                    }
                    else
                    {
                        playersAliveText.text = "MODO CALENTAMIENTO - Reiniciando mapa...";
                    }
                }

                StartCoroutine(ReloadWarmupAfterDelay());
                return;
            }

            if (playersAliveText != null)
            {
                playersAliveText.text = aliveCount == 1
                    ? $"¡Ganador: {GetWinnerName()}!"
                    : "¡Empate!";
            }

            PlayVictorySound();
            Time.timeScale = 0f;
            StartCoroutine(RestartToWarmupAfterOfficialDelay());
            return;
        }

        if (playersAliveText == null)
        {
            Debug.LogWarning("GameManager: playersAliveText is not assigned in the Inspector.");
            return;
        }

        if (IsOfficialMatchRunning)
        {
            playersAliveText.text = isLocalSpectator
                ? $"Jugadores vivos: {aliveCount} (Espectador)"
                : $"Jugadores vivos: {aliveCount}";
        }
        else
        {
            playersAliveText.text = $"MODO CALENTAMIENTO - Jugadores vivos: {aliveCount}";
        }
    }

    private string BuildOnlineWarmupEndMessage(int aliveCount, int expectedPlayers)
    {
        if (expectedPlayers >= 2)
        {
            if (aliveCount == 1)
            {
                return $"MODO CALENTAMIENTO - ¡Ganador: {GetWinnerName()}! Reiniciando...";
            }

            return "MODO CALENTAMIENTO - ¡Empate! Reiniciando...";
        }

        int roomPlayerCount = PhotonNetwork.CurrentRoom != null ? PhotonNetwork.CurrentRoom.PlayerCount : 1;
        return roomPlayerCount <= 1
            ? "¿En serio quieres jugar online? Vete al Hello Kitty Online mejor 😂"
            : "Espero que se te dé mejor la partida que el calentamiento 🤦";
    }

    [PunRPC]
    private void RPC_EndWarmupRound(string endMessage)
    {
        matchHasEnded = true;
        RefreshOnlineUI();

        if (playersAliveText != null)
        {
            playersAliveText.text = endMessage;
        }

        if (!PhotonNetwork.InRoom || PhotonNetwork.IsMasterClient)
        {
            StopAllCoroutines();
            StartCoroutine(ReloadWarmupAfterDelay());
        }
    }

    [PunRPC]
    private void RPC_EndOfficialMatch(string endMessage)
    {
        matchHasEnded = true;
        Time.timeScale = 0f;
        PlayVictorySound();
        RefreshOnlineUI();

        if (playersAliveText != null)
        {
            playersAliveText.text = endMessage;
        }

        if (!PhotonNetwork.InRoom || PhotonNetwork.IsMasterClient)
        {
            StopAllCoroutines();
            StartCoroutine(RestartToWarmupAfterOfficialDelay());
        }
    }

    private void PlayVictorySound()
    {
        if (victoryClip != null)
        {
            Vector3 pos = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            AudioSource.PlayClipAtPoint(victoryClip, pos, victoryVolume);
        }
    }

    private string GetWinnerName()
    {
        if (alivePlayers.Count != 1 || alivePlayers[0] == null)
        {
            return "Desconocido";
        }

        PlayerController winnerController = alivePlayers[0].GetComponent<PlayerController>();
        if (winnerController != null && !string.IsNullOrWhiteSpace(winnerController.DisplayName))
        {
            return winnerController.DisplayName;
        }

        PhotonView winnerView = alivePlayers[0].GetComponent<PhotonView>();
        if (winnerView != null)
        {
            if (winnerView.Owner != null && !string.IsNullOrWhiteSpace(winnerView.Owner.NickName))
            {
                return winnerView.Owner.NickName;
            }

            if (winnerView.Controller != null && !string.IsNullOrWhiteSpace(winnerView.Controller.NickName))
            {
                return winnerView.Controller.NickName;
            }

            if (winnerView.Owner != null)
            {
                return $"Jugador {winnerView.Owner.ActorNumber}";
            }
        }

        if (!PhotonNetwork.InRoom && !string.IsNullOrWhiteSpace(PhotonNetwork.NickName))
        {
            return PhotonNetwork.NickName;
        }

        return alivePlayers[0].name;
    }

    private void StartNewRoundSynchronized(bool isOfficial)
    {
        if (mapGenerator == null)
        {
            mapGenerator = FindFirstObjectByType<MapGenerator>();
        }

        if (!GameSession.IsOfflineBotsMode && PhotonNetwork.InRoom)
        {
            if (!PhotonNetwork.IsMasterClient || PhotonNetwork.CurrentRoom == null)
            {
                return;
            }

            int nextRoundId = Mathf.Max(currentRoundId + 1, GetRoomRoundId() + 1);

            // Everyone in the room (including previous spectators) participates as active player in the new round.
            Player[] players = PhotonNetwork.PlayerList;
            int[] activeActors = new int[players.Length];
            for (int i = 0; i < players.Length; i++)
            {
                activeActors[i] = players[i].ActorNumber;
            }

            int botCount = GameSession.CalculateOnlineBotCount(activeActors.Length);
            int totalActive = Mathf.Clamp(activeActors.Length + botCount, 1, 4);
            int mapPlayerCount = Mathf.Clamp(totalActive, 2, 4);

            IsOfficialMatchRunning = isOfficial;

            Hashtable props = new Hashtable
            {
                { GameStartedPropertyKey, isOfficial },
                { RoundIdPropertyKey, nextRoundId },
                { ActiveActorsPropertyKey, activeActors },
                { FillWithBotsPropertyKey, GameSession.OnlineFillWithBots },
                { BotTargetPlayersPropertyKey, GameSession.OnlineBotTargetPlayers },
                { MatchEndedPropertyKey, false },
                { EndMessagePropertyKey, "" }
            };
            PhotonNetwork.CurrentRoom.SetCustomProperties(props);

            if (mapGenerator != null)
            {
                mapGenerator.RegenerateMapForAll(mapPlayerCount);
            }

            photonView.RPC(nameof(RPC_StartRound), RpcTarget.All, nextRoundId, isOfficial, activeActors);
            return;
        }

        if (mapGenerator != null)
        {
            if (GameSession.IsOfflineBotsMode)
            {
                mapGenerator.playerCount = Mathf.Clamp(1 + GameSession.OfflineBotCount, 2, 4);
            }

            mapGenerator.GenerateMap();
        }

        RPC_StartRound(currentRoundId + 1, isOfficial, Array.Empty<int>());
    }

    [PunRPC]
    private void RPC_StartRound(int roundId, bool isOfficial, int[] activeActors)
    {
        Debug.Log($"[GM] RPC_StartRound round={roundId} isOfficial={isOfficial} isMaster={PhotonNetwork.IsMasterClient} timeScaleAntes={Time.timeScale} matchEndedAntes={matchHasEnded}"); // borrar

        StopAllCoroutines();
        Time.timeScale = 1f;
        IsOfficialMatchRunning = isOfficial;
        currentRoundId = roundId;
        isLocalSpectator = false;
        matchHasStarted = false;
        matchHasEnded = false;
        hadAlivePlayers = false;
        lastDisplayedCount = -1;
        lastDisplayedSpectator = false;

        activeRoundActorNumbers.Clear();
        if (activeActors != null)
        {
            activeRoundActorNumbers.AddRange(activeActors);
        }

        if (!GameSession.IsOfflineBotsMode && PhotonNetwork.InRoom)
        {
            SetLocalSpectatorProperty(false);

            if (!isOfficial && PhotonNetwork.CurrentRoom != null)
            {
                hasResetMapForSecondPlayer = PhotonNetwork.CurrentRoom.PlayerCount >= 2;
            }
        }

        CleanupRoundObjects(roundId);
        SpawnLocalPlayer(roundId);

        if (!GameSession.IsOfflineBotsMode && PhotonNetwork.InRoom && PhotonNetwork.IsMasterClient)
        {
            SpawnOnlineBotsForRound(roundId);
        }

        SyncAlivePlayers();
        UpdateMatchStartState();
        RefreshOnlineUI();
        UpdateStatusText();
    }

    private void CleanupRoundObjects(int newRoundId)
    {
        foreach (ExplosionController explosion in FindObjectsByType<ExplosionController>(FindObjectsSortMode.None))
        {
            if (explosion != null)
            {
                explosion.gameObject.SetActive(false);
                Destroy(explosion.gameObject);
            }
        }

        foreach (BombController bomb in FindObjectsByType<BombController>(FindObjectsSortMode.None))
        {
            if (bomb == null)
            {
                continue;
            }

            if (!GameSession.IsOfflineBotsMode && PhotonNetwork.InRoom)
            {
                if (bomb.photonView != null && bomb.photonView.IsMine)
                {
                    bomb.gameObject.SetActive(false);
                    PhotonNetwork.Destroy(bomb.gameObject);
                }
                else
                {
                    DisableObjectVisually(bomb.gameObject);
                }
            }
            else
            {
                bomb.gameObject.SetActive(false);
                Destroy(bomb.gameObject);
            }
        }

        foreach (PowerUpController powerUp in FindObjectsByType<PowerUpController>(FindObjectsSortMode.None))
        {
            if (powerUp == null)
            {
                continue;
            }

            if (!GameSession.IsOfflineBotsMode && PhotonNetwork.InRoom)
            {
                if (powerUp.photonView != null && powerUp.photonView.IsMine)
                {
                    powerUp.gameObject.SetActive(false);
                    PhotonNetwork.Destroy(powerUp.gameObject);
                }
                else
                {
                    DisableObjectVisually(powerUp.gameObject);
                }
            }
            else
            {
                powerUp.gameObject.SetActive(false);
                Destroy(powerUp.gameObject);
            }
        }

        alivePlayers.Clear();
        knownPlayers.Clear();

        GameObject[] existingPlayers = GameObject.FindGameObjectsWithTag(playerTag);
        foreach (GameObject existingPlayer in existingPlayers)
        {
            if (existingPlayer == null)
            {
                continue;
            }

            if (!GameSession.IsOfflineBotsMode && PhotonNetwork.InRoom)
            {
                PlayerController pc = existingPlayer.GetComponent<PlayerController>();
                if (pc != null && pc.RoundId == newRoundId)
                {
                    continue;
                }

                PhotonView pv = existingPlayer.GetComponent<PhotonView>();
                if (pv != null && pv.IsMine)
                {
                    existingPlayer.tag = "Untagged";
                    existingPlayer.SetActive(false);
                    PhotonNetwork.Destroy(existingPlayer);
                }
                else
                {
                    existingPlayer.tag = "Untagged";
                    DisableObjectVisually(existingPlayer);
                }
            }
            else
            {
                existingPlayer.tag = "Untagged";
                existingPlayer.SetActive(false);
                Destroy(existingPlayer);
            }
        }
    }

    private static void DisableObjectVisually(GameObject go)
    {
        foreach (Collider2D col in go.GetComponentsInChildren<Collider2D>())
        {
            col.enabled = false;
        }

        foreach (Renderer rend in go.GetComponentsInChildren<Renderer>())
        {
            rend.enabled = false;
        }
    }

    private IEnumerator ReloadWarmupAfterDelay()
    {
        yield return new WaitForSecondsRealtime(warmupReloadDelay);

        if (!IsOfficialMatchRunning && (GameSession.IsOfflineBotsMode || !PhotonNetwork.InRoom || PhotonNetwork.IsMasterClient))
        {
            StartNewRoundSynchronized(false);
        }
    }

    private IEnumerator RestartToWarmupAfterOfficialDelay()
    {
        yield return new WaitForSecondsRealtime(returnToLobbyDelay);
        Time.timeScale = 1f;

        Debug.Log($"[GM] RestartDelay terminado {(PhotonNetwork.IsMasterClient ? "MASTER" : "CLIENT")} timeScale={Time.timeScale} InRoom={PhotonNetwork.InRoom}"); // Borrarrrrrr

        IsOfficialMatchRunning = false;

        if (!GameSession.IsOfflineBotsMode && PhotonNetwork.InRoom)
        {
            if (PhotonNetwork.IsMasterClient)
            {
                StartNewRoundSynchronized(false);
            }

            yield break;
        }

        StartNewRoundSynchronized(false);
    }

    private int GetExpectedActivePlayerCount()
    {
        if (GameSession.IsOfflineBotsMode)
        {
            return 1 + Mathf.Clamp(GameSession.OfflineBotCount, 0, 3);
        }

        if (PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null)
        {
            int humans = GetActiveHumanCount();
            int bots = GameSession.CalculateOnlineBotCount(humans);
            return Mathf.Clamp(humans + bots, 1, 4);
        }

        return 1;
    }

    private int GetActiveHumanCount()
    {
        if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom == null)
        {
            return 1;
        }

        if (IsOfficialMatchRunning && activeRoundActorNumbers.Count > 0)
        {
            return activeRoundActorNumbers.Count;
        }

        return PhotonNetwork.CurrentRoom.PlayerCount;
    }

    private int GetLocalOnlineSpawnIndex()
    {
        if (!PhotonNetwork.InRoom || PhotonNetwork.LocalPlayer == null)
        {
            return 0;
        }

        int localActorNumber = PhotonNetwork.LocalPlayer.ActorNumber;
        int index = 0;
        Player[] players = PhotonNetwork.PlayerList;
        if (players != null)
        {
            foreach (Player player in players)
            {
                if (player != null && player.ActorNumber < localActorNumber)
                {
                    index++;
                }
            }
        }

        return Mathf.Clamp(index, 0, 3);
    }

    private bool CanStartOfficialMatch()
    {
        if (GameSession.IsOfflineBotsMode || IsOfficialMatchRunning || matchHasEnded)
        {
            return false;
        }

        if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient || PhotonNetwork.CurrentRoom == null)
        {
            return false;
        }

        return GetExpectedActivePlayerCount() >= 2;
    }

    private void RefreshOnlineUI()
    {
        bool isOnlineMasterWarmup = !GameSession.IsOfflineBotsMode
            && !IsOfficialMatchRunning
            && !matchHasEnded
            && PhotonNetwork.InRoom
            && PhotonNetwork.IsMasterClient;

        if (startGameButton != null)
        {
            bool canStart = CanStartOfficialMatch();
            startGameButton.gameObject.SetActive(canStart);
            startGameButton.interactable = canStart;
        }

        if (leaveButton != null)
        {
            leaveButton.gameObject.SetActive(true);
            leaveButton.interactable = true;
        }


        if (fillWithBotsToggle != null)
        {
            fillWithBotsToggle.gameObject.SetActive(isOnlineMasterWarmup);
            suppressToggleCallback = true;
            fillWithBotsToggle.isOn = GameSession.OnlineFillWithBots;
            suppressToggleCallback = false;
        }

        bool showBotTarget = isOnlineMasterWarmup && GameSession.OnlineFillWithBots;
        if (botTargetSelectorRoot != null)
        {
            botTargetSelectorRoot.SetActive(showBotTarget);
        }

        if (botTargetCountText != null)
        {
            int target = Mathf.Clamp(GameSession.OnlineBotTargetPlayers, 2, 4);
            botTargetCountText.text = $"Total: {target}";
        }

        if (decreaseBotTargetButton != null)
        {
            decreaseBotTargetButton.interactable = GameSession.OnlineBotTargetPlayers > 2;
        }

        if (increaseBotTargetButton != null)
        {
            increaseBotTargetButton.interactable = GameSession.OnlineBotTargetPlayers < 4;
        }
    }

    private void SyncStateFromRoomProperties()
    {
        if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom == null || PhotonNetwork.CurrentRoom.CustomProperties == null)
        {
            return;
        }

        Hashtable props = PhotonNetwork.CurrentRoom.CustomProperties;
        if (props.TryGetValue(GameStartedPropertyKey, out object startedValue) && startedValue is bool started)
        {
            IsOfficialMatchRunning = started;
        }

        if (props.TryGetValue(FillWithBotsPropertyKey, out object fillObj) && fillObj is bool fill)
        {
            GameSession.SetOnlineFillWithBots(fill);
        }

        if (props.TryGetValue(BotTargetPlayersPropertyKey, out object targetObj) && targetObj is int target)
        {
            GameSession.SetOnlineBotTargetPlayers(target);
        }

        if (props.TryGetValue(ActiveActorsPropertyKey, out object actorsObj) && actorsObj is int[] actors)
        {
            activeRoundActorNumbers.Clear();
            activeRoundActorNumbers.AddRange(actors);
        }

        if (props.TryGetValue(RoundIdPropertyKey, out object roundObj) && roundObj is int roundId)
        {
            currentRoundId = Mathf.Max(1, roundId);
        }
    }

    private void PopulateActiveActorsFromRoom()
    {
        activeRoundActorNumbers.Clear();
        if (!PhotonNetwork.InRoom)
        {
            return;
        }

        foreach (Player p in PhotonNetwork.PlayerList)
        {
            if (p != null)
            {
                activeRoundActorNumbers.Add(p.ActorNumber);
            }
        }
    }

    private void PushWarmupRoomMetadata()
    {
        if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom == null || !PhotonNetwork.IsMasterClient)
        {
            return;
        }

        Hashtable props = new Hashtable
        {
            { GameStartedPropertyKey, false },
            { RoundIdPropertyKey, currentRoundId },
            { ActiveActorsPropertyKey, activeRoundActorNumbers.ToArray() },
            { FillWithBotsPropertyKey, GameSession.OnlineFillWithBots },
            { BotTargetPlayersPropertyKey, GameSession.OnlineBotTargetPlayers }
        };
        PhotonNetwork.CurrentRoom.SetCustomProperties(props);
    }

    private void PushBotConfigToRoom()
    {
        if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom == null || !PhotonNetwork.IsMasterClient)
        {
            return;
        }

        Hashtable props = new Hashtable
        {
            { FillWithBotsPropertyKey, GameSession.OnlineFillWithBots },
            { BotTargetPlayersPropertyKey, GameSession.OnlineBotTargetPlayers }
        };
        PhotonNetwork.CurrentRoom.SetCustomProperties(props);
    }

    private static int GetRoomRoundId()
    {
        if (PhotonNetwork.CurrentRoom != null &&
            PhotonNetwork.CurrentRoom.CustomProperties != null &&
            PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(RoundIdPropertyKey, out object roundObj) &&
            roundObj is int roundId)
        {
            return roundId;
        }

        return 1;
    }

    private static void SetLocalSpectatorProperty(bool isSpectator)
    {
        if (!PhotonNetwork.InRoom || PhotonNetwork.LocalPlayer == null)
        {
            return;
        }

        Hashtable props = new Hashtable
        {
            { PlayerSpectatorPropertyKey, isSpectator }
        };
        PhotonNetwork.LocalPlayer.SetCustomProperties(props);
    }
}
