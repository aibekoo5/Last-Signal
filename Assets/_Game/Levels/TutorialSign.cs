using UnityEngine;

/// <summary>Shows its text while the player stands near.</summary>
public class TutorialSign : MonoBehaviour
{
    [SerializeField] private GameObject bubble;

    private void Awake() => bubble.SetActive(false);

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player")) bubble.SetActive(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player")) bubble.SetActive(false);
    }
}
