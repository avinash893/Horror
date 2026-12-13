using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AI;
using TMPro;

public class DaySurvivalManager : MonoBehaviour
{
    public static DaySurvivalManager Instance;

    [System.Serializable]
    public class DayCheckpoint
    {
        public string checkpointName;
        public string morningWarningTitle;
        public string morningWarningDetail;
        public Vector3 spawnPosition;
        public float spawnRotationY;
        [TextArea(2, 4)]
        public string radioTransmission;
        public AudioClip voiceClip;
    }

    [Header("4-Day Survival Settings")]
    public int currentDay = 1;
    public const int MaxDays = 4;
    public float dayDuration = 95f; // Crisp pacing per survival wave (~1m 35s)
    public float timer;
    public bool isDayActive = true;

    [Header("4-Day Story Checkpoints & Wave Sectors")]
    public DayCheckpoint[] checkpoints = new DayCheckpoint[4];

    [Header("Day-Gated Natural Sector Borders")]
    public DayBorderGate[] borderGates;

    [Header("References")]
    public Transform playerTransform;
    public CharacterController playerCharacterController;
    public YouWonScreen youWonScreen;
    public Transform extractionBoat;
    public float extractionRadius = 9f;
    public AudioSource radioAudioSource;
    public AudioClip morningSirenClip;
    public AudioClip victoryClip;
    public AudioClip captainSector1IntelClip;
    public AudioClip captainChainHintClip;
    public AudioClip captainExtractNowClip;
    public AudioClip radioClickInClip;
    public AudioClip radioClickOutClip;
    public GameObject radioIndicatorObject;

    [Header("Checkpoint Guidance Voice Directives (Days 1-4)")]
    public AudioClip[] checkpointNudgeClips = new AudioClip[4];
    public TextMeshProUGUI checkpointBearingText;
    private float dayElapsedForNudge = 0f;
    private float bearingUpdateTimer = 0f;
    private int nudgeStageForDay = 0;
    private string lastBearingString = null;

    private static readonly string[] DefaultCheckpointNudges = {
        "Son, move across the bridge to Checkpoint One right in front of you. Get geared up before the wave closes in.",
        "The sector border is open. Push north down the valley road to Checkpoint Two — there are supplies waiting.",
        "Keep moving north past the ruins toward Central Armory. Checkpoint Three has the shotgun you need to survive.",
        "Extraction Pier is northeast through the final gate! Get to Checkpoint Four and board that rescue boat!"
    };

    [Header("Night Zombie Wave Settings")]
    public GameObject[] zombiePrefabs;
    public int baseWaveZombies = 5;
    public int waveZombiesPerDay = 3;
    public float waveSpawnRadiusMin = 18f;
    public float waveSpawnRadiusMax = 38f;
    private List<GameObject> activeWaveZombies = new List<GameObject>();
    private float trickleTimer = 0f;
    private float trickleInterval = 22f;

    [Header("UI - Day & Timer")]
    public TextMeshProUGUI dayText;
    public TextMeshProUGUI timerText;
    public GameObject dayTransitionBanner;
    public TextMeshProUGUI transitionDayText;

    [Header("UI - Morning Wave Warning")]
    public GameObject warningBanner;
    public TextMeshProUGUI warningTitleText;
    public TextMeshProUGUI warningSubtitleText;
    private Coroutine warningCoroutine;

    [Header("UI - Captions (Radio / Subtitles)")]
    public GameObject captionPanel;
    public CanvasGroup captionCanvasGroup;
    public TextMeshProUGUI speakerText;
    public TextMeshProUGUI captionBodyText;
    public TextMeshProUGUI captionToggleStatusText;
    public Image[] radioSignalBars;
    public bool captionsEnabled = true;
    public float captionDuration = 8f;
    public float typewriterSpeed = 0.022f;
    private bool isPlayingWalkieTalkie = false;
    private struct RadioDialogueEntry
    {
        public string speaker;
        public string text;
        public AudioClip voice;
        public bool isWalkieTalkie;
    }

    private readonly Queue<RadioDialogueEntry> dialogueQueue = new Queue<RadioDialogueEntry>();
    private Coroutine dialogueQueueCoroutine;
    private bool isDialogueBusy = false;
    private Coroutine openingSequenceCoroutine;
    private bool gameWon = false;
    private bool waitingForChainBurn = false;

    void Awake()
    {
        Instance = this;
        InitializeCheckpoints();
    }

    void Start()
    {
        HorrorUITheme.LoadAndApplyPrefs();
        captionsEnabled = HorrorUITheme.CaptionsEnabled;
        UpdateCaptionToggleStatusText();
        SetRadioBarsAlpha(0f);

        if (playerTransform == null)
        {
            var pGo = GameObject.Find("FPSController");
            if (pGo != null)
            {
                playerTransform = pGo.transform;
                playerCharacterController = pGo.GetComponent<CharacterController>();
            }
        }

        if (youWonScreen == null)
        {
            var ywGo = GameObject.Find("YouWon");
            if (ywGo != null) youWonScreen = ywGo.GetComponent<YouWonScreen>();
        }

        if (radioAudioSource == null)
        {
            radioAudioSource = GetComponent<AudioSource>();
            if (radioAudioSource == null) radioAudioSource = gameObject.AddComponent<AudioSource>();
        }

        InitializeZombiePrefabs();

        // Always start from single starting point on Day 1
        currentDay = Mathf.Clamp(SaveScript.currentDay, 1, MaxDays);
        if (currentDay == 1)
        {
            SpawnPlayerAtDay(1);
        }
        StartDay(currentDay);
    }

    void InitializeZombiePrefabs()
    {
        if (zombiePrefabs != null && zombiePrefabs.Length > 0) return;

        var spawners = FindObjectsOfType<ZombieSpawn>();
        List<GameObject> list = new List<GameObject>();
        foreach (var sp in spawners)
        {
            if (sp.zombies != null)
            {
                foreach (var z in sp.zombies)
                {
                    if (z != null && !list.Contains(z)) list.Add(z);
                }
            }
        }
        if (list.Count > 0)
        {
            zombiePrefabs = list.ToArray();
        }
    }

    void Update()
    {
        if (gameWon) return;

        // Toggle caption option with 'C' key (default ON)
        if (Input.GetKeyDown(KeyCode.C))
        {
            SetCaptionsEnabled(!captionsEnabled);
            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.ShowToast(captionsEnabled ? "CAPTIONS ON" : "CAPTIONS OFF");
            }
        }

        if (isPlayingWalkieTalkie && captionsEnabled && !SaveScript.isMenuActive && radioSignalBars != null && radioSignalBars.Length > 0)
        {
            float now = Time.unscaledTime;
            for (int i = 0; i < radioSignalBars.Length; i++)
            {
                if (radioSignalBars[i] == null) continue;
                Color c = radioSignalBars[i].color;
                c.a = 0.25f + 0.75f * Mathf.PingPong(now * (3.0f + i * 1.15f), 1f);
                radioSignalBars[i].color = c;
            }
        }

        if (isDayActive)
        {
            if (timer > 0f)
            {
                timer -= Time.deltaTime;
                UpdateHUD();

                if (timer > 12f)
                {
                    trickleTimer += Time.deltaTime;
                    if (trickleTimer >= trickleInterval)
                    {
                        trickleTimer = 0f;
                        activeWaveZombies.RemoveAll(z => z == null);
                        int maxAlive = baseWaveZombies + (currentDay - 1) * waveZombiesPerDay;
                        if (activeWaveZombies.Count < maxAlive)
                        {
                            Vector3 anchor = playerTransform != null ? playerTransform.position : checkpoints[currentDay - 1].spawnPosition;
                            SpawnSingleWaveZombie(anchor, currentDay);
                        }
                    }
                }

                if (timer <= 0f)
                {
                    timer = 0f;
                    UpdateHUD();
                    OnDayCompleted();
                }
            }
        }

        // Day 4 Extraction Boat Win Check
        if (currentDay >= MaxDays && !gameWon && extractionBoat != null && playerTransform != null)
        {
            float dist = Vector3.Distance(playerTransform.position, extractionBoat.position);
            if (dist <= extractionRadius)
            {
                TriggerExtractionWin();
            }
        }

        // Checkpoint Captain Voice Guidance & Live Bearing Update
        if (!SaveScript.isMenuActive && !SaveScript.inventoryOpen)
        {
            dayElapsedForNudge += Time.deltaTime;
            bearingUpdateTimer += Time.deltaTime;
            if (bearingUpdateTimer >= 0.6f)
            {
                bearingUpdateTimer = 0f;
                UpdateCheckpointGuidance();
            }
        }
    }

    public void OnCheckpointReached(int day, string captainLine, AudioClip voiceClip)
    {
        if (day == currentDay)
        {
            nudgeStageForDay = 99;
        }
        UpdateBearingHUD();

        if (!string.IsNullOrEmpty(captainLine))
        {
            QueueRadioDialogue("CAPTAIN", captainLine, voiceClip, true, false);
        }
    }

    private void UpdateCheckpointGuidance()
    {
        UpdateBearingHUD();

        CheckpointZone zone = CheckpointZone.GetZoneForDay(currentDay);
        if (zone == null || zone.HasVisited || playerTransform == null) return;
        if (openingSequenceCoroutine != null || isDialogueBusy || dialogueQueue.Count > 0) return;

        float dist = Vector3.Distance(playerTransform.position, zone.transform.position);
        if (nudgeStageForDay == 0 && dayElapsedForNudge >= 18f && dist > 11f)
        {
            nudgeStageForDay = 1;
            int idx = Mathf.Clamp(currentDay - 1, 0, DefaultCheckpointNudges.Length - 1);
            AudioClip clip = (checkpointNudgeClips != null && idx < checkpointNudgeClips.Length) ? checkpointNudgeClips[idx] : null;
            QueueRadioDialogue("CAPTAIN", DefaultCheckpointNudges[idx], clip, true, false);
        }
        else if (nudgeStageForDay == 1 && dayElapsedForNudge >= 54f && dist > 16f)
        {
            nudgeStageForDay = 2;
            string dir = GetCardinalDirection(playerTransform.position, zone.transform.position);
            string line = string.Format("Recruit, push {0} — Checkpoint {1} is {2} meters ahead on your nav marker.", dir, currentDay, Mathf.RoundToInt(dist));
            QueueRadioDialogue("CAPTAIN", line, null, true, false);
        }
    }

    private void UpdateBearingHUD()
    {
        if (checkpointBearingText == null || playerTransform == null) return;

        CheckpointZone zone = CheckpointZone.GetZoneForDay(currentDay);
        string nextText;
        if (zone != null && !zone.HasVisited)
        {
            float dist = Vector3.Distance(playerTransform.position, zone.transform.position);
            string dir = GetCardinalDirection(playerTransform.position, zone.transform.position);
            nextText = string.Format("CP {0}  \u00b7  {1}m {2}", currentDay, Mathf.RoundToInt(dist), dir);
        }
        else if (currentDay == 1 && !SaveScript.chainBurned)
        {
            nextText = "OBJECTIVE  \u00b7  BURN CHAIN [M]";
        }
        else if (currentDay >= MaxDays && extractionBoat != null)
        {
            float dist = Vector3.Distance(playerTransform.position, extractionBoat.position);
            string dir = GetCardinalDirection(playerTransform.position, extractionBoat.position);
            nextText = string.Format("BOAT  \u00b7  {0}m {1}", Mathf.RoundToInt(dist), dir);
        }
        else
        {
            nextText = string.Format("CP {0} CLEARED  \u00b7  HOLD SECTOR", currentDay);
        }

        if (nextText != lastBearingString)
        {
            lastBearingString = nextText;
            checkpointBearingText.text = nextText;
        }
    }

    private static string GetCardinalDirection(Vector3 from, Vector3 to)
    {
        Vector2 delta = new Vector2(to.x - from.x, to.z - from.z);
        if (delta.sqrMagnitude < 0.01f) return "HERE";
        float angle = Mathf.Atan2(delta.x, delta.y) * Mathf.Rad2Deg;
        if (angle < 0f) angle += 360f;
        string[] dirs = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        int sector = Mathf.RoundToInt(angle / 45f) % 8;
        return dirs[sector];
    }

    public void ResetPlayerStats()
    {
        SaveScript.health = 100;
        FirstPersonController.FpsStamina = 100f;
        SaveScript.stamina = 100f;
        SaveScript.infection = 0f;
    }

    public void StartDay(int day)
    {
        currentDay = Mathf.Clamp(day, 1, MaxDays);
        SaveScript.currentDay = currentDay;
        timer = dayDuration;
        isDayActive = true;
        trickleTimer = 0f;
        waitingForChainBurn = false;
        dayElapsedForNudge = 0f;
        nudgeStageForDay = 0;

        // Reset vitals cleanly on each morning
        ResetPlayerStats();

        // Unlock any natural sector border gates up to this day
        RefreshBorderGates();

        UpdateHUD();
        UpdateBearingHUD();

        if (openingSequenceCoroutine != null) StopCoroutine(openingSequenceCoroutine);
        openingSequenceCoroutine = StartCoroutine(DayOpeningSequence(currentDay));
    }

    IEnumerator DayOpeningSequence(int day)
    {
        if (day == 1)
        {
            yield return new WaitForSeconds(1.6f);
            QueueRadioDialogue("CAPTAIN", checkpoints[0].radioTransmission, checkpoints[0].voiceClip, true, false);

            while (isDialogueBusy || dialogueQueue.Count > 0)
            {
                yield return null;
            }

            yield return new WaitForSeconds(0.6f);
            QueueRadioDialogue(
                "CAPTAIN",
                "Listen up. No firearms remain in Sector 1 — check the Police Armory for melee gear and The Rusty Club for Molotov supplies.",
                captainSector1IntelClip,
                true,
                false
            );

            if (MissionManager.Instance != null)
            {
                MissionManager.Instance.NotifyNewMission(0);
            }

            yield return new WaitForSeconds(7.0f);
            ShowMorningWarning(1);
            SpawnNightWave(1);
        }
        else
        {
            yield return new WaitForSeconds(0.5f);
            ShowMorningWarning(day);
            SpawnNightWave(day);

            yield return new WaitForSeconds(1.3f);
            int idx = Mathf.Clamp(day - 1, 0, checkpoints.Length - 1);
            QueueRadioDialogue("CAPTAIN", checkpoints[idx].radioTransmission, checkpoints[idx].voiceClip, true, false);

            yield return new WaitForSeconds(5.6f);
            if (MissionManager.Instance != null)
            {
                MissionManager.Instance.NotifyNewMission(day == 2 ? 1 : 2);
            }
        }
        openingSequenceCoroutine = null;
    }

    void RefreshBorderGates()
    {
        if (borderGates == null || borderGates.Length == 0)
        {
            borderGates = FindObjectsOfType<DayBorderGate>();
        }
        foreach (var g in borderGates)
        {
            if (g != null) g.CheckUnlock(currentDay);
        }
    }

    public void OnZombieChainBurned()
    {
        if (waitingForChainBurn && currentDay == 1)
        {
            waitingForChainBurn = false;
            OnDayCompleted();
        }
    }

    public void SpawnPlayerAtDay(int day)
    {
        int idx = Mathf.Clamp(day - 1, 0, checkpoints.Length - 1);
        Vector3 targetPos = checkpoints[idx].spawnPosition;
        float targetRotY = checkpoints[idx].spawnRotationY;

        if (playerTransform != null)
        {
            if (playerCharacterController != null) playerCharacterController.enabled = false;
            playerTransform.position = targetPos;
            playerTransform.rotation = Quaternion.Euler(0f, targetRotY, 0f);
            if (playerCharacterController != null) playerCharacterController.enabled = true;
        }
    }

    public void ShowMorningWarning(int day)
    {
        if (morningSirenClip != null && radioAudioSource != null)
        {
            radioAudioSource.PlayOneShot(morningSirenClip, 0.7f);
        }

        if (warningBanner == null) return;
        int idx = Mathf.Clamp(day - 1, 0, checkpoints.Length - 1);
        if (warningCoroutine != null) StopCoroutine(warningCoroutine);
        warningCoroutine = StartCoroutine(ShowWarningRoutine(checkpoints[idx].morningWarningTitle, checkpoints[idx].morningWarningDetail));
    }

    IEnumerator ShowWarningRoutine(string title, string detail)
    {
        warningBanner.SetActive(true);
        if (warningTitleText != null) warningTitleText.text = title;
        if (warningSubtitleText != null) warningSubtitleText.text = detail;
        yield return new WaitForSeconds(5.5f);
        warningBanner.SetActive(false);
    }

    public void SpawnNightWave(int day)
    {
        ClearWaveZombies();
        if (zombiePrefabs == null || zombiePrefabs.Length == 0) InitializeZombiePrefabs();
        if (zombiePrefabs == null || zombiePrefabs.Length == 0) return;

        int count = baseWaveZombies + (day - 1) * waveZombiesPerDay;
        Vector3 center = playerTransform != null ? playerTransform.position : checkpoints[day - 1].spawnPosition;

        for (int i = 0; i < count; i++)
        {
            SpawnSingleWaveZombie(center, day);
        }
    }

    private void SpawnSingleWaveZombie(Vector3 center, int day)
    {
        if (zombiePrefabs == null || zombiePrefabs.Length == 0) return;

        Vector2 circle = Random.insideUnitCircle.normalized * Random.Range(waveSpawnRadiusMin, waveSpawnRadiusMax);
        Vector3 targetPos = center + new Vector3(circle.x, 0f, circle.y);

        if (NavMesh.SamplePosition(targetPos, out NavMeshHit hit, 18f, NavMesh.AllAreas))
        {
            GameObject prefab = zombiePrefabs[Random.Range(0, zombiePrefabs.Length)];
            if (prefab != null)
            {
                GameObject zObj = Instantiate(prefab, hit.position + Vector3.up * 0.1f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                Zombie zComp = zObj.GetComponent<Zombie>();
                if (zComp != null)
                {
                    float roll = Random.value;
                    if (day == 1)
                    {
                        zComp.variant = Zombie.ZombieVariant.Walker;
                    }
                    else if (day == 2)
                    {
                        zComp.variant = roll < 0.60f ? Zombie.ZombieVariant.FastRunner : Zombie.ZombieVariant.Walker;
                    }
                    else if (day == 3)
                    {
                        if (roll < 0.35f) zComp.variant = Zombie.ZombieVariant.BlastZombie;
                        else if (roll < 0.70f) zComp.variant = Zombie.ZombieVariant.FastRunner;
                        else zComp.variant = Zombie.ZombieVariant.Walker;
                    }
                    else
                    {
                        if (roll < 0.25f) zComp.variant = Zombie.ZombieVariant.BlastZombie;
                        else if (roll < 0.55f) zComp.variant = Zombie.ZombieVariant.FastRunner;
                        else if (roll < 0.75f) zComp.variant = Zombie.ZombieVariant.Brute;
                        else zComp.variant = Zombie.ZombieVariant.Walker;
                    }
                    zComp.ApplyVariantStats();
                }

                activeWaveZombies.Add(zObj);
                SaveScript.zombiesInGameAmt++;
            }
        }
    }

    public void ClearWaveZombies()
    {
        for (int i = activeWaveZombies.Count - 1; i >= 0; i--)
        {
            if (activeWaveZombies[i] != null)
            {
                Destroy(activeWaveZombies[i]);
            }
        }
        activeWaveZombies.Clear();
    }

    public void OnDayCompleted()
    {
        // On Day 1, player must burn the Zombie Chain to break past Sector 1 border
        if (currentDay == 1 && !SaveScript.chainBurned)
        {
            waitingForChainBurn = true;
            QueueRadioDialogue("RECRUIT", "Dawn is breaking, but the zombie chain still blocks the gate. I need a Molotov [M] to clear it.", null, false, false);
            UpdateHUD();
            return;
        }

        ClearWaveZombies();
        SaveScript.daysSurvived = Mathf.Max(SaveScript.daysSurvived, currentDay);
        SaveScript.AddScore(500 * currentDay, "Day " + currentDay + " Survived");
        SaveScript.SaveHighScores();

        if (MissionManager.Instance != null && currentDay == 1)
        {
            MissionManager.Instance.CompleteMission(0);
        }

        if (currentDay < MaxDays)
        {
            StartCoroutine(DayTransitionRoutine(currentDay + 1));
        }
        else
        {
            isDayActive = false;
            QueueRadioDialogue("CAPTAIN", "All four waves cleared. Move to the Northern Lake Pier now — the extraction boat is waiting.", captainExtractNowClip, true, false);
        }
    }

    IEnumerator DayTransitionRoutine(int nextDay)
    {
        isDayActive = false;
        ClearWaveZombies();

        if (dayTransitionBanner != null)
        {
            dayTransitionBanner.SetActive(true);
            if (transitionDayText != null)
            {
                transitionDayText.text = string.Format("DAY {0} SURVIVED\nSECTOR BORDER UNLOCKED — ADVANCE NORTH", currentDay);
            }
        }

        yield return new WaitForSeconds(3.8f);

        if (dayTransitionBanner != null)
        {
            dayTransitionBanner.SetActive(false);
        }

        // Player keeps moving forward naturally through unlocked sector gate (no forced warp out of their location)
        StartDay(nextDay);
    }

    public void TriggerExtractionWin()
    {
        if (gameWon) return;
        gameWon = true;
        isDayActive = false;
        ClearWaveZombies();

        SaveScript.daysSurvived = MaxDays;
        SaveScript.AddScore(2000, "Extraction Complete");
        SaveScript.SaveHighScores();

        if (MissionManager.Instance != null)
        {
            MissionManager.Instance.CompleteMission(2);
        }

        QueueRadioDialogue("CAPTAIN", "You did it, son. Four days in hell and you're still standing. Welcome to the real war.", victoryClip, true, true);

        if (youWonScreen != null)
        {
            youWonScreen.ShowYouWonScreen();
        }
    }

    public void SetCaptionsEnabled(bool on)
    {
        captionsEnabled = on;
        HorrorUITheme.SetCaptions(on);
        UpdateCaptionToggleStatusText();

        if (!captionsEnabled)
        {
            if (captionCanvasGroup != null) captionCanvasGroup.alpha = 0f;
            if (captionPanel != null) captionPanel.SetActive(false);
            if (radioIndicatorObject != null) radioIndicatorObject.SetActive(false);
            SetRadioBarsAlpha(0f);
        }
    }

    private void UpdateCaptionToggleStatusText()
    {
        if (captionToggleStatusText != null)
        {
            captionToggleStatusText.text = captionsEnabled ? "[C] CAPTIONS ON" : "[C] CAPTIONS OFF";
        }
    }

    private void SetRadioBarsAlpha(float alpha)
    {
        if (radioSignalBars == null) return;
        for (int i = 0; i < radioSignalBars.Length; i++)
        {
            if (radioSignalBars[i] == null) continue;
            Color c = radioSignalBars[i].color;
            c.a = alpha;
            radioSignalBars[i].color = c;
        }
    }

    public void PlayRadioCaption(string speaker, string text, AudioClip voice)
    {
        bool isRadio = !string.IsNullOrEmpty(speaker) && speaker.ToUpper().Contains("CAPTAIN");
        QueueRadioDialogue(speaker, text, voice, isRadio, false);
    }

    public void QueueRadioDialogue(string speaker, string text, AudioClip voice, bool isWalkieTalkie = false, bool clearQueue = false)
    {
        if (clearQueue)
        {
            dialogueQueue.Clear();
            if (dialogueQueueCoroutine != null)
            {
                StopCoroutine(dialogueQueueCoroutine);
                dialogueQueueCoroutine = null;
            }
            if (radioAudioSource != null) radioAudioSource.Stop();
            if (captionCanvasGroup != null) captionCanvasGroup.alpha = 0f;
            if (captionPanel != null) captionPanel.SetActive(false);
            if (radioIndicatorObject != null) radioIndicatorObject.SetActive(false);
            SetRadioBarsAlpha(0f);
            isPlayingWalkieTalkie = false;
            isDialogueBusy = false;
        }

        if (!captionsEnabled && voice == null) return;

        dialogueQueue.Enqueue(new RadioDialogueEntry
        {
            speaker = FormatSpeakerLabel(speaker, isWalkieTalkie),
            text = text,
            voice = voice,
            isWalkieTalkie = isWalkieTalkie
        });

        if (dialogueQueueCoroutine == null)
        {
            dialogueQueueCoroutine = StartCoroutine(ProcessDialogueQueue());
        }
    }

    private static string FormatSpeakerLabel(string speaker, bool isWalkieTalkie)
    {
        if (string.IsNullOrEmpty(speaker))
        {
            return isWalkieTalkie ? "CAPTAIN  \u00b7  RADIO" : "RECRUIT";
        }
        string upper = speaker.ToUpper();
        if (upper.Contains("CAPTAIN")) return "CAPTAIN  \u00b7  RADIO";
        if (upper.Contains("RECRUIT")) return "RECRUIT";
        return speaker;
    }

    IEnumerator ProcessDialogueQueue()
    {
        isDialogueBusy = true;

        while (dialogueQueue.Count > 0)
        {
            RadioDialogueEntry entry = dialogueQueue.Dequeue();
            isPlayingWalkieTalkie = entry.isWalkieTalkie;

            if (radioIndicatorObject != null)
            {
                radioIndicatorObject.SetActive(entry.isWalkieTalkie && captionsEnabled);
            }

            if (entry.voice != null && radioAudioSource != null)
            {
                radioAudioSource.Stop();
                radioAudioSource.clip = entry.voice;
                radioAudioSource.Play();
            }
            else if (entry.isWalkieTalkie && radioClickInClip != null && radioAudioSource != null)
            {
                radioAudioSource.PlayOneShot(radioClickInClip, 0.7f);
            }

            if (captionsEnabled)
            {
                if (captionPanel != null) captionPanel.SetActive(true);
                if (speakerText != null) speakerText.text = entry.speaker;

                if (captionCanvasGroup != null)
                {
                    captionCanvasGroup.alpha = 0f;
                    float fadeIn = 0f;
                    while (fadeIn < 0.14f && captionsEnabled)
                    {
                        if (!SaveScript.isMenuActive) fadeIn += Time.unscaledDeltaTime;
                        captionCanvasGroup.alpha = Mathf.Clamp01(fadeIn / 0.14f);
                        yield return null;
                    }
                    captionCanvasGroup.alpha = captionsEnabled ? 1f : 0f;
                }

                float typingElapsed = 0f;
                if (captionBodyText != null && captionsEnabled)
                {
                    captionBodyText.text = entry.text;
                    captionBodyText.maxVisibleCharacters = 0;
                    captionBodyText.ForceMeshUpdate();

                    int totalVisible = captionBodyText.textInfo != null ? captionBodyText.textInfo.characterCount : 0;
                    for (int i = 0; i <= totalVisible; i++)
                    {
                        if (!captionsEnabled) break;
                        while (SaveScript.isMenuActive) yield return null;
                        captionBodyText.maxVisibleCharacters = i;
                        float charTimer = 0f;
                        while (charTimer < typewriterSpeed && captionsEnabled)
                        {
                            if (!SaveScript.isMenuActive) charTimer += Time.unscaledDeltaTime;
                            yield return null;
                        }
                        typingElapsed += typewriterSpeed;
                    }
                }

                float totalDisplay = entry.voice != null ? Mathf.Max(entry.voice.length + 0.65f, captionDuration) : captionDuration;
                float remaining = Mathf.Max(0.8f, totalDisplay - typingElapsed);
                float holdElapsed = 0f;
                while (holdElapsed < remaining && captionsEnabled)
                {
                    if (!SaveScript.isMenuActive) holdElapsed += Time.unscaledDeltaTime;
                    yield return null;
                }

                if (captionCanvasGroup != null && captionsEnabled)
                {
                    float startAlpha = captionCanvasGroup.alpha;
                    float fadeOut = 0f;
                    while (fadeOut < 0.22f && captionsEnabled)
                    {
                        if (!SaveScript.isMenuActive) fadeOut += Time.unscaledDeltaTime;
                        captionCanvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, Mathf.Clamp01(fadeOut / 0.22f));
                        yield return null;
                    }
                    captionCanvasGroup.alpha = 0f;
                }

                if (captionPanel != null) captionPanel.SetActive(false);
            }
            else if (entry.voice != null)
            {
                float voiceElapsed = 0f;
                while (voiceElapsed < entry.voice.length)
                {
                    if (!SaveScript.isMenuActive) voiceElapsed += Time.unscaledDeltaTime;
                    yield return null;
                }
            }

            if (entry.isWalkieTalkie && entry.voice == null && radioClickOutClip != null && radioAudioSource != null)
            {
                radioAudioSource.PlayOneShot(radioClickOutClip, 0.7f);
            }

            isPlayingWalkieTalkie = false;
            SetRadioBarsAlpha(0f);

            if (radioIndicatorObject != null)
            {
                radioIndicatorObject.SetActive(false);
            }

            float gapElapsed = 0f;
            while (gapElapsed < 0.75f)
            {
                if (!SaveScript.isMenuActive) gapElapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        isDialogueBusy = false;
        dialogueQueueCoroutine = null;
    }

    void UpdateHUD()
    {
        if (dayText != null)
        {
            dayText.text = string.Format("DAY {0} / {1}", currentDay, MaxDays);
        }

        if (timerText != null)
        {
            if (waitingForChainBurn)
            {
                timerText.text = "BURN ZOMBIE CHAIN TO PASS";
            }
            else if (currentDay >= MaxDays && !isDayActive)
            {
                timerText.text = "REACH EXTRACTION BOAT";
            }
            else
            {
                int minutes = Mathf.FloorToInt(timer / 60f);
                int seconds = Mathf.FloorToInt(timer % 60f);
                timerText.text = string.Format("NEXT BORDER: {0:00}:{1:00}", minutes, seconds);
            }
        }
    }

    void InitializeCheckpoints()
    {
        checkpoints[0] = new DayCheckpoint {
            checkpointName = "Starting Bridge Shelter",
            morningWarningTitle = "DAY 1  \u00b7  CONTAINMENT BREACH",
            morningWarningDetail = "Walkers approaching. Search Police Armory & The Rusty Club for Molotov supplies.",
            spawnPosition = new Vector3(455.05f, 28.50f, 148.00f),
            spawnRotationY = 0f,
            radioTransmission = "Go, son. Prove yourself. Survive these four days in the quarantine zone, and you'll be ready to walk into the real war."
        };

        checkpoints[1] = new DayCheckpoint {
            checkpointName = "Valley Police Outpost",
            morningWarningTitle = "DAY 2  \u00b7  FAST RUNNERS SIGHTED",
            morningWarningDetail = "Sprinting variants in the valley. Use hiding lockers and burn the Factory House.",
            spawnPosition = new Vector3(480.00f, 19.50f, 260.00f),
            spawnRotationY = 0f,
            radioTransmission = "Day two morning warning. Fast runners are swarming the valley — they move faster than you. Use hiding lockers to break sight, grab supplies, and burn down the infected Factory House."
        };

        checkpoints[2] = new DayCheckpoint {
            checkpointName = "Central Armory & Clinic",
            morningWarningTitle = "DAY 3  \u00b7  VOLATILE BIO-BOMBERS",
            morningWarningDetail = "Blast infected explode on contact. Secure firearms and engage at range.",
            spawnPosition = new Vector3(465.00f, 21.60f, 440.00f),
            spawnRotationY = 0f,
            radioTransmission = "Day three warning. Volatile blast zombies are moving in — those things explode on contact. Keep your distance, grab firearms from the armory, and drop them before they get close."
        };

        checkpoints[3] = new DayCheckpoint {
            checkpointName = "Northern Extraction Pier",
            morningWarningTitle = "DAY 4  \u00b7  FINAL HORDE CONVERGENCE",
            morningWarningDetail = "All variants inbound. Hold out and reach the Northern Lake Pier.",
            spawnPosition = new Vector3(520.00f, 18.80f, 595.00f),
            spawnRotationY = 25f,
            radioTransmission = "Final day, son. Every variant is converging — sprinters, bombers, heavy brutes. Survive this last wave and push north to the Extraction Dock."
        };
    }
}
