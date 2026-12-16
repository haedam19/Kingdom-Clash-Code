using System.Collections;
using UnityEngine;

public class DropInstance : MonoBehaviour
{
    [SerializeField] float originSpeedY = -2f;
    [SerializeField] float originOffsetY = 4f;
    [SerializeField] float gravity = 9.81f;
    [SerializeField] float bounceDamping = 0.5f;
    [SerializeField] int BounceNum = 3;
    [SerializeField] float playerFollowingSpeed = 20f;
    [SerializeField] float FollowingSpeedAcceleration = 20f;

    SpriteRenderer sp;
    float speed = 0f;
    bool droppingEffectDone = false;
    bool valueSet = false;
    bool fadeOutStarted = false;
    float randomShowOnDelay = 0f;
    // float elapsedTime = 0f;

    // RelicDropper가 설정하는 값
    public PlayerController player;
    int relicId;

    void Awake()
    {
        randomShowOnDelay = Random.Range(0f, 0.2f);
        sp = GetComponent<SpriteRenderer>();
        sp.color = new Color(1f, 1f, 1f, 0f);
    }
    private void Start()
    {
        StartCoroutine(Bouncing());
    }

    private void Update()
    {
        if (valueSet && droppingEffectDone && !fadeOutStarted)
        {
            fadeOutStarted = true;
            StartCoroutine(FadeOutAndDestroy());
        }
    }

    public void SetValues(int relicId, Sprite sprite)
    {
        this.relicId = relicId;
        valueSet = true;
        if(sprite)
            sp.sprite = sprite;
    }

    IEnumerator Bouncing()
    {
        yield return new WaitForSeconds(randomShowOnDelay);
        sp.color = new Color(1f, 1f, 1f, 1f);

        int bounceLeft = BounceNum;
        float originY = transform.position.y;
        float currentY = originY;

        speed = originSpeedY;
        while (bounceLeft > 0)
        {
            speed -= gravity * Time.deltaTime;
            currentY += speed * Time.deltaTime;
            if (currentY <= originY)
            {
                currentY = originY;
                speed = -speed * bounceDamping;
                bounceLeft--;
            }
            transform.position = new Vector3(transform.position.x, currentY, transform.position.z);
            yield return null;
        }
        droppingEffectDone = true;
    }

    IEnumerator FadeOutAndDestroy()
    {
        if (player == null)
        {
            Destroy(gameObject);
            yield break;
        }

        Vector2 Origin = transform.position; // - new Vector3(0.0f, originOffsetY, 0.0f);
        Vector2 PlayerPos = player.transform.position;
        float distSquared = (PlayerPos - Origin).sqrMagnitude;
        while (distSquared > 4f || sp.color.a <= 0f)
        {
            if (!player)
                break;

            PlayerPos = player.transform.position;
            Vector2 direction = (PlayerPos - (Vector2)transform.position).normalized;
            float currentSpeed = playerFollowingSpeed;
            currentSpeed += FollowingSpeedAcceleration * Time.deltaTime;
            transform.position += (Vector3)direction * currentSpeed * Time.deltaTime;


            distSquared = (PlayerPos - (Vector2)transform.position).sqrMagnitude;
            // 페이드 아웃
            Color color = sp.color;
            color.a -= Time.deltaTime;
            sp.color = color;

            yield return null;
        }

        Collect();

        Destroy(gameObject);
    }

    private void Collect()
    {
        Managers.relicManager?.TryAcquireRelic(relicId);
    }
}
