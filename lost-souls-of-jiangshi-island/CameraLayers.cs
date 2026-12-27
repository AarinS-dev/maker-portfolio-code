using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MapManager : MonoBehaviour
{
    /// <summary>
    /// A zone camera the player can verify from. Only these branches are rate-limited —
    /// Check / Oracle / Results / Allocation navigation stays free, since the cost we want
    /// to impose is on *verification*, not on using the UI.
    /// </summary>
    [System.Serializable]
    public class GatedCamera
    {
        [Tooltip("The branch root in allMaps that this camera view lives on.")]
        public GameObject branch;

        [Tooltip("Zone id this camera shows. Must match ZoneWaveData.zoneId exactly " +
                 "(Farmland / Shrine / Housing / Ghettos) or verification won't be recorded.")]
        public string zoneId;

        [Tooltip("Button that opens this camera. Greyed out while cooling down.")]
        public Button button;

        [Tooltip("Optional countdown readout shown on the button during cooldown.")]
        public TextMeshProUGUI cooldownLabel;

        [HideInInspector] public int lastLabelSeconds = -1;
    }

    [Header("Map Node Root Objects")]
    public GameObject[] allMaps;

    [Header("Zone Camera Cooldown")]
    [SerializeField] private GatedCamera[] gatedCameras;
    [Tooltip("Seconds before the player may re-enter a zone camera after leaving it. " +
             "Per-camera, not global — leaving Housing does not lock Shrine.")]
    [SerializeField] private float cameraCooldownSeconds = 3f;

    private GameObject previousMap;
    private GameObject currentMap;

    // branch -> Time.time at which that camera becomes enterable again
    private readonly Dictionary<GameObject, float> nextAllowedTime = new Dictionary<GameObject, float>();

    private void Start()
    {
        foreach (GameObject map in allMaps)
        {
            if (map != null && map.activeSelf)
            {
                currentMap = map;
                break;
            }
        }
    }

    private void Update()
    {
        RefreshCooldownUI();
    }

    public void GoToBranch(GameObject targetMap)
    {
        if (targetMap == null || targetMap == currentMap) return;

        // Blocked while cooling down: no transition, and crucially no previousMap overwrite,
        // so the back button still points where the player expects.
        if (IsOnCooldown(targetMap)) return;

        previousMap = currentMap;
        StartCoroutine(SafeTransition(targetMap));
    }

    public void GoToPreviousBranch()
    {
        if (previousMap == null) return;
        if (IsOnCooldown(previousMap)) return;
        StartCoroutine(SafeTransition(previousMap));
        previousMap = null;
    }

    // ====================================================================
    // ZONE CAMERA COOLDOWN
    // ====================================================================

    private GatedCamera FindGatedCamera(GameObject branch)
    {
        if (branch == null || gatedCameras == null) return null;
        for (int i = 0; i < gatedCameras.Length; i++)
        {
            if (gatedCameras[i] != null && gatedCameras[i].branch == branch)
            {
                return gatedCameras[i];
            }
        }
        return null;
    }

    private bool IsOnCooldown(GameObject branch)
    {
        return branch != null
            && nextAllowedTime.TryGetValue(branch, out float readyAt)
            && Time.time < readyAt;
    }

    /// <summary>
    /// Stamps the cooldown on the camera the player is leaving, and records the camera they
    /// are entering as a verification of that zone.
    /// </summary>
    private void HandleGatedTransition(GameObject leaving, GameObject entering)
    {
        if (leaving != null && leaving != entering && FindGatedCamera(leaving) != null)
        {
            // Time.time, not realtime — the cooldown shares a clock with the wave timer,
            // which is the whole point: looking around costs you the wave.
            nextAllowedTime[leaving] = Time.time + cameraCooldownSeconds;
        }

        GatedCamera entered = FindGatedCamera(entering);
        if (entered != null && VerificationTracker.Instance != null)
        {
            VerificationTracker.Instance.MarkVerified(entered.zoneId);
        }
    }

    private void RefreshCooldownUI()
    {
        if (gatedCameras == null) return;

        for (int i = 0; i < gatedCameras.Length; i++)
        {
            GatedCamera cam = gatedCameras[i];
            if (cam == null || cam.branch == null) continue;

            bool cooling = IsOnCooldown(cam.branch);

            if (cam.button != null)
            {
                cam.button.interactable = !cooling;
            }

            if (cam.cooldownLabel != null)
            {
                if (cooling)
                {
                    float left = nextAllowedTime[cam.branch] - Time.time;
                    int seconds = Mathf.CeilToInt(left);
                    cam.cooldownLabel.gameObject.SetActive(true);
                    // only rebuild the string when the whole second actually changes
                    if (seconds != cam.lastLabelSeconds)
                    {
                        cam.lastLabelSeconds = seconds;
                        cam.cooldownLabel.text = seconds.ToString();
                    }
                }
                else
                {
                    cam.lastLabelSeconds = -1;
                    cam.cooldownLabel.gameObject.SetActive(false);
                }
            }
        }
    }

    private IEnumerator SafeTransition(GameObject targetMap)
    {
        yield return new WaitForSecondsRealtime(0.05f);

        for (int i = 0; i < allMaps.Length; i++)
        {
            if (allMaps[i] != null)
            {
                allMaps[i].SetActive(false);
            }
        }

        targetMap.SetActive(true);

        // Stamp the cooldown on the camera being left, and mark the one being entered as
        // verified for this wave. Done here rather than in GoToBranch so it only fires for
        // transitions that actually happened.
        HandleGatedTransition(currentMap, targetMap);

        currentMap = targetMap;

        Canvas sceneCanvas = targetMap.GetComponentInChildren<Canvas>();
        
        if (sceneCanvas == null)
        {
            sceneCanvas = Object.FindFirstObjectByType<Canvas>();
        }

        if (sceneCanvas != null)
        {
            Camera newMapCamera = targetMap.GetComponentInChildren<Camera>(false);
            if (newMapCamera != null)
            {
                sceneCanvas.worldCamera = newMapCamera;
            }
        }

        CleanExtraAudioListeners();

        // ====================================================================
        // ULTIMATE SAFETY FIX: Double-check EventSystem on BOTH sides of the wait frame
        // ====================================================================
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.enabled = false;
        }

        yield return null; // Wait exactly 1 engine frame

        // Recheck to guarantee it wasn't destroyed or lost during the frame skip
        if (EventSystem.current != null)
        {
            EventSystem.current.enabled = true;
        }
        else
        {
            // Fallback: If it's completely missing from the scene, look for it or log it safely
            EventSystem sceneEventSystem = Object.FindFirstObjectByType<EventSystem>();
            if (sceneEventSystem != null)
            {
                sceneEventSystem.enabled = true;
            }
        }
        // ====================================================================
    }

    private void CleanExtraAudioListeners()
    {
        AudioListener[] listeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
        if (listeners.Length > 1)
        {
            for (int i = 1; i < listeners.Length; i++)
            {
                listeners[i].enabled = false;
            }
        }
    }
}
