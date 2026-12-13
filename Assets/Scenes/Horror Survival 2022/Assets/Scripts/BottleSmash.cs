using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BottleSmash : MonoBehaviour
{
    private AudioSource audioplayer;
    private bool hasImpacted = false;
    private Rigidbody rb;
    public GameObject bottleParent;

    public bool flames = false;
    public GameObject explosion;
    public float destroyTime = 3f;
    public float fireRadius = 6.5f;

    void Start()
    {
        audioplayer = GetComponent<AudioSource>();
        rb = GetComponent<Rigidbody>();
        if (bottleParent != null) Destroy(bottleParent, 20f);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (hasImpacted) return;
        if (collision.gameObject.CompareTag("Player")) return;

        hasImpacted = true;

        if (audioplayer != null && audioplayer.clip != null) audioplayer.Play();
        if (rb != null) rb.isKinematic = true;

        SaveScript.bottlePos = transform.position;

        if (flames)
        {
            if (explosion != null)
            {
                Instantiate(explosion, transform.position, Quaternion.identity);
            }
            IgniteNearbyTargets(transform.position);
        }

        if (bottleParent != null)
        {
            Destroy(bottleParent, destroyTime);
        }
        else
        {
            Destroy(gameObject, destroyTime);
        }
    }

    void IgniteNearbyTargets(Vector3 center)
    {
        // 1. Burn all zombies inside radius
        Collider[] hits = Physics.OverlapSphere(center, fireRadius);
        foreach (var hit in hits)
        {
            var zd = hit.GetComponentInParent<ZombieDamages>();
            if (zd != null) zd.FlameDeath();

            var gd = hit.GetComponent<GunDamage>();
            if (gd != null)
            {
                if (gd.flamesObj != null) gd.flamesObj.SetActive(true);
            }
        }

        // 2. Check all ZombieChainBlockade objectives cleanly by distance
        var blockades = FindObjectsOfType<ZombieChainBlockade>();
        foreach (var blk in blockades)
        {
            if (blk != null && Vector3.Distance(center, blk.transform.position) <= fireRadius + 3f)
            {
                blk.OnMolotovHit(center);
            }
        }

        // 3. Check all BurnableObjective targets (e.g. Factory House)
        var burnables = FindObjectsOfType<BurnableObjective>();
        foreach (var b in burnables)
        {
            if (b != null && Vector3.Distance(center, b.transform.position) <= fireRadius + 4f)
            {
                b.OnMolotovHit(center);
            }
        }
    }
}
