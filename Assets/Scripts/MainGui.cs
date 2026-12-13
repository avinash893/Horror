using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MainGui : MonoBehaviour
{
    [Header("Bar Fills")]
    public Image healthBarFill;
    public Image staminaBarFill;
    public Image infectionBarFill;

    [Header("TextMeshPro Readouts")]
    public TextMeshProUGUI healthText;
    public TextMeshProUGUI staminaText;
    public TextMeshProUGUI infectionText;
    public TextMeshProUGUI conditionStatusText;
    public TextMeshProUGUI staminaStateBadge;
    public Graphic staminaTrackFrame;

    [Header("Legacy UI Text (Fallback)")]
    public Text healthAmt;
    public Text staminaAmt;
    public Text infectionAmt;

    [Header("Monochrome Survival Horror Palette")]
    public Color healthFineColor = new Color(0.88f, 0.87f, 0.84f, 0.94f);
    public Color healthCautionColor = new Color(0.68f, 0.65f, 0.58f, 0.92f);
    public Color healthDangerColor = new Color(0.62f, 0.20f, 0.20f, 0.96f);
    public Color staminaNormalColor = new Color(0.62f, 0.61f, 0.58f, 0.85f);
    public Color staminaLowColor = new Color(0.42f, 0.40f, 0.38f, 0.85f);
    public Color infectionCleanColor = new Color(0.55f, 0.54f, 0.51f, 0.45f);
    public Color infectionWarningColor = new Color(0.66f, 0.58f, 0.48f, 0.85f);
    public Color infectionSevereColor = new Color(0.62f, 0.20f, 0.20f, 0.95f);

    private static readonly Color BoneTextColor = new Color(0.925f, 0.918f, 0.894f, 1f);
    private static readonly Color DangerTextColor = new Color(0.72f, 0.25f, 0.25f, 1f);

    private float currentHealthFill = 1f;
    private float currentStaminaFill = 1f;
    private float currentInfectionFill = 0f;

    private int lastHealthInt = -1;
    private int lastStaminaInt = -1;
    private int lastInfectionInt = -1;
    private string lastStatusWord = null;
    private bool? lastExhausted = null;

    void Update()
    {
        float targetHealth = Mathf.Clamp01(SaveScript.health / 100f);
        float targetStamina = Mathf.Clamp01(SaveScript.stamina / 100f);
        float targetInfection = Mathf.Clamp01(SaveScript.infection / 100f);

        currentHealthFill = Mathf.Lerp(currentHealthFill, targetHealth, Time.deltaTime * 7f);
        currentStaminaFill = Mathf.Lerp(currentStaminaFill, targetStamina, Time.deltaTime * 12f);
        currentInfectionFill = Mathf.Lerp(currentInfectionFill, targetInfection, Time.deltaTime * 5f);

        int healthInt = Mathf.Clamp(Mathf.CeilToInt(SaveScript.health), 0, 100);
        int staminaInt = Mathf.Clamp(Mathf.CeilToInt(SaveScript.stamina), 0, 100);
        int infectionInt = Mathf.Clamp(Mathf.CeilToInt(SaveScript.infection), 0, 100);

        Color activeHpColor;
        string statusWord;
        if (SaveScript.infection >= 75f)
        {
            activeHpColor = HorrorUITheme.Danger;
            statusWord = "INFECTED";
        }
        else if (targetHealth > 0.70f)
        {
            activeHpColor = HorrorUITheme.HealthFine;
            statusWord = "FINE";
        }
        else if (targetHealth > 0.28f)
        {
            activeHpColor = HorrorUITheme.HealthCaution;
            statusWord = "CAUTION";
        }
        else
        {
            float pulse = 0.78f + Mathf.PingPong(Time.time * 2.6f, 0.22f);
            activeHpColor = new Color(HorrorUITheme.Danger.r * pulse, HorrorUITheme.Danger.g * pulse, HorrorUITheme.Danger.b * pulse, 1f);
            statusWord = "DANGER";
        }

        if (healthBarFill != null)
        {
            healthBarFill.fillAmount = currentHealthFill;
            healthBarFill.color = activeHpColor;
        }

        bool isCritical = SaveScript.infection >= 75f || targetHealth <= 0.28f;

        if (conditionStatusText != null)
        {
            if (statusWord != lastStatusWord)
            {
                conditionStatusText.text = statusWord;
                lastStatusWord = statusWord;
            }
            conditionStatusText.color = isCritical ? HorrorUITheme.Danger : HorrorUITheme.Bone;
        }

        bool isExhausted = SaveScript.IsSprintExhausted || SaveScript.stamina < 20f;
        if (staminaBarFill != null)
        {
            staminaBarFill.fillAmount = currentStaminaFill;
            staminaBarFill.color = isExhausted ? HorrorUITheme.StaminaExhausted : HorrorUITheme.StaminaReady;
        }

        if (staminaTrackFrame != null)
        {
            staminaTrackFrame.color = isExhausted
                ? new Color(HorrorUITheme.StaminaExhausted.r, HorrorUITheme.StaminaExhausted.g, HorrorUITheme.StaminaExhausted.b, 0.55f)
                : new Color(HorrorUITheme.Bone.r, HorrorUITheme.Bone.g, HorrorUITheme.Bone.b, 0.12f);
        }

        if (staminaStateBadge != null && (!lastExhausted.HasValue || lastExhausted.Value != isExhausted))
        {
            staminaStateBadge.gameObject.SetActive(isExhausted);
            if (isExhausted)
            {
                staminaStateBadge.text = "EXHAUSTED";
                staminaStateBadge.color = HorrorUITheme.StaminaExhausted;
            }
            lastExhausted = isExhausted;
        }

        if (infectionBarFill != null)
        {
            infectionBarFill.fillAmount = currentInfectionFill;
            if (infectionInt <= 0)
            {
                infectionBarFill.color = new Color(HorrorUITheme.Muted.r, HorrorUITheme.Muted.g, HorrorUITheme.Muted.b, 0.45f);
            }
            else if (infectionInt < 50)
            {
                infectionBarFill.color = HorrorUITheme.InfectionLow;
            }
            else if (infectionInt < 90)
            {
                infectionBarFill.color = HorrorUITheme.InfectionMid;
            }
            else
            {
                infectionBarFill.color = HorrorUITheme.Danger;
            }
        }

        if (healthInt != lastHealthInt)
        {
            lastHealthInt = healthInt;
            string hpStr = healthInt.ToString();
            if (healthText != null) healthText.text = hpStr;
            if (healthAmt != null) healthAmt.text = hpStr + "%";
        }
        if (healthText != null)
        {
            healthText.color = isCritical ? HorrorUITheme.Danger : HorrorUITheme.Bone;
        }

        if (staminaInt != lastStaminaInt)
        {
            lastStaminaInt = staminaInt;
            string stamStr = staminaInt.ToString();
            if (staminaText != null) staminaText.text = stamStr;
            if (staminaAmt != null) staminaAmt.text = stamStr + "%";
        }
        if (staminaText != null)
        {
            staminaText.color = isExhausted ? HorrorUITheme.StaminaExhausted : HorrorUITheme.Bone;
        }

        if (infectionInt != lastInfectionInt)
        {
            lastInfectionInt = infectionInt;
            string infStr = infectionInt + "%";
            if (infectionText != null) infectionText.text = infStr;
            if (infectionAmt != null) infectionAmt.text = infStr;
        }
        if (infectionText != null)
        {
            if (infectionInt >= 90) infectionText.color = HorrorUITheme.Danger;
            else if (infectionInt >= 50) infectionText.color = HorrorUITheme.InfectionMid;
            else if (infectionInt > 0) infectionText.color = HorrorUITheme.InfectionLow;
            else infectionText.color = HorrorUITheme.Ash;
        }
    }
}
