using UnityEngine;

/// <summary>
/// Skeleton (and goblin placeholder). Every attack has a visible windup, so the player can read it and dodge.
/// Idle -> Chase -> Windup (red pulse) -> Strike (hit window) -> Recover -> Chase.
/// </summary>
public class Enemy : Actor
{
    public enum State { Idle, Chase, Windup, Strike, Recover, Hurt, Dead }

    public const float WindupTime = 0.75f;
    public const float StrikeTime = 0.5f;
    public const float RecoverTime = 0.55f;

    public readonly bool Goblin;
    public State Mode { get; private set; }

    public int Damage = 1;
    public float Reach = 1.1f;
    public bool StrikeActive;
    public bool StrikeResolved;
    public bool CorpseDone;

    float stateTime;
    float cooldown;
    float speed;
    float hurtTimer;
    float corpseTimer;

    public Enemy(Transform parent, bool goblin, Vector2 start)
        : base(goblin ? "Goblin" : "Skeleton", parent, 200, goblin ? 1.3f : 1.45f)
    {
        Goblin = goblin;
        Pos = start;
        Facing = -1;
        if (goblin)
        {
            // Placeholder: the goblin pack is too big to download, so goblins reuse the skeleton art, tinted green.
            MaxHp = 1;
            speed = 2.0f;
            baseTint = new Color(0.6f, 1f, 0.6f);
        }
        else
        {
            MaxHp = 3;
            speed = 1.3f;
        }
        Hp = MaxHp;

        string p = "Characters/skeleton/";
        AddAnim("idle", p + "idle", 8f, true);
        AddAnim("walk", p + "walk", 12f, true);
        AddAnim("attack", p + "attack", 12f, false);
        AddAnim("hurt", p + "hurt", 12f, false);
        AddAnim("dead", p + "dead", 10f, false);

        cooldown = Random.Range(0.2f, 0.8f);
        Mode = State.Idle;
        Play("idle");
        Tick(0f);
    }

    public void Update(float dt, Vector2 heroPos)
    {
        if (Mode == State.Dead)
        {
            corpseTimer += dt;
            if (corpseTimer > 1.2f)
            {
                CorpseDone = true;
            }
            return;
        }

        stateTime += dt;
        if (cooldown > 0f)
        {
            cooldown -= dt;
        }

        Vector2 to = heroPos - Pos;
        bool inRange = Mathf.Abs(to.x) <= Reach && Mathf.Abs(to.y) <= 0.45f;

        if (Mode != State.Strike && Mode != State.Hurt && Mathf.Abs(to.x) > 0.05f)
        {
            Facing = to.x > 0f ? 1 : -1;
        }

        switch (Mode)
        {
            case State.Idle:
                Play("idle");
                if (stateTime > 0.5f)
                {
                    SetMode(State.Chase);
                }
                break;

            case State.Chase:
                if (inRange)
                {
                    if (cooldown <= 0f)
                    {
                        SetMode(State.Windup);
                    }
                    else
                    {
                        Play("idle");
                    }
                }
                else
                {
                    Approach(to, dt);
                    Play("walk");
                }
                break;

            case State.Windup:
                // Telegraph: stand still and pulse red. The player has time to dodge or block.
                Play("idle");
                if (stateTime >= WindupTime)
                {
                    SetMode(State.Strike);
                }
                break;

            case State.Strike:
                Play("attack", 2f);
                StrikeActive = stateTime >= 0.18f && stateTime <= 0.36f;
                if (stateTime >= StrikeTime)
                {
                    SetMode(State.Recover);
                }
                break;

            case State.Recover:
                StrikeActive = false;
                Play("idle");
                if (stateTime >= RecoverTime)
                {
                    cooldown = Random.Range(0.3f, 0.9f);
                    SetMode(State.Chase);
                }
                break;

            case State.Hurt:
                Play("hurt");
                hurtTimer -= dt;
                if (hurtTimer <= 0f)
                {
                    cooldown = 0.5f;
                    SetMode(State.Chase);
                }
                break;
        }
    }

    /// <summary>A player hit. Interrupts windup and strike.</summary>
    public void TakeHit(int damage, float knockX)
    {
        if (Dead)
        {
            return;
        }
        Hp -= damage;
        flashTime = 0.12f;
        Pos.x += knockX;
        StrikeActive = false;

        if (Hp <= 0)
        {
            Hp = 0;
            Dead = true;
            Mode = State.Dead;
            stateTime = 0f;
            Play("dead", 1f, true);
            return;
        }
        Mode = State.Hurt;
        stateTime = 0f;
        hurtTimer = 0.22f;
        Play("hurt", 1.2f, true);
    }

    void Approach(Vector2 to, float dt)
    {
        Vector2 dir = new Vector2(to.x, to.y * 0.7f);
        if (dir.sqrMagnitude < 0.0001f)
        {
            return;
        }
        Pos += dir.normalized * speed * dt;
    }

    void SetMode(State s)
    {
        if (Mode == s)
        {
            return;
        }
        Mode = s;
        stateTime = 0f;
        if (s == State.Strike)
        {
            StrikeResolved = false;
        }
    }

    protected override Color TintNow()
    {
        if (Mode == State.Windup)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(stateTime * 28f);
            return Color.Lerp(baseTint, new Color(1f, 0.25f, 0.2f), pulse);
        }
        return baseTint;
    }
}
