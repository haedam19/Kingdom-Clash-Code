using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SideHUDPlayerHealthBar : MonoBehaviour
{
    [SerializeField] Slider hpfill;

    PlayerController player;
    public PlayerController Player
    {
        get
        {
            if (player == null)
            {
                player = Managers.Instance.PlayerCtrl;
            }
            return player;
        }
    }
    
    void Update()
    {
        hpfill.value = Mathf.Clamp01(Player.health / Player.MaxHealth);
    }
}
