using UnityEngine;
using UnityEngine.UI;

/// <summary>Turns all sound on and off. Used in the main menu and in the pause menu.</summary>
[RequireComponent(typeof(Button))]
public class SoundButton : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private Sprite soundOn;
    [SerializeField] private Sprite soundOff;

    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(() =>
        {
            AudioManager.Muted = !AudioManager.Muted;
            AudioManager.Play(Sfx.Click);
            Refresh();
        });
    }

    private void OnEnable() => Refresh();

    private void Refresh() => icon.sprite = AudioManager.Muted ? soundOff : soundOn;
}
