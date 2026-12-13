using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GunDamage : MonoBehaviour
{
    public GameObject zombieDamageObj;
    public GameObject flamesObj;

    public void SendGunDamage(Vector3 hitPoint)
    {
        var zd = zombieDamageObj != null ? zombieDamageObj.GetComponent<ZombieDamages>() : GetComponentInParent<ZombieDamages>();
        if (zd != null) zd.gunDamage(hitPoint);
    }

    public void SendShotDamage(Vector3 hitPoint)
    {
        var zd = zombieDamageObj != null ? zombieDamageObj.GetComponent<ZombieDamages>() : GetComponentInParent<ZombieDamages>();
        if (zd != null) zd.ShotDamage(hitPoint);
    }

    private void OnParticleCollision(GameObject other)
    {
        var zd = zombieDamageObj != null ? zombieDamageObj.GetComponent<ZombieDamages>() : GetComponentInParent<ZombieDamages>();
        if (zd != null) zd.FlameDeath();
        if (flamesObj != null) flamesObj.SetActive(true);
    }
}
