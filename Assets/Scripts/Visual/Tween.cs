using System;
using System.Collections;
using UnityEngine;

public enum Ease
{
    Linear,
    OutQuad,
    OutBack,
    InOutSine
}

/// <summary>
/// Tiny coroutine tweens. They run on a hidden runner object, so the tweened object
/// does not need to be active; a destroyed target simply ends its tween.
/// </summary>
public static class Tween
{
    private class Runner : MonoBehaviour
    {
    }

    private static Runner runner;

    private static Runner Host
    {
        get
        {
            if (runner == null)
            {
                var go = new GameObject("TweenRunner");
                UnityEngine.Object.DontDestroyOnLoad(go);
                runner = go.AddComponent<Runner>();
            }
            return runner;
        }
    }

    public static float Evaluate(Ease ease, float t)
    {
        t = Mathf.Clamp01(t);
        switch (ease)
        {
            case Ease.OutQuad: return 1f - (1f - t) * (1f - t);
            case Ease.OutBack:
                const float c1 = 1.70158f, c3 = c1 + 1f;
                return 1f + c3 * Mathf.Pow(t - 1f, 3) + c1 * Mathf.Pow(t - 1f, 2);
            case Ease.InOutSine: return -(Mathf.Cos(Mathf.PI * t) - 1f) / 2f;
            default: return t;
        }
    }

    /// <summary>
    /// After delay, begin() captures the start values and returns the per-frame step(eased 0..1);
    /// it runs for dur seconds (unscaled time), then done. Stops quietly once alive() is false.
    /// </summary>
    public static Coroutine Run(float dur, Ease ease, Func<Action<float>> begin, Func<bool> alive, Action done = null, float delay = 0f) =>
        Host.StartCoroutine(Routine(dur, ease, begin, alive, done, delay));

    private static IEnumerator Routine(float dur, Ease ease, Func<Action<float>> begin, Func<bool> alive, Action done, float delay)
    {
        if (delay > 0)
            yield return new WaitForSecondsRealtime(delay);
        if (!alive())
            yield break;

        var step = begin();
        float t = 0;
        while (t < dur)
        {
            if (!alive())
                yield break;
            step(Evaluate(ease, t / dur));
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        if (!alive())
            yield break;
        step(1f);
        done?.Invoke();
    }

    public static Coroutine Scale(Transform target, Vector3 to, float dur, Ease ease = Ease.OutQuad, float delay = 0f, Action done = null) =>
        Run(dur, ease, () =>
        {
            Vector3 from = target.localScale;
            return k => target.localScale = Vector3.LerpUnclamped(from, to, k);
        }, () => target != null, done, delay);

    public static Coroutine Move(RectTransform target, Vector2 to, float dur, Ease ease = Ease.OutQuad, float delay = 0f, Action done = null) =>
        Run(dur, ease, () =>
        {
            Vector2 from = target.anchoredPosition;
            return k => target.anchoredPosition = Vector2.LerpUnclamped(from, to, k);
        }, () => target != null, done, delay);

    public static Coroutine Fade(CanvasGroup target, float to, float dur, float delay = 0f, Action done = null) =>
        Run(dur, Ease.Linear, () =>
        {
            float from = target.alpha;
            return k => target.alpha = Mathf.Lerp(from, to, k);
        }, () => target != null, done, delay);

    /// <summary>Quick grow-and-back (1 → 1+amount → 1).</summary>
    public static Coroutine Punch(Transform target, float amount, float dur, float delay = 0f) =>
        Run(dur, Ease.Linear, () => k => target.localScale = Vector3.one * (1f + amount * Mathf.Sin(k * Mathf.PI)),
            () => target != null, () => target.localScale = Vector3.one, delay);
}
