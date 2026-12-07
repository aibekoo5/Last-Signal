using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// An on-screen button that knows whether a finger is on it.
/// A normal UI Button reacts only when the finger is lifted, so it cannot fire continuously.
/// </summary>
public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private CanvasGroup visual;
    [SerializeField] private float idleAlpha = 0.6f;

    public bool Held { get; private set; }

    public void OnPointerDown(PointerEventData eventData) => SetHeld(true);
    public void OnPointerUp(PointerEventData eventData) => SetHeld(false);

    private void Awake() => SetHeld(false);
    private void OnDisable() => SetHeld(false);

    private void SetHeld(bool held)
    {
        Held = held;
        visual.alpha = held ? 1f : idleAlpha;
    }
}
