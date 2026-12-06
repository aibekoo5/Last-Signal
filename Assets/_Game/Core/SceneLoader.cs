using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The only place that knows scene names. Scenes must be in the Build Profiles scene list.
/// </summary>
public static class SceneLoader
{
    public const int LevelCount = 3;

    private const string MainMenuScene = "MainMenu";
    private const string LevelPrefix = "Level_";

    /// <summary>Number of the open level (1..LevelCount), or 0 outside the levels.</summary>
    public static int CurrentLevel
    {
        get
        {
            string scene = SceneManager.GetActiveScene().name;
            return scene.StartsWith(LevelPrefix)
                   && int.TryParse(scene.Substring(LevelPrefix.Length), out int level)
                ? level
                : 0;
        }
    }

    public static bool HasNextLevel => CurrentLevel > 0 && CurrentLevel < LevelCount;

    public static void LoadMainMenu() => Load(MainMenuScene);

    public static void LoadLevel(int level)
    {
        if (level < 1 || level > LevelCount)
        {
            Debug.LogError($"Level {level} does not exist.");
            return;
        }

        Load(LevelPrefix + level);
    }

    /// <summary>Opens the next level, or the main menu after the last one.</summary>
    public static void LoadNextLevel()
    {
        if (HasNextLevel) LoadLevel(CurrentLevel + 1);
        else LoadMainMenu();
    }

    public static void RestartLevel() => Load(SceneManager.GetActiveScene().name);

    private static void Load(string scene)
    {
        Time.timeScale = 1f; // Pause and Win/Lose freeze time; never carry that into the next scene.
        SceneManager.LoadScene(scene);
    }
}
