using UnityEngine;

/// <summary>
/// Skeleton or goblin. Chases the hero, telegraphs each attack with a windup (the arm rises),
/// then strikes. Driven by GameSession.Tick.
/// </summary>
public class Enemy : MonoBehaviour
{
    const float AttackRange = 1.7f;
    const float DeathDuration = 1.4f;

    Humanoid body;
    Hero target;
    GameSession session;
    bool goblin;
    int hp;
    float speed;
    float windupTime;
    float cooldownTime;
    float cooldown;
    float windupT = -1f;
    float swingT = -1f;
    float deathTimer = -1f;
    Vector3 knockback;

    public bool IsAlive { get { return hp > 0; } }
    public bool IsGoblin { get { return goblin; } }

    public static Enemy Spawn(Transform parent, Vector3 position, bool isGoblin, Hero target, GameSession session)
    {
        GameObject go = new GameObject(isGoblin ? "Goblin" : "Skeleton");
        go.transform.SetParent(parent, false);
        go.transform.position = position;

        Enemy e = go.AddComponent<Enemy>();
        e.goblin = isGoblin;
        e.target = target;
        e.session = session;

        if (isGoblin)
        {
            e.hp = 1;
            e.speed = 3.3f;
            e.windupTime = 0.45f;
            e.cooldownTime = 1.1f;
            e.body = Humanoid.Create(go.transform, Humanoid.Kind.Goblin,
                new Color(0.3f, 0.5f, 0.2f), new Color(0.35f, 0.25f, 0.15f), new Color(0.45f, 0.75f, 0.3f));
        }
        else
        {
            Color bone = new Color(0.9f, 0.88f, 0.8f);
            e.hp = 2;
            e.speed = 2.2f;
            e.windupTime = 0.7f;
            e.cooldownTime = 1.6f;
            e.body = Humanoid.Create(go.transform, Humanoid.Kind.Skeleton, bone, bone, bone);
        }

        e.cooldown = Random.Range(0.3f, 1.2f);
        return e;
    }

    /// <summary>Advances the enemy. Returns false when it should be removed from the world.</summary>
    public bool Tick(float dt)
    {
        if (!IsAlive)
        {
            deathTimer += dt;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(-80f, transform.eulerAngles.y, 0f), 6f * dt);
            transform.position += Vector3.down * 0.25f * dt;
            body.Moving = 0f;
            body.Swing = -1f;
            body.Windup = -1f;
            body.Pose(dt);
            return deathTimer < DeathDuration;
        }

        knockback = Vector3.MoveTowards(knockback, Vector3.zero, dt * 9f);
        cooldown -= dt;

        if (target == null || !target.Alive)
        {
            body.Moving = 0f;
            body.Swing = -1f;
            body.Windup = -1f;
            transform.position += knockback * dt;
            body.Pose(dt);
            return true;
        }

        Vector3 toHero = target.transform.position - transform.position;
        toHero.y = 0f;
        float dist = toHero.magnitude;
        Vector3 dir = dist > 0.001f ? toHero / dist : transform.forward;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-10f * dt));

        if (swingT >= 0f)
        {
            // Striking: the swing animation plays out, the enemy stays put.
            swingT += dt / 0.3f;
            if (swingT >= 1f)
            {
                swingT = -1f;
            }
            body.Moving = 0f;
            transform.position += knockback * dt;
        }
        else if (windupT >= 0f)
        {
            // Telegraph: the arm rises so the player can see it coming.
            windupT += dt / windupTime;
            body.Moving = 0f;
            transform.position += knockback * dt;
            if (windupT >= 1f)
            {
                windupT = -1f;
                swingT = 0f;
                cooldown = cooldownTime;
                if (dist <= AttackRange + 0.6f)
                {
                    target.TakeDamage(1, transform.position);
                }
            }
        }
        else if (dist > AttackRange)
        {
            transform.position += (dir * speed + knockback) * dt;
            body.Moving = 1f;
        }
        else
        {
            body.Moving = 0f;
            transform.position += knockback * dt;
            if (cooldown <= 0f)
            {
                windupT = 0f;
            }
        }

        body.Swing = swingT;
        body.Windup = windupT;
        body.Pose(dt);
        return true;
    }

    public void Hit(int damage, Vector3 fromDirection)
    {
        if (!IsAlive)
        {
            return;
        }

        hp -= damage;
        body.Hit = 1f;
        knockback = fromDirection * 3.5f;
        windupT = -1f;

        if (hp <= 0)
        {
            deathTimer = 0f;
            session.OnEnemyKilled(this);
        }
    }
}
