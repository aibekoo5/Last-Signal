using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Play opens the newest unlocked level, Levels opens the level select screen.</summary>
public class MainMenu : MonoBehaviour
{
    [SerializeField] private Button playButton;
    [SerializeField] private Button levelsButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private GameObject levelSelect;

    private void Awake()
    {
        levelSelect.SetActive(false);
        playButton.onClick.AddListener(() => SceneLoader.LoadLevel(SaveSystem.UnlockedLevel));
        levelsButton.onClick.AddListener(() => levelSelect.SetActive(true));
        quitButton.onClick.AddListener(Application.Quit);
        foreach (Button button in new[] { playButton, levelsButton, quitButton })
            button.onClick.AddListener(() => AudioManager.Play(Sfx.Click));
    }

    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;

        if (levelSelect.activeSelf) levelSelect.SetActive(false);
        else Application.Quit();
    }
}
