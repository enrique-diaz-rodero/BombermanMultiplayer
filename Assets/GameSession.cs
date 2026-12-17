using UnityEngine;

/// <summary>
/// Holds session configuration shared between the lobby menu and the gameplay scene.
/// </summary>
public static class GameSession
{
    private const string SkinPrefKey = "Bomberman_SelectedSkinIndex";
    private const string NicknamePrefKey = "Bomberman_PlayerNickname";

    public static readonly string[] SkinNames =
    {
        "Naranja",
        "Rojo",
        "Gris",
        "Azul"
    };

    public static readonly Color[] SkinColors =
    {
        new Color(1f, 0.55f, 0.1f, 1f),
        new Color(0.95f, 0.2f, 0.2f, 1f),
        new Color(0.6f, 0.6f, 0.65f, 1f),
        new Color(0.15f, 0.45f, 1f, 1f)
    };

    public static bool IsOfflineBotsMode = false;
    public static int OfflineBotCount = 1;
    public static bool OnlineFillWithBots = false;
    public static int OnlineBotTargetPlayers = 2;
    public static int SelectedSkinIndex = 0;
    public static string PlayerNickname = "Jugador";

    static GameSession()
    {
        SelectedSkinIndex = NormalizeSkinIndex(PlayerPrefs.GetInt(SkinPrefKey, 0));
        string savedNickname = PlayerPrefs.GetString(NicknamePrefKey, "Jugador");
        PlayerNickname = string.IsNullOrWhiteSpace(savedNickname) ? "Jugador" : savedNickname.Trim();
    }

    public static int NormalizeSkinIndex(int index)
    {
        int count = SkinNames.Length;
        return ((index % count) + count) % count;
    }

    public static void SetSelectedSkinIndex(int index)
    {
        SelectedSkinIndex = NormalizeSkinIndex(index);
        PlayerPrefs.SetInt(SkinPrefKey, SelectedSkinIndex);
        PlayerPrefs.Save();
    }

    public static string GetSkinName(int index)
    {
        return SkinNames[NormalizeSkinIndex(index)];
    }

    public static Color GetSkinColor(int index)
    {
        return SkinColors[NormalizeSkinIndex(index)];
    }

    public static void SetPlayerNickname(string nickname)
    {
        string trimmed = string.IsNullOrWhiteSpace(nickname) ? "Jugador" : nickname.Trim();
        PlayerNickname = trimmed;
        PlayerPrefs.SetString(NicknamePrefKey, trimmed);
        PlayerPrefs.Save();
    }

    public static void SetOfflineBotCount(int botCount)
    {
        OfflineBotCount = Mathf.Clamp(botCount, 0, 3);
    }

    public static void SetOnlineFillWithBots(bool fillWithBots)
    {
        OnlineFillWithBots = fillWithBots;
    }

    public static void SetOnlineBotTargetPlayers(int targetPlayers)
    {
        OnlineBotTargetPlayers = Mathf.Clamp(targetPlayers, 2, 4);
    }

    public static int CalculateOnlineBotCount(int activeHumanCount)
    {
        if (!OnlineFillWithBots)
        {
            return 0;
        }

        int target = Mathf.Clamp(OnlineBotTargetPlayers, 2, 4);
        int clampedHumans = Mathf.Max(0, activeHumanCount);
        return Mathf.Clamp(target - clampedHumans, 0, 3);
    }
}
