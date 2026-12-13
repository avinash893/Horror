using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MissionManager : MonoBehaviour
{
    public static MissionManager Instance;

    [System.Serializable]
    public class Mission
    {
        public int id;
        public string title;
        [TextArea(2, 3)]
        public string description;
        public bool isCompleted;
        public bool isActive;
    }

    [Header("Missions")]
    public List<Mission> missions = new List<Mission>();
    public int currentMissionIndex = 0;

    [Header("UI - Mission Overlay (TAB)")]
    public GameObject missionOverlayPanel;
    public TextMeshProUGUI activeMissionHeader;
    public TextMeshProUGUI activeMissionBody;
    public TextMeshProUGUI allMissionsText;

    [Header("UI - Notification Banner")]
    public GameObject bannerObject;
    public TextMeshProUGUI bannerTitleText;
    public TextMeshProUGUI bannerSubtitleText;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip chimeClip;

    [HideInInspector]
    public bool isOverlayOpen = false;
    private Coroutine bannerCoroutine;

    void Awake()
    {
        Instance = this;
        InitializeDefaultMissions();
    }

    void Start()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        }

        if (chimeClip == null)
        {
            chimeClip = GenerateTacticalChime();
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            ToggleMissionOverlay();
        }

        if (isOverlayOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseMissionOverlay();
        }
    }

    public void ToggleMissionOverlay()
    {
        if (isOverlayOpen) CloseMissionOverlay();
        else OpenMissionOverlay();
    }

    public void OpenMissionOverlay()
    {
        isOverlayOpen = true;
        if (missionOverlayPanel != null)
        {
            missionOverlayPanel.SetActive(true);
            UpdateOverlayUI();
        }
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void CloseMissionOverlay()
    {
        isOverlayOpen = false;
        if (missionOverlayPanel != null)
        {
            missionOverlayPanel.SetActive(false);
        }

        if (!SaveScript.inventoryOpen && !SaveScript.isMenuActive)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    public void NotifyNewMission(int index)
    {
        if (index < 0 || index >= missions.Count) return;

        currentMissionIndex = index;
        for (int i = 0; i < missions.Count; i++)
        {
            missions[i].isActive = (i == index);
        }

        if (audioSource != null && chimeClip != null)
        {
            audioSource.PlayOneShot(chimeClip, 0.85f);
        }

        if (isOverlayOpen) UpdateOverlayUI();

        if (bannerCoroutine != null) StopCoroutine(bannerCoroutine);
        bannerCoroutine = StartCoroutine(ShowBannerRoutine(missions[index]));
    }

    public void CompleteMission(int index)
    {
        if (index >= 0 && index < missions.Count)
        {
            missions[index].isCompleted = true;
            missions[index].isActive = false;

            if (isOverlayOpen) UpdateOverlayUI();

            if (index + 1 < missions.Count)
            {
                NotifyNewMission(index + 1);
            }
        }
    }

    IEnumerator ShowBannerRoutine(Mission mission)
    {
        if (bannerObject != null)
        {
            bannerObject.SetActive(true);
            if (bannerTitleText != null)
                bannerTitleText.text = "OBJECTIVE";

            if (bannerSubtitleText != null)
                bannerSubtitleText.text = mission.title + "\n<size=12><color=#8F8D87>[TAB] FIELD LOG</color></size>";

            yield return new WaitForSeconds(5.5f);
            bannerObject.SetActive(false);
        }
    }

    void UpdateOverlayUI()
    {
        if (allMissionsText != null)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine(string.Format("<color=#9C9A94>SCORE  {0:N0}   \u00b7   DAYS  {1}/4   \u00b7   KILLS  {2}</color>", SaveScript.score, SaveScript.daysSurvived, SaveScript.zombiesKilled));
            sb.AppendLine();

            for (int i = 0; i < missions.Count; i++)
            {
                var m = missions[i];
                string statusTag;
                string titleColor;
                string descColor;
                if (m.isCompleted)
                {
                    statusTag = "<color=#9C9A94>[DONE]</color>";
                    titleColor = "#ECEAE4";
                    descColor = "#9C9A94";
                }
                else if (m.isActive)
                {
                    statusTag = "<color=#ECEAE4>[ACTIVE]</color>";
                    titleColor = "#ECEAE4";
                    descColor = "#9C9A94";
                }
                else
                {
                    statusTag = "<color=#63615C>[LOCKED]</color>";
                    titleColor = "#9C9A94";
                    descColor = "#63615C";
                }

                sb.AppendLine(string.Format("<b>{0} <color={1}>{2}. {3}</color></b>", statusTag, titleColor, i + 1, m.title));
                sb.AppendLine(string.Format("<size=13><color={0}>{1}</color></size>", descColor, m.description));
                sb.AppendLine();
            }
            allMissionsText.text = sb.ToString();
        }
    }

    void InitializeDefaultMissions()
    {
        missions.Clear();

        missions.Add(new Mission {
            id = 1,
            title = "Find Safe Spot, Craft Molotov & Survive Night 1",
            description = "No guns on Day 1. Check Police Armory for melee gear and visit The Rusty Club for Alcohol Bottles, Rags & Lighter. Press [M] to craft a Molotov, burn the Zombie Chain at Border 1, and survive until Dawn.",
            isActive = true,
            isCompleted = false
        });

        missions.Add(new Mission {
            id = 2,
            title = "Break the Chain Perimeter & Burn the Factory House",
            description = "Advance past the opened gate. Beware Fast Runners! Use Hiding Lockers [E] to break line of sight and throw a Molotov to burn down the infected Factory House.",
            isActive = false,
            isCompleted = false
        });

        missions.Add(new Mission {
            id = 3,
            title = "Survive Days 3–4 Waves & Reach the Extraction Dock",
            description = "Equip firearms from Sector 2–3 Armories, eliminate Volatile Blast Zombies at range, survive the 4-day storm, and board the Extraction Boat at the Northern Lake Pier.",
            isActive = false,
            isCompleted = false
        });
    }

    AudioClip GenerateTacticalChime()
    {
        int sampleRate = 44100;
        float duration = 0.7f;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float tone1 = Mathf.Sin(2f * Mathf.PI * 660f * t) * Mathf.Exp(-t * 9f);
            float tone2 = t > 0.10f ? Mathf.Sin(2f * Mathf.PI * 880f * (t - 0.10f)) * Mathf.Exp(-(t - 0.10f) * 7f) : 0f;
            samples[i] = Mathf.Clamp(tone1 * 0.35f + tone2 * 0.45f, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("TacticalMissionChime", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
