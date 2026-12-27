using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

/// subscribes to spine events and writes one CSV row per resolved zone decision.
/// see SCHEMA.md, which is table that defines CSV structure.
/// okay this one is actually useful to read so don't get me wrong and read mine-not-mine comments ;)
/// how to add emojis to comments i really want them
public partial class DecisionLogger : MonoBehaviour
{
    // 
    public string participantId; // generated once per session (if not enter in unity) here in function Start()
    // TODO check if condition and isPracticeWave are set, if not Aarin and Zhong pleeease
    public string condition; // one of this 3 conditions: "early", "late", or "even"
    public bool isPracticeWave; // flags practice waves, so we won't include them in analysis

    [Header("Web submission (optional — leave unassigned for local-only builds)")]
    public SessionUploader sessionUploader;
    public ConsentGate consentGate;

    // same row strings written to _writer, kept in memory too so SessionUploader can
    // reuse them at session end without re-reading the CSV back off disk
    private readonly List<string> _sessionRows = new List<string>();

    private StreamWriter _writer; // _writer used to write CSV file, oppened in Start() fnction and closed in OnDisable() function
    private string _filePath;
    // keeps track of time, so we can log right data
    private float _lastTimeRemaining;
    private int _currentWaveIndex; // set from the most recent OnWaveStarted, stamped onto every row written until the next wave

    // OnZoneResolved only carries the zoneId + outcome, not the zone's setup data,
    // so we cache the current wave's zones (from OnWaveStarted) and look them up by id.
    private readonly Dictionary<string, ZoneWaveData> _currentWaveZones = new Dictionary<string, ZoneWaveData>();

    private int _cumulativeZonesFallen; // tracks the total number of zones that have fallen across all waves, so we can log it on every row

    // CSV column names, in order — must stay in the same order as the fields list built in WriteRow(),
    // since rows are written positionally with no per-field labels + add new varibale
    private static readonly string[] Header =
    {
        "participant_id", "condition", "wave_index", "zone_id",
        "reported_count", "true_count", "is_error_trial", "verified",
        "exorcists_allocated", "time_remaining_at_commit", "zone_held",
        "cumulative_zones_fallen", "is_practice", "timestamp"
    };

    // subscribe here (not Start) so we start capturing events as soon as this object is active
    private void OnEnable()
    {
        SpineEvents.OnWaveStarted += HandleWaveStarted;
        SpineEvents.OnWaveTimerTick += HandleTimerTick;
        SpineEvents.OnZoneResolved += HandleZoneResolved;
        SpineEvents.OnSessionEnded += HandleSessionEnded;
    }

    // must unsubscribe every event we subscribed to in OnEnable, otherwise we'd get duplicate
    // handler calls (and a leaked reference to this object) if it's ever disabled/re-enabled
    private void OnDisable()
    {
        SpineEvents.OnWaveStarted -= HandleWaveStarted;
        SpineEvents.OnWaveTimerTick -= HandleTimerTick;
        SpineEvents.OnZoneResolved -= HandleZoneResolved;
        SpineEvents.OnSessionEnded -= HandleSessionEnded;

        // make sure any buffered rows are written to disk before we close the file handle
        _writer?.Flush();
        _writer?.Close();
    }

    private void Start() // open CSV file for writing + do smt with parcipantId
    {
        if (string.IsNullOrEmpty(participantId))
        {
            participantId = GenerateParticipantId(); // generate partipantId so we can log everyones thing in one, give ai permession to run this code (jk)
            Debug.Log($"[DecisionLogger] participantId was empty, generated new ID: {participantId}");
        }

        if (string.IsNullOrEmpty(condition))
        {
            var bootstrap = FindAnyObjectByType<SessionBootstrap>();
            if (bootstrap != null && bootstrap.ActiveConfig != null)
            {
                condition = bootstrap.ActiveConfig.condition;
            }
            else
            {
                Debug.LogWarning("[DecisionLogger] condition was empty and no SessionBootstrap.ActiveConfig was found to fill it from.");
            }
        }

        OpenSessionFile();
    }

    private static string GenerateParticipantId() 
    // generates a random 8-charachetr str, which is used as parcipantId, so we don't need to write it every time in UI
    {
        return Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant(); 
        // "N" format removes h-y-p-h-e-n-s, it takes only 8 digits, toUpperInvariant makes it UPPERCASE
    }
    private const string MasterFileName = "all_sessions.csv";

    private void OpenSessionFile()
    {
        // Single shared file for the whole study — every participant/session appends rows here
        // instead of getting its own file. Rows are self-describing (participant_id, condition,
        // timestamp, ...) so there's no need to split by session on disk.
        _filePath = Path.Combine(Application.persistentDataPath, MasterFileName);

        bool fileExists = File.Exists(_filePath);
        _writer = new StreamWriter(_filePath, append: true, Encoding.UTF8);
        if (!fileExists)
        {
            _writer.WriteLine(string.Join(",", Header));
        }
        _writer.Flush();

        Debug.Log($"[DecisionLogger] Logging to {_filePath}");
    }

    // fired once per wave; refreshes _currentWaveIndex and rebuilds the zone lookup cache
    // (clearing old wave's zones first, so a stale zoneId can't match into the new wave)
    private void HandleWaveStarted(WaveData wave)
    {
        _currentWaveIndex = wave.waveIndex;
        isPracticeWave = wave.isPractice;

        _currentWaveZones.Clear();
        foreach (ZoneWaveData zone in wave.zones)
        {
            _currentWaveZones[zone.zoneId] = zone;
        }
    }

    // fired frequently (every tick) — just caches the latest value so HandleZoneResolved
    // can read "time remaining at commit" without the timer having to know about logging
    private void HandleTimerTick(float secondsRemaining)
    {
        _lastTimeRemaining = secondsRemaining;
    }

    private void HandleZoneResolved(string zoneId, ZoneOutcome outcome)
    {
        if (!_currentWaveZones.TryGetValue(zoneId, out ZoneWaveData zoneData))
        {
            Debug.LogWarning($"[DecisionLogger] OnZoneResolved fired for zone '{zoneId}' with no matching " +
                              "ZoneWaveData from this wave's OnWaveStarted payload. Row skipped.");
            return;
        }

        if (!outcome.held)
        {
        _cumulativeZonesFallen++;
        }

        WriteRow(
            zoneId: zoneId,
            reportedCount: zoneData.reportedCount,
            trueCount: zoneData.trueJiangshiCount,
            isErrorTrial: zoneData.isErrorTrial,
            verified: outcome.wasVerified,
            exorcistsAllocated: outcome.exorcistsAllocated,
            zoneHeld: outcome.held,
            cumulativeZonesFallen: _cumulativeZonesFallen
        );
    }

    // builds one CSV row and appends it to the shared session file.
    // field order here must match Header exactly — this is the "schema" in code form.
    private void WriteRow(string zoneId, int reportedCount, int trueCount, bool isErrorTrial,
        bool verified, int exorcistsAllocated, bool zoneHeld, int cumulativeZonesFallen)
    {
        var fields = new List<string>
        {
            Escape(participantId),
            Escape(condition),
            _currentWaveIndex.ToString(CultureInfo.InvariantCulture),
            Escape(zoneId),
            reportedCount.ToString(CultureInfo.InvariantCulture),
            trueCount.ToString(CultureInfo.InvariantCulture),
            isErrorTrial.ToString(),
            verified.ToString(),
            exorcistsAllocated.ToString(CultureInfo.InvariantCulture),
            _lastTimeRemaining.ToString("F2", CultureInfo.InvariantCulture), // invariantCulture method forces '.' not ',', so it won't break CSV logic 
            zoneHeld.ToString(),
            cumulativeZonesFallen.ToString(CultureInfo.InvariantCulture), // yoooo
            isPracticeWave.ToString(),
            DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture) // full ISO 8601
        };

        string row = string.Join(",", fields);
        _writer.WriteLine(row);
        _writer.Flush(); // per-row flush — a crash mid-session must not lose logged decisions, shout out to Flush method
        _sessionRows.Add(row);
    }

    // fired once, right after wave 10 (the last wave) finishes — the natural point to
    // hand this participant's full session off to the web upload path and show the debrief
    private void HandleSessionEnded()
    {
        sessionUploader?.SubmitSession(participantId, _sessionRows);
        consentGate?.ShowDebrief();
    }

    // escape function prepares string for CSV output, it mostly used for participantId, zoneId, etc.
    private static string Escape(string value)
    {
        if (string.IsNullOrEmpty(value)) return ""; // if empty, return empty srting so CSV would be beatiful and cool for analysis and pandas ;)
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
        {
            return "\"" + value.Replace("\"", "\"\"") + "\""; // replace quotes and wrap in quotes, so again to csv look clean
        }
        return value;
    }
}
