using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Joins the on-screen controls and the keyboard into one input. The player scripts read only this.
/// Runs before other scripts so that everyone sees the input of the current frame.
/// </summary>
[DefaultExecutionOrder(-100)]
public class TouchInput : MonoBehaviour
{
    [SerializeField] private Joystick joystick;
    [SerializeField] private HoldButton fire;

    public static TouchInput Instance { get; private set; }

    /// <summary>Direction of the movement, length 0..1.</summary>
    public Vector2 Move { get; private set; }
    public bool Fire { get; private set; }

    private void Awake() => Instance = this;

    private void Update()
    {
        Vector2 move = joystick.Value;
        bool fireHeld = fire.Held;

        Keyboard keys = Keyboard.current; // null on a phone without a keyboard
        if (keys != null)
        {
            if (keys.aKey.isPressed || keys.leftArrowKey.isPressed) move.x -= 1f;
            if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) move.x += 1f;
            if (keys.sKey.isPressed || keys.downArrowKey.isPressed) move.y -= 1f;
            if (keys.wKey.isPressed || keys.upArrowKey.isPressed) move.y += 1f;
            fireHeld |= keys.spaceKey.isPressed;
        }

        Move = Vector2.ClampMagnitude(move, 1f); // the diagonal must not be faster
        Fire = fireHeld;
    }
}
