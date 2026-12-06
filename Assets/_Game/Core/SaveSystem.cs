using System;
using UnityEngine;

/// <summary>
/// Unlocked levels and stars, stored as one JSON string in PlayerPrefs.
/// A missing or broken save falls back to a new game instead of crashing.
/// </summary>
public static class SaveSystem
{
    public const int MaxStars = 3;

    private const string Key = "save";

    [Serializable]
    private class SaveData
    {
        public int unlockedLevel = 1;
        public int[] stars = new int[SceneLoader.LevelCount];
    }

    private static SaveData data;

    private static SaveData Data => data ??= Load();

    /// <summary>The newest level the player may open.</summary>
    public static int UnlockedLevel => Data.unlockedLevel;

    public static bool IsUnlocked(int level) => level >= 1 && level <= Data.unlockedLevel;

    public static int GetStars(int level) => IsLevel(level) ? Data.stars[level - 1] : 0;

    /// <summary>Unlocks the next level and keeps the best star result (hidden batteries found).</summary>
    public static void CompleteLevel(int level, int stars)
    {
        if (!IsLevel(level))
        {
            Debug.LogError($"Cannot save: level {level} does not exist.");
            return;
        }

        int best = Mathf.Max(Data.stars[level - 1], Mathf.Clamp(stars, 0, MaxStars));
        Data.stars[level - 1] = best;
        Data.unlockedLevel = Mathf.Clamp(level + 1, Data.unlockedLevel, SceneLoader.LevelCount);

        PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
        PlayerPrefs.Save(); // Write now: Android may kill the app without a normal quit.
    }

    public static void ResetProgress()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
        data = null;
    }

    private static bool IsLevel(int level) => level >= 1 && level <= SceneLoader.LevelCount;

    private static SaveData Load()
    {
        string json = PlayerPrefs.GetString(Key, "");
        if (json.Length == 0) return new SaveData();

        try
        {
            return Repair(JsonUtility.FromJson<SaveData>(json));
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Save is broken, starting a new game: {e.Message}");
            return new SaveData();
        }
    }

    // The JSON can be valid and still hold impossible values, so bring everything into range.
    private static SaveData Repair(SaveData loaded)
    {
        var clean = new SaveData();
        if (loaded == null) return clean;

        clean.unlockedLevel = Mathf.Clamp(loaded.unlockedLevel, 1, SceneLoader.LevelCount);
        int count = Mathf.Min(loaded.stars?.Length ?? 0, clean.stars.Length);
        for (int i = 0; i < count; i++)
            clean.stars[i] = Mathf.Clamp(loaded.stars[i], 0, MaxStars);
        return clean;
    }

    // See GameEvents.ResetEvents: statics survive between Play Mode runs.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCache() => data = null;
}
