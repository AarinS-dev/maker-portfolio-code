using UnityEngine;

// Entry point when game starts
// picks the condition, loads the config,
// and hands the wave list to WaveManager.
// Attach to a scene object
// waveManager == var
// WaveManager == type
public class SessionBootstrap : MonoBehaviour // MonoBehaviour is a class unity provides (blue print for GameObject scripts)
{
    public enum Condition { Early, Late, Even } // user options

    [Header("Study condition for this session")]
    [SerializeField] private Condition condition = Condition.Early; // Early is set as default

    [Header("References")]
    [SerializeField] private WaveManager waveManager;  // Saf's class

    // EXPOSED PROPERTY: Allows your UI controller to read the loaded configuration data
    public SessionConfig ActiveConfig { get; private set; }

    private static SessionBootstrap _instance;

    private void Awake()
    {
        // we survive scene loads, so re-entering MapSelection would stack up duplicate bootstraps
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;

        DontDestroyOnLoad(this.gameObject);

        if (waveManager == null)
            throw new System.InvalidOperationException(
                "[SessionBootstrap] waveManager not assigned in the Inspector."); // checks if waveManager points to WaveManager

        string file = condition switch
        // sets file paths
        {
            Condition.Early => "WaveConfig/early.json",
            Condition.Late  => "WaveConfig/late.json",
            Condition.Even  => "WaveConfig/even.json",
            _ => throw new System.ArgumentOutOfRangeException() // error handeling if user chooses soemthing else 
        };

        // Stores the configuration inside the class property instead of a local variable
        ActiveConfig = ConfigLoader.Load(file); 

        //  WaveManager consumes List<WaveData>
        // we can tell the data and info it holds because we established it in SessionConfig.cs but only CREATED it in this file
        waveManager.Initialize(ActiveConfig.PracticeWaveData(), ActiveConfig.WaveSequence());

        Debug.Log($"SessionBootstrap: Session initialized with condition '{ActiveConfig.condition}'.");
    }
}
