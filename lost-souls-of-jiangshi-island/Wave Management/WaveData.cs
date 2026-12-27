using System.Collections.Generic;

[System.Serializable]
public class WaveData
{
    public int waveIndex;     // hi this is 100$ ai code ooh scaryyyy - tis basiclly js means which wave #
    public float duration;             // do i need to explain
    public bool isPractice;            // practice wave flag, drives is_practice in the CSV
    public List<ZoneWaveData> zones;   // list of zones

}

[System.Serializable]
public class ZoneWaveData
{
    public string zoneId;              // matches zone IDs on the existing map ex: Shrine, Farmland, Housing
    public int trueJiangshiCount;      // spawn count of jiangshi, predertmined by Aarin's algorithm
    public int reportedCount;          // number oracle will show
    public bool isErrorTrial;          // lower information
    public int humansInZone;           // how many zombiefiable peoeple are there
}
