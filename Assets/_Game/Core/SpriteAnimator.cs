using UnityEngine;

/// <summary>Plays a list of sprites in a loop, or once and then removes the object.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteAnimator : MonoBehaviour
{
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float framesPerSecond = 8f;
    [SerializeField] private bool destroyAtEnd;

    private SpriteRenderer spriteRenderer;
    private float time;

    private void Awake() => spriteRenderer = GetComponent<SpriteRenderer>();

    /// <summary>Switches to another animation. Calling it every frame with the same one is fine.</summary>
    public void Play(Sprite[] newFrames, float fps)
    {
        framesPerSecond = fps;
        if (frames == newFrames) return;
        frames = newFrames;
        time = 0f;
    }

    private void Update()
    {
        if (frames == null || frames.Length == 0) return;

        int frame = (int)(time * framesPerSecond);
        if (destroyAtEnd && frame >= frames.Length)
        {
            Destroy(gameObject);
            return;
        }

        spriteRenderer.sprite = frames[frame % frames.Length];
        time += Time.deltaTime;
    }
}
