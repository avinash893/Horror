using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class WeaponInventory : MonoBehaviour
{
    public Sprite[] iconOverview;
    public Image bigIcon;
    public string[] titles;
    public Text title;
    public string[] discriptions;
    public Text discription;
    private AudioSource audioPlayer;
    public AudioClip click, select;
    private int choosenWeaponNo;

    public Button[] weaponButtons;
    public GameObject useButtons, combineButton;
    public GameObject CombinePanel, CombineUsebutton;
    public Image[] combineItems;
    public Text amtText;
    public GameObject sprayPannel;

    void Start()
    {
        if (iconOverview != null && iconOverview.Length > 0 && bigIcon != null)
            bigIcon.sprite = iconOverview[0];
        if (titles != null && titles.Length > 0 && title != null)
            title.text = titles[0];
        if (discriptions != null && discriptions.Length > 0 && discription != null)
            discription.text = discriptions[0];
        if (amtText != null)
            amtText.text = "QTY: 1";

        audioPlayer = GetComponent<AudioSource>();
        if (CombinePanel != null) CombinePanel.SetActive(false);
        if (combineButton != null) combineButton.SetActive(false);
    }

    private void OnEnable()
    {
        if (weaponButtons != null)
        {
            for (int i = 0; i < weaponButtons.Length; i++)
            {
                if (weaponButtons[i] == null) continue;
                bool unlocked = i < SaveScript.weaponsPickedUp.Length && SaveScript.weaponsPickedUp[i];
                weaponButtons[i].image.color = unlocked ? new Color(1, 1, 1, 1) : new Color(1, 1, 1, 0.08f);
                weaponButtons[i].image.raycastTarget = unlocked;
            }
        }

        if (choosenWeaponNo < 6)
        {
            if (CombinePanel != null) CombinePanel.SetActive(false);
            if (combineButton != null) combineButton.SetActive(false);
        }

        if (choosenWeaponNo < 0 || choosenWeaponNo >= SaveScript.weaponAmount.Length || SaveScript.weaponAmount[choosenWeaponNo] <= 0)
        {
            ChooseWeapon(0);
        }
        else
        {
            ChooseWeapon(choosenWeaponNo);
        }
    }

    private void UpdateCombineItems()
    {
        if (combineItems == null) return;
        if (combineItems.Length > 0 && combineItems[0] != null)
        {
            combineItems[0].color = SaveScript.itemsPickedUp[2] ? Color.white : new Color(1, 1, 1, 0.12f);
        }
        if (combineItems.Length > 1 && combineItems[1] != null)
        {
            combineItems[1].color = SaveScript.itemsPickedUp[3] ? Color.white : new Color(1, 1, 1, 0.12f);
        }
    }

    public void ChooseWeapon(int weaponNumber)
    {
        if (weaponNumber < 0 || weaponNumber >= SaveScript.weaponAmount.Length) return;

        if (iconOverview != null && weaponNumber < iconOverview.Length && bigIcon != null)
            bigIcon.sprite = iconOverview[weaponNumber];
        if (titles != null && weaponNumber < titles.Length && title != null)
            title.text = titles[weaponNumber];
        if (discriptions != null && weaponNumber < discriptions.Length && discription != null)
            discription.text = discriptions[weaponNumber];

        if (audioPlayer != null && click != null)
        {
            audioPlayer.clip = click;
            audioPlayer.Play();
        }

        choosenWeaponNo = weaponNumber;
        if (amtText != null)
        {
            amtText.text = "QTY: " + SaveScript.weaponAmount[weaponNumber];
        }

        bool canCombine = choosenWeaponNo >= 6 && SaveScript.weaponAmount[choosenWeaponNo] > 0;
        if (combineButton != null) combineButton.SetActive(canCombine);
        if (!canCombine && CombinePanel != null) CombinePanel.SetActive(false);

        UpdateCombineItems();
    }

    public void CombineAssignWeapon()
    {
        if (choosenWeaponNo == 6)
        {
            SaveScript.Weaponid = 6;
            if (sprayPannel != null)
            {
                var sp = sprayPannel.GetComponent<SprayScript>();
                if (sp != null && sp.sprayAmount <= 0.0f) sp.sprayAmount = 1.0f;
            }
        }
        else if (choosenWeaponNo == 7)
        {
            // Equip Molotov (weapon id 8) without mutating choosenWeaponNo
            SaveScript.Weaponid = 8;
        }

        if (audioPlayer != null && select != null)
        {
            audioPlayer.clip = select;
            audioPlayer.Play();
        }
    }

    public void AssignWeapon()
    {
        SaveScript.Weaponid = choosenWeaponNo;
        if (audioPlayer != null && select != null)
        {
            audioPlayer.clip = select;
            audioPlayer.Play();
        }
    }

    public void CombineAction()
    {
        if (CombinePanel != null) CombinePanel.SetActive(true);

        if (choosenWeaponNo == 7 && SaveScript.itemsPickedUp[2] && SaveScript.itemsPickedUp[3])
        {
            if (combineItems != null && combineItems.Length > 1 && combineItems[1] != null)
                combineItems[1].gameObject.SetActive(true);
            if (CombineUsebutton != null) CombineUsebutton.SetActive(true);
        }
        else if (choosenWeaponNo == 6 && SaveScript.itemsPickedUp[2])
        {
            if (combineItems != null && combineItems.Length > 1 && combineItems[1] != null)
                combineItems[1].gameObject.SetActive(false);
            if (CombineUsebutton != null) CombineUsebutton.SetActive(true);
        }
        else
        {
            if (CombineUsebutton != null) CombineUsebutton.SetActive(false);
        }
    }
}
