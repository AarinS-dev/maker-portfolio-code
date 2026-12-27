using UnityEngine;
using TMPro;

/// <summary>
/// Minimal consent/debrief flow. Wire the two panels up in the inspector,
/// hook the buttons to the public methods below, and call ShowDebrief() from
/// your existing end-of-session logic (right after SubmitSession is called
/// works well, since submission runs in the background while they read this).
/// </summary>
public class ConsentGate : MonoBehaviour
{
    [Header("Panels (assign in inspector)")]
    public GameObject consentPanel;
    public GameObject debriefPanel;
    public GameObject gameplayRoot; // whatever holds your actual game — disabled until consent

    [Header("Consent copy (edit as needed)")]
    [TextArea(4, 8)]
    public string consentText =
        "This is a short research study for a class project on trust in AI-assisted " +
        "decision-making. It takes about 15 minutes. Your gameplay choices will be logged " +
        "anonymously — no name or personal info is collected. You can stop at any time with " +
        "no penalty. Click \"I agree\" to begin.";

    [TextArea(4, 8)]
    public string debriefText =
        "Thanks for playing! Here's what was actually going on: the AI advisor was " +
        "deliberately programmed to report wrong headcounts at certain points in the " +
        "session — this was scripted in advance, not random. We didn't tell you beforehand " +
        "because part of what we're studying is how people build and lose trust in an " +
        "imperfect AI advisor over time. Your data is used anonymously for a class " +
        "presentation. If you have questions or don't want your data included, let us know.";

    private void Start()
    {
        gameplayRoot.SetActive(false);
        debriefPanel.SetActive(false);
        consentPanel.SetActive(true);
        ApplyTextIfPresent(consentPanel, consentText);
    }

    // hook this to the "I agree" button's OnClick
    public void OnConsentAccepted()
    {
        consentPanel.SetActive(false);
        gameplayRoot.SetActive(true);
    }

    // hook this to the "No thanks" button's OnClick
    public void OnConsentDeclined()
    {
        Debug.Log("Participant declined consent — no session started, no data logged.");
        consentPanel.SetActive(false);
        // TODO: point this at whatever a non-participant should see instead —
        // a thank-you screen, or just quit if this build has no other content.
    }

    // call this from your session-end logic, after or alongside SubmitSession
    public void ShowDebrief()
    {
        gameplayRoot.SetActive(false);
        debriefPanel.SetActive(true);
        ApplyTextIfPresent(debriefPanel, debriefText);
    }

    private void ApplyTextIfPresent(GameObject panel, string text)
    {
        var label = panel.GetComponentInChildren<TMP_Text>();
        if (label != null) label.text = text;
    }
}
