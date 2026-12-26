using UnityEngine;

/// <summary>The player's character. Driven by GameSession.Tick (no Update of its own).</summary>
public class Hero : MonoBehaviour
{
    const float ArenaRadius = 20f;
    const float SwingDuration = 0.36f;
    const float HitRange = 2.3f;
    const float HitCosine = 0.35f;   // roughly a 140 degree forward arc

    HeroDef def;
    GameSession session;
    int hp;
    float attackCooldown;
    float swingT = -1f;
    bool swingHit;
    float invulnTimer;
    Vector3 facing = Vector3.forward;

    public HeroDef Def { get { return def; } }
    public int Hp { get { return hp; } }
    public bool Alive { get { return hp > 0; } }
    public Humanoid Body { get; private set; }

    public static Hero Spawn(Transform parent, HeroDef def, GameSession session)
    {
        GameObject go = new GameObject("Hero");
        go.transform.SetParent(parent, false);
        Hero hero = go.AddComponent<Hero>();
        hero.def = def;
        hero.session = session;
        hero.hp = def.maxHp;
        Humanoid.Kind kind = def.knight ? Humanoid.Kind.Knight : Humanoid.Kind.Ninja;
        hero.Body = Humanoid.Create(go.transform, kind, def.primary, def.secondary, def.skin);
        return hero;
    }

    public void Tick(float dt)
    {
        bool wantAttack = TouchControls.ConsumeAttack();
        attackCooldown -= dt;
        invulnTimer -= dt;

        if (!Alive)
        {
            // Fall backwards.
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(-80f, transform.eulerAngles.y, 0f), 4f * dt);
            Body.Moving = 0f;
            Body.Swing = -1f;
            Body.Windup = -1f;
            Body.Pose(dt);
            return;
        }

        // Movement.
        Vector2 input = TouchControls.Move;
        Vector3 dir = new Vector3(input.x, 0f, input.y);
        float amount = Mathf.Clamp01(dir.magnitude);
        dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.zero;

        float speed = def.moveSpeed * amount * (swingT >= 0f ? 0.45f : 1f);
        Vector3 next = transform.position + dir * speed * dt;
        if (next.magnitude > ArenaRadius)
        {
            next = next.normalized * ArenaRadius;
        }
        transform.position = next;

        if (amount > 0.1f)
        {
            facing = dir;
        }
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(facing), 1f - Mathf.Exp(-12f * dt));
        Body.Moving = Mathf.Lerp(Body.Moving, amount, 1f - Mathf.Exp(-10f * dt));

        // Attack timeline.
        if (wantAttack && attackCooldown <= 0f && swingT < 0f)
        {
            swingT = 0f;
            swingHit = false;
            attackCooldown = def.attackCooldown;
        }
        if (swingT >= 0f)
        {
            swingT += dt / SwingDuration;
            if (!swingHit && swingT >= 0.4f)
            {
                swingHit = true;
                StrikeEnemies();
            }
            if (swingT >= 1f)
            {
                swingT = -1f;
            }
        }

        Body.Swing = swingT;
        Body.Windup = -1f;
        Body.Pose(dt);

        // Blink while invulnerable after a hit.
        bool visible = invulnTimer <= 0f || Mathf.FloorToInt(invulnTimer * 12f) % 2 == 0;
        Body.SetVisible(visible);
    }

    public void TakeDamage(int amount, Vector3 from)
    {
        if (!Alive || invulnTimer > 0f)
        {
            return;
        }

        hp -= amount;
        invulnTimer = 0.9f;
        Body.Hit = 1f;

        Vector3 push = transform.position - from;
        push.y = 0f;
        if (push.sqrMagnitude > 0.01f)
        {
            transform.position += push.normalized * 0.6f;
        }

        FollowCamera.Shake(0.3f);
        session.OnHeroHurt(hp, def.maxHp);

        if (hp <= 0)
        {
            hp = 0;
            session.OnHeroDied();
        }
    }

    void StrikeEnemies()
    {
        for (int i = 0; i < session.Enemies.Count; i++)
        {
            Enemy e = session.Enemies[i];
            if (!e.IsAlive)
            {
                continue;
            }

            Vector3 to = e.transform.position - transform.position;
            to.y = 0f;
            float d = to.magnitude;
            if (d < 0.001f || d > HitRange)
            {
                continue;
            }
            if (Vector3.Dot(to / d, transform.forward) < HitCosine)
            {
                continue;
            }
            e.Hit(1, to / d);
        }
    }
}
