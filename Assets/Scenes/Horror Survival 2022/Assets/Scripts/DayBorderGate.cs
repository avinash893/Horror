using System.Collections;
using UnityEngine;

public class DayBorderGate : MonoBehaviour
{
    [Header("Gate Configuration")]
    public string borderName = "Quarantine Sector Border 1";
    public int unlockOnDay = 2; // Opens when game reaches this day
    public bool requiresChainBurned = true;
    public bool isOpen = false;

    [Header("Physical Components")]
    public Collider blockingCollider;
    public Transform gateDoorPivot; // rotates open on Y axis
    public Vector3 openRotationOffset = new Vector3(0f, 88f, 0f);
    public GameObject unlockDustPrefab;
    public AudioSource audioSource;
    public AudioClip openSound;

    private Quaternion initialRotation;

    void Start()
    {
        if (gateDoorPivot != null) initialRotation = gateDoorPivot.localRotation;
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
    }

    public string GetInspectPrompt()
    {
        if (isOpen) return borderName + " — OPEN";
        if (requiresChainBurned && !SaveScript.chainBurned)
            return "SEALED BY INFECTED CHAIN — BURN WITH MOLOTOV [M]";
        return string.Format("QUARANTINE LOCKDOWN — OPENS AT DAWN (DAY {0})", unlockOnDay);
    }

    public void CheckUnlock(int currentDay)
    {
        if (isOpen) return;
        if (currentDay >= unlockOnDay)
        {
            if (requiresChainBurned && !SaveScript.chainBurned) return;
            OpenBorderGate();
        }
    }

    public void OpenBorderGate()
    {
        if (isOpen) return;
        isOpen = true;

        if (blockingCollider != null) blockingCollider.enabled = false;
        if (audioSource != null && openSound != null) audioSource.PlayOneShot(openSound, 0.9f);
        if (unlockDustPrefab != null) Instantiate(unlockDustPrefab, transform.position + Vector3.up, Quaternion.identity);

        StartCoroutine(AnimateGateOpen());
    }

    IEnumerator AnimateGateOpen()
    {
        if (gateDoorPivot == null) yield break;
        Quaternion targetRot = initialRotation * Quaternion.Euler(openRotationOffset);
        float t = 0f;
        while (t < 1.8f)
        {
            t += Time.deltaTime;
            gateDoorPivot.localRotation = Quaternion.Slerp(initialRotation, targetRot, t / 1.8f);
            yield return null;
        }
        gateDoorPivot.localRotation = targetRot;
    }
}
