using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The player's knight. Light 3-hit combo, a charged heavy strike, block, and a dodge roll with i-frames.
/// GameSession resolves the damage, using the hit window fields below.
/// </summary>
public class Hero : Actor
{
    public enum State { Free, Attack, Heavy, Block, Dodge, Hurt, Dead }

    public readonly HeroDef Def;
    public State Mode { get; private set; }

    float stateTime;
    float comboTimer;      // time left to chain the next light hit
    int comboStep;         // 1..3 while a combo is live
    float chargeTime;
    float dodgeCooldown;
    float hurtTimer;
    Vector2 dodgeDir;
    bool queued;           // attack pressed during a swing, play the next step after it

    string swingAnim = "idle";
    float swingSpeed = 1f;
    float swingDuration;
    float hitStart;
    float hitEnd;

    // Current swing data, read by GameSession.
    public int SwingDamage;
    public float SwingReach;
    public float SwingKnock;
    public readonly HashSet<Enemy> SwingHits = new HashSet<Enemy>();

    public Hero(Transform parent, HeroDef def, Vector2 start)
        : base(def.Name, parent, 201, 1.35f)
    {
        Def = def;
        Pos = start;
        MaxHp = def.MaxHp;
        Hp = MaxHp;

        string p = "Characters/" + def.Key + "/";
        AddAnim("idle", p + "idle", 6f, true);
        AddAnim("walk", p + "walk", 10f, true);
        AddAnim("run", p + "run", 14f, true);
        AddAnim("attack1", p + "attack1", 12f, false);
        AddAnim("attack2", p + "attack2", 12f, false);
        AddAnim("attack3", p + "attack3", 12f, false);
        AddAnim("defend", p + "defend", 10f, false);
        AddAnim("hurt", p + "hurt", 12f, false);
        AddAnim("dead", p + "dead", 8f, false);

        Mode = State.Free;
        Play("idle");
        Tick(0f);
    }

    public bool ActiveHit
    {
        get
        {
            return (Mode == State.Attack || Mode == State.Heavy) && stateTime >= hitStart && stateTime <= hitEnd;
        }
    }

    public bool Invulnerable
    {
        get { return Mode == State.Dodge || Dead; }
    }

    public bool Blocking
    {
        get { return Mode == State.Block; }
    }

    public void Update(float dt, FrameInput input, Vector2 min, Vector2 max)
    {
        stateTime += dt;
        if (dodgeCooldown > 0f)
        {
            dodgeCooldown -= dt;
        }
        if (Mode == State.Free || Mode == State.Block)
        {
            if (comboTimer > 0f)
            {
                comboTimer -= dt;
            }
            else
            {
                comboStep = 0;
            }
        }

        switch (Mode)
        {
            case State.Dead:
                Play("dead");
                break;

            case State.Hurt:
                Play("hurt");
                if (stateTime >= 0.35f)
                {
                    SetMode(State.Free);
                }
                break;

            case State.Dodge:
                MoveBy(dodgeDir, 7.2f, dt, min, max);
                Play("run", 1.4f);
                if (stateTime >= 0.36f)
                {
                    SetMode(State.Free);
                }
                break;

            case State.Attack:
            case State.Heavy:
                if (input.attackTap && Mode == State.Attack)
                {
                    queued = true;
                }
                Play(swingAnim, swingSpeed);
                if (stateTime >= swingDuration)
                {
                    if (Mode == State.Attack && queued)
                    {
                        queued = false;
                        StartLight(comboStep >= 3 ? 1 : comboStep + 1);
                    }
                    else
                    {
                        if (Mode == State.Attack)
                        {
                            comboTimer = 0.4f;
                        }
                        queued = false;
                        SetMode(State.Free);
                    }
                }
                break;

            default:   // Free and Block
                HandleGround(dt, input, min, max);
                break;
        }

        Pos.x = Mathf.Clamp(Pos.x, min.x, max.x);
        Pos.y = Mathf.Clamp(Pos.y, min.y, max.y);
    }

    void HandleGround(float dt, FrameInput input, Vector2 min, Vector2 max)
    {
        if (input.heavyReleased)
        {
            bool full = chargeTime >= 0.45f;
            chargeTime = 0f;
            StartHeavy(full);
            return;
        }
        if (input.heavyHeld)
        {
            chargeTime += dt;
        }
        if (input.attackTap)
        {
            int next = (comboTimer > 0f && comboStep > 0 && comboStep < 3) ? comboStep + 1 : 1;
            StartLight(next);
            return;
        }
        if (input.dodgeTap && dodgeCooldown <= 0f)
        {
            StartDodge(input.move);
            return;
        }
        if (input.blockHeld && !input.heavyHeld)
        {
            SetMode(State.Block);
            Play("defend");
            return;
        }

        SetMode(State.Free);
        if (input.move.sqrMagnitude > 0.01f)
        {
            MoveBy(input.move, Def.Speed, dt, min, max);
            if (Mathf.Abs(input.move.x) > 0.15f)
            {
                Facing = input.move.x > 0f ? 1 : -1;
            }
            Play("walk", input.heavyHeld ? 0.6f : 1f);
        }
        else
        {
            Play("idle");
        }
    }

    void MoveBy(Vector2 dir, float speed, float dt, Vector2 min, Vector2 max)
    {
        // Depth (y) moves a little slower than sideways, which reads as 3/4 perspective.
        Pos += new Vector2(dir.x, dir.y * 0.7f) * speed * dt;
        Pos.x = Mathf.Clamp(Pos.x, min.x, max.x);
        Pos.y = Mathf.Clamp(Pos.y, min.y, max.y);
    }

    void StartLight(int step)
    {
        comboStep = step;
        comboTimer = 0f;
        if (step == 1)
        {
            BeginSwing("attack1", 1, 1.5f, 0.35f, 0.10f, 0.30f, 1f, State.Attack);
        }
        else if (step == 2)
        {
            BeginSwing("attack2", 1, 1.6f, 0.35f, 0.08f, 0.26f, 1f, State.Attack);
        }
        else
        {
            // Third hit is the finisher: harder and more knockback.
            BeginSwing("attack3", 2, 1.8f, 0.8f, 0.12f, 0.32f, 1f, State.Attack);
        }
    }

    void StartHeavy(bool full)
    {
        comboStep = 0;
        comboTimer = 0f;
        BeginSwing("attack3", full ? 3 : 1, 2.0f, 1.0f, 0.28f, 0.50f, 0.6f, State.Heavy);
    }

    void StartDodge(Vector2 move)
    {
        dodgeDir = move.sqrMagnitude > 0.01f ? move.normalized : new Vector2(Facing, 0f);
        if (Mathf.Abs(dodgeDir.x) > 0.1f)
        {
            Facing = dodgeDir.x > 0f ? 1 : -1;
        }
        dodgeCooldown = 0.75f;
        SetMode(State.Dodge);
        Play("run", 1.4f, true);
    }

    void BeginSwing(string anim, int damage, float reach, float knock, float hitFrom, float hitTo, float speed, State mode)
    {
        Mode = mode;
        stateTime = 0f;
        SwingDamage = damage;
        SwingReach = reach;
        SwingKnock = knock;
        hitStart = hitFrom;
        hitEnd = hitTo;
        SwingHits.Clear();
        swingAnim = anim;
        swingSpeed = speed;
        swingDuration = Anims[anim].Duration / speed;
        queued = false;
        Play(anim, speed, true);
    }

    /// <summary>A hit that got through. Interrupts whatever the hero was doing.</summary>
    public void TakeDamage(int damage, float knockX)
    {
        if (Dead)
        {
            return;
        }
        Hp -= damage;
        flashTime = 0.15f;
        Pos.x += knockX;
        queued = false;
        comboStep = 0;
        comboTimer = 0f;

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
        Play("hurt", 1f, true);
    }

    /// <summary>A hit stopped by the shield. No damage, a small push.</summary>
    public void Blocked(float knockX)
    {
        Pos.x += knockX;
    }

    void SetMode(State s)
    {
        if (Mode != s)
        {
            Mode = s;
            stateTime = 0f;
        }
    }
}
