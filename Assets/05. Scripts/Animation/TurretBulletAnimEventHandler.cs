using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TurretBulletAnimEventHandler : MonoBehaviour
{
    public void DestroyBullet()
    {
        GetComponentInParent<TurretBullet>().DestroyBullet();
    }
}
