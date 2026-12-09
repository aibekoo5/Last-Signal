using UnityEngine;
using UnityEngine.UI;

/// <summary>One card on the level select screen.</summary>
public class LevelButton : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private GameObject lockIcon;
    [SerializeField] private Image[] stars;
    [SerializeField] private Sprite fullStar;
    [SerializeField] private Sprite emptyStar;

    private int level;

    private void Awake()
    {
        button.onClick.AddListener(() =>
        {
            AudioManager.Play(Sfx.Click);
            SceneLoader.LoadLevel(level);
        });
    }

    public void Show(int number, bool unlocked, int starCount)
    {
        level = number;
        button.interactable = unlocked;
        lockIcon.SetActive(!unlocked);
        for (int i = 0; i < stars.Length; i++)
            stars[i].sprite = i < starCount ? fullStar : emptyStar;
    }
}
