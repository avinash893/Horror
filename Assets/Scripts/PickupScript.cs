using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PickupScript : MonoBehaviour
{
    private RaycastHit hit;
    public LayerMask excludeLayers;

    public GameObject pickupPanel;
    public float pickupDisplayDistance = 6f;

    public Image mainImage;
    public Sprite[] weaponSprite;
    public Text mainTitle;
    public string[] WeaponTitle;

    public Sprite[] itemSprite;
    public string[] itemTitle;

    public Sprite[] ammoSprite;
    public string[] ammoTitle;

    private int objID = 0;
    private AudioSource audioPlayer;

    public GameObject doorMessageObj;
    public Text doorMessage;
    public AudioClip[] pickupSounds;

    [Header("Optional TextMeshPro Fields")]
    public TextMeshProUGUI mainTitleTmp;
    public TextMeshProUGUI actionTmp;
    public TextMeshProUGUI doorMessageTmp;

    private RaycastHit gunHit;
    private RaycastHit shotHits;
    private bool showingHoverPrompt = false;

    void Start()
    {
        if (pickupPanel != null) pickupPanel.SetActive(false);
        audioPlayer = GetComponent<AudioSource>();
        if (doorMessageObj != null) doorMessageObj.SetActive(false);
    }

    void Update()
    {
        if (SaveScript.isMenuActive || SaveScript.inventoryOpen) return;

        // Always allow exiting active hiding locker cleanly with [E]
        if (SaveScript.isHidden && HideSpotInteractable.ActiveLocker != null)
        {
            if (pickupPanel != null && pickupPanel.activeSelf) pickupPanel.SetActive(false);
            ShowDoorHint("[E] Exit Hiding Locker");
            if (Input.GetKeyDown(KeyCode.E))
            {
                HideSpotInteractable.ActiveLocker.ToggleHide(transform.root);
            }
            return;
        }

        bool hitSomething = false;

        if (SphereCastNonPlayer(transform.position, 0.25f, transform.forward, pickupDisplayDistance, ~excludeLayers, out hit))
        {
            if (Vector3.Distance(transform.position, hit.transform.position) <= pickupDisplayDistance)
            {
                GameObject target = hit.transform.gameObject;

                if (target.CompareTag("weapon") && target.GetComponent<WeaponType>() != null)
                {
                    hitSomething = true;
                    objID = (int)target.GetComponent<WeaponType>().chooseWeapon;
                    string titleStr = (WeaponTitle != null && objID < WeaponTitle.Length) ? WeaponTitle[objID] : "Weapon";

                    if (doorMessageObj != null && doorMessageObj.activeSelf) doorMessageObj.SetActive(false);
                    if (pickupPanel != null && !pickupPanel.activeSelf) pickupPanel.SetActive(true);
                    if (mainImage != null && weaponSprite != null && objID < weaponSprite.Length) mainImage.sprite = weaponSprite[objID];
                    if (mainTitle != null) mainTitle.text = titleStr;
                    if (mainTitleTmp != null) mainTitleTmp.text = titleStr;
                    if (actionTmp != null) actionTmp.text = "[E] PICK UP";

                    if (Input.GetKeyDown(KeyCode.E))
                    {
                        SaveScript.weaponAmount[objID]++;
                        SaveScript.weaponsPickedUp[objID] = true;
                        SaveScript.change = true;
                        PlayPickupSound(3);
                        Destroy(target, 0.12f);
                    }
                }
                else if (target.CompareTag("item") && target.GetComponent<ItemsType>() != null)
                {
                    hitSomething = true;
                    objID = (int)target.GetComponent<ItemsType>().chooseItem;
                    string titleStr = (itemTitle != null && objID < itemTitle.Length) ? itemTitle[objID] : "Item";

                    if (doorMessageObj != null && doorMessageObj.activeSelf) doorMessageObj.SetActive(false);
                    if (pickupPanel != null && !pickupPanel.activeSelf) pickupPanel.SetActive(true);
                    if (mainImage != null && itemSprite != null && objID < itemSprite.Length) mainImage.sprite = itemSprite[objID];
                    if (mainTitle != null) mainTitle.text = titleStr;
                    if (mainTitleTmp != null) mainTitleTmp.text = titleStr;
                    if (actionTmp != null) actionTmp.text = "[E] PICK UP";

                    if (Input.GetKeyDown(KeyCode.E))
                    {
                        SaveScript.itemAmount[objID]++;
                        SaveScript.itemsPickedUp[objID] = true;
                        SaveScript.change = true;
                        PlayPickupSound(3);
                        Destroy(target, 0.12f);
                    }
                }
                else if (target.CompareTag("ammo") && target.GetComponent<AmmoType>() != null)
                {
                    hitSomething = true;
                    objID = (int)target.GetComponent<AmmoType>().chooseAmmo;
                    string titleStr = (ammoTitle != null && objID < ammoTitle.Length) ? ammoTitle[objID] : "Ammo";

                    if (doorMessageObj != null && doorMessageObj.activeSelf) doorMessageObj.SetActive(false);
                    if (pickupPanel != null && !pickupPanel.activeSelf) pickupPanel.SetActive(true);
                    if (mainImage != null && ammoSprite != null && objID < ammoSprite.Length) mainImage.sprite = ammoSprite[objID];
                    if (mainTitle != null) mainTitle.text = titleStr;
                    if (mainTitleTmp != null) mainTitleTmp.text = titleStr;
                    if (actionTmp != null) actionTmp.text = "[E] TAKE";

                    if (Input.GetKeyDown(KeyCode.E))
                    {
                        if (objID == 0) SaveScript.ammoAmount[0] += 12;
                        else if (objID == 1) SaveScript.ammoAmount[1] += 8;
                        SaveScript.change = true;
                        PlayPickupSound(3);
                        Destroy(target, 0.12f);
                    }
                }
                else if (target.CompareTag("door") && target.GetComponent<DoorType>() != null)
                {
                    hitSomething = true;
                    if (pickupPanel != null && pickupPanel.activeSelf) pickupPanel.SetActive(false);
                    SaveScript.doorObj = target;
                    DoorType dt = target.GetComponent<DoorType>();
                    objID = (int)dt.chooseDoor;

                    if (dt.locked)
                    {
                        ShowDoorHint("Locked — Requires " + dt.chooseDoor + " Key");
                    }
                    else
                    {
                        ShowDoorHint(dt.opened ? "[E] Close Door" : "[E] Open Door");
                    }

                    if (Input.GetKeyDown(KeyCode.E) && !dt.locked)
                    {
                        PlayPickupSound(objID);
                        Animator doorAnim = target.GetComponent<Animator>();
                        if (!dt.opened)
                        {
                            dt.opened = true;
                            if (doorAnim != null) doorAnim.SetTrigger("Open");
                        }
                        else
                        {
                            dt.opened = false;
                            if (doorAnim != null) doorAnim.SetTrigger("Close");
                        }
                    }
                }
                else if (target.GetComponent<HideSpotInteractable>() != null || target.GetComponentInParent<HideSpotInteractable>() != null)
                {
                    hitSomething = true;
                    if (pickupPanel != null && pickupPanel.activeSelf) pickupPanel.SetActive(false);
                    var hsi = target.GetComponent<HideSpotInteractable>() ?? target.GetComponentInParent<HideSpotInteractable>();
                    ShowDoorHint(SaveScript.isHidden ? "[E] Exit Hiding Locker" : "[E] Hide Inside Locker");
                    if (Input.GetKeyDown(KeyCode.E))
                    {
                        hsi.ToggleHide(transform.root);
                    }
                }
                else if (target.GetComponent<DayBorderGate>() != null || target.GetComponentInParent<DayBorderGate>() != null)
                {
                    hitSomething = true;
                    if (pickupPanel != null && pickupPanel.activeSelf) pickupPanel.SetActive(false);
                    var dbg = target.GetComponent<DayBorderGate>() ?? target.GetComponentInParent<DayBorderGate>();
                    ShowDoorHint(dbg.GetInspectPrompt());
                }
            }
        }

        if (!hitSomething)
        {
            if (pickupPanel != null && pickupPanel.activeSelf) pickupPanel.SetActive(false);
            if (doorMessageObj != null && doorMessageObj.activeSelf) doorMessageObj.SetActive(false);
            SaveScript.doorObj = null;
        }

        // Firearms Raycast Damage (supports hitting ANY zombie body/head/limb collider)
        if (!SaveScript.inventoryOpen && Input.GetMouseButtonDown(0))
        {
            if (SaveScript.Weaponid == 4 && SaveScript.currAmmo[4] > 0)
            {
                if (SphereCastNonPlayer(transform.position, 0.14f, transform.forward, 250f, ~excludeLayers, out gunHit))
                {
                    ApplyBulletHit(gunHit, false);
                }
            }
            else if (SaveScript.Weaponid == 5 && SaveScript.currAmmo[5] > 0)
            {
                if (SphereCastNonPlayer(transform.position, 0.35f, transform.forward, 60f, ~excludeLayers, out shotHits))
                {
                    ApplyBulletHit(shotHits, true);
                }
            }
        }
    }

    bool SphereCastNonPlayer(Vector3 origin, float radius, Vector3 dir, float maxDist, int mask, out RaycastHit bestHit)
    {
        bestHit = default(RaycastHit);
        RaycastHit[] hits = Physics.SphereCastAll(origin, radius, dir, maxDist, mask, QueryTriggerInteraction.Collide);
        if (hits == null || hits.Length == 0) return false;
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        for (int i = 0; i < hits.Length; i++)
        {
            var h = hits[i];
            if (h.transform == null || h.transform.IsChildOf(transform.root)) continue;
            if (h.collider != null && h.collider.isTrigger && h.collider.gameObject.layer == 2) continue;
            bestHit = h;
            return true;
        }
        return false;
    }

    void ApplyBulletHit(RaycastHit rh, bool isShotgun)
    {
        if (rh.transform == null) return;

        var gd = rh.transform.GetComponent<GunDamage>() ?? rh.transform.GetComponentInParent<GunDamage>() ?? rh.transform.GetComponentInChildren<GunDamage>();
        if (gd != null)
        {
            if (isShotgun) gd.SendShotDamage(rh.point);
            else gd.SendGunDamage(rh.point);
            return;
        }

        var zd = rh.transform.GetComponent<ZombieDamages>() ?? rh.transform.GetComponentInParent<ZombieDamages>() ?? rh.transform.GetComponentInChildren<ZombieDamages>();
        if (zd != null)
        {
            if (isShotgun) zd.ShotDamage(rh.point);
            else zd.gunDamage(rh.point);
        }
    }

    void ShowDoorHint(string msg)
    {
        if (doorMessageObj != null) doorMessageObj.SetActive(true);
        if (doorMessage != null) doorMessage.text = msg;
        if (doorMessageTmp != null) doorMessageTmp.text = msg;
    }

    void PlayPickupSound(int idx)
    {
        if (audioPlayer != null && pickupSounds != null && pickupSounds.Length > 0)
        {
            int safeIdx = Mathf.Clamp(idx, 0, pickupSounds.Length - 1);
            if (pickupSounds[safeIdx] != null)
            {
                audioPlayer.PlayOneShot(pickupSounds[safeIdx]);
            }
        }
    }
}
