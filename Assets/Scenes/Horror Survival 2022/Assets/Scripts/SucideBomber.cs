using System.Collections;
using UnityEngine;

public class SucideBomber : MonoBehaviour
{
    public float attackDistance = 2.6f;
    public float explosionRadius = 5.5f;
    public ParticleSystem blow;
    public AudioSource blowSound;
    public AudioClip blowClip;

    private GameObject Player;
    private bool hasDetonated = false;
    private float pulsePhase = 0f;
    private Light warningLight;

    void Start()
    {
        blowSound = GetComponent<AudioSource>();
        if (blowSound == null) blowSound = gameObject.AddComponent<AudioSource>();

        Player = GameObject.Find("FPSController");
        warningLight = GetComponentInChildren<Light>();

        if (blow == null)
        {
            var res = Resources.Load<GameObject>("AAA_ExplosionFX");
            if (res != null) blow = res.GetComponent<ParticleSystem>();
            if (blow == null)
            {
                var go = Resources.FindObjectsOfTypeAll<ParticleSystem>();
                foreach (var ps in go)
                {
                    if (ps.gameObject.name.Contains("AAA_Explosion") || ps.gameObject.name.Contains("BigExplosion"))
                    {
                        blow = ps;
                        break;
                    }
                }
            }
        }
    }

    void Update()
    {
        if (hasDetonated || Player == null) return;

        float distanceToPlayer = Vector3.Distance(transform.position, Player.transform.position);

        // Visual pulsing warning as bomber nears player
        if (warningLight != null)
        {
            float rate = distanceToPlayer < 8f ? 10f : 3f;
            pulsePhase += Time.deltaTime * rate;
            warningLight.intensity = 1.5f + Mathf.Abs(Mathf.Sin(pulsePhase)) * 3.5f;
        }

        if (distanceToPlayer <= attackDistance)
        {
            Detonate(false);
        }
    }

    public void Detonate(bool killedFromRange)
    {
        if (hasDetonated) return;
        hasDetonated = true;

        // Spawn explosion VFX
        if (blow != null)
        {
            Instantiate(blow, transform.position + Vector3.up * 0.8f, Quaternion.identity);
        }

        if (blowSound != null && blowClip != null)
        {
            blowSound.clip = blowClip;
            blowSound.Play();
        }

        // AoE Damage to player with distance falloff
        if (Player != null)
        {
            float dist = Vector3.Distance(transform.position, Player.transform.position);
            if (dist <= explosionRadius)
            {
                float falloff = 1f - Mathf.Clamp01(dist / explosionRadius);
                int hpDmg = Mathf.RoundToInt((killedFromRange ? 18f : 36f) * Mathf.Max(0.35f, falloff));
                float infAdd = (killedFromRange ? 8f : 18f) * Mathf.Max(0.35f, falloff);
                SaveScript.health = Mathf.Max(0, SaveScript.health - hpDmg);
                SaveScript.infection = Mathf.Min(100f, SaveScript.infection + infAdd);
            }
        }

        // Chain-kill nearby zombies
        Collider[] cols = Physics.OverlapSphere(transform.position, explosionRadius * 0.85f);
        foreach (var c in cols)
        {
            if (c.transform.IsChildOf(transform)) continue;
            var zd = c.GetComponentInParent<ZombieDamages>();
            if (zd != null) zd.FlameDeath();
        }

        if (SaveScript.zommbieChasing.Contains(gameObject))
        {
            SaveScript.zommbieChasing.Remove(gameObject);
        }

        foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;

        float delay = (blowClip != null) ? blowClip.length : 1.5f;
        Destroy(gameObject, delay);
    }
}
