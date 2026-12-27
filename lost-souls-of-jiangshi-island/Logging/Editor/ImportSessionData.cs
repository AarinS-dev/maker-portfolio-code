using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// Copies this machine's local session log into the repo so it can be committed and
// shared with teammates, without the game itself writing into the repo every session
// (that would mean git conflicts every time multiple people log data in parallel).
// to access go to unity editor menu: Tools --> Decision Logger --> Import Session Data Into Repo
public static class ImportSessionData
{
    private const string SourceFileName = "all_sessions.csv";
    private const string RepoRelativeDestination = "Data/all_sessions.csv";

    [MenuItem("Tools/Decision Logger/Import Session Data Into Repo")] // create buttons in unity editor yo
    public static void Import()
    {
        string sourcePath = Path.Combine(Application.persistentDataPath, SourceFileName);
        if (!File.Exists(sourcePath))
        {
            Debug.LogWarning($"[ImportSessionData] No local session file found at {sourcePath}. Nothing to import.");
            return;
        }

        string[] sourceLines = File.ReadAllLines(sourcePath);
        if (sourceLines.Length == 0)
        {
            Debug.LogWarning("[ImportSessionData] Local session file is empty. Nothing to import.");
            return;
        }

        string repoRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string destPath = Path.Combine(repoRoot, RepoRelativeDestination);
        Directory.CreateDirectory(Path.GetDirectoryName(destPath));

        // Dedupe by exact row match so running Import multiple times (or importing
        // overlapping data from more than one machine) never creates duplicate rows.
        var existingRows = new HashSet<string>();
        bool destExists = File.Exists(destPath);
        if (destExists)
        {
            string[] destLines = File.ReadAllLines(destPath);
            for (int i = 1; i < destLines.Length; i++) existingRows.Add(destLines[i]);
        }

        string header = sourceLines[0];
        int added = 0;
        using (var writer = new StreamWriter(destPath, append: destExists, Encoding.UTF8))
        {
            if (!destExists) writer.WriteLine(header);
            for (int i = 1; i < sourceLines.Length; i++)
            {
                string row = sourceLines[i];
                if (string.IsNullOrEmpty(row) || existingRows.Contains(row)) continue;
                writer.WriteLine(row);
                existingRows.Add(row);
                added++;
            }
        }

        Debug.Log($"[ImportSessionData] Imported {added} new row(s) from {sourcePath} into {destPath}.");
    }
}
