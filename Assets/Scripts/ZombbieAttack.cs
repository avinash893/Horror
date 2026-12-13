using System.Collections;
using UnityEngine;

public class ZombbieAttack : MonoBehaviour
{
    private bool canDamage = true;
    private float nextAllowedAttackTime = 0f;
    private Collider col;
    private Animator bloodEffect;
    public int damageAmount = 8;
    private AudioSource hitsound;

    void Start()
    {
        col = GetComponent<Collider>();
        var bs = GameObject.Find("BloodScreen");
        if (bs != null) bloodEffect = bs.GetComponent<Animator>();
        hitsound = GetComponent<AudioSource>();
    }

    void Update()
    {
        if (col != null && col.enabled == false)
        {
            canDamage = true;
        }
        else if (Time.time >= nextAllowedAttackTime)
        {
            canDamage = true;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        TryApplyDamage(other);
    }

    private void OnTriggerStay(Collider other)
    {
        TryApplyDamage(other);
    }

    private void TryApplyDamage(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (SaveScript.isMenuActive || SaveScript.isHidden) return;
        if (!canDamage || Time.time < nextAllowedAttackTime) return;

        canDamage = false;
        nextAllowedAttackTime = Time.time + 1.15f;

        if (SaveScript.health > 0)
        {
            SaveScript.health = Mathf.Max(0, SaveScript.health - damageAmount);
        }

        if (SaveScript.infection < 100f)
        {
            SaveScript.infection = Mathf.Min(100f, SaveScript.infection + damageAmount);
        }

        if (bloodEffect != null) bloodEffect.SetTrigger("Blood");
        if (hitsound != null && hitsound.clip != null) hitsound.Play();
    }
}
