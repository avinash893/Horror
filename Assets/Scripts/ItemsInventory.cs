using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ItemsInventory : MonoBehaviour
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
    private int choosenItemNo;

    public Button[] ItemButtons;
    public RectTransform selectionFrame;
    public TextMeshProUGUI equippedBadgeTmp;
    public GameObject useButton;
    public GameObject combinePanel;
    public Text amtsText;

    private int updateHealth;
    private int updateStamina;
    private int updateInfection;

    private bool addhealth = false;
    private bool addStamina = false;
    private bool reduceInfection = false;

    public GameObject flashlightPannel, nightvisionPannel;
    private bool flRefill = false;
    private bool nvRefill = false;

    void Start()
    {
        if (iconOverview != null && iconOverview.Length > 0 && bigIcon != null)
            bigIcon.sprite = iconOverview[0];
        string initTitle = (titles != null && titles.Length > 0) ? titles[0] : "";
        string initDesc = (discriptions != null && discriptions.Length > 0) ? discriptions[0] : "";
        SetDetailsUI(initTitle, initDesc, "QTY: 1");

        audioPlayer = GetComponent<AudioSource>();
        if (useButton != null) useButton.SetActive(false);
        if (combinePanel != null) combinePanel.SetActive(false);
    }

    private void SetDetailsUI(string t, string d, string qty)
    {
        if (title != null) title.text = t;
        if (titleTmp != null) titleTmp.text = t;
        if (discription != null) discription.text = d;
        if (discriptionTmp != null) discriptionTmp.text = d;
        if (amtsText != null) amtsText.text = qty;
        if (amtTmp != null) amtTmp.text = qty;
    }

    private void OnEnable()
    {
        if (ItemButtons != null)
        {
            for (int i = 0; i < ItemButtons.Length; i++)
            {
                if (ItemButtons[i] == null) continue;
                bool owned = i < SaveScript.itemsPickedUp.Length && SaveScript.itemsPickedUp[i];
                ItemButtons[i].image.color = owned ? Color.white : new Color(1, 1, 1, 0.08f);
                ItemButtons[i].image.raycastTarget = owned;
            }
        }

        if (choosenItemNo < 0 || choosenItemNo >= SaveScript.itemAmount.Length || SaveScript.itemAmount[choosenItemNo] <= 0)
        {
            ChooseItem(0);
        }
        else
        {
            ChooseItem(choosenItemNo);
        }
    }

    public void fillFlBattery()
    {
        flRefill = true;
    }

    public void fillNvBattery()
    {
        nvRefill = true;
    }

    public void ChooseItem(int ItemNo)
    {
        if (ItemNo < 0 || ItemNo >= SaveScript.itemAmount.Length) return;

        if (iconOverview != null && ItemNo < iconOverview.Length && bigIcon != null)
            bigIcon.sprite = iconOverview[ItemNo];

        string t = (titles != null && ItemNo < titles.Length) ? titles[ItemNo] : "";
        string d = (discriptions != null && ItemNo < discriptions.Length) ? discriptions[ItemNo] : "";

        if (audioPlayer != null && click != null)
        {
            audioPlayer.clip = click;
            audioPlayer.Play();
        }

        choosenItemNo = ItemNo;
        SetDetailsUI(t, d, "QTY: " + SaveScript.itemAmount[ItemNo]);

        if (selectionFrame != null && ItemButtons != null && ItemNo < ItemButtons.Length && ItemButtons[ItemNo] != null)
        {
            RectTransform btnRect = ItemButtons[ItemNo].GetComponent<RectTransform>();
            if (btnRect != null)
            {
                selectionFrame.gameObject.SetActive(true);
                selectionFrame.anchoredPosition = btnRect.anchoredPosition;
            }
        }
        UpdateEquippedBadge();

        if (ItemNo < 2)
        {
            if (useButton != null) useButton.SetActive(false);
            if (combinePanel != null) combinePanel.SetActive(false);
        }
        else
        {
            if (useButton != null) useButton.SetActive(SaveScript.itemAmount[ItemNo] > 0);
        }

        if (ItemNo != 8) flRefill = false;
        if (ItemNo != 9) nvRefill = false;
    }

    public void AssignItem()
    {
        SaveScript.Itemid = choosenItemNo;
        if (audioPlayer != null && select != null)
        {
            audioPlayer.clip = select;
            audioPlayer.Play();
        }

        // Keys remain in inventory
        if (choosenItemNo != 10 && choosenItemNo != 11)
        {
            if (SaveScript.itemAmount[choosenItemNo] > 0)
            {
                SaveScript.itemAmount[choosenItemNo]--;
            }
            ChooseItem(choosenItemNo);

            if (SaveScript.itemAmount[choosenItemNo] == 0)
            {
                SaveScript.itemsPickedUp[choosenItemNo] = false;
                if (useButton != null) useButton.SetActive(false);
            }
        }

        if (addhealth)
        {
            addhealth = false;
            SaveScript.health = Mathf.Clamp(SaveScript.health + updateHealth, 0, 100);
        }

        if (addStamina)
        {
            addStamina = false;
            FirstPersonController.FpsStamina = Mathf.Clamp(FirstPersonController.FpsStamina + updateStamina, 0f, 100f);
            SaveScript.stamina = FirstPersonController.FpsStamina;
        }

        if (reduceInfection)
        {
            reduceInfection = false;
            SaveScript.infection = Mathf.Clamp(SaveScript.infection - updateInfection, 0f, 100f);
        }

        if (flRefill && flashlightPannel != null)
        {
            flRefill = false;
            var fl = flashlightPannel.GetComponent<FlScript>();
            if (fl != null) fl.batteryPower = 1.0f;
        }
        else if (nvRefill && nightvisionPannel != null)
        {
            nvRefill = false;
            var nv = nightvisionPannel.GetComponent<NightVision>();
            if (nv != null) nv.batteryPower = 1.0f;
        }

        if (choosenItemNo == 10) UnlockDoor(1);
        else if (choosenItemNo == 11) UnlockDoor(2);

        UpdateEquippedBadge();
    }

    private void UpdateEquippedBadge()
    {
        if (equippedBadgeTmp != null)
        {
            equippedBadgeTmp.text = (SaveScript.Itemid == choosenItemNo && SaveScript.itemAmount[choosenItemNo] > 0) ? "EQUIPPED" : "";
        }
    }

    public void AddStamina(int staminaUpdate)
    {
        updateStamina = staminaUpdate;
        addStamina = true;
    }

    public void AddHealth(int healthUpdate)
    {
        updateHealth = healthUpdate;
        addhealth = true;
    }

    public void ReduceIfection(int infectionUpdate)
    {
        updateInfection = infectionUpdate;
        reduceInfection = true;
    }

    private void UnlockDoor(int doorType)
    {
        if (SaveScript.doorObj != null)
        {
            DoorType doorComponent = SaveScript.doorObj.GetComponent<DoorType>();
            if (doorComponent != null && (int)doorComponent.chooseDoor == doorType && doorComponent.locked)
            {
                doorComponent.locked = false;
                Debug.Log("Door unlocked!");
            }
        }
    }
}
