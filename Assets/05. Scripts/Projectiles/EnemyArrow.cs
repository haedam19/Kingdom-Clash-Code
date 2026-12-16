using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class EnemyArrow : MonoBehaviour
{
    [SerializeField]
    Vector2 destination;
    Vector2 direction;
    [SerializeField]
    float speed;
    float damage;
    float range;
    Vector2 initialShooterPos;

    void Start()
    {
        
    }

    void Update()
    {

        transform.position += (Vector3)direction * speed * Time.deltaTime;

        if (Vector2.Distance(initialShooterPos, transform.position) >= range + 1f)
            Destroy(gameObject);
    }

    public void SetDestination(Vector2 des)
    {
        destination = des;
        direction = destination - (Vector2)transform.position;
        direction.Normalize();
    }

    public void SetShootingInfo(Vector2 origin, Vector2 dir, float dist, float damage)
    {
        initialShooterPos = origin;
        direction = dir.normalized;
        range = dist;
        this.damage = damage;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        UnitController otherController = other.GetComponent<UnitController>();
        if (otherController != null && Skill.GetTeam(other.tag) == Skill.Team.Player)
        {
            otherController.TakeDamage(damage);
            Destroy(gameObject);
        }
    }
}
