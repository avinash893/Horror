using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WeaponUiManager : MonoBehaviour
{
    public static WeaponUiManager Instance;

    public GameObject pistolPanel, shotGunPanel, sprayPanel;
    public Text pistolTotAmmo;
    public Text shotGunTotAmmo;
    public Text pistolCurAmmo;
    public Text shotGunCurAmmo;

    [Header("RE-Style Unified Weapon Readout")]
    public TextMeshProUGUI weaponNameHud;
    public TextMeshProUGUI weaponAmmoHud;

    private Graphic crosshairGraphic;
    private Coroutine hitMarkerCoroutine;

    private static readonly string[] WeaponNames = {
        "COMBAT KNIFE",
        "MEAT CLEAVER",
        "IRON BAT",
        "FIRE AXE",
        "TACTICAL PISTOL",
        "W-870 SHOTGUN",
        "FLAME SPRAY",
        "ALCOHOL BOTTLE",
        "MOLOTOV COCKTAIL"
    };

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        HideAllPanels();
        var sp = GameObject.Find("ScreenPointer");
        if (sp != null) crosshairGraphic = sp.GetComponent<Graphic>();
    }

    public void FlashHitMarker()
    {
        if (crosshairGraphic == null) return;
        if (hitMarkerCoroutine != null) StopCoroutine(hitMarkerCoroutine);
        hitMarkerCoroutine = StartCoroutine(HitMarkerRoutine());
    }

    IEnumerator HitMarkerRoutine()
    {
        crosshairGraphic.rectTransform.localScale = new Vector3(2.4f, 2.4f, 1f);
        crosshairGraphic.color = new Color(0.85f, 0.25f, 0.25f, 1f);
        yield return new WaitForSeconds(0.11f);
        crosshairGraphic.rectTransform.localScale = Vector3.one;
        crosshairGraphic.color = Color.white;
        hitMarkerCoroutine = null;
    }

    void HideAllPanels()
    {
        if (pistolPanel != null) pistolPanel.SetActive(false);
        if (shotGunPanel != null) shotGunPanel.SetActive(false);
        if (sprayPanel != null) sprayPanel.SetActive(false);
    }

    void Update()
    {
        if (SaveScript.inventoryOpen || SaveScript.isMenuActive)
        {
            HideAllPanels();
            return;
        }

        // Toggle legacy panels accurately when switching weapons
        if (pistolPanel != null) pistolPanel.SetActive(SaveScript.Weaponid == 4);
        if (shotGunPanel != null) shotGunPanel.SetActive(SaveScript.Weaponid == 5);
        if (sprayPanel != null) sprayPanel.SetActive(SaveScript.Weaponid == 6);

        if (pistolTotAmmo != null) pistolTotAmmo.text = SaveScript.ammoAmount[0].ToString();
        if (shotGunTotAmmo != null) shotGunTotAmmo.text = SaveScript.ammoAmount[1].ToString();
        if (pistolCurAmmo != null) pistolCurAmmo.text = SaveScript.currAmmo[4].ToString();
        if (shotGunCurAmmo != null) shotGunCurAmmo.text = SaveScript.currAmmo[5].ToString();

        // Update crisp RE-style unified HUD readout
        int wid = Mathf.Clamp(SaveScript.Weaponid, 0, WeaponNames.Length - 1);
        if (weaponNameHud != null)
        {
            weaponNameHud.text = WeaponNames[wid];
        }

        if (weaponAmmoHud != null)
        {
            if (wid == 4)
            {
                int loaded = SaveScript.currAmmo[4];
                int res = SaveScript.ammoAmount[0];
                string col = loaded <= 0 ? "#A63A3A" : "#ECEAE4";
                weaponAmmoHud.text = string.Format("<color={0}><size=24><b>{1}</b></size></color> <color=#6E6C67>/</color> <color=#9C9A94>{2}</color>", col, loaded, res);
            }
            else if (wid == 5)
            {
                int loaded = SaveScript.currAmmo[5];
                int res = SaveScript.ammoAmount[1];
                string col = loaded <= 0 ? "#A63A3A" : "#ECEAE4";
                weaponAmmoHud.text = string.Format("<color={0}><size=24><b>{1}</b></size></color> <color=#6E6C67>/</color> <color=#9C9A94>{2}</color>", col, loaded, res);
            }
            else if (wid == 7 || wid == 8)
            {
                int bottles = SaveScript.weaponAmount[7];
                int rags = SaveScript.itemAmount[3];
                bool craftReady = WeaponManager.CanCraftMolotov();
                string craftHint = craftReady ? "  <color=#D6D3CB>[M] MOLOTOV READY</color>" : "";
                weaponAmmoHud.text = string.Format("<size=16><color=#9C9A94>BOTTLES: <b>{0}</b>  \u00b7  RAGS: <b>{1}</b></color></size>{2}", bottles, rags, craftHint);
            }
            else
            {
                string craftHint = WeaponManager.CanCraftMolotov() ? "<color=#D6D3CB>[M] CRAFT MOLOTOV</color>" : "<color=#9C9A94>MELEE</color>";
                weaponAmmoHud.text = craftHint;
            }
        }
    }
}
