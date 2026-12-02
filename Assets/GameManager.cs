using System.Collections.Generic;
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

    private readonly List<GameObject> alivePlayers = new List<GameObject>();
    private int lastDisplayedCount = -1;

    private void Start()
    {
        InitializePlayers();
        UpdateStatusText();
    }

    private void Update()
    {
        if (RemoveDestroyedPlayers())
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

    private bool RemoveDestroyedPlayers()
    {
        bool removedAny = false;

        for (int i = alivePlayers.Count - 1; i >= 0; i--)
        {
            if (alivePlayers[i] == null)
            {
                alivePlayers.RemoveAt(i);
                removedAny = true;
            }
        }

        return removedAny;
    }

    private void UpdateStatusText()
    {
        int aliveCount = alivePlayers.Count;
        if (aliveCount == lastDisplayedCount)
        {
            return;
        }

        lastDisplayedCount = aliveCount;

        if (playersAliveText == null)
        {
            Debug.LogWarning("GameManager: playersAliveText is not assigned in the Inspector.");
            return;
        }

        if (aliveCount == 1)
        {
            playersAliveText.text = "¡Ganador!";
            Time.timeScale = 0f;
        }
        else
        {
            playersAliveText.text = $"Jugadores vivos: {aliveCount}";
        }
    }
}
