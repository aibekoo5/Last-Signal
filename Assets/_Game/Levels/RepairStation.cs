using TMPro;
using UnityEngine;

/// <summary>
/// The broken antenna at the end of a level. With all the tools the player stands next to it
/// and it gets repaired. It can also have a guard (the Big Drone) that must be destroyed first.
/// </summary>
public class RepairStation : MonoBehaviour
{
    [SerializeField] private float repairTime = 2.5f;
    [Tooltip("Optional. The station cannot be repaired until this object is destroyed.")]
    [SerializeField] private GameObject guard;

    [Header("Look")]
    [SerializeField] private GameObject bubble;
    [SerializeField] private TMP_Text message;
    [SerializeField] private GameObject progressBar;
    [SerializeField] private Transform progressFill;
    [SerializeField] private GameObject signalWave;

    private bool playerNear;
    private bool repaired;
    private float progress;

    private void Awake()
    {
        bubble.SetActive(false);
        progressBar.SetActive(false);
        signalWave.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D other) => SetPlayerNear(other, true);
    private void OnTriggerExit2D(Collider2D other) => SetPlayerNear(other, false);

    private void SetPlayerNear(Collider2D other, bool near)
    {
        if (other.CompareTag("Player")) playerNear = near;
    }

    private void Update()
    {
        if (repaired) return;

        int toolsLeft = LevelManager.Instance.ToolsLeft;
        // Unity makes a destroyed object equal to null, so no link to the enemy code is needed.
        bool guarded = guard != null;
        bool repairing = playerNear && toolsLeft == 0 && !guarded;

        bubble.SetActive(playerNear);
        progressBar.SetActive(progress > 0f);
        if (playerNear)
            message.text = toolsLeft > 0 ? $"Find {toolsLeft} more tool{(toolsLeft > 1 ? "s" : "")} to repair me"
                : guarded ? "Destroy the Big Drone first" : "Repairing...";

        if (!repairing) return;

        if (progress == 0f) AudioManager.Play(Sfx.Repair);
        progress += Time.deltaTime / repairTime;
        progressFill.localScale = new Vector3(Mathf.Clamp01(progress), 1f, 1f);
        if (progress < 1f) return;

        repaired = true;
        signalWave.SetActive(true);
        LevelManager.Instance.Complete();
    }
}
