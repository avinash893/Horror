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

    [Header("Resident Evil Authentic Palette")]
    public Color healthFineColor = new Color(0.18f, 0.72f, 0.36f, 1f);      // Medical green FINE
    public Color healthCautionColor = new Color(0.86f, 0.64f, 0.14f, 1f);   // Amber CAUTION
    public Color healthDangerColor = new Color(0.78f, 0.15f, 0.15f, 1f);    // Crimson DANGER
    public Color staminaNormalColor = new Color(0.68f, 0.72f, 0.78f, 0.9f); // Restrained tactical slate
    public Color staminaLowColor = new Color(0.82f, 0.50f, 0.12f, 1f);
    public Color infectionCleanColor = new Color(0.24f, 0.62f, 0.36f, 0.75f);
    public Color infectionWarningColor = new Color(0.75f, 0.45f, 0.12f, 1f);
    public Color infectionSevereColor = new Color(0.58f, 0.16f, 0.65f, 1f); // Poison/Infection violet-red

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

        if (conditionStatusText != null)
        {
            conditionStatusText.text = statusWord;
            conditionStatusText.color = activeHpColor;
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

        if (healthText != null) healthText.text = Mathf.CeilToInt(SaveScript.health).ToString();
        if (staminaText != null) staminaText.text = Mathf.CeilToInt(SaveScript.stamina).ToString();
        if (infectionText != null) infectionText.text = Mathf.CeilToInt(SaveScript.infection) + "%";

        if (healthAmt != null) healthAmt.text = SaveScript.health.ToString("F0") + "%";
        if (staminaAmt != null) staminaAmt.text = SaveScript.stamina.ToString("F0") + "%";
        if (infectionAmt != null) infectionAmt.text = SaveScript.infection.ToString("F0") + "%";
    }
}
