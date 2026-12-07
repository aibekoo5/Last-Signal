using UnityEngine;

/// <summary>Everything the player picks up by walking over it.</summary>
public class Collectible : MonoBehaviour
{
    private enum Kind { Part, Battery, Tool, Medkit }

    [SerializeField] private Kind kind;
    [Tooltip("Only for Kind = Tool.")]
    [SerializeField] private ToolType tool;
    [Tooltip("Only for Kind = Medkit: hearts it restores.")]
    [SerializeField] private int hearts = 2;
    [SerializeField] private GameObject collectEffect;

    /// <summary>Used by ObjectiveArrow to find the tools that are left.</summary>
    public bool IsTool => kind == Kind.Tool;

    private bool collected;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || !other.CompareTag("Player")) return;

        collected = true; // Destroy works at the end of the frame, so guard against a second call.
        switch (kind)
        {
            case Kind.Part:
                AudioManager.Play(Sfx.Part);
                LevelManager.Instance.AddPart();
                break;
            case Kind.Battery:
                AudioManager.Play(Sfx.Battery);
                LevelManager.Instance.AddBattery();
                break;
            case Kind.Tool:
                AudioManager.Play(Sfx.Tool);
                LevelManager.Instance.AddTool(tool);
                break;
            case Kind.Medkit:
                AudioManager.Play(Sfx.Medkit);
                GameEvents.RaiseMedkitCollected(hearts);
                break;
        }

        Instantiate(collectEffect, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }
}
