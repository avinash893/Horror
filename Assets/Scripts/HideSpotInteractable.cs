using UnityEngine;

public class HideSpotInteractable : MonoBehaviour
{
    public Vector3 insideOffset = new Vector3(0f, 0.1f, 0.05f);
    public Vector3 exitOffset = new Vector3(0f, 0.1f, -1.25f);
    private bool playerInside = false;

    public void ToggleHide(Transform playerRoot)
    {
        if (playerRoot == null) return;
        var cc = playerRoot.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        if (!playerInside)
        {
            playerInside = true;
            SaveScript.isHidden = true;
            playerRoot.position = transform.TransformPoint(insideOffset);
            // Face outward through the locker louvers
            playerRoot.rotation = Quaternion.Euler(0f, transform.eulerAngles.y + 180f, 0f);
        }
        else
        {
            playerInside = false;
            SaveScript.isHidden = false;
            playerRoot.position = transform.TransformPoint(exitOffset);
        }

        if (cc != null) cc.enabled = true;
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            SaveScript.isHidden = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") && !playerInside)
        {
            SaveScript.isHidden = false;
        }
    }
}
