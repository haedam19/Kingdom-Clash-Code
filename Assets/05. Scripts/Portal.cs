using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Portal : MonoBehaviour
{
    [SerializeField] Portal destination = null;
    [SerializeField] private AudioClip enterSound;
    bool isActive = false;
    PlayerController player;

    private void Update()
    {
        if (isActive && player && destination && Input.GetKeyDown(KeyCode.F))
        {
            player.transform.position = destination.transform.position;
            if (enterSound != null && AudioManager.Instance != null)
                AudioManager.Instance.Play(AudioChannel.SFX, enterSound, 0.5f, 1f, false, 0.25f);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            isActive = true;
            player = collision.GetComponent<PlayerController>();
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            isActive = false;
            player = null;
        }
    }
}
