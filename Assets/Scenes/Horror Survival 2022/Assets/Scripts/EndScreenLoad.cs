using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class EndScreenLoad : MonoBehaviour
{
    public TextMeshProUGUI statsSummaryText;

    void Start()
    {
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
            statsSummaryText.text = ScoreManager.BuildSummaryText(false) + "\n\n<size=15><color=#7E7C76>PRESS ANY KEY OR CLICK TO CONTINUE</color></size>";
        }
    }

    void Update()
    {
        if (Input.anyKeyDown)
        {
            LoadStartScene();
        }
    }

    public void LoadStartScene()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SaveScript.ResetRunState();
        SceneManager.LoadScene(0);
    }
}
