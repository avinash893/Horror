using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Allocation-free hover, selection, and press feedback for monochrome survival horror UI buttons.
/// </summary>
public class UIButtonFeedback : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler,
    ISelectHandler, IDeselectHandler
{
    [Header("Optional Visual Targets")]
    public Graphic targetText;
    public RectTransform slideTarget;
    public Graphic accentBar;

    [Header("Colors")]
    public Color normalColor = new Color(0.604f, 0.588f, 0.553f, 1f);  // Ash #9A968D
    public Color hoverColor = new Color(0.902f, 0.882f, 0.839f, 1f);   // Bone #E6E1D6
    public Color pressedColor = new Color(0.867f, 0.851f, 0.808f, 1f); // HealthFine #DDD9CE

    [Header("Motion")]
    public float slideAmount = 8f;
    public float transitionSpeed = 14f;

    private Vector2 baseAnchoredPos;
    private bool basePosCaptured = false;
    private bool isHovered = false;
    private bool isSelected = false;
    private bool isPressed = false;
    private bool isDirty = false;
    private float currentBlend = 0f;

    void Awake()
    {
        CaptureBasePos();
        ApplyImmediate(0f, normalColor);
    }

    void OnEnable()
    {
        CaptureBasePos();
        isHovered = false;
        isSelected = false;
        isPressed = false;
        isDirty = false;
        currentBlend = 0f;
        ApplyImmediate(0f, normalColor);
    }

    void OnDisable()
    {
        isHovered = false;
        isSelected = false;
        isPressed = false;
        isDirty = false;
        currentBlend = 0f;
        ApplyImmediate(0f, normalColor);
    }

    private void CaptureBasePos()
    {
        if (!basePosCaptured && slideTarget != null)
        {
            baseAnchoredPos = slideTarget.anchoredPosition;
            basePosCaptured = true;
        }
    }

    void Update()
    {
        if (!isDirty) return;

        bool active = isHovered || isSelected;
        float targetBlend = active ? 1f : 0f;
        Color targetColor = isPressed ? pressedColor : (active ? hoverColor : normalColor);

        float step = Time.unscaledDeltaTime * transitionSpeed;
        currentBlend = Mathf.MoveTowards(currentBlend, targetBlend, step);

        bool settled = Mathf.Approximately(currentBlend, targetBlend);

        if (slideTarget != null)
        {
            Vector2 desiredPos = baseAnchoredPos + new Vector2(slideAmount * currentBlend, 0f);
            slideTarget.anchoredPosition = desiredPos;
        }

        if (accentBar != null)
        {
            Color c = accentBar.color;
            c.a = currentBlend;
            accentBar.color = c;
        }

        if (targetText != null)
        {
            Color nextCol = Color.Lerp(targetText.color, targetColor, Mathf.Clamp01(step));
            if (Vector4.Distance(nextCol, targetColor) < 0.004f)
            {
                nextCol = targetColor;
            }
            else
            {
                settled = false;
            }
            targetText.color = nextCol;
        }

        if (settled)
        {
            isDirty = false;
        }
    }

    private void ApplyImmediate(float blend, Color textColor)
    {
        if (slideTarget != null && basePosCaptured)
        {
            slideTarget.anchoredPosition = baseAnchoredPos + new Vector2(slideAmount * blend, 0f);
        }
        if (accentBar != null)
        {
            Color c = accentBar.color;
            c.a = blend;
            accentBar.color = c;
        }
        if (targetText != null)
        {
            targetText.color = textColor;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        isDirty = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        isPressed = false;
        isDirty = true;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        isPressed = true;
        isDirty = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isPressed = false;
        isDirty = true;
    }

    public void OnSelect(BaseEventData eventData)
    {
        isSelected = true;
        isDirty = true;
    }

    public void OnDeselect(BaseEventData eventData)
    {
        isSelected = false;
        isPressed = false;
        isDirty = true;
    }
}
