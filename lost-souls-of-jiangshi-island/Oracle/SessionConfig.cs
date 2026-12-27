// purpose is to hold the data and defines the shape from the json file to be sent to SessionBootstrap.cs and finally to WaveManager.cs
using System;
using System.Collections.Generic;
// parses based on these classes (blueprints)
// Added classes resembling the condition config JSON (Field names must match JSON keys )
// WaveData / ZoneWaveData produced via ToWaveData().

// SessionConfig points to ConfigWave object which points to ConfigZone object.
// This means SessionConfig points to ConfigWave and ConfigZone
[Serializable]
public class SessionConfig
{
    public string condition;          // early, late, even conditions (mirrors json file)
    public ConfigWave practiceWave; // variable that holds the address of a ConfigWave object
    public List<ConfigWave> waves;    // must be exactly 10

    public WaveData PracticeWaveData() => practiceWave.ToWaveData(); // one line method
    public List<WaveData> WaveSequence() => waves.ConvertAll(w => w.ToWaveData()); // take every item w in the list and call ToWaveData() on it
}

[Serializable]
public class ConfigWave
{
    public int waveIndex;             // -1 for the practice waveso 
    public float duration;            // seconds
    public bool isPractice;           // only present on practiceWave in the JSON
    public List<ConfigZone> zones;


    public WaveData ToWaveData() => new WaveData // WaveData is in Saf's WaveData.cs, returns WaveData
    {
        waveIndex = waveIndex,
        duration = duration,
        isPractice = isPractice,
        zones = zones.ConvertAll(z => z.ToZoneWaveData()), // take every item z in the list and call ToZoneWaveData() on it
    };
}

[Serializable]
public class ConfigZone
{
    public string zoneId;             // farmland, shrine, housing, zone4 ...
    public int trueJiangshiCount;
    public int skew;                  // report - actual val, 0 = honest oracle
    public int humansInZone;

    public ZoneWaveData ToZoneWaveData() => new ZoneWaveData // ZoneWaveData lives in Saf's WaveData.cs
    {
        zoneId = zoneId,
        trueJiangshiCount = trueJiangshiCount,
        reportedCount = trueJiangshiCount + skew,
        isErrorTrial = skew != 0, // True if skew exists
        humansInZone = humansInZone,
    };
}