using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Hearts, tools, parts, batteries and the pause button. Only listens to GameEvents.</summary>
public class HUD : MonoBehaviour
{
    private static readonly Color MissingTool = new(0f, 0f, 0f, 0.35f); // a dark shape until it is found

    [SerializeField] private Image[] hearts;
    [SerializeField] private Sprite fullHeart;
    [SerializeField] private Sprite emptyHeart;
    [SerializeField] private TMP_Text partsText;
    [SerializeField] private TMP_Text batteriesText;
    [Tooltip("Same order as ToolType.")]
    [SerializeField] private Image[] toolIcons;
    [SerializeField] private Button pauseButton;

    private void Awake()
    {
        pauseButton.onClick.AddListener(() =>
        {
            AudioManager.Play(Sfx.Click);
            GameManager.Instance.Pause();
        });
        foreach (Image icon in toolIcons) icon.color = MissingTool;
        ShowParts(0);
        ShowBatteries(0);
    }

    private void OnEnable()
    {
        GameEvents.PlayerHealthChanged += ShowHearts;
        GameEvents.PartCollected += ShowParts;
        GameEvents.BatteryCollected += ShowBatteries;
        GameEvents.ToolCollected += ShowTool;
    }

    private void OnDisable()
    {
        GameEvents.PlayerHealthChanged -= ShowHearts;
        GameEvents.PartCollected -= ShowParts;
        GameEvents.BatteryCollected -= ShowBatteries;
        GameEvents.ToolCollected -= ShowTool;
    }

    private void ShowHearts(int hp)
    {
        for (int i = 0; i < hearts.Length; i++)
            hearts[i].sprite = i < hp ? fullHeart : emptyHeart;
    }

    private void ShowTool(ToolType tool) => toolIcons[(int)tool].color = Color.white;

    private void ShowParts(int total) => partsText.text = total.ToString();

    private void ShowBatteries(int total) => batteriesText.text = $"{total}/{SaveSystem.MaxStars}";
}
