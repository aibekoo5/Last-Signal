using UnityEngine;

/// <summary>Makes an important item easy to notice: it moves up and down, and light turns behind it.</summary>
public class FloatingItem : MonoBehaviour
{
    [SerializeField] private Transform item;
    [SerializeField] private Transform glow;
    [SerializeField] private float height = 0.12f;
    [SerializeField] private float speed = 3f;
    [SerializeField] private float glowDegreesPerSecond = 40f;

    private Vector3 start;

    private void Awake() => start = item.localPosition;

    private void Update()
    {
        item.localPosition = start + Vector3.up * (Mathf.Sin(Time.time * speed) * height);
        glow.Rotate(0f, 0f, glowDegreesPerSecond * Time.deltaTime);
    }
}
