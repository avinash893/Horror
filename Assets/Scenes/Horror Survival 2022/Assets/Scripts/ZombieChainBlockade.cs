using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ZombieChainBlockade : MonoBehaviour
{
    [Header("Dialogue / Captions")]
    public string speakerName = "RECRUIT";
    [TextArea(2, 4)]
    public string dialogueText = "There must be something important inside of this zombie chain... I need to burn through them with a Molotov to get out.";
    public AudioClip dialogueVoice;

    [TextArea(2, 4)]
    public string chainHintText = "That's the quarantine choke point. Head back to The Rusty Club on the east road — grab alcohol, rags, and a lighter to burn them down.";
    public AudioClip chainHintVoice;

    public string burnedSpeaker = "RECRUIT";
    [TextArea(2, 4)]
    public string burnedDialogueText = "The chain is burning. Now I just have to hold out until dawn to push past the border.";
    public AudioClip burnedVoice;
    public AudioClip burnWhooshClip;

    [Header("Chained Gate References")]
    public bool hasTriggered = false;
    public bool isBurned = false;
    public GameObject[] chainedZombies;
    public GameObject fireEffectPrefab;
    public DayBorderGate linkedBorderGate;
    public AudioSource audioSource;

    void Start()
    {
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered || isBurned) return;
        if (other.CompareTag("Player"))
        {
            hasTriggered = true;
            if (DaySurvivalManager.Instance != null)
            {
                DaySurvivalManager.Instance.QueueRadioDialogue("RECRUIT", dialogueText, dialogueVoice, false, false);
                if (!ClubRoomTrigger.ClubVisited && !WeaponManager.CanCraftMolotov() && SaveScript.weaponAmount[8] <= 0)
                {
                    DaySurvivalManager.Instance.QueueRadioDialogue("CAPTAIN", chainHintText, chainHintVoice, true, false);
                }
            }
            if (chainedZombies != null)
            {
                foreach (var z in chainedZombies)
                {
                    if (z == null) continue;
                    var anim = z.GetComponent<Animator>();
                    if (anim != null) anim.SetTrigger("Alert");
                }
            }
        }
    }

    public void OnMolotovHit(Vector3 impactPoint)
    {
        if (isBurned) return;
        isBurned = true;
        SaveScript.chainBurned = true;

        if (audioSource != null && burnWhooshClip != null)
        {
            audioSource.PlayOneShot(burnWhooshClip, 1f);
        }

        // Ignite every chained zombie cleanly
        if (chainedZombies != null)
        {
            foreach (var z in chainedZombies)
            {
                if (z == null) continue;
                if (fireEffectPrefab != null)
                {
                    Instantiate(fireEffectPrefab, z.transform.position + Vector3.up * 0.9f, Quaternion.identity);
                }
                var zd = z.GetComponentInChildren<ZombieDamages>();
                if (zd != null) zd.FlameDeath();
                else Destroy(z, 2.5f);
            }
        }

        if (fireEffectPrefab != null)
        {
            Instantiate(fireEffectPrefab, transform.position + Vector3.up * 1.1f, Quaternion.identity);
        }

        SaveScript.AddScore(350, "Zombie Chain Burned");

        if (DaySurvivalManager.Instance != null)
        {
            DaySurvivalManager.Instance.QueueRadioDialogue("RECRUIT", burnedDialogueText, burnedVoice, false, false);
            DaySurvivalManager.Instance.OnZombieChainBurned();
        }
    }
}
