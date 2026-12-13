using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WeaponInventory : MonoBehaviour
{
    public Sprite[] iconOverview;
    public Image bigIcon;
    public string[] titles;
    public Text title;
    public string[] discriptions;
    public Text discription;
    public TextMeshProUGUI titleTmp;
    public TextMeshProUGUI discriptionTmp;
    public TextMeshProUGUI amtTmp;
    private AudioSource audioPlayer;
    public AudioClip click, select;
    private int choosenWeaponNo;

    public Button[] weaponButtons;
    public RectTransform selectionFrame;
    public TextMeshProUGUI equippedBadgeTmp;
    public GameObject useButtons, combineButton;
    public GameObject CombinePanel, CombineUsebutton;
    public Image[] combineItems;
    public Text amtText;
    public GameObject sprayPannel;

    void Start()
    {
        if (iconOverview != null && iconOverview.Length > 0 && bigIcon != null)
            bigIcon.sprite = iconOverview[0];
        string initTitle = (titles != null && titles.Length > 0) ? titles[0] : "";
        string initDesc = (discriptions != null && discriptions.Length > 0) ? discriptions[0] : "";
        SetDetailsUI(initTitle, initDesc, "QTY: 1");

        audioPlayer = GetComponent<AudioSource>();
        if (CombinePanel != null) CombinePanel.SetActive(false);
        if (combineButton != null) combineButton.SetActive(false);
    }

    private void SetDetailsUI(string t, string d, string qty)
    {
        if (title != null) title.text = t;
        if (titleTmp != null) titleTmp.text = t;
        if (discription != null) discription.text = d;
        if (discriptionTmp != null) discriptionTmp.text = d;
        if (amtText != null) amtText.text = qty;
        if (amtTmp != null) amtTmp.text = qty;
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

        string t = (titles != null && weaponNumber < titles.Length) ? titles[weaponNumber] : "";
        string d = (discriptions != null && weaponNumber < discriptions.Length) ? discriptions[weaponNumber] : "";

        if (audioPlayer != null && click != null)
        {
            audioPlayer.clip = click;
            audioPlayer.Play();
        }

        choosenWeaponNo = weaponNumber;
        SetDetailsUI(t, d, "QTY: " + SaveScript.weaponAmount[weaponNumber]);

        if (selectionFrame != null && weaponButtons != null && weaponNumber < weaponButtons.Length && weaponButtons[weaponNumber] != null)
        {
            RectTransform btnRect = weaponButtons[weaponNumber].GetComponent<RectTransform>();
            if (btnRect != null)
            {
                selectionFrame.gameObject.SetActive(true);
                selectionFrame.anchoredPosition = btnRect.anchoredPosition;
            }
        }
        UpdateEquippedBadge();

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
        UpdateEquippedBadge();
    }

    public void AssignWeapon()
    {
        SaveScript.Weaponid = choosenWeaponNo;
        if (audioPlayer != null && select != null)
        {
            audioPlayer.clip = select;
            audioPlayer.Play();
        }
        UpdateEquippedBadge();
    }

    private void UpdateEquippedBadge()
    {
        if (equippedBadgeTmp != null)
        {
            equippedBadgeTmp.text = (SaveScript.Weaponid == choosenWeaponNo) ? "EQUIPPED" : "";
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
