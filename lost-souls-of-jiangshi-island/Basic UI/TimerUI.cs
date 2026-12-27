using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD countdown for the active wave. Polls WaveManager directly rather than subscribing to
/// SpineEvents.OnWaveTimerTick, because that event only fires once per second — fine for the
/// CSV, far too chunky for a bar that has to drain smoothly across a 12 second wave.
///
/// IMPORTANT scene requirement: this must live on a canvas that is NOT a member of
/// MapManager.allMaps. SafeTransition deactivates every entry in that array on each branch
/// swap, so a timer parented under a branch would blink out every time the player opens a
/// zone camera — exactly when the pressure needs to be most visible.
/// </summary>
public class TimerUI : MonoBehaviour
{
    [Header("Wiring")]
    [SerializeField] private WaveManager waveManager;
    [SerializeField] private TextMeshProUGUI timeText;
    [Tooltip("Image with Type set to Filled. Optional — leave empty for a number-only HUD.")]
    [SerializeField] private Image fillBar;

    [Header("Thresholds")]
    [Tooltip("Fraction of the wave duration below which the timer turns amber.")]
    [SerializeField, Range(0f, 1f)] private float warningThreshold = 0.4f;
    [Tooltip("Seconds remaining below which the timer turns red and pulses.")]
    [SerializeField] private float criticalSeconds = 5f;

    [Header("Colors")]
    [SerializeField] private Color normalColor = new Color(0.85f, 0.85f, 0.85f);
    [SerializeField] private Color warningColor = new Color(1f, 0.72f, 0.20f);
    [SerializeField] private Color criticalColor = new Color(0.93f, 0.24f, 0.24f);

    [Header("Critical Pulse")]
    [SerializeField] private float pulseSpeed = 4f;
    [SerializeField] private float pulseScale = 0.12f;

    private Vector3 timeTextBaseScale = Vector3.one;
    private bool hasWarnedMissingManager;

    // The displayed number only changes once a second; caching it avoids allocating a string
    // every frame for the whole session.
    private int lastDisplayedSeconds = -1;

    private void Awake()
    {
        if (timeText != null)
        {
            timeTextBaseScale = timeText.rectTransform.localScale;
        }
    }

    private void Update()
    {
        if (waveManager == null)
        {
            // Same late-binding fallback GameSessionWireManager uses — the WaveManager may
            // live on a DontDestroyOnLoad object that outlives the scene this HUD sits in.
            waveManager = FindAnyObjectByType<WaveManager>();
            if (waveManager == null)
            {
                if (!hasWarnedMissingManager)
                {
                    hasWarnedMissingManager = true;
                    Debug.LogWarning("[TimerUI] No WaveManager found; countdown is idle.", this);
                }
                return;
            }
        }

        // Between waves the manager sits in TruthReport/SessionEnd. Freeze on the last value
        // rather than clearing it, so the player can still see how close the wave ran.
        if (!waveManager.IsWaveActive)
        {
            return;
        }

        float remaining = Mathf.Max(0f, waveManager.TimeRemaining);
        float duration = waveManager.CurrentWaveDuration;

        // Ceil, so the display reads "1" for the whole final second instead of
        // snapping to 0 with a second still left to play.
        int wholeSeconds = Mathf.CeilToInt(remaining);
        if (timeText != null && wholeSeconds != lastDisplayedSeconds)
        {
            lastDisplayedSeconds = wholeSeconds;
            timeText.text = wholeSeconds.ToString();
        }

        if (fillBar != null)
        {
            fillBar.fillAmount = duration > 0f ? Mathf.Clamp01(remaining / duration) : 0f;
        }

        Color tint = normalColor;
        if (remaining <= criticalSeconds)
        {
            tint = criticalColor;
        }
        else if (duration > 0f && remaining / duration <= warningThreshold)
        {
            tint = warningColor;
        }

        if (timeText != null) timeText.color = tint;
        if (fillBar != null) fillBar.color = tint;

        ApplyPulse(remaining > 0f && remaining <= criticalSeconds);
    }

    private void ApplyPulse(bool active)
    {
        if (timeText == null) return;

        if (!active)
        {
            timeText.rectTransform.localScale = timeTextBaseScale;
            return;
        }

        // unscaledTime so the pulse keeps beating even if a pause menu ever zeroes timeScale
        float t = Mathf.PingPong(Time.unscaledTime * pulseSpeed, 1f);
        timeText.rectTransform.localScale = timeTextBaseScale * (1f + t * pulseScale);
    }
}
