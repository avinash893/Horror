using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

public class YouWonScreen : MonoBehaviour
{
    public Image img;
    public TextMeshProUGUI textToBlink;
    public TextMeshProUGUI summaryStatsText;
    public float blinkSpeed = 0.55f;

    private bool isBlinking = false;

    void Start()
    {
        if (!isBlinking && img != null)
        {
            img.gameObject.SetActive(false);
        }
    }

    void Update()
    {
        if (isBlinking && Input.anyKeyDown)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SaveScript.ResetRunState();
            SceneManager.LoadScene(0);
        }
    }

    public void ShowYouWonScreen()
    {
        gameObject.SetActive(true);
        if (img != null) img.gameObject.SetActive(true);

        if (summaryStatsText != null)
        {
            summaryStatsText.text = ScoreManager.BuildSummaryText(true) + "\n\n<size=14><color=#7E7C76>PRESS ANY KEY TO RETURN TO MAIN MENU</color></size>";
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        isBlinking = true;
        StopAllCoroutines();
        if (textToBlink != null) StartCoroutine(BlinkText());
    }

    IEnumerator BlinkText()
    {
        while (isBlinking && textToBlink != null)
        {
            textToBlink.enabled = !textToBlink.enabled;
            yield return new WaitForSeconds(blinkSpeed);
        }
    }
}
