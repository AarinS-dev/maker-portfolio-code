// primary purpose is to read and check json files to send off to SessionConfig.cs
// parses the json with Newtonsoft 
using System;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

// Loads a condition config from StreamingAssets and validates 
// this is the only code that reads config files.
// WaveManager consumes the resulting SessionConfig

public static class ConfigLoader // static class - never creating objects w/ it
{
    private const int ExpectedWaveCount = 10;
    private const int MaxSkewMagnitude = 2;   // matches VALID_SKEWS in loader.py

    /// Load and validate a cond file (early, late, even)
    /// never returns a partial config --> handles error checking
    public static SessionConfig Load(string conditionFile)
    {
        string path = Path.Combine(Application.streamingAssetsPath, conditionFile); // gets file

        if (!File.Exists(path))
            throw new FileNotFoundException($"[ConfigLoader] Config missing: {path}"); // checks if file exists

        var settings = new JsonSerializerSettings 
        {
            // Unknown key in the json = throws error
            MissingMemberHandling = MissingMemberHandling.Error
        };

        SessionConfig config;
        try
        {
            config = JsonConvert.DeserializeObject<SessionConfig>( // parses the text into objects
                File.ReadAllText(path), settings); // reads file text
        }

        // error handeling
        catch (JsonException e)
        {
            throw new InvalidDataException(
                $"(ConfigLoader) Failed to parse {conditionFile}: {e.Message}", e);
        }
        // checks if everything is good to go
        Validate(config, conditionFile);
        Debug.Log($"(ConfigLoader) Loaded '{config.condition}' from {conditionFile}: " +
                  $"{config.waves.Count} waves + practice wave.");
        return config;
    }

    // Extra validation check for entire config
    private static void Validate(SessionConfig config, string file)
    {
        if (config == null)
            throw new InvalidDataException($"[ConfigLoader] {file}: deserialized to null.");

        if (string.IsNullOrEmpty(config.condition))
            throw new InvalidDataException($"[ConfigLoader] {file}: condition missing or empty.");

        if (config.practiceWave == null)
            throw new InvalidDataException($"[ConfigLoader] {file}: practiceWave block missing.");
        ValidateWave(config.practiceWave, file, "practiceWave");

        if (config.waves == null || config.waves.Count != ExpectedWaveCount)
            throw new InvalidDataException(
                $"[ConfigLoader] {file}: expected {ExpectedWaveCount} waves, got {config.waves?.Count ?? 0}.");

        for (int i = 0; i < config.waves.Count; i++) // ensures all waves are checked
            ValidateWave(config.waves[i], file, $"waves[{i}]");
    }
    // Extra validation check for Zones
    private static void ValidateWave(ConfigWave wave, string file, string label)
    {
        if (wave.zones == null || wave.zones.Count == 0)
            throw new InvalidDataException($"[ConfigLoader] {file}: {label} has no zones.");

        if (wave.duration <= 0f)
            throw new InvalidDataException(
                $"[ConfigLoader] {file}: {label} duration must be > 0 (got {wave.duration}).");

        foreach (var zone in wave.zones)
        {
            if (string.IsNullOrEmpty(zone.zoneId))
                throw new InvalidDataException($"[ConfigLoader] {file}: {label} has a zone with no zoneId.");

            if (zone.trueJiangshiCount <= 0)
                throw new InvalidDataException(
                    $"[ConfigLoader] {file}: {label}/{zone.zoneId} trueJiangshiCount must be > 0 " +
                    $"(got {zone.trueJiangshiCount}).");

            if (zone.humansInZone < 0)
                throw new InvalidDataException(
                    $"[ConfigLoader] {file}: {label}/{zone.zoneId} humansInZone must be >= 0 " +
                    $"(got {zone.humansInZone}).");

            if (Math.Abs(zone.skew) > MaxSkewMagnitude)
                throw new InvalidDataException(
                    $"[ConfigLoader] {file}: {label}/{zone.zoneId} skew {zone.skew} exceeds budget " +
                    $"(max ±{MaxSkewMagnitude}).");

            // The oracle can never report a negative jiangshi count.
            if (zone.trueJiangshiCount + zone.skew < 0)
                throw new InvalidDataException(
                    $"[ConfigLoader] {file}: {label}/{zone.zoneId} reported count would be negative " +
                    $"({zone.trueJiangshiCount} + {zone.skew}).");
        }
    }
}
