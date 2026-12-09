using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Opens when GameManager goes to Paused. The Android Back button also pauses and resumes.</summary>
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button menuButton;

    private void Awake()
    {
        panel.SetActive(false);
        resumeButton.onClick.AddListener(() => GameManager.Instance.Resume());
        restartButton.onClick.AddListener(SceneLoader.RestartLevel);
        menuButton.onClick.AddListener(SceneLoader.LoadMainMenu);
        foreach (Button button in new[] { resumeButton, restartButton, menuButton })
            button.onClick.AddListener(() => AudioManager.Play(Sfx.Click));
    }

    private void OnEnable() => GameManager.StateChanged += OnStateChanged;
    private void OnDisable() => GameManager.StateChanged -= OnStateChanged;

    private void OnStateChanged(GameState state) => panel.SetActive(state == GameState.Paused);

    private void Update()
    {
        // Unity reports the Android Back button as Escape.
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;

        if (GameManager.Instance.State == GameState.Paused) GameManager.Instance.Resume();
        else GameManager.Instance.Pause();
    }
}
