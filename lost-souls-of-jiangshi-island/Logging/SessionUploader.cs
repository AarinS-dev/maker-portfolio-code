using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

/// Sends one participant's full session (all 40 decision rows) to the Google
/// Apps Script endpoint in a single POST at the end of the session. Falls back
/// to a local/browser download if the network submission fails after retries.

/// Attach this to any persistent GameObject (e.g. your GameManager) and call
/// SubmitSession(...) once, from wherever your session-end logic currently is —
/// right after your existing DecisionLogger finishes building its rows.

public class SessionUploader : MonoBehaviour
{
    [Header("Deployment")]
    [Tooltip("The /exec URL you get after deploying the Apps Script as a Web App")]
    public string scriptUrl = "REMOVED_FOR_PUBLIC_COPY";

    [Tooltip("Must exactly match SHARED_SECRET in the Apps Script")]
    public string sharedSecret = "REMOVED_FOR_PUBLIC_COPY";

    [Header("Retry behavior")]
    public int maxRetries = 3;
    public float retryDelaySeconds = 2f;

    private bool hasSubmitted = false;

 
    /// Call this exactly once, at the end of a participant's session.
    /// csvRows should be the same row strings your existing CSV logger already
    /// one comma-joined string per decision, in the 14-column schema
    /// order from SCHEMA.md (participant_id, condition, wave_index, zone_id,
    /// reported_count, true_count, is_error_trial, verified, exorcists_allocated,
    /// time_remaining_at_commit, zone_held, cumulative_zones_fallen, is_practice, timestamp).

    public void SubmitSession(string participantId, List<string> csvRows)
    {
        if (hasSubmitted)
        {
            Debug.LogWarning("SubmitSession called again after a submit already started — ignoring duplicate (double-click guard).");
            return;
        }
        hasSubmitted = true; // set before the coroutine even starts, guards double-clicks/double-calls
        StartCoroutine(SubmitCoroutine(participantId, csvRows));
    }

    private IEnumerator SubmitCoroutine(string participantId, List<string> csvRows)
    {
        string rowsPayload = string.Join("\n", csvRows);
        int attempt = 0;
        bool success = false;

        while (attempt < maxRetries && !success)
        {
            attempt++;

            WWWForm form = new WWWForm();
            form.AddField("secret", sharedSecret);
            form.AddField("participantId", participantId);
            form.AddField("rows", rowsPayload);

            using (UnityWebRequest request = UnityWebRequest.Post(scriptUrl, form))
            {
                yield return request.SendWebRequest();

#if UNITY_2020_2_OR_NEWER
                bool transportOk = request.result == UnityWebRequest.Result.Success;
#else
                bool transportOk = !request.isNetworkError && !request.isHttpError;
#endif
                string body = request.downloadHandler != null
                    ? (request.downloadHandler.text ?? "").Trim()
                    : "";
                success = transportOk && body.StartsWith("OK:");

                if (success)
                {
                    Debug.Log($"Session {participantId} submitted OK on attempt {attempt}: {body}");
                }
                else
                {
                    Debug.LogWarning($"Submit attempt {attempt}/{maxRetries} failed: {request.error} {body}");
                    if (attempt < maxRetries)
                        yield return new WaitForSeconds(retryDelaySeconds);
                }
            }
        }

        if (!success)
        {
            Debug.LogError($"All {maxRetries} submit attempts failed for {participantId} — falling back to local download.");
            FallbackSave(participantId, rowsPayload);
        }
    }

    private void FallbackSave(string participantId, string rowsPayload)
    {
        string header = "participant_id,condition,wave_index,zone_id,reported_count,true_count,is_error_trial,verified,exorcists_allocated,time_remaining_at_commit,zone_held,cumulative_zones_fallen,is_practice,timestamp";
        string csvContent = header + "\n" + rowsPayload;
        string fileName = $"session_{participantId}.csv";

#if UNITY_WEBGL && !UNITY_EDITOR
        DownloadFileFromBrowser(fileName, csvContent);
#else
        string path = Path.Combine(Application.persistentDataPath, fileName);
        File.WriteAllText(path, csvContent);
        Debug.Log($"Saved fallback CSV to {path}");
#endif
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern void DownloadFile(string fileName, string content);

    private void DownloadFileFromBrowser(string fileName, string content)
    {
        DownloadFile(fileName, content);
    }
#endif
}
