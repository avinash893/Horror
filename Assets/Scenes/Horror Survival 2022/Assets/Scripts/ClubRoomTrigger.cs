using UnityEngine;

public class ClubRoomTrigger : MonoBehaviour
{
    public static bool ClubVisited = false;

    public bool triggered = false;
    public AudioClip clubRadioClip;

    private void OnTriggerEnter(Collider other)
    {
        if (triggered) return;
        if (other.CompareTag("Player"))
        {
            triggered = true;
            ClubVisited = true;
            if (DaySurvivalManager.Instance != null)
            {
                DaySurvivalManager.Instance.QueueRadioDialogue(
                    "CAPTAIN",
                    "Good, you made it into The Rusty Club. Grab alcohol bottles from the bar, find a rag and lighter, and press [M] to craft a Molotov.",
                    clubRadioClip,
                    true,
                    false
                );
            }
            SaveScript.AddScore(100, "Discovered The Rusty Club");
        }
    }
}
