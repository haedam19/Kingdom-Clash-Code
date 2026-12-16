using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class BossBlade : MonoBehaviour
{
    enum STATE { StandBy, Align, Shoot }
    STATE state;

    // Used in StandBy & Align Phase
    public sp_BossBladeHail master;
    public Collider2D col;
    public Vector3 origin;
    public float hoveringAmplitude = 0.3f;
    private int hoveringDirection = 1;
    private Color m_color = new Color(0f, 0.55f, 1f, 1f);
    private SpriteRenderer m_sp;
    private bool summonComplete = false;

    // Used in Shooting Phase
    public float speed = 75f;
    [HideInInspector] public float damage = 20f;
    [HideInInspector] public float range;
    Vector2 initialPos;
    public GameObject AfterEffectPrefab;
    float effectSpawnInterval = 0.05f;
    Coroutine spawnCoroutine;

    // Start is called before the first frame update
    void Start()
    {
        col = GetComponent<Collider2D>();
        col.enabled = false; // Disable Collider until Shoot
        m_sp = GetComponent<SpriteRenderer>();
        StartCoroutine(SummonBlade());
    }

    // Update is called once per frame
    void Update()
    {

        // Simple FSM to Control Blade
        if (state == STATE.StandBy)
        {
            // Hovering
            if (transform.localPosition.y - origin.y >= hoveringAmplitude / 2f)
                hoveringDirection = -1;
            else if (transform.localPosition.y - origin.y <= -hoveringAmplitude / 2f)
                hoveringDirection = 1;
            transform.localPosition += hoveringDirection * new Vector3(0f, hoveringAmplitude * Time.deltaTime, 0f);
            if(summonComplete)
                state = STATE.Align;
        }
        else if (state == STATE.Align)
        {
            // Stop Hovering and Move Back to Original Position
            if(transform.localPosition.y - origin.y < 0.1f)
            {
                transform.localPosition = origin;
                state = STATE.Shoot;
                Shoot();
            }
            else
                transform.localPosition = (origin + transform.localPosition) / 2f;
        }
        else if (state == STATE.Shoot)
        {
            transform.position += transform.up * Time.deltaTime * speed;
            if(Vector2.Distance(initialPos, transform.position) >= range)
                Destroy(gameObject);
        }
    }

    IEnumerator SummonBlade()
    {
        // Total Summon Time = 0.5 secs
        Color startColor = m_sp.color;
        for (int i = 1; i <= 10; i++)
        {
            yield return new WaitForSeconds(0.05f);
            m_sp.color = m_color * i / 10f + startColor * (10f - i) / 10f;
            
        }
        yield return new WaitForSeconds(0.33f);
        summonComplete = true;
    }

    void Shoot()
    {
        col.enabled = true; // Enable Collider to Hit Player
        transform.SetParent(null); // Seperate From Boss Oject to Shoot
        initialPos = transform.position;
        if (master != null)
            master.ammo -= 1;

        // Shooting Effect
        spawnCoroutine = StartCoroutine(SpawnAfterEffect());
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (Skill.GetTeam(other.tag) == Skill.Team.Player)
        {
            Debug.Log(other.name);
            other.GetComponent<UnitController>()?.TakeDamage(damage);
            if (spawnCoroutine != null)
                StopCoroutine(spawnCoroutine);
            Destroy(gameObject);
        }
    }

    IEnumerator SpawnAfterEffect()
    {
        while (true)
        {
            GameObject instance = GameObject.Instantiate(AfterEffectPrefab, transform);
            instance.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
            instance.transform.SetParent(null);
            yield return new WaitForSeconds(effectSpawnInterval);
        }
    }
}
