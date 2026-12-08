using System.Linq;
using UnityEngine;

/// <summary>Turns around the player and points to the nearest tool, or to the station when all are found.</summary>
public class ObjectiveArrow : MonoBehaviour
{
    [SerializeField] private float distance = 1.5f;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [Tooltip("The arrow is hidden when the target is this close.")]
    [SerializeField] private float hideDistance = 4f;

    private Transform player;
    private Transform station;
    private Collectible[] tools;

    private void Start()
    {
        player = GameObject.FindWithTag("Player").transform;
        station = FindAnyObjectByType<RepairStation>().transform;
        tools = FindObjectsByType<Collectible>().Where(item => item.IsTool).ToArray();
    }

    private void LateUpdate()
    {
        Vector3 center = player.position + Vector3.up * 0.5f;
        Transform target = station;
        float best = float.MaxValue;
        foreach (Collectible tool in tools)
        {
            if (tool == null) continue; // already collected
            float toTool = Vector2.Distance(center, tool.transform.position);
            if (toTool >= best) continue;
            best = toTool;
            target = tool.transform;
        }

        Vector2 direction = target.position - center;
        spriteRenderer.enabled = direction.magnitude > hideDistance;
        transform.position = center + (Vector3)(direction.normalized * distance);
        transform.right = direction;
    }
}
