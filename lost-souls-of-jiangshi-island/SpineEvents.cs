using System;

public struct ZoneOutcome
{
    public bool held; // did u defend the zone or nah
  // translating: did you get slimed by the zombies or did you slime the zombies
    public int exorcistsLost;
    public int exorcistsAllocated;
    public bool wasVerified;   // basically if a player checks the map and sees the zone, it is verified. if they don't check the map, it is unverified. this is important for the oracle's report
}

public static class SpineEvents
{
    // action is a class that takes parameters but returns void
    // what is the point you may ask
    // i have no idea, but it is a thing that exists in c# and i am using it here
    public static event Action<WaveData> OnWaveStarted; // wave data to be loaded in 
    public static event Action<int> OnWaveEnded;     // waveIndex   
    public static event Action<float> OnWaveTimerTick;   // seconds remaining
    public static event Action<string> OnZoneActivated;    // zoneId
    public static event Action<string, ZoneOutcome> OnZoneResolved; // held / fell, exorcists lost, exorcists allocated

    public static event Action<WaveData> OnWaveReset; // fired by wavemanager before onwave started
    public static event Action OnSessionEnded; // fires after last wave

    // NEW EVENT: Fired when a healer or exorcist diminishes the population of a specific zone
    public static event Action OnZoneCleanse; 

    // raise methods can only be called in the class in which they are declared
    // so we need to have these methods here so that WaveManager can call them, and ZoneController can call them, but no other class can call them
    // incredibly complex way of just having a private method icl
    public static void RaiseWaveStarted(WaveData wave) => OnWaveStarted?.Invoke(wave);
    public static void RaiseWaveEnded(int waveIndex) => OnWaveEnded?.Invoke(waveIndex);
    public static void RaiseWaveTimerTick(float secondsRemaining) => OnWaveTimerTick?.Invoke(secondsRemaining);

    public static void RaiseZoneActivated(string zoneId) => OnZoneActivated?.Invoke(zoneId);
    public static void RaiseZoneResolved(string zoneId, ZoneOutcome outcome) => OnZoneResolved?.Invoke(zoneId, outcome);

    public static void RaiseSessionEnded() => OnSessionEnded?.Invoke();

    public static void RaiseWaveReset(WaveData wave) => OnWaveReset?.Invoke(wave); // on wave reset fires before on wave started for every wave. 

    // NEW RAISE METHOD: Allows the WaveManager to securely trigger the event sequence across the game architecture
    public static void RaiseZoneCleanse() => OnZoneCleanse?.Invoke();
}
