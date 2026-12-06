using UnityEngine;

/// <summary>Runs once at launch, before the first scene.</summary>
public static class GameBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Start()
    {
        Application.targetFrameRate = 60; // Android limits games to 30 FPS by default.
        Object.Instantiate(Resources.Load<AudioManager>("AudioManager"));
    }
}
