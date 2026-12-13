using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SaveScript : MonoBehaviour
{
    public static bool inventoryOpen = false;
    public static int Weaponid = 0;
    public static bool[] weaponsPickedUp = new bool[9];
    public static int Itemid = 0;

    public static bool[] itemsPickedUp = new bool[13];
    public static int[] weaponAmount = new int[9];
    public static bool change = false;

    public static int[] itemAmount = new int[13];

    public static int[] ammoAmount = new int[2];
    public static int[] currAmmo = new int[9];

    public static float stamina = 100f;
    public static bool IsSprintExhausted = false;
    public static float infection = 0f;
    public static int health = 100;
    public static int currentDay = 1;

    // Scoring & Story Progress
    public static int score = 0;
    public static int zombiesKilled = 0;
    public static int runnersKilled = 0;
    public static int blastZombiesKilled = 0;
    public static int daysSurvived = 0;
    public static bool chainBurned = false;
    public static bool factoryBurned = false;
    public static int bestScore = 0;
    public static int bestDaysSurvived = 0;

    public static GameObject doorObj;
    public static List<GameObject> zommbieChasing = new List<GameObject>();

    public static bool gunUsed = false;

    public static Vector3 bottlePos = new Vector3(0, 0, 0);
    private bool isShmashed = false;

    public static bool isHidden = false;
    public static int zombiesInGameAmt = 0;

    // MainMenu / Pause
    public static bool isMenuActive = false;

    private float infectionHealthDrainAccum = 0f;

    public static void ResetRunState()
    {
        inventoryOpen = false;
        isMenuActive = false;
        Weaponid = 0;
        Itemid = 0;
        weaponsPickedUp = new bool[9];
        weaponAmount = new int[9];
        itemsPickedUp = new bool[13];
        itemAmount = new int[13];
        ammoAmount = new int[2];
        currAmmo = new int[9];

        health = 100;
        infection = 0f;
        FirstPersonController.FpsStamina = 100f;
        FirstPersonController.InventorySwitchOn = false;
        stamina = 100f;
        IsSprintExhausted = false;
        currentDay = 1;

        score = 0;
        zombiesKilled = 0;
        runnersKilled = 0;
        blastZombiesKilled = 0;
        daysSurvived = 0;
        chainBurned = false;
        factoryBurned = false;
        ClubRoomTrigger.ClubVisited = false;

        doorObj = null;
        zommbieChasing.Clear();
        gunUsed = false;
        bottlePos = Vector3.zero;
        isHidden = false;
        zombiesInGameAmt = 0;
        HideSpotInteractable.ActiveLocker = null;
        CheckpointZone.ResetAll();

        LoadHighScores();
    }

    public static void LoadHighScores()
    {
        bestScore = PlayerPrefs.GetInt("Horror_BestScore", 0);
        bestDaysSurvived = PlayerPrefs.GetInt("Horror_BestDays", 0);
    }

    public static void SaveHighScores()
    {
        if (score > bestScore)
        {
            bestScore = score;
            PlayerPrefs.SetInt("Horror_BestScore", bestScore);
        }
        if (daysSurvived > bestDaysSurvived)
        {
            bestDaysSurvived = daysSurvived;
            PlayerPrefs.SetInt("Horror_BestDays", bestDaysSurvived);
        }
        PlayerPrefs.Save();
    }

    public static void AddScore(int points, string reason = "")
    {
        if (points <= 0) return;
        score += points;
        if (score > bestScore)
        {
            bestScore = score;
        }
        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.OnScoreAdded(points, reason);
        }
    }

    void Start()
    {
        LoadHighScores();
        Time.timeScale = 1f;

        // Clean starting state for Day 1: Knife + Flashlight + Night Vision ONLY (NO gun on Day 1)
        health = 100;
        infection = 0f;
        FirstPersonController.FpsStamina = 100f;
        stamina = 100f;
        IsSprintExhausted = false;
        currentDay = Mathf.Clamp(currentDay, 1, 4);
        if (currentDay == 1)
        {
            score = 0;
            zombiesKilled = 0;
            runnersKilled = 0;
            blastZombiesKilled = 0;
            daysSurvived = 0;
            chainBurned = false;
            factoryBurned = false;
        }

        isMenuActive = false;
        inventoryOpen = false;
        FirstPersonController.InventorySwitchOn = false;
        zommbieChasing.Clear();
        zombiesInGameAmt = 0;
        isHidden = false;
        bottlePos = Vector3.zero;

        weaponsPickedUp[0] = true; // Knife
        weaponAmount[0] = 1;
        weaponsPickedUp[2] = false; // No phantom bat
        weaponAmount[2] = 0;

        itemsPickedUp[0] = true; // Flashlight
        itemAmount[0] = 1;
        itemsPickedUp[1] = true; // NightVision
        itemAmount[1] = 1;

        for (int i = 0; i < currAmmo.Length; i++) currAmmo[i] = 0;
        currAmmo[4] = 8; // Loaded clip when player eventually finds Pistol in Armory
        currAmmo[5] = 4; // Loaded shells when player finds Shotgun
        ammoAmount[0] = 0;
        ammoAmount[1] = 0;
    }

    void Update()
    {
        inventoryOpen = FirstPersonController.InventorySwitchOn;
        if (isMenuActive) return;

        bool hasMoveInput = Mathf.Abs(Input.GetAxis("Vertical")) > 0.05f || Mathf.Abs(Input.GetAxis("Horizontal")) > 0.05f;
        bool sprintingNow = !IsSprintExhausted && hasMoveInput && Input.GetKey(KeyCode.LeftShift) && FirstPersonController.FpsStamina > 0f && !inventoryOpen;
        if (sprintingNow)
        {
            FirstPersonController.FpsStamina = Mathf.Max(0f, FirstPersonController.FpsStamina - 12f * Time.deltaTime);
            stamina = FirstPersonController.FpsStamina;
        }
        else if (FirstPersonController.FpsStamina < 100f)
        {
            // Regenerate stamina only while not actively sprinting
            FirstPersonController.FpsStamina = Mathf.Min(100f, FirstPersonController.FpsStamina + 6.5f * Time.deltaTime);
            stamina = FirstPersonController.FpsStamina;
        }

        if (FirstPersonController.FpsStamina <= 0.25f)
        {
            IsSprintExhausted = true;
        }
        else if (FirstPersonController.FpsStamina >= 20f)
        {
            IsSprintExhausted = false;
        }

        if (Input.GetMouseButtonDown(0) && stamina > 10 && Weaponid < 4 && !inventoryOpen)
        {
            FirstPersonController.FpsStamina = Mathf.Max(0f, FirstPersonController.FpsStamina - 6f);
            stamina = FirstPersonController.FpsStamina;
        }

        stamina = Mathf.Clamp(FirstPersonController.FpsStamina, 0f, 100f);

        // Infection progresses slowly ONLY once infected (> 0), lethal sepsis drain at 100%
        if (infection > 0f && infection < 50f)
        {
            infection = Mathf.Min(100f, infection + 0.12f * Time.deltaTime);
        }
        else if (infection >= 50f && infection < 100f)
        {
            infection = Mathf.Min(100f, infection + 0.35f * Time.deltaTime);
        }
        else if (infection >= 100f)
        {
            infectionHealthDrainAccum += 3f * Time.deltaTime;
            if (infectionHealthDrainAccum >= 1f)
            {
                int dmg = Mathf.FloorToInt(infectionHealthDrainAccum);
                infectionHealthDrainAccum -= dmg;
                health = Mathf.Max(0, health - dmg);
            }
        }

        if (health <= 0)
        {
            SaveHighScores();
            zommbieChasing.Clear();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(2);
            return;
        }

        if (change)
        {
            change = false;
            for (int i = 1; i < weaponAmount.Length; i++)
            {
                weaponsPickedUp[i] = weaponAmount[i] > 0;
            }
            for (int i = 1; i < itemAmount.Length; i++)
            {
                itemsPickedUp[i] = itemAmount[i] > 0;
            }
        }

        if (bottlePos != Vector3.zero && !isShmashed)
        {
            isShmashed = true;
            StartCoroutine(ResetBottlePos());
        }
    }

    IEnumerator ResetBottlePos()
    {
        yield return new WaitForSeconds(15f);
        bottlePos = Vector3.zero;
        isShmashed = false;
    }
}
