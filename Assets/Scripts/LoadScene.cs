using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class LoadScene : MonoBehaviour
{
    public GameObject loadingScreen;
    public Slider loadBar;
    public Text loadPercent;
    public Text loadingText;
    public TextMeshProUGUI bestRecordText;
    public GameSettingsPanel settingsPanel;
    public TextMeshProUGUI loadingTmp;
    public TextMeshProUGUI loadPercentTmp;
    private bool isAnimating = false;

    void Start()
    {
        HorrorUITheme.LoadAndApplyPrefs();
        SaveScript.LoadHighScores();
        if (bestRecordText != null)
        {
            bestRecordText.text = string.Format(
                "BEST SURVIVAL  \u00b7  {0}/4 DAYS  \u00b7  HIGH SCORE  {1:D5}",
                SaveScript.bestDaysSurvived,
                SaveScript.bestScore
            );
        }
    }

    public void OpenSettings()
    {
        if (settingsPanel != null)
        {
            settingsPanel.Open();
        }
    }

    public void LoadLevel()
    {
        SaveScript.ResetRunState();
        StartCoroutine(LoadSceneAsync(1));
    }


    private IEnumerator LoadSceneAsync(int sceneIndex)
    {
        loadingScreen.SetActive(true);

        // Start animating the loading text
        StartCoroutine(AnimateLoadingText());

        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneIndex);
        operation.allowSceneActivation = false;

        while (operation.progress < 0.9f)
        {
            float targetProgress = Mathf.Clamp01(operation.progress / 0.9f);
            if (loadBar != null) loadBar.value = Mathf.Lerp(loadBar.value, targetProgress, Time.deltaTime * 5f);
            float pctVal = loadBar != null ? loadBar.value * 100f : targetProgress * 100f;
            string pctStr = $"{pctVal:0}%";
            if (loadPercent != null) loadPercent.text = pctStr;
            if (loadPercentTmp != null) loadPercentTmp.text = pctStr;
            yield return null;
        }

        if (loadBar != null) loadBar.value = 1f;
        if (loadPercent != null) loadPercent.text = "100%";
        if (loadPercentTmp != null) loadPercentTmp.text = "100%";
        isAnimating = false;

        yield return new WaitForSeconds(1f);
        operation.allowSceneActivation = true;
    }


    public void ExitGame()
    {
        // Log a message to indicate the game is exiting
        Debug.Log("Exiting the game...");

        // Exits the application if running outside the editor
        Application.Quit();

        // If running in the Unity Editor, stop playing the game
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private IEnumerator AnimateLoadingText()
    {
        isAnimating = true;

        string baseText = "LOADING";
        int dotCount = 0;

        while (isAnimating)
        {
            dotCount = (dotCount + 1) % 4;
            string msg = baseText + new string('.', dotCount);
            if (loadingText != null) loadingText.text = msg;
            if (loadingTmp != null) loadingTmp.text = msg;
            yield return new WaitForSeconds(0.5f);
        }
    }
}
