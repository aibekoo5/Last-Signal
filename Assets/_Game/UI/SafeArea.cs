using UnityEngine;

/// <summary>Keeps the UI away from the camera cut-out and rounded corners of the phone.</summary>
[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    private RectTransform rect;
    private Rect applied;

    private void Awake() => rect = GetComponent<RectTransform>();

    // Checked every frame because turning the phone over moves the cut-out to the other side.
    private void Update()
    {
        Rect safe = Screen.safeArea;
        if (safe == applied) return;

        applied = safe;
        var screen = new Vector2(Screen.width, Screen.height);
        rect.anchorMin = safe.min / screen;
        rect.anchorMax = safe.max / screen;
    }
}
