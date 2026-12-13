using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class EndScreenLoad : MonoBehaviour
{
    public TextMeshProUGUI statsSummaryText;
    private float inputUnlockTime = 0f;

    void Start()
    {
        inputUnlockTime = Time.unscaledTime + 0.6f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;

        if (statsSummaryText == null)
        {
            var found = GameObject.Find("StatsSummaryText");
            if (found != null) statsSummaryText = found.GetComponent<TextMeshProUGUI>();
        }

        if (statsSummaryText != null)
        {
            statsSummaryText.text = ScoreManager.BuildSummaryText(false);
        }
    }

    void Update()
    {
        if (Time.unscaledTime >= inputUnlockTime && Input.GetKeyDown(KeyCode.Return))
        {
            RetryOperation();
        }
    }

    public void RetryOperation()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SaveScript.ResetRunState();
        SceneManager.LoadScene(1);
    }

    public void LoadStartScene()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SaveScript.ResetRunState();
        SceneManager.LoadScene(0);
    }
}
