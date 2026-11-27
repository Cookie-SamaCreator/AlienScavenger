using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class TextBlinker : MonoBehaviour
{
    [SerializeField, Min(0.01f), Tooltip("Duration of each visible and hidden phase when fading is disabled.")]
    private float blink_time = 0.5f;
    [SerializeField, Tooltip("Fade the text out and back in instead of switching its visibility.")]
    private bool fade_in_out;
    [SerializeField, Min(0.01f), Tooltip("Duration of each fade in or fade out.")]
    private float fade_duration = 0.5f;
    [SerializeField, Tooltip("Continue animating while the game is paused.")]
    private bool use_unscaled_time;

    private TMP_Text text;
    private Color original_color;
    private Coroutine blinkRoutine;

    private void OnEnable()
    {
        text = GetComponent<TMP_Text>();
        original_color = text.color;
        blinkRoutine = StartCoroutine(BlinkLoop());
    }

    private void OnDisable()
    {
        if (blinkRoutine != null)
        {
            StopCoroutine(blinkRoutine);
            blinkRoutine = null;
        }

        SetAlpha(original_color.a);
    }

    private System.Collections.IEnumerator BlinkLoop()
    {
        while (true)
        {
            if (fade_in_out)
            {
                yield return FadeTo(0f);
                yield return FadeTo(original_color.a);
            }
            else
            {
                yield return Wait(blink_time);
                SetAlpha(0f);
                yield return Wait(blink_time);
                SetAlpha(original_color.a);
            }
        }
    }

    private System.Collections.IEnumerator FadeTo(float targetAlpha)
    {
        float startAlpha = text.color.a;
        float duration = Mathf.Max(0.01f, fade_duration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += use_unscaled_time ? Time.unscaledDeltaTime : Time.deltaTime;
            SetAlpha(Mathf.Lerp(startAlpha, targetAlpha, Mathf.Clamp01(elapsed / duration)));
            yield return null;
        }

        SetAlpha(targetAlpha);
    }

    private object Wait(float duration)
    {
        duration = Mathf.Max(0.01f, duration);
        if (use_unscaled_time)
        {
            return new WaitForSecondsRealtime(duration);
        }

        return new WaitForSeconds(duration);
    }

    private void SetAlpha(float alpha)
    {
        Color color = text.color;
        color.a = alpha;
        text.color = color;
    }
}
