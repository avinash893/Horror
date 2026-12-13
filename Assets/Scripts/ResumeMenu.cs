using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ResumeMenu : MonoBehaviour
{

    public GameObject Resumemenu;
    public GameSettingsPanel settingsPanel;

    // Start is called before the first frame update

    private void Start()
    {
        if (Resumemenu == null)
        {
            Resumemenu = GameObject.Find("Resumemenu");
            if (Resumemenu == null)
            {
                Debug.LogError("Resumemenu GameObject not found. Ensure it is assigned or named correctly.");
            }
        }
        Resumemenu.SetActive(false);
       
    }
    
    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (SaveScript.inventoryOpen) return;
            if (MissionManager.Instance != null && MissionManager.Instance.isOverlayOpen) return;

            if (settingsPanel != null && settingsPanel.IsOpen)
            {
                settingsPanel.Close();
                return;
            }

            if (!SaveScript.isMenuActive)
            {
                resumeMenuOn();
            }
            else
            {
                resumeMenuOff();
            }
        }
    }

    public void resumeMenuOn()
    {
        if (settingsPanel != null && settingsPanel.IsOpen) settingsPanel.Close();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (Resumemenu != null) Resumemenu.SetActive(true);
        Time.timeScale = 0f;
        SaveScript.isMenuActive = true;
    }

    public void resumeMenuOff()
    {
        if (settingsPanel != null && settingsPanel.IsOpen) settingsPanel.Close();
        if (Resumemenu != null) Resumemenu.SetActive(false);
        Time.timeScale = 1f;
        SaveScript.isMenuActive = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void OpenSettings()
    {
        if (settingsPanel != null)
        {
            settingsPanel.Open();
        }
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        SaveScript.ResetRunState();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(0);
    }

    public void resumeByButton()
    {
        if (!SaveScript.isMenuActive)
        {
            resumeMenuOn();
        }
        else
        {
            resumeMenuOff();
        }
    }
    public void playNew()
    {
        Time.timeScale = 1f;
        SaveScript.ResetRunState();
        SceneManager.LoadScene(1);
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

}
