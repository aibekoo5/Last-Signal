using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// On-screen stick. It covers the left part of the screen, and the stick jumps to the place
/// where the thumb lands, so the player does not have to look for it.
/// </summary>
public class Joystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [SerializeField] private RectTransform stick;
    [SerializeField] private RectTransform knob;
    [SerializeField] private CanvasGroup visual;
    [SerializeField] private float radius = 80f;
    [Tooltip("Smaller movements are ignored, otherwise a resting thumb makes the hero creep.")]
    [SerializeField] private float deadZone = 0.2f;

    /// <summary>Direction and strength, length 0..1.</summary>
    public Vector2 Value { get; private set; }

    private Vector2 restPosition;

    private void Awake() => restPosition = stick.anchoredPosition;

    public void OnPointerDown(PointerEventData eventData)
    {
        stick.localPosition = ToLocal(eventData);
        visual.alpha = 1f;
    }

    public void OnDrag(PointerEventData eventData)
    {
        Vector2 offset = Vector2.ClampMagnitude((ToLocal(eventData) - (Vector2)stick.localPosition) / radius, 1f);
        knob.localPosition = offset * radius;
        Value = offset.magnitude < deadZone ? Vector2.zero : offset;
    }

    public void OnPointerUp(PointerEventData eventData) => Release();

    private void OnDisable() => Release();

    private void Release()
    {
        Value = Vector2.zero;
        stick.anchoredPosition = restPosition;
        knob.localPosition = Vector3.zero;
        visual.alpha = 0.6f;
    }

    private Vector2 ToLocal(PointerEventData eventData)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, eventData.position,
            eventData.pressEventCamera, out Vector2 point);
        return point;
    }
}
