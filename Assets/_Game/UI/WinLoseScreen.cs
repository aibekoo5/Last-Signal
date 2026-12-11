using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Opens on Won or Lost and shows what was collected in this attempt.</summary>
public class WinLoseScreen : MonoBehaviour
{
    private const int PointsPerPart = 10;
    private const float Delay = 0.7f;

    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text details;
    [SerializeField] private Image[] stars;
    [SerializeField] private Sprite fullStar;
    [SerializeField] private Sprite emptyStar;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button menuButton;

    private int parts;
    private int batteries;
    private int enemyPoints;

    private void Awake()
    {
        panel.SetActive(false);
        nextButton.onClick.AddListener(SceneLoader.LoadNextLevel);
        restartButton.onClick.AddListener(SceneLoader.RestartLevel);
        menuButton.onClick.AddListener(SceneLoader.LoadMainMenu);
        foreach (Button button in new[] { nextButton, restartButton, menuButton })
            button.onClick.AddListener(() => AudioManager.Play(Sfx.Click));
    }

    private void OnEnable()
    {
        GameManager.StateChanged += OnStateChanged;
        GameEvents.PartCollected += OnPartCollected;
        GameEvents.BatteryCollected += OnBatteryCollected;
        GameEvents.EnemyDefeated += OnEnemyDefeated;
    }

    private void OnDisable()
    {
        GameManager.StateChanged -= OnStateChanged;
        GameEvents.PartCollected -= OnPartCollected;
        GameEvents.BatteryCollected -= OnBatteryCollected;
        GameEvents.EnemyDefeated -= OnEnemyDefeated;
    }

    private void OnPartCollected(int total) => parts = total;
    private void OnBatteryCollected(int total) => batteries = total;
    private void OnEnemyDefeated(int points) => enemyPoints += points;

    private void OnStateChanged(GameState state)
    {
        if (state == GameState.Won || state == GameState.Lost) StartCoroutine(Show(state == GameState.Won));
    }

    private IEnumerator Show(bool won)
    {
        yield return new WaitForSecondsRealtime(Delay); // game time is stopped here

        bool gameFinished = won && !SceneLoader.HasNextLevel;
        title.text = !won ? "Game over" : gameFinished ? "Signal restored!" : "Level complete!";
        details.text = $"Parts {parts}/{GameManager.Instance.PartsInLevel}     Score {parts * PointsPerPart + enemyPoints}";
        for (int i = 0; i < stars.Length; i++)
            stars[i].sprite = i < batteries ? fullStar : emptyStar;
        nextButton.gameObject.SetActive(won && SceneLoader.HasNextLevel);
        panel.SetActive(true);
    }
}
