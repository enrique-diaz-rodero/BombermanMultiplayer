using System;
using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using TMPro;
using UnityEngine;

/// <summary>
/// Tracks players tagged with "Player", updates the HUD counter when players are destroyed,
/// and displays the winner message when only one player remains alive.
/// </summary>
public class GameManager : MonoBehaviour
{
    [SerializeField] private TMP_Text playersAliveText;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private string playerPrefabName = "PlayerPrefab";
    [SerializeField] private MapGenerator mapGenerator;
    [SerializeField] private float returnToLobbyDelay = 5f;
    [SerializeField] private string lobbySceneName = "LobbyScene";

    private readonly List<GameObject> alivePlayers = new List<GameObject>();
    private int lastDisplayedCount = -1;
    private bool matchHasStarted;
    private bool matchHasEnded;

    private void Start()
    {
        Time.timeScale = 1f;
        SpawnLocalPlayer();
        InitializePlayers();
        UpdateMatchStartState();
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
        GameObject[] foundPlayers = GameObject.FindGameObjectsWithTag(playerTag);

        foreach (GameObject player in foundPlayers)
        {
            if (player != null)
            {
                alivePlayers.Add(player);
            }
        }
    }

    private bool SyncAlivePlayers()
    {
        bool changed = false;

        if (!matchHasStarted)
        {
            GameObject[] foundPlayers = GameObject.FindGameObjectsWithTag(playerTag);
            foreach (GameObject player in foundPlayers)
            {
                if (player != null && !alivePlayers.Contains(player))
                {
                    alivePlayers.Add(player);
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
        bool shouldEndMatch = matchHasStarted && aliveCount <= 1;

        if (!shouldEndMatch && aliveCount == lastDisplayedCount)
        {
            return;
        }

        lastDisplayedCount = aliveCount;

        if (shouldEndMatch)
        {
            matchHasEnded = true;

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

        playersAliveText.text = $"Jugadores vivos: {aliveCount}";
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

    private IEnumerator ReturnToLobbyAfterDelay()
    {
        yield return new WaitForSecondsRealtime(returnToLobbyDelay);
        Time.timeScale = 1f;

        if (!PhotonNetwork.InRoom || PhotonNetwork.IsMasterClient)
        {
            PhotonNetwork.LoadLevel(lobbySceneName);
        }
    }
}
