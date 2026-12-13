using System.Collections;
using UnityEngine;

public class BurnableObjective : MonoBehaviour
{
    public string objectiveName = "Infected Factory House";
    public int missionIndexToComplete = 1; // Mission 2
    public int bonusScore = 500;
    public bool isBurned = false;

    public GameObject firePrefab;
    public GameObject smokePrefab;
    public AudioSource audioSource;
    public AudioClip ignitionClip;
    public AudioClip captainBurnedClip;

    public void OnMolotovHit(Vector3 hitPos)
    {
        if (isBurned) return;
        isBurned = true;
        SaveScript.factoryBurned = true;

        Vector3 basePos = transform.position;
        if (firePrefab != null)
        {
            Instantiate(firePrefab, basePos + new Vector3(0f, 0.5f, 0f), Quaternion.identity);
            Instantiate(firePrefab, basePos + new Vector3(2.2f, 1.0f, 1.5f), Quaternion.identity);
            Instantiate(firePrefab, basePos + new Vector3(-2.0f, 0.8f, -1.2f), Quaternion.identity);
        }
        if (smokePrefab != null)
        {
            Instantiate(smokePrefab, basePos + Vector3.up * 3.5f, Quaternion.identity);
        }

        if (audioSource != null && ignitionClip != null) audioSource.PlayOneShot(ignitionClip, 1f);

        SaveScript.AddScore(bonusScore, objectiveName + " Incinerated");

        if (MissionManager.Instance != null)
        {
            MissionManager.Instance.CompleteMission(missionIndexToComplete);
        }
        if (DaySurvivalManager.Instance != null)
        {
            DaySurvivalManager.Instance.QueueRadioDialogue(
                "CAPTAIN",
                "Factory House is up in flames. Good work, son. Push north and stay alive for extraction.",
                captainBurnedClip,
                true,
                false
            );
        }
    }
}
