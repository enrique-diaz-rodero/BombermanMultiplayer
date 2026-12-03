using System;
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

    private readonly List<GameObject> alivePlayers = new List<GameObject>();
    private int lastDisplayedCount = -1;
    private bool matchHasStarted;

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
        int aliveCount = alivePlayers.Count;
        bool shouldEndMatch = matchHasStarted && aliveCount <= 1;

        if (!shouldEndMatch && aliveCount == lastDisplayedCount)
        {
            return;
        }

        lastDisplayedCount = aliveCount;

        if (playersAliveText == null)
        {
            Debug.LogWarning("GameManager: playersAliveText is not assigned in the Inspector.");
            return;
        }

        if (shouldEndMatch)
        {
            playersAliveText.text = aliveCount == 1 ? "¡Ganador!" : "¡Empate!";
            Time.timeScale = 0f;
        }
        else
        {
            playersAliveText.text = $"Jugadores vivos: {aliveCount}";
        }
    }
}
