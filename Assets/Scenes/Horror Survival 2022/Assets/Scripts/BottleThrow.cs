using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BottleThrow : MonoBehaviour
{
    public float throwPower = 20f;
    public GameObject bottleObj;
    public GameObject molotovBottleObj;
    public Transform throwpoint;

    LineRenderer line;
    public int linePoint = 55;
    public float startWidth = 0.04f;
    public float endWidth = 0.02f;
    public float pointDistance = 0.04f;
    public LayerMask collideLayer;
    public Material mBlue, mRed;

    void Start()
    {
        line = GetComponent<LineRenderer>();
        if (line != null)
        {
            line.startWidth = startWidth;
            line.endWidth = endWidth;
            line.positionCount = 0;
        }
    }

    void Update()
    {
        if (SaveScript.isMenuActive || SaveScript.inventoryOpen || SaveScript.Weaponid <= 6)
        {
            if (line != null && line.positionCount > 0) line.positionCount = 0;
            return;
        }

        if (throwpoint == null) throwpoint = transform;

        // Scroll wheel adjusts throw power cleanly without breaking camera rotation
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.001f)
        {
            throwPower = Mathf.Clamp(throwPower + scroll * 18f, 12f, 38f);
        }

        // Right-click or G shows realistic parabolic trajectory arc
        if (Input.GetMouseButton(1) || Input.GetKey(KeyCode.G))
        {
            if (line != null)
            {
                if (SaveScript.Weaponid == 7 && mBlue != null) line.material = mBlue;
                if (SaveScript.Weaponid == 8 && mRed != null) line.material = mRed;

                List<Vector3> points = new List<Vector3>();
                Vector3 startPos = throwpoint.position;
                Vector3 startVelocity = throwpoint.forward * throwPower;

                for (int step = 0; step < linePoint; step++)
                {
                    float t = step * pointDistance;
                    Vector3 newPoint = startPos + startVelocity * t + 0.5f * Physics.gravity * (t * t);
                    points.Add(newPoint);

                    if (step > 2 && Physics.OverlapSphere(newPoint, 0.05f, collideLayer).Length > 0)
                    {
                        break;
                    }
                }

                line.positionCount = points.Count;
                line.SetPositions(points.ToArray());
            }
        }
        else if (Input.GetMouseButtonUp(1) || Input.GetKeyUp(KeyCode.G))
        {
            if (line != null) line.positionCount = 0;
        }

        if (WeaponManager.bottleThrow)
        {
            WeaponManager.bottleThrow = false;
            if (bottleObj != null && SaveScript.weaponAmount[7] > 0)
            {
                GameObject createBottle = Instantiate(bottleObj, throwpoint.position, throwpoint.rotation);
                var rb = createBottle.GetComponentInChildren<Rigidbody>();
                if (rb != null) rb.linearVelocity = throwpoint.forward * throwPower;

                SaveScript.weaponAmount[7] = Mathf.Max(0, SaveScript.weaponAmount[7] - 1);
                SaveScript.change = true;
                if (SaveScript.weaponAmount[7] <= 0) SaveScript.Weaponid = 0;
            }
        }

        if (WeaponManager.molotovBottleThrow)
        {
            WeaponManager.molotovBottleThrow = false;
            if (molotovBottleObj != null && (WeaponManager.CanCraftMolotov() || SaveScript.weaponAmount[8] > 0))
            {
                GameObject createBottle = Instantiate(molotovBottleObj, throwpoint.position, throwpoint.rotation);
                var rb = createBottle.GetComponentInChildren<Rigidbody>();
                if (rb != null) rb.linearVelocity = throwpoint.forward * throwPower;

                if (SaveScript.weaponAmount[7] > 0) SaveScript.weaponAmount[7]--;
                if (SaveScript.itemAmount[3] > 0) SaveScript.itemAmount[3]--;
                SaveScript.change = true;

                if (!WeaponManager.CanCraftMolotov())
                {
                    SaveScript.weaponsPickedUp[8] = false;
                    SaveScript.Weaponid = 0;
                }
            }
        }
    }
}
