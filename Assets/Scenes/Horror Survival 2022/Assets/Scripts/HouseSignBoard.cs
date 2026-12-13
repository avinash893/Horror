using UnityEngine;
using TMPro;

public class HouseSignBoard : MonoBehaviour
{
    public TextMeshPro titleText;
    public TextMeshPro subtitleText;

    public void Configure(string buildingTitle, string missionHint, Color accentColor)
    {
        if (titleText != null)
        {
            titleText.text = buildingTitle.ToUpper();
            titleText.color = accentColor;
        }
        if (subtitleText != null)
        {
            subtitleText.text = missionHint;
        }
    }
}
