using UnityEngine;

public class ClubRoomTrigger : MonoBehaviour
{
    public bool triggered = false;
    public AudioClip clubRadioClip;

    private void OnTriggerEnter(Collider other)
    {
        if (triggered) return;
        if (other.CompareTag("Player"))
        {
            triggered = true;
            if (DaySurvivalManager.Instance != null)
            {
                DaySurvivalManager.Instance.PlayRadioCaption(
                    "[CAPTAIN]",
                    "You made it to The Rusty Club. Grab those alcohol bottles, rags, and a lighter—press [M] to craft a Molotov!",
                    clubRadioClip
                );
            }
            SaveScript.AddScore(100, "Discovered The Rusty Club");
        }
    }
}
