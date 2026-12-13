using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WeaponManager : MonoBehaviour
{
    public enum weaponSelect
    {
        knife,
        cleaver,
        bat,
        Axe,
        pistol,
        shotgun,
        sprayCan,
        bottle,
        bottleWithCloth
    }

    public weaponSelect choosenWeapon;
    public GameObject[] weapons;
    private Animator anim;
    private AudioSource audioPlayer;
    public AudioClip[] weaponSounds;
    private int currentWeaponId = -1;

    [Header("Spray Settings")]
    private bool spraySoundOn = false;
    public GameObject sprayPanel;
    private bool sprayEmpty = false;
    private bool stopSpray = false;

    public static bool bottleThrow = false;
    public static bool molotovBottleThrow = false;

    public AudioClip[] reloadsounds;

    private Light muzzleLight;
    private Coroutine muzzleRoutine;

    void Start()
    {
        SaveScript.Weaponid = (int)choosenWeapon;
        if (SaveScript.Weaponid < 0 || SaveScript.Weaponid >= weapons.Length)
        {
            SaveScript.Weaponid = (int)weaponSelect.knife;
        }
        anim = GetComponent<Animator>();
        audioPlayer = GetComponent<AudioSource>();
        ChangeWeapons();

        var mlGo = new GameObject("MuzzleFlashLight");
        mlGo.transform.SetParent(transform, false);
        mlGo.transform.localPosition = new Vector3(0.2f, -0.05f, 0.7f);
        muzzleLight = mlGo.AddComponent<Light>();
        muzzleLight.type = LightType.Point;
        muzzleLight.color = new Color(1f, 0.78f, 0.42f);
        muzzleLight.range = 10f;
        muzzleLight.intensity = 4.5f;
        muzzleLight.enabled = false;
    }

    public static bool CanCraftMolotov()
    {
        return SaveScript.weaponAmount[7] > 0 && SaveScript.itemAmount[3] > 0 && SaveScript.itemAmount[2] > 0;
    }

    void Update()
    {
        if (SaveScript.isMenuActive) return;

        if (SaveScript.Weaponid != currentWeaponId)
        {
            ChangeWeapons();
        }

        if (SaveScript.inventoryOpen || (MissionManager.Instance != null && MissionManager.Instance.isOverlayOpen))
        {
            if (anim != null)
            {
                anim.ResetTrigger("Attack");
                anim.ResetTrigger("release");
            }
            return;
        }

        // Quick-switch weapons via number keys 1..9
        HandleWeaponHotkeys();

        // Quick-craft & equip Molotov with [M] when Bottle + Rag + Lighter are in inventory
        if (Input.GetKeyDown(KeyCode.M))
        {
            if (CanCraftMolotov())
            {
                SaveScript.weaponsPickedUp[8] = true;
                SaveScript.Weaponid = (int)weaponSelect.bottleWithCloth;
                if (ScoreManager.Instance != null)
                    ScoreManager.Instance.OnScoreAdded(0, "MOLOTOV EQUIPPED — RIGHT CLICK TO AIM, LEFT CLICK TO THROW");
                if (audioPlayer != null && reloadsounds != null && reloadsounds.Length > 0 && reloadsounds[0] != null)
                    audioPlayer.PlayOneShot(reloadsounds[0], 0.7f);
            }
            else if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.OnScoreAdded(0, "NEED BOTTLE + RAG + LIGHTER");
            }
        }

        if (Input.GetMouseButtonDown(0))
        {
            bool canAttack = false;
            if (SaveScript.Weaponid < 4)
            {
                canAttack = SaveScript.stamina > 10;
            }
            else if (SaveScript.Weaponid == 4 || SaveScript.Weaponid == 5)
            {
                canAttack = SaveScript.currAmmo[SaveScript.Weaponid] > 0;
            }
            else if (SaveScript.Weaponid == 7)
            {
                canAttack = SaveScript.weaponAmount[7] > 0;
            }
            else if (SaveScript.Weaponid == 8)
            {
                canAttack = CanCraftMolotov() || SaveScript.weaponAmount[8] > 0;
            }

            if (canAttack)
            {
                if (anim != null) anim.SetTrigger("Attack");
                if (audioPlayer != null && weaponSounds != null && SaveScript.Weaponid < weaponSounds.Length && weaponSounds[SaveScript.Weaponid] != null)
                {
                    audioPlayer.clip = weaponSounds[SaveScript.Weaponid];
                    audioPlayer.Play();
                }

                if (SaveScript.Weaponid == 4 || SaveScript.Weaponid == 5)
                {
                    SaveScript.gunUsed = true;
                    SaveScript.currAmmo[SaveScript.Weaponid]--;
                    TriggerMuzzleFlash();
                    StartCoroutine(ClearGunUsedFlag());
                }
                else if (SaveScript.Weaponid < 4)
                {
                    StartCoroutine(PerformMeleeStrike(SaveScript.Weaponid));
                }
                else if (SaveScript.Weaponid == 7)
                {
                    StartCoroutine(FallbackBottleThrow(false));
                }
                else if (SaveScript.Weaponid == 8)
                {
                    StartCoroutine(FallbackBottleThrow(true));
                }
            }
            else
            {
                if (SaveScript.Weaponid == 4 || SaveScript.Weaponid == 5)
                {
                    if (audioPlayer != null && weaponSounds != null && weaponSounds.Length > 8 && weaponSounds[8] != null)
                    {
                        audioPlayer.clip = weaponSounds[8];
                        audioPlayer.Play();
                    }
                }
            }
        }

        // Spray handling
        var sprayScript = sprayPanel != null ? sprayPanel.GetComponent<SprayScript>() : null;
        if (sprayScript != null)
        {
            if (Input.GetMouseButton(0) && sprayScript.sprayAmount > 0.0f)
            {
                sprayEmpty = false;
                stopSpray = false;
                if (SaveScript.Weaponid == (int)weaponSelect.sprayCan && !spraySoundOn)
                {
                    spraySoundOn = true;
                    if (anim != null) anim.SetTrigger("Attack");
                    StartCoroutine(startSpraySound());
                }
            }
            else if (Input.GetMouseButtonUp(0) || sprayScript.sprayAmount <= 0.0f)
            {
                if (SaveScript.Weaponid == (int)weaponSelect.sprayCan && !stopSpray)
                {
                    if (anim != null) anim.SetTrigger("release");
                    spraySoundOn = false;
                    if (audioPlayer != null)
                    {
                        audioPlayer.Stop();
                        audioPlayer.loop = false;
                    }
                    stopSpray = true;
                }
            }

            if (sprayScript.sprayAmount <= 0 && !sprayEmpty)
            {
                sprayEmpty = true;
                if (SaveScript.weaponAmount[6] > 0) SaveScript.weaponAmount[6]--;
                if (SaveScript.weaponAmount[6] <= 0) SaveScript.weaponsPickedUp[6] = false;
            }
        }

        // Reload Pistol (max 12) / Shotgun (max 6)
        if (SaveScript.Weaponid == 4 || SaveScript.Weaponid == 5)
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                int ammoIdx = SaveScript.Weaponid - 4;
                int maxMag = SaveScript.Weaponid == 4 ? 12 : 6;
                int curMag = SaveScript.currAmmo[SaveScript.Weaponid];

                if (curMag >= maxMag) return;

                if (ammoIdx >= 0 && ammoIdx < SaveScript.ammoAmount.Length && SaveScript.ammoAmount[ammoIdx] > 0)
                {
                    int needed = maxMag - curMag;
                    int load = Mathf.Min(needed, SaveScript.ammoAmount[ammoIdx]);
                    SaveScript.currAmmo[SaveScript.Weaponid] += load;
                    SaveScript.ammoAmount[ammoIdx] -= load;

                    if (anim != null) anim.SetTrigger("Reload");
                    if (audioPlayer != null && reloadsounds != null && ammoIdx < reloadsounds.Length && reloadsounds[ammoIdx] != null)
                    {
                        audioPlayer.clip = reloadsounds[ammoIdx];
                        audioPlayer.Play();
                    }
                    if (ScoreManager.Instance != null) ScoreManager.Instance.ShowToast("RELOADED");
                }
                else if (ScoreManager.Instance != null)
                {
                    ScoreManager.Instance.ShowToast("OUT OF RESERVE AMMO");
                }
            }
        }
    }

    IEnumerator PerformMeleeStrike(int wid)
    {
        yield return new WaitForSeconds(0.14f);
        Camera cam = Camera.main;
        if (cam == null) yield break;

        RaycastHit[] hits = Physics.SphereCastAll(cam.transform.position, 0.45f, cam.transform.forward, 2.65f);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        for (int i = 0; i < hits.Length; i++)
        {
            var hit = hits[i];
            if (hit.transform == null || hit.transform.CompareTag("Player")) continue;
            var zd = hit.transform.GetComponent<ZombieDamages>()
                ?? hit.transform.GetComponentInParent<ZombieDamages>()
                ?? hit.transform.GetComponentInChildren<ZombieDamages>();
            if (zd != null)
            {
                int dmg = wid == 0 ? 40 : (wid == 1 ? 58 : (wid == 2 ? 68 : 95));
                string kind = wid == 2 ? "baseballbat" : (wid == 3 ? "axe" : "knife");
                zd.MeleeDamage(dmg, hit.point, kind);
                break;
            }
        }
    }

    void HandleWeaponHotkeys()
    {
        for (int i = 0; i < 9; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i))
            {
                if (i == 8 && CanCraftMolotov())
                {
                    SaveScript.Weaponid = 8;
                    return;
                }
                if (i < SaveScript.weaponsPickedUp.Length && SaveScript.weaponsPickedUp[i])
                {
                    SaveScript.Weaponid = i;
                    return;
                }
            }
        }
    }

    void TriggerMuzzleFlash()
    {
        if (muzzleLight == null) return;
        if (muzzleRoutine != null) StopCoroutine(muzzleRoutine);
        muzzleRoutine = StartCoroutine(FlashMuzzle());
    }

    IEnumerator FlashMuzzle()
    {
        muzzleLight.enabled = true;
        yield return new WaitForSeconds(0.06f);
        muzzleLight.enabled = false;
    }

    IEnumerator ClearGunUsedFlag()
    {
        yield return new WaitForSeconds(4f);
        SaveScript.gunUsed = false;
    }

    IEnumerator FallbackBottleThrow(bool isMolotov)
    {
        yield return new WaitForSeconds(0.32f);
        // Ensure throw fires even if animation clip lacks event on this controller state
        if (isMolotov)
        {
            if (!molotovBottleThrow && SaveScript.Weaponid == 8) molotovBottleThrow = true;
        }
        else
        {
            if (!bottleThrow && SaveScript.Weaponid == 7) bottleThrow = true;
        }
    }

    private void ChangeWeapons()
    {
        if (weapons == null || weapons.Length == 0) return;

        foreach (GameObject weapon in weapons)
        {
            if (weapon != null) weapon.SetActive(false);
        }

        int id = Mathf.Clamp(SaveScript.Weaponid, 0, weapons.Length - 1);
        if (weapons[id] != null) weapons[id].SetActive(true);

        choosenWeapon = (weaponSelect)id;
        if (anim != null)
        {
            anim.SetInteger("weaponId", id);
            anim.SetBool("weaponChange", true);
            anim.ResetTrigger("Attack");
            anim.ResetTrigger("release");
        }
        currentWeaponId = id;

        MoveWeapon();
        StartCoroutine(WeaponReset());
    }

    private void MoveWeapon()
    {
        Transform weaponTransform = weapons[SaveScript.Weaponid] != null ? weapons[SaveScript.Weaponid].transform : null;
        if (weaponTransform == null) return;

        switch (choosenWeapon)
        {
            case weaponSelect.pistol:
                weaponTransform.localPosition = new Vector3(0.0564f, 0.0102f, -0.1063f);
                break;
            case weaponSelect.Axe:
                weaponTransform.localPosition = new Vector3(0.082f, 0.098f, -0.114f);
                break;
            case weaponSelect.sprayCan:
                weaponTransform.localPosition = new Vector3(0.011f, -0.026f, -0.077f);
                break;
            case weaponSelect.bottle:
            case weaponSelect.bottleWithCloth:
                weaponTransform.localPosition = new Vector3(-0.047f, -0.139f, -0.059f);
                break;
            default:
                break;
        }
    }

    public void BottleThrow()
    {
        bottleThrow = true;
    }

    public void MolotovBottleThrow()
    {
        molotovBottleThrow = true;
    }

    public void loadAnotherBottle()
    {
        if (SaveScript.Weaponid == 7) ChangeWeapons();
    }

    public void loadAnotherFireBottle()
    {
        if (SaveScript.Weaponid == 8) ChangeWeapons();
    }

    IEnumerator WeaponReset()
    {
        yield return new WaitForSeconds(0.8f);
        if (anim != null) anim.SetBool("weaponChange", false);
    }

    IEnumerator startSpraySound()
    {
        yield return new WaitForSeconds(0.3f);
        if (spraySoundOn && audioPlayer != null && weaponSounds != null && SaveScript.Weaponid < weaponSounds.Length)
        {
            audioPlayer.clip = weaponSounds[SaveScript.Weaponid];
            audioPlayer.Play();
            audioPlayer.loop = true;
        }
    }
}
