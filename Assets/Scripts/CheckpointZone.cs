using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Physical Day 1-4 Checkpoint milestone trigger with sector supply relief & discovery scoring.
/// </summary>
public class CheckpointZone : MonoBehaviour
{
    public int dayNumber = 1;
    public string checkpointTitle = "Bridgehead Shelter";
    public int healBonus = 25;
    public float staminaBonus = 30f;
    public int discoveryScore = 150;
    public AudioClip arrivalChime;
    public AudioClip arrivalVoiceClip;
    [TextArea(2, 3)]
    public string arrivalCaptainLine;

    public bool HasVisited => visited;

    private bool visited = false;
    private AudioSource audioSource;
    private static readonly List<CheckpointZone> AllZones = new List<CheckpointZone>();

    public static CheckpointZone GetZoneForDay(int day)
    {
        for (int i = 0; i < AllZones.Count; i++)
        {
            if (AllZones[i] != null && AllZones[i].dayNumber == day)
            {
                return AllZones[i];
            }
        }
        return null;
    }

    public static void ResetAll()
    {
        for (int i = AllZones.Count - 1; i >= 0; i--)
        {
            if (AllZones[i] == null)
            {
                AllZones.RemoveAt(i);
                continue;
            }
            AllZones[i].visited = false;
        }
    }

    void OnEnable()
    {
        if (!AllZones.Contains(this)) AllZones.Add(this);
    }

    void OnDisable()
    {
        AllZones.Remove(this);
    }

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
    }

    private void OnTriggerEnter(Collider other)
    {
        bool isPlayer = other.CompareTag("Player") || other.GetComponentInParent<FirstPersonController>() != null;
        if (visited || !isPlayer) return;

        int currentDay = DaySurvivalManager.Instance != null ? DaySurvivalManager.Instance.currentDay : SaveScript.currentDay;
        if (dayNumber > currentDay) return;

        visited = true;

        if (dayNumber > 1)
        {
            SaveScript.health = Mathf.Clamp(SaveScript.health + healBonus, 0, 100);
            FirstPersonController.FpsStamina = Mathf.Clamp(FirstPersonController.FpsStamina + staminaBonus, 0f, 100f);
            SaveScript.stamina = FirstPersonController.FpsStamina;
        }

        string reason = string.Format("DAY {0} CHECKPOINT  ·  {1}", dayNumber, checkpointTitle.ToUpper());
        if (dayNumber > 1)
        {
            SaveScript.AddScore(discoveryScore, reason);
        }
        else if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.ShowToast(reason);
        }

        if (arrivalChime != null && audioSource != null)
        {
            audioSource.PlayOneShot(arrivalChime, 0.75f);
        }
        else if (MissionManager.Instance != null && MissionManager.Instance.audioSource != null && MissionManager.Instance.chimeClip != null)
        {
            MissionManager.Instance.audioSource.PlayOneShot(MissionManager.Instance.chimeClip, 0.65f);
        }

        if (DaySurvivalManager.Instance != null)
        {
            DaySurvivalManager.Instance.OnCheckpointReached(dayNumber, arrivalCaptainLine, arrivalVoiceClip);
        }
    }
}
