using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>The name and one line of the story at the start of a level, then it fades out.</summary>
public class LevelIntro : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text story;
    [SerializeField] private float showTime = 3f;
    [SerializeField] private float fadeTime = 0.6f;

    private IEnumerator Start()
    {
        LevelData data = LevelManager.Instance.Data;
        title.text = $"Level {data.number}: {data.title}";
        story.text = data.story;

        yield return new WaitForSeconds(showTime);
        for (float time = 0f; time < fadeTime; time += Time.deltaTime)
        {
            group.alpha = 1f - time / fadeTime;
            yield return null;
        }
        gameObject.SetActive(false);
    }
}
