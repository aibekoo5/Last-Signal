using UnityEngine;
using UnityEngine.UI;

/// <summary>Level buttons with stars. Locked levels cannot be opened.</summary>
public class LevelSelect : MonoBehaviour
{
    [SerializeField] private LevelButton[] levels;
    [SerializeField] private Button backButton;

    private void Awake()
    {
        backButton.onClick.AddListener(() =>
        {
            AudioManager.Play(Sfx.Click);
            gameObject.SetActive(false);
        });
    }

    private void OnEnable()
    {
        for (int i = 0; i < levels.Length; i++)
            levels[i].Show(i + 1, SaveSystem.IsUnlocked(i + 1), SaveSystem.GetStars(i + 1));
    }
}
