using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance;

    [Header("HUD Elements")]
    public TextMeshProUGUI scoreHudText;
    public TextMeshProUGUI scorePopupText;
    public TextMeshProUGUI hiddenBadgeText;

    private Coroutine popupCoroutine;

    void Awake()
    {
        Instance = this;
    }

    void Update()
    {
        if (scoreHudText != null)
        {
            scoreHudText.text = string.Format("SCORE  {0:D5}   \u00b7   KILLS  {1}", SaveScript.score, SaveScript.zombiesKilled);
        }

        if (hiddenBadgeText != null)
        {
            hiddenBadgeText.gameObject.SetActive(SaveScript.isHidden);
        }
    }

    public void OnScoreAdded(int points, string reason)
    {
        if (scorePopupText == null) return;
        if (popupCoroutine != null) StopCoroutine(popupCoroutine);
        popupCoroutine = StartCoroutine(ShowScorePopup(points, reason));
    }

    public void ShowToast(string message)
    {
        OnScoreAdded(0, message);
    }

    IEnumerator ShowScorePopup(int points, string reason)
    {
        scorePopupText.gameObject.SetActive(true);
        if (points <= 0)
            scorePopupText.text = string.IsNullOrEmpty(reason) ? "" : reason.ToUpper();
        else if (string.IsNullOrEmpty(reason))
            scorePopupText.text = string.Format("+{0}", points);
        else
            scorePopupText.text = string.Format("+{0}  {1}", points, reason.ToUpper());

        Color c = scorePopupText.color;
        c.a = 1f;
        scorePopupText.color = c;

        yield return new WaitForSeconds(2.2f);

        float t = 0f;
        while (t < 0.8f)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(1f, 0f, t / 0.8f);
            scorePopupText.color = c;
            yield return null;
        }

        scorePopupText.gameObject.SetActive(false);
        popupCoroutine = null;
    }

    public static string GetRank(int totalScore, int days)
    {
        if (days >= 4 && totalScore >= 3500) return "S";
        if (days >= 4 && totalScore >= 2000) return "A";
        if (days >= 2 || totalScore >= 1000) return "B";
        return "C";
    }

    public static string BuildSummaryText(bool victory)
    {
        string rank = GetRank(SaveScript.score, SaveScript.daysSurvived);
        return string.Format(
            "{0}\n\n" +
            "<align=left>" +
            "<pos=0%><color=#9A968D>DAYS SURVIVED</color><pos=65%><color=#E6E1D6>{1} / 4</color>\n" +
            "<pos=0%><color=#9A968D>FINAL SCORE</color><pos=65%><color=#E6E1D6>{2:N0}</color>\n" +
            "<pos=0%><color=#9A968D>BEST SCORE</color><pos=65%><color=#E6E1D6>{3:N0}</color>\n" +
            "<pos=0%><color=#9A968D>INFECTED CLEARED</color><pos=65%><color=#E6E1D6>{4}</color>\n" +
            "<pos=0%><color=#9A968D>FAST RUNNERS</color><pos=65%><color=#E6E1D6>{5}</color>\n" +
            "<pos=0%><color=#9A968D>BLAST ZOMBIES</color><pos=65%><color=#E6E1D6>{6}</color>\n" +
            "<pos=0%><color=#9A968D>OPERATION GRADE</color><pos=65%><color=#E6E1D6>[ {7} ]</color>" +
            "</align>",
            victory ? "EXTRACTION CONFIRMED  \u00b7  MISSION COMPLETE" : "QUARANTINE SECTOR  \u00b7  TRANSMISSION TERMINATED",
            SaveScript.daysSurvived,
            SaveScript.score,
            Mathf.Max(SaveScript.score, SaveScript.bestScore),
            SaveScript.zombiesKilled,
            SaveScript.runnersKilled,
            SaveScript.blastZombiesKilled,
            rank
        );
    }
}
