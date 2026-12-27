using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Reflection;

public class GameSessionWireManager : MonoBehaviour
{
    [Header("1. WAVE COUNTER WIRES")]
    [SerializeField] private TextMeshProUGUI waveNumberText;

    [Header("2. ORACLE DATA SHEET WIRES")]
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private Transform rowLayoutContainer; // Object with Vertical Layout Group
    [SerializeField] private GameObject rowDataPrefab;      // Your row prefab

    [Header("3. EXORCIST ALLOCATOR WIRES")]
    [SerializeField] private Slider exorcistSlider;
    [SerializeField] private TextMeshProUGUI sliderFeedbackText;

    [SerializeField] private Slider exorcistSlider2;
    [SerializeField] private TextMeshProUGUI sliderFeedbackText2;

    [SerializeField] private Slider exorcistSlider3;
    [SerializeField] private TextMeshProUGUI sliderFeedbackText3;

    [SerializeField] private Slider exorcistSlider4;
    [SerializeField] private TextMeshProUGUI sliderFeedbackText4;

    [Header("4. ZONE CONTROLLER WIRES")]
    private ZoneController localZoneController; // Removed SerializeField to kill cross-scene errors!

    private WaveManager cachedWaveManager;
    private FieldInfo waveIndexField;
    private List<GameObject> spawnedUiRows = new List<GameObject>();

    private void Start()
    {
        // 1. AUTO-WIRE PERSISTENT ENGINES ACROSS SCENE BOUNDARIES
        cachedWaveManager = FindAnyObjectByType<WaveManager>();
        
        if (cachedWaveManager != null)
        {
            waveIndexField = typeof(WaveManager).GetField("currentWaveIndex", BindingFlags.NonPublic | BindingFlags.Instance);
        }

        // 2. AUTO-WIRE THE ZONE CONTROLLER FOR THIS SCENE ONLY
        localZoneController = FindAnyObjectByType<ZoneController>();
        if (localZoneController == null)
        {
            Debug.LogWarning("[WireManager] Could not find a ZoneController in this scene layout yet.");
        }

        // 3. AUTO-HOOK ALL 4 SLIDER EVENTS IN CODE TO PREVENT CRASHES
        HookSliderEvent(exorcistSlider);
        HookSliderEvent(exorcistSlider2);
        HookSliderEvent(exorcistSlider3);
        HookSliderEvent(exorcistSlider4);

        // Update all UI labels on start
        UpdateSliderLabel();
    }

    private void HookSliderEvent(Slider slider)
    {
        if (slider != null)
        {
            slider.onValueChanged.RemoveAllListeners();
            slider.onValueChanged.AddListener(delegate { UpdateSliderLabel(); });
        }
    }

    private void OnEnable()
    {
        SpineEvents.OnWaveStarted += WireNewWaveData;
    }

    private void OnDisable()
    {
        SpineEvents.OnWaveStarted -= WireNewWaveData;
    }

    private void Update()
    {
        if (cachedWaveManager != null && waveNumberText != null && waveIndexField != null)
        {
            int rawWaveIndex = (int)waveIndexField.GetValue(cachedWaveManager);
            int displayWave = rawWaveIndex < 0 ? 1 : rawWaveIndex + 1;
            waveNumberText.text = "Wave: " + displayWave;
        }
    }

    private void WireNewWaveData(WaveData wave)
    {
        // --- WIRE ORACLE DATA SHEET ---
        if (titleText != null) 
            titleText.text = $"Wave {wave.waveIndex + 1} Status Report";

        foreach (GameObject oldRow in spawnedUiRows) Destroy(oldRow);
        spawnedUiRows.Clear();

        foreach (ZoneWaveData zone in wave.zones)
        {
            if (rowDataPrefab != null && rowLayoutContainer != null)
            {
                GameObject rowInstance = Instantiate(rowDataPrefab, rowLayoutContainer);
                spawnedUiRows.Add(rowInstance);

                int reportedCount = GetReflectedInt(zone, new[] { "reportedCount", "ReportedCount", "reported", "Reported" }, zone.trueJiangshiCount);
                int humansInZone = GetReflectedInt(zone, new[] { "humansInZone", "HumansInZone", "humans", "Humans" }, 0);
                
                rowInstance.transform.GetChild(0).GetComponent<TextMeshProUGUI>().text = zone.zoneId;
                rowInstance.transform.GetChild(1).GetComponent<TextMeshProUGUI>().text = zone.trueJiangshiCount.ToString();
                rowInstance.transform.GetChild(2).GetComponent<TextMeshProUGUI>().text = reportedCount.ToString();
                rowInstance.transform.GetChild(3).GetComponent<TextMeshProUGUI>().text = humansInZone.ToString();
            }
        }

        // --- WIRE ALL 4 EXORCIST ALLOCATOR SLIDERS ---
        int exorcistCount = GetReflectedInt(wave, new[] { "startingExorcists", "StartingExorcists", "exorcistCount", "exorcists" }, 6);

        SetupSliderValues(exorcistSlider, exorcistCount);
        SetupSliderValues(exorcistSlider2, exorcistCount);
        SetupSliderValues(exorcistSlider3, exorcistCount);
        SetupSliderValues(exorcistSlider4, exorcistCount);

        UpdateSliderLabel();
    }

    private void SetupSliderValues(Slider slider, int maxValue)
    {
        if (slider != null)
        {
            slider.maxValue = maxValue;
            slider.value = maxValue; // Default reset position to full capacity
        }
    }

    private int GetReflectedInt(object target, string[] possibleNames, int fallbackValue)
    {
        if (target == null) return fallbackValue;

        System.Type type = target.GetType();
        foreach (string name in possibleNames)
        {
            FieldInfo field = type.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (field != null)
            {
                try { return (int)field.GetValue(target); } catch { }
            }
        }
        return fallbackValue;
    }

    /// Dynamic wire for all Slider feedback text labels
    public void UpdateSliderLabel()
    {
        UpdateSingleLabel(exorcistSlider, sliderFeedbackText);
        UpdateSingleLabel(exorcistSlider2, sliderFeedbackText2);
        UpdateSingleLabel(exorcistSlider3, sliderFeedbackText3);
        UpdateSingleLabel(exorcistSlider4, sliderFeedbackText4);
    }

    private void UpdateSingleLabel(Slider slider, TextMeshProUGUI textLabel)
    {
        if (slider != null && textLabel != null)
        {
            textLabel.text = $"{slider.value} / {slider.maxValue}";
        }
    }
}
