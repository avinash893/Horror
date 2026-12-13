using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class Zombie : MonoBehaviour
{
    public enum ZombieType
    {
        shuffle,
        dizzy,
        alert
    }

    public enum zombieSate
    {
        Idle,
        Walking,
        Eating
    }

    public enum ZombieVariant
    {
        Walker,
        FastRunner,
        BlastZombie,
        Brute
    }

    [Header("Variant & Behavior")]
    public ZombieVariant variant = ZombieVariant.Walker;
    public ZombieType ZombieStyle = ZombieType.alert;
    public zombieSate chooseState = zombieSate.Walking;
    public float yadj = 0.0f;

    [Header("Movement & Detection")]
    public bool randomState = true;
    public float randomTiming = 5f;
    public float[] walkSpeed = { 1.15f, 1.55f, 1.85f };
    public float chaseSpeedMultiplier = 1.25f;
    public float baseAlertRange = 24f;
    public float attackDistance = 1.65f;
    public float rotateSpeed = 5f;
    public float gunAlertRange = 90f;

    [Header("Combat & State")]
    public GameObject Player;
    public bool isAngry = false;

    private Animator anim;
    private NavMeshAgent agent;
    private GameObject[] target;
    private int currentTarget = 0;
    private int newState = 0;
    private int currentState;
    private float distanceToPlayer;
    private float zombieAlertrange;
    private float hiddenRange = 2.5f;
    private float gunNoiseTimer = 0f;
    private float lostSightTimer = 0f;
    private bool awareofPlayer = false;
    private bool adding = true;
    private int animLayerIndex = 1;

    private AudioSource chaseMusicPlayer;
    public static AudioSource backgroundMusicPlayer;
    private AudioSource ZombieSound;
    private float chaseCooldown = 0f;

    void Start()
    {
        var bgGo = GameObject.Find("BackgroundMusic");
        if (bgGo != null) backgroundMusicPlayer = bgGo.GetComponent<AudioSource>();
        var cmGo = GameObject.Find("ChaseMusic");
        if (cmGo != null) chaseMusicPlayer = cmGo.GetComponent<AudioSource>();
        ZombieSound = GetComponent<AudioSource>();

        anim = GetComponent<Animator>();
        agent = GetComponent<NavMeshAgent>();
        target = GameObject.FindGameObjectsWithTag("Target");
        Player = GameObject.Find("FPSController");

        if (anim != null)
        {
            animLayerIndex = Mathf.Clamp((int)ZombieStyle + 1, 0, Mathf.Max(0, anim.layerCount - 1));
            for (int i = 1; i < anim.layerCount; i++)
            {
                anim.SetLayerWeight(i, i == animLayerIndex ? 1f : 0f);
            }
            anim.SetTrigger(chooseState.ToString());
        }

        if (ZombieStyle == ZombieType.shuffle)
        {
            transform.position = new Vector3(transform.position.x, transform.position.y + yadj, transform.position.z);
        }

        currentState = (int)chooseState;
        ApplyVariantStats();

        if (randomState)
        {
            InvokeRepeating("SetAnimState", randomTiming, randomTiming);
        }

        if (agent != null && agent.enabled && agent.isOnNavMesh && target != null && target.Length > 0)
        {
            currentTarget = Random.Range(0, target.Length);
            agent.destination = target[currentTarget].transform.position;
        }
    }

    public void ApplyVariantStats()
    {
        float speed = walkSpeed[Mathf.Clamp((int)ZombieStyle, 0, walkSpeed.Length - 1)];
        int hp = 100;
        int dmg = 10;
        int pts = 100;

        switch (variant)
        {
            case ZombieVariant.FastRunner:
                speed = 3.85f;
                baseAlertRange = 42f;
                hp = 85;
                dmg = 12;
                pts = 175;
                TintVariant(new Color(0.95f, 0.35f, 0.3f, 1f), 0f);
                break;

            case ZombieVariant.BlastZombie:
                speed = 2.35f;
                baseAlertRange = 36f;
                hp = 90;
                dmg = 25;
                pts = 250;
                TintVariant(new Color(0.95f, 0.55f, 0.15f, 1f), 1.2f);
                EnsureBomberComponent();
                break;

            case ZombieVariant.Brute:
                speed = 1.65f;
                transform.localScale = Vector3.one * 1.18f;
                baseAlertRange = 32f;
                hp = 220;
                dmg = 22;
                pts = 300;
                break;

            default:
                speed = Mathf.Max(1.35f, speed);
                baseAlertRange = Mathf.Max(18f, baseAlertRange);
                break;
        }

        zombieAlertrange = baseAlertRange;
        if (agent != null) agent.speed = speed;

        var zd = GetComponentInChildren<ZombieDamages>();
        if (zd != null)
        {
            zd.SetMaxHealth(hp, pts, variant);
        }
        var atk = GetComponentInChildren<ZombbieAttack>();
        if (atk != null)
        {
            atk.damageAmount = dmg;
        }
    }

    void TintVariant(Color tint, float glowIntensity)
    {
        var renderers = GetComponentsInChildren<Renderer>();
        foreach (var r in renderers)
        {
            if (r == null || r.GetComponent<ParticleSystemRenderer>() != null) continue;
            foreach (var m in r.materials)
            {
                if (m == null) continue;
                m.color = Color.Lerp(m.color, tint, 0.35f);
                if (glowIntensity > 0f)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", tint * glowIntensity * 0.45f);
                }
            }
        }

        if (glowIntensity > 0f && GetComponentInChildren<Light>() == null)
        {
            var lGo = new GameObject("BlastGlowLight");
            lGo.transform.SetParent(transform, false);
            lGo.transform.localPosition = new Vector3(0f, 1.3f, 0.1f);
            var pt = lGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = new Color(1f, 0.45f, 0.1f);
            pt.range = 6f;
            pt.intensity = 2.2f;
        }
    }

    void EnsureBomberComponent()
    {
        if (GetComponent<SucideBomber>() == null)
        {
            var sb = gameObject.AddComponent<SucideBomber>();
            sb.attackDistance = 2.5f;
        }
    }

    void Update()
    {
        if (anim == null || Player == null) return;
        if (SaveScript.isMenuActive) return;

        bool isDead = anim.GetBool("IsDead");
        if (isDead)
        {
            HandleDeathCleanup();
            return;
        }

        distanceToPlayer = Vector3.Distance(transform.position, Player.transform.position);

        // Manage gun noise / hidden sight range
        if (SaveScript.gunUsed)
        {
            gunNoiseTimer = 5f;
        }
        if (gunNoiseTimer > 0f)
        {
            gunNoiseTimer -= Time.deltaTime;
            zombieAlertrange = gunAlertRange;
        }
        else if (SaveScript.isHidden)
        {
            zombieAlertrange = hiddenRange;
        }
        else
        {
            zombieAlertrange = baseAlertRange;
        }

        if (SaveScript.bottlePos == Vector3.zero)
        {
            isAngry = false;
        }

        // 1. Bottle distraction priority
        if (SaveScript.bottlePos != Vector3.zero && distanceToPlayer > attackDistance && !isAngry && !SaveScript.isHidden)
        {
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = false;
                agent.destination = SaveScript.bottlePos;
            }
            anim.SetBool("Attacking", false);
            ForceWalkingState();
            SyncAnimSpeed();
            return;
        }

        // 2. Melee attack when close (unless player is safely hidden far enough)
        if (distanceToPlayer <= attackDistance && (!SaveScript.isHidden || distanceToPlayer <= 1.8f))
        {
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
            }
            anim.SetBool("Attacking", true);

            Vector3 dir = (Player.transform.position - transform.position).normalized;
            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion posRotation = Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.z));
                transform.rotation = Quaternion.Slerp(transform.rotation, posRotation, rotateSpeed * Time.deltaTime);
            }
            anim.speed = variant == ZombieVariant.FastRunner ? 1.4f : 1f;
            return;
        }

        // 3. Not in melee range -> resume movement & clear Attacking flag
        anim.SetBool("Attacking", false);
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = false;
        }

        UpdateChaseMusic();

        // 4. Detection logic works from ANY idle/eating/walking state!
        if (distanceToPlayer <= zombieAlertrange && (!SaveScript.isHidden || distanceToPlayer <= hiddenRange))
        {
            awareofPlayer = true;
            lostSightTimer = 4f;
            ForceWalkingState();

            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.speed = GetEffectiveSpeed() * (variant == ZombieVariant.FastRunner ? 1.15f : chaseSpeedMultiplier);
                agent.destination = Player.transform.position;
            }

            if (adding)
            {
                if (!SaveScript.zommbieChasing.Contains(this.gameObject))
                {
                    SaveScript.zommbieChasing.Add(this.gameObject);
                }
                adding = false;
            }
        }
        else
        {
            if (awareofPlayer)
            {
                lostSightTimer -= Time.deltaTime;
                if (lostSightTimer <= 0f || SaveScript.isHidden)
                {
                    awareofPlayer = false;
                    if (SaveScript.zommbieChasing.Contains(this.gameObject))
                    {
                        SaveScript.zommbieChasing.Remove(this.gameObject);
                        adding = true;
                    }
                    if (agent != null && agent.enabled && agent.isOnNavMesh)
                    {
                        agent.speed = GetEffectiveSpeed();
                        PickNewPatrolDestination();
                    }
                }
            }
        }

        // 5. Patrol waypoint progression when wandering
        if (!awareofPlayer && chooseState == zombieSate.Walking && agent != null && agent.enabled && agent.isOnNavMesh && target != null && target.Length > 0)
        {
            float disToTarget = Vector3.Distance(transform.position, target[currentTarget].transform.position);
            if (disToTarget < 2.0f || agent.remainingDistance < 1.5f)
            {
                PickNewPatrolDestination();
            }
        }

        // 6. Despawn very distant ambient zombies (never destroy active day-wave runners close by)
        if (distanceToPlayer > 180f && !awareofPlayer)
        {
            if (SaveScript.zommbieChasing.Contains(this.gameObject))
            {
                SaveScript.zommbieChasing.Remove(this.gameObject);
            }
            SaveScript.zombiesInGameAmt = Mathf.Max(0, SaveScript.zombiesInGameAmt - 1);
            Destroy(gameObject);
            return;
        }

        SyncAnimSpeed();
    }

    float GetEffectiveSpeed()
    {
        if (variant == ZombieVariant.FastRunner) return 3.85f;
        if (variant == ZombieVariant.BlastZombie) return 2.35f;
        if (variant == ZombieVariant.Brute) return 1.65f;
        return walkSpeed[Mathf.Clamp((int)ZombieStyle, 0, walkSpeed.Length - 1)];
    }

    void ForceWalkingState()
    {
        if (chooseState != zombieSate.Walking)
        {
            chooseState = zombieSate.Walking;
            currentState = (int)zombieSate.Walking;
            if (anim != null) anim.SetTrigger("Walking");
        }
    }

    void SyncAnimSpeed()
    {
        if (anim == null || agent == null) return;
        if (chooseState == zombieSate.Walking && agent.enabled && !agent.isStopped)
        {
            float vel = agent.velocity.magnitude;
            if (vel > 0.1f)
            {
                float ratio = vel / Mathf.Max(0.8f, walkSpeed[Mathf.Clamp((int)ZombieStyle, 0, walkSpeed.Length - 1)]);
                anim.speed = Mathf.Clamp(ratio, 0.85f, variant == ZombieVariant.FastRunner ? 1.85f : 1.35f);
            }
            else
            {
                anim.speed = 1f;
            }
        }
        else
        {
            anim.speed = 1f;
        }
    }

    void PickNewPatrolDestination()
    {
        if (target == null || target.Length == 0 || agent == null || !agent.enabled || !agent.isOnNavMesh) return;
        currentTarget = Random.Range(0, target.Length);
        agent.destination = target[currentTarget].transform.position;
    }

    void UpdateChaseMusic()
    {
        SaveScript.zommbieChasing.RemoveAll(z => z == null);

        if (SaveScript.zommbieChasing.Count > 0)
        {
            if (backgroundMusicPlayer != null && backgroundMusicPlayer.isPlaying)
                backgroundMusicPlayer.Stop();

            if (chaseMusicPlayer != null)
            {
                if (!chaseMusicPlayer.isPlaying) chaseMusicPlayer.Play();
                if (chaseMusicPlayer.volume < 0.6f)
                    chaseMusicPlayer.volume = Mathf.Min(0.6f, chaseMusicPlayer.volume + 0.5f * Time.deltaTime);
            }
        }
        else
        {
            if (chaseMusicPlayer != null && chaseMusicPlayer.volume > 0f)
            {
                chaseMusicPlayer.volume = Mathf.Max(0f, chaseMusicPlayer.volume - 0.5f * Time.deltaTime);
                if (chaseMusicPlayer.volume <= 0.01f) chaseMusicPlayer.Stop();
            }
            if (backgroundMusicPlayer != null && !backgroundMusicPlayer.isPlaying && (chaseMusicPlayer == null || !chaseMusicPlayer.isPlaying))
            {
                backgroundMusicPlayer.Play();
            }
        }
    }

    void HandleDeathCleanup()
    {
        if (agent != null && agent.enabled)
        {
            if (agent.isOnNavMesh) agent.isStopped = true;
            agent.enabled = false;
        }

        if (SaveScript.zommbieChasing.Contains(this.gameObject))
        {
            SaveScript.zommbieChasing.Remove(this.gameObject);
            adding = true;
        }

        UpdateChaseMusic();
        CancelInvoke();
        Destroy(gameObject, 4.5f);
    }

    void SetAnimState()
    {
        if (anim == null || anim.GetBool("IsDead")) return;

        if (!awareofPlayer)
        {
            newState = Random.Range(0, 3);
            if (newState != currentState)
            {
                chooseState = (zombieSate)newState;
                currentState = newState;
                anim.SetTrigger(chooseState.ToString());
            }
        }
        else
        {
            ForceWalkingState();
        }

        if (ZombieSound != null && ZombieSound.clip != null && !ZombieSound.isPlaying)
        {
            ZombieSound.Play();
        }
    }

    public void Walkon()
    {
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = false;
            if (awareofPlayer && Player != null)
                agent.destination = Player.transform.position;
            else if (target != null && target.Length > 0)
                agent.destination = target[currentTarget].transform.position;
        }
    }

    public void Walkoff()
    {
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
        }
    }
}
