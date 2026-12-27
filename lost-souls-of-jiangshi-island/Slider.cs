using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Linq;

public class ExorcistDeploymentManager : MonoBehaviour
{
    [Header("Dependencies")]
    [SerializeField] private ZoneController zoneController;
    [Tooltip("Drag the object with your ExorcistZoneSpawner script here.")]
    [SerializeField] private ExorcistZoneSpawner zoneSpawner;

    [Header("UI Element Arrays (Must match in size)")]
    [Tooltip("Sliders to control exorcist allocation for each active zone.")]
    public Slider[] sliders;
    [Tooltip("Text displays for individual slider counts.")]
    public TextMeshProUGUI[] valueTexts;
    [Tooltip("Text labels to show the actual Zone ID/Name for each slider. Order must match " +
             "the sliders array. TMP_Text so both TextMeshProUGUI and world-space TextMeshPro " +
             "labels can be used — the allocation panel's zone labels are the 3D kind.")]
    public TMP_Text[] zoneNameTexts;

    [Header("Global Pool UI Display")]
    [Tooltip("Optional text to show remaining unassigned exorcists.")]
    public TextMeshProUGUI remainingExorcistsText;

    // Maps slider indices to active Zone IDs dynamically
    private string[] sliderZoneMapping;
    // Internal array to keep track of current deployed counts safely
    private int[] deployedExorcists;
    // Flag to block recursive infinite event listener loops
    private bool isUpdatingSliders = false;

    private void Awake()
    {
        if (sliders.Length != valueTexts.Length)
        {
            Debug.LogError("ExorcistDeploymentManager: The number of sliders and value text fields must match!");
            return;
        }

        deployedExorcists = new int[sliders.Length];
        sliderZoneMapping = new string[sliders.Length];

        for (int i = 0; i < sliders.Length; i++)
        {
            int index = i; 
            sliders[index].wholeNumbers = true;
            sliders[index].minValue = 0;
            sliders[index].onValueChanged.AddListener((newValue) => 
            {
                OnSliderChanged(index, (int)newValue);
            });
        }
    }

    private void Start()
    {
        if (zoneController == null)
        {
            zoneController = FindFirstObjectByType<ZoneController>();
        }

        if (zoneSpawner == null)
        {
            zoneSpawner = FindFirstObjectByType<ExorcistZoneSpawner>();
        }
    }

    private void OnEnable()
    {
        SpineEvents.OnWaveReset += HandleWaveReset;
        SpineEvents.OnZoneActivated += HandleZoneActivated; 

        ResetAndRefreshUI();
    }

    private void OnDisable()
    {
        SpineEvents.OnWaveReset -= HandleWaveReset;
        SpineEvents.OnZoneActivated -= HandleZoneActivated;
    }

    private void HandleWaveReset(WaveData wave)
    {
        ResetAndRefreshUI();
    }

    private void HandleZoneActivated(string zoneId)
    {
        RefreshSliders();
    }

    public void ResetAndRefreshUI()
    {
        isUpdatingSliders = true;

        System.Array.Clear(deployedExorcists, 0, deployedExorcists.Length);
        System.Array.Clear(sliderZoneMapping, 0, sliderZoneMapping.Length);

        for (int i = 0; i < sliders.Length; i++)
        {
            sliders[i].value = 0;
            sliders[i].interactable = true; 
            UpdateTextDisplay(i, 0);
        }

        isUpdatingSliders = false;
        RefreshSliders();
    }

    public void RefreshSliders()
    {
        if (zoneController == null) return;

        isUpdatingSliders = true;
        List<string> activeZones = zoneController.GetActiveZoneIds().ToList();
        int remainingPool = zoneController.GetExorcistsRemaining();

        for (int i = 0; i < sliders.Length; i++)
        {
            if (i < activeZones.Count)
            {
                sliderZoneMapping[i] = activeZones[i];
                
                // Uppercased to match the existing all-caps look of the allocation panel.
                if (zoneNameTexts != null && i < zoneNameTexts.Length && zoneNameTexts[i] != null)
                {
                    zoneNameTexts[i].text = activeZones[i].ToUpper();
                }

                sliders[i].interactable = true;
                // Every slider spans the whole pool, and the shared budget is enforced by
                // clamping in OnSliderChanged instead. Giving each slider its own shrinking
                // maxValue used to make the OTHER handles visibly slide whenever one was
                // dragged, because a Slider's handle sits at value/maxValue — the values were
                // right, the handles just lied about them.
                sliders[i].maxValue = Mathf.Max(0, remainingPool);
            }
            else
            {
                sliderZoneMapping[i] = null;
                if (zoneNameTexts != null && i < zoneNameTexts.Length && zoneNameTexts[i] != null)
                {
                    zoneNameTexts[i].text = "INACTIVE";
                }
                sliders[i].interactable = false;
                sliders[i].value = 0;
                deployedExorcists[i] = 0;
            }
        }

        isUpdatingSliders = false;
        UpdateGlobalPoolUI();
    }

    void OnSliderChanged(int index, int requestedAmount)
    {
        if (isUpdatingSliders) return;

        string zoneId = sliderZoneMapping[index];
        if (string.IsNullOrEmpty(zoneId)) return;

        if (requestedAmount < 0) requestedAmount = 0;

        int spentElsewhere = 0;
        for (int i = 0; i < deployedExorcists.Length; i++)
        {
            if (i != index && !string.IsNullOrEmpty(sliderZoneMapping[i]))
            {
                spentElsewhere += deployedExorcists[i];
            }
        }

        // The pool only shrinks on commit, so during allocation this is the whole wave budget.
        int totalPool = Mathf.Max(0, zoneController.GetExorcistsRemaining());

        if (spentElsewhere + requestedAmount > totalPool)
        {
            requestedAmount = Mathf.Max(0, totalPool - spentElsewhere);

            isUpdatingSliders = true;
            sliders[index].value = requestedAmount;
            isUpdatingSliders = false;
        }

        deployedExorcists[index] = requestedAmount;

        // Deliberately does NOT touch the other sliders. The clamp above already prevents
        // overspending, and rewriting their maxValue is what made their handles jump.
        UpdateTextDisplay(index, requestedAmount);
        UpdateGlobalPoolUI();
    }

    void UpdateTextDisplay(int index, float value)
    {
        valueTexts[index].text = Mathf.Max(0, value).ToString("F0") + " Exorcists";
    }

    void UpdateGlobalPoolUI()
    {
        if (remainingExorcistsText == null || zoneController == null) return;

        int remainingInController = zoneController.GetExorcistsRemaining();
        int totalSpentInUI = deployedExorcists.Sum();
        int visualRemaining = Mathf.Max(0, remainingInController - totalSpentInUI);

        remainingExorcistsText.text = $"Available Pool: {visualRemaining}";
    }

    /// <summary>
    /// PUBLIC FUNCTION: Link this to your "Ready/Commit" UI button to spend points safely
    /// and physically terminate or wipe out the matching visual Exorcist GameObjects.
    /// </summary>
    public void ConfirmAndDeployExorcists()
    {
        if (zoneController == null) return;

        // Loop through every single slider row
        for (int i = 0; i < sliders.Length; i++)
        {
            string targetZoneId = sliderZoneMapping[i];
            
            // Hard baseline clamp check to catch visual slider values accurately
            int countToBanish = Mathf.Max(0, deployedExorcists[i]);

            if (!string.IsNullOrEmpty(targetZoneId))
            {
                // --- IF THE PLAYER REQUESTS EXORCISTS (> 0) ---
                if (countToBanish > 0)
                {
                    // 1. Visual/Data Eradication: Deletes matching Jiangshi GameObjects natively
                    zoneController.CleanseRuntimeZoneEntities(targetZoneId, countToBanish);

                    // 2. Structural Lock-In: Formally commits allocation counts to your database logs.
                    //    wasVerified reflects whether the player actually opened this zone's
                    //    camera during this wave — it is the study's dependent measure, so it
                    //    must never be hardcoded true.
                    zoneController.CommitAllocation(
                        targetZoneId,
                        countToBanish,
                        wasVerified: VerificationTracker.IsZoneVerified(targetZoneId));
                }

                // =========================================================================
                // 🛠️ THE WIPE PIPELINE: ROUTE BOTH HIGH AND ZERO COUNTS TO THE SPAWNER
                // =========================================================================
                // If countToBanish is 0, the spawner's built-in "Absolute Wipe Protocol" 
                // will execute, finding all existing healers/exorcists in this zone and 
                // completely vaporizing them off the map!
                if (zoneSpawner == null)
                {
                    zoneSpawner = FindFirstObjectByType<ExorcistZoneSpawner>();
                }

                if (zoneSpawner != null)
                {
                    zoneSpawner.SpawnExorcistsInZone(targetZoneId, countToBanish);
                }
            }
        }

        // Clean up visual layout sliders so they reset down to zero cleanly for the next wave
        ResetAndRefreshUI();
    }
}