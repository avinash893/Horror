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

    void Update()
    {
        float targetHealth = Mathf.Clamp01(SaveScript.health / 100f);
        float targetStamina = Mathf.Clamp01(SaveScript.stamina / 100f);
        float targetInfection = Mathf.Clamp01(SaveScript.infection / 100f);

        currentHealthFill = Mathf.Lerp(currentHealthFill, targetHealth, Time.deltaTime * 7f);
        currentStaminaFill = Mathf.Lerp(currentStaminaFill, targetStamina, Time.deltaTime * 12f);
        currentInfectionFill = Mathf.Lerp(currentInfectionFill, targetInfection, Time.deltaTime * 5f);

        Color activeHpColor;
        string statusWord;
        if (SaveScript.infection >= 75f)
        {
            activeHpColor = infectionSevereColor;
            statusWord = "INFECTED";
        }
        else if (targetHealth > 0.70f)
        {
            activeHpColor = healthFineColor;
            statusWord = "FINE";
        }
        else if (targetHealth > 0.28f)
        {
            activeHpColor = healthCautionColor;
            statusWord = "CAUTION";
        }
        else
        {
            float pulse = 0.78f + Mathf.PingPong(Time.time * 2.6f, 0.22f);
            activeHpColor = new Color(healthDangerColor.r * pulse, healthDangerColor.g * pulse, healthDangerColor.b * pulse, 1f);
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
            conditionStatusText.text = statusWord;
            conditionStatusText.color = isCritical ? DangerTextColor : BoneTextColor;
        }

        if (staminaBarFill != null)
        {
            staminaBarFill.fillAmount = currentStaminaFill;
            staminaBarFill.color = targetStamina < 0.22f ? staminaLowColor : staminaNormalColor;
        }

        if (infectionBarFill != null)
        {
            infectionBarFill.fillAmount = currentInfectionFill;
            if (targetInfection < 0.30f) infectionBarFill.color = infectionCleanColor;
            else if (targetInfection < 0.75f) infectionBarFill.color = infectionWarningColor;
            else infectionBarFill.color = infectionSevereColor;
        }

        if (healthText != null)
        {
            healthText.text = Mathf.CeilToInt(SaveScript.health).ToString();
            healthText.color = isCritical ? DangerTextColor : BoneTextColor;
        }
        if (staminaText != null)
        {
            staminaText.text = Mathf.CeilToInt(SaveScript.stamina).ToString();
            staminaText.color = BoneTextColor;
        }
        if (infectionText != null)
        {
            infectionText.text = Mathf.CeilToInt(SaveScript.infection) + "%";
            infectionText.color = SaveScript.infection >= 75f ? DangerTextColor : BoneTextColor;
        }

        if (healthAmt != null) healthAmt.text = SaveScript.health.ToString("F0") + "%";
        if (staminaAmt != null) staminaAmt.text = SaveScript.stamina.ToString("F0") + "%";
        if (infectionAmt != null) infectionAmt.text = SaveScript.infection.ToString("F0") + "%";
    }
}
