using UnityEngine;

/// <summary>A slow, small heartbeat (scale) on a reward waiting to be taken. Layout is not affected.</summary>
public class ClaimPulse : MonoBehaviour
{
    private const float Amount = 0.06f;
    private const float Period = 1.4f;

    private void OnDisable() => transform.localScale = Vector3.one;

    private void Update()
    {
        // Quick swell, longer rest: a beat rather than a wobble.
        float t = Time.unscaledTime % Period / Period;
        float s = t < 0.3f ? Mathf.Sin(t / 0.3f * Mathf.PI) : 0f;
        transform.localScale = Vector3.one * (1f + Amount * s);
    }
}
