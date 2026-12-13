using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ZombieDamages : MonoBehaviour
{
    private bool damaging = true;
    private int zombieHeath = 100;
    private int maxHealth = 100;
    private int scoreValue = 100;
    private Zombie.ZombieVariant myVariant = Zombie.ZombieVariant.Walker;

    private Animator zombieAnim;
    private Collider zombieCollider;
    private AudioSource damageZombie;

    public GameObject bloodSplat;
    public string[] weaponTag;
    public int[] damageAmt;
    public AudioClip[] damageSounds;

    private bool death = false;
    private bool flameDeath = false;
    private float lastMeleeHitTime = -10f;

    void Start()
    {
        zombieAnim = GetComponentInParent<Animator>();
        damageZombie = GetComponent<AudioSource>();
        zombieCollider = GetComponent<Collider>();
    }

    public void SetMaxHealth(int hp, int scorePts, Zombie.ZombieVariant variant)
    {
        maxHealth = hp;
        zombieHeath = hp;
        scoreValue = scorePts;
        myVariant = variant;
    }

    void Update()
    {
        if (SaveScript.isMenuActive) return;

        if (Input.GetMouseButtonDown(0))
        {
            damaging = true;
        }

        if (zombieHeath <= 0 && !death)
        {
            TriggerDeath(false);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (death || weaponTag == null) return;

        for (int i = 0; i < weaponTag.Length; i++)
        {
            if (other.CompareTag(weaponTag[i]))
            {
                if (damaging)
                {
                    damaging = false;
                    int dmg = (damageAmt != null && i < damageAmt.Length) ? damageAmt[i] : 35;
                    zombieHeath -= dmg;

                    Vector3 pos = other.ClosestPoint(transform.position);
                    if (bloodSplat != null) Instantiate(bloodSplat, pos, other.transform.rotation);

                    if (damageZombie != null && damageSounds != null && i < damageSounds.Length && damageSounds[i] != null)
                    {
                        damageZombie.clip = damageSounds[i];
                        damageZombie.Play();
                    }

                    var zParent = GetComponentInParent<Zombie>();
                    if (zParent != null) zParent.isAngry = true;

                    if (zombieHeath > 0 && zombieAnim != null)
                    {
                        if (weaponTag[i] == "baseballbat")
                            zombieAnim.SetTrigger("React");
                        else if (weaponTag[i] == "axe")
                            zombieAnim.SetTrigger("AxeReact");
                        else
                            zombieAnim.SetTrigger("React");
                    }
                    else if (zombieHeath <= 0)
                    {
                        TriggerDeath(false);
                    }
                    if (WeaponUiManager.Instance != null) WeaponUiManager.Instance.FlashHitMarker();
                }
            }
        }
    }

    public void MeleeDamage(int dmg, Vector3 hitPoint, string weaponKind)
    {
        if (death || Time.time - lastMeleeHitTime < 0.32f) return;
        lastMeleeHitTime = Time.time;

        zombieHeath -= dmg;
        if (bloodSplat != null) Instantiate(bloodSplat, hitPoint, transform.rotation);

        if (damageZombie != null && damageSounds != null && damageSounds.Length > 0 && damageSounds[0] != null)
        {
            damageZombie.PlayOneShot(damageSounds[0], 0.85f);
        }

        var zParent = GetComponentInParent<Zombie>();
        if (zParent != null) zParent.isAngry = true;

        if (WeaponUiManager.Instance != null) WeaponUiManager.Instance.FlashHitMarker();

        if (zombieHeath <= 0)
        {
            TriggerDeath(false);
        }
        else if (zombieAnim != null)
        {
            if (weaponKind == "axe") zombieAnim.SetTrigger("AxeReact");
            else zombieAnim.SetTrigger("React");
        }
    }

    public void gunDamage(Vector3 hitPoint)
    {
        if (death) return;
        zombieHeath -= 50;

        if (bloodSplat != null) Instantiate(bloodSplat, hitPoint, transform.rotation);

        var zParent = GetComponentInParent<Zombie>();
        if (zParent != null) zParent.isAngry = true;
        if (WeaponUiManager.Instance != null) WeaponUiManager.Instance.FlashHitMarker();

        if (zombieHeath <= 0)
        {
            TriggerDeath(false);
        }
        else if (zombieAnim != null)
        {
            zombieAnim.SetTrigger("React");
        }
    }

    public void ShotDamage(Vector3 hitPoint)
    {
        if (death) return;
        zombieHeath -= 110;

        if (bloodSplat != null) Instantiate(bloodSplat, hitPoint, transform.rotation);
        if (WeaponUiManager.Instance != null) WeaponUiManager.Instance.FlashHitMarker();

        if (zombieHeath <= 0)
        {
            TriggerDeath(false);
        }
        else if (zombieAnim != null)
        {
            zombieAnim.SetTrigger("React");
        }
    }

    public void FlameDeath()
    {
        if (flameDeath || death) return;
        flameDeath = true;
        StartCoroutine(ZombieFireWalk());
    }

    IEnumerator ZombieFireWalk()
    {
        var gd = GetComponent<GunDamage>();
        if (gd != null && gd.flamesObj != null)
        {
            gd.flamesObj.SetActive(true);
        }

        yield return new WaitForSeconds(0.5f);
        if (!death)
        {
            if (zombieAnim != null) zombieAnim.SetTrigger("FireDie");
            yield return new WaitForSeconds(2.5f);
            TriggerDeath(true);
        }
    }

    private void TriggerDeath(bool fromFire)
    {
        if (death) return;
        death = true;

        if (zombieCollider != null) zombieCollider.enabled = false;

        if (zombieAnim != null)
        {
            if (!fromFire) zombieAnim.SetTrigger("Dead");
            zombieAnim.SetBool("IsDead", true);
        }

        // Trigger bomber detonation if killed by melee/fire while not yet detonated
        var bomber = GetComponentInParent<SucideBomber>();
        if (bomber != null)
        {
            bomber.Detonate(true);
        }

        SaveScript.zombiesKilled++;
        if (myVariant == Zombie.ZombieVariant.FastRunner) SaveScript.runnersKilled++;
        if (myVariant == Zombie.ZombieVariant.BlastZombie) SaveScript.blastZombiesKilled++;
        SaveScript.zombiesInGameAmt = Mathf.Max(0, SaveScript.zombiesInGameAmt - 1);
        SaveScript.AddScore(scoreValue, myVariant + " Eliminated");
    }
}
