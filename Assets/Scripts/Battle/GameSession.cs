using System.Collections.Generic;
using UnityEngine;

public enum Outcome
{
    None,
    Won,
    Lost
}

/// <summary>
/// One fight in one world: spawns enemies, resolves hits both ways, decides win or lose.
/// Impact feedback: hit-stop (a few frozen frames), screen shake, and flashes on the sprites.
/// </summary>
public class GameSession
{
    const int MaxAlive = 4;

    public readonly WorldDef World;
    public readonly Stage Arena;
    public readonly Hero Player;
    public readonly List<Enemy> Enemies = new List<Enemy>();
    public Outcome Result { get; private set; }
    public float ResultAge { get; private set; }
    public int Kills { get; private set; }
    public bool Frozen;    // true during intro/outro: animate only, no combat

    readonly Queue<bool> queue = new Queue<bool>();   // true = goblin
    readonly Camera cam;
    float spawnTimer = 0.8f;
    float hitStop;
    float shake;

    public GameSession(WorldDef world, HeroDef heroDef, Camera camera)
    {
        World = world;
        cam = camera;
        Arena = new Stage(world);
        Player = new Hero(Arena.Root, heroDef, new Vector2(-5.2f, -2.4f));
        Lighting.AddLantern(Arena.Root);

        int goblins = Mathf.RoundToInt(world.enemyCount * world.goblinPercent / 100f);
        List<bool> kinds = new List<bool>();
        for (int i = 0; i < world.enemyCount; i++)
        {
            kinds.Add(i < goblins);
        }
        for (int i = kinds.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            bool t = kinds[i];
            kinds[i] = kinds[j];
            kinds[j] = t;
        }
        foreach (bool g in kinds)
        {
            queue.Enqueue(g);
        }
    }

    public int Remaining
    {
        get { return queue.Count + AliveCount(); }
    }

    public void Update(float frameDt, FrameInput input)
    {
        float dt = frameDt;
        if (hitStop > 0f)
        {
            hitStop -= frameDt;
            dt = 0f;
        }

        if (Frozen)
        {
            dt = 0f;
        }

        if (Result == Outcome.None)
        {
            if (!Frozen)
            {
                Vector2 min = new Vector2(Stage.MinX, Stage.MinY);
                Vector2 max = new Vector2(Stage.MaxX, Stage.MaxY);
                Player.Update(dt, input, min, max);
                ResolveHeroSwing();
                UpdateEnemies(dt, min, max);
                Separate();
                ResolveEnemyStrikes();
                Spawn(dt);
                CheckEnd();
            }
        }
        else
        {
            ResultAge += frameDt;
        }

        Player.Tick(dt);
        for (int i = 0; i < Enemies.Count; i++)
        {
            Enemies[i].Tick(dt);
        }
        Cleanup();
        Fx.Tick(frameDt);
        Lighting.Tick();
        Lighting.FollowLantern(Player.Pos);
        UpdateShake(frameDt);
    }

    void ResolveHeroSwing()
    {
        if (!Player.ActiveHit)
        {
            return;
        }
        for (int i = 0; i < Enemies.Count; i++)
        {
            Enemy e = Enemies[i];
            if (e.Dead || Player.SwingHits.Contains(e))
            {
                continue;
            }
            float dx = (e.Pos.x - Player.Pos.x) * Player.Facing;   // positive = in front
            float dy = Mathf.Abs(e.Pos.y - Player.Pos.y);
            if (dx < -0.2f || dx > Player.SwingReach || dy > 0.5f)
            {
                continue;
            }

            Player.SwingHits.Add(e);
            bool killing = e.Hp <= Player.SwingDamage;
            e.TakeHit(Player.SwingDamage, Player.Facing * Player.SwingKnock);
            hitStop = Mathf.Max(hitStop, killing ? 0.09f : 0.05f);
            Shake(killing ? 0.10f : 0.05f);
            if (e.Dead)
            {
                Kills++;
            }
        }
    }

    void UpdateEnemies(float dt, Vector2 min, Vector2 max)
    {
        for (int i = 0; i < Enemies.Count; i++)
        {
            Enemy e = Enemies[i];
            e.Update(dt, Player.Pos);
            e.Pos = new Vector2(Mathf.Clamp(e.Pos.x, min.x, max.x), Mathf.Clamp(e.Pos.y, min.y, max.y));
        }
    }

    void Separate()
    {
        for (int i = 0; i < Enemies.Count; i++)
        {
            for (int j = i + 1; j < Enemies.Count; j++)
            {
                Enemy a = Enemies[i];
                Enemy b = Enemies[j];
                if (a.Dead || b.Dead)
                {
                    continue;
                }
                float dx = a.Pos.x - b.Pos.x;
                float dy = a.Pos.y - b.Pos.y;
                if (Mathf.Abs(dx) < 0.6f && Mathf.Abs(dy) < 0.3f)
                {
                    float push = (dx >= 0f ? 1f : -1f) * 0.02f;
                    a.Pos.x += push;
                    b.Pos.x -= push;
                }
            }
        }
    }

    void ResolveEnemyStrikes()
    {
        for (int i = 0; i < Enemies.Count; i++)
        {
            Enemy e = Enemies[i];
            if (!e.StrikeActive || e.StrikeResolved || e.Dead)
            {
                continue;
            }
            float dx = Player.Pos.x - e.Pos.x;
            if (Mathf.Abs(dx) > e.Reach + 0.25f || Mathf.Abs(Player.Pos.y - e.Pos.y) > 0.5f)
            {
                continue;
            }

            e.StrikeResolved = true;
            if (Player.Invulnerable)
            {
                continue;   // dodged
            }
            // Blocking works when the shield faces the enemy.
            if (Player.Blocking && Player.Facing == -e.Facing)
            {
                Player.Blocked(-e.Facing * 0.12f);
                Shake(0.04f);
                hitStop = Mathf.Max(hitStop, 0.03f);
                continue;
            }
            Player.TakeDamage(e.Damage, e.Facing * 0.4f);
            Shake(0.18f);
            hitStop = Mathf.Max(hitStop, 0.07f);
        }
    }

    void Spawn(float dt)
    {
        if (queue.Count == 0)
        {
            return;
        }
        spawnTimer -= dt;
        if (spawnTimer > 0f || AliveCount() >= MaxAlive)
        {
            return;
        }
        bool goblin = queue.Dequeue();
        // Appear on the side away from the hero.
        float x = Player.Pos.x < 0f ? 7.0f : -7.0f;
        float y = Random.Range(Stage.MinY, Stage.MaxY);
        Enemies.Add(new Enemy(Arena.Root, goblin, new Vector2(x, y)));
        spawnTimer = Random.Range(1.2f, 2.0f);
    }

    int AliveCount()
    {
        int n = 0;
        for (int i = 0; i < Enemies.Count; i++)
        {
            if (!Enemies[i].Dead)
            {
                n++;
            }
        }
        return n;
    }

    void CheckEnd()
    {
        if (Player.Dead)
        {
            Result = Outcome.Lost;
            ResultAge = 0f;
        }
        else if (queue.Count == 0 && AliveCount() == 0)
        {
            Result = Outcome.Won;
            ResultAge = 0f;
        }
    }

    void Cleanup()
    {
        for (int i = Enemies.Count - 1; i >= 0; i--)
        {
            if (Enemies[i].CorpseDone)
            {
                // The fallen enemy puffs away in smoke instead of vanishing.
                Fx.SmokeBurst(Arena.Root, Enemies[i].Pos, 1.4f, 300);
                Enemies[i].Remove();
                Enemies.RemoveAt(i);
            }
        }
    }

    void Shake(float amount)
    {
        shake = Mathf.Max(shake, amount);
    }

    void UpdateShake(float dt)
    {
        if (cam == null)
        {
            return;
        }
        if (shake > 0f)
        {
            shake = Mathf.Max(0f, shake - dt * 0.9f);
            cam.transform.localPosition = new Vector3(
                Random.Range(-1f, 1f) * shake,
                Random.Range(-1f, 1f) * shake,
                -10f);
        }
        else
        {
            cam.transform.localPosition = new Vector3(0f, 0f, -10f);
        }
    }

    public void Dispose()
    {
        if (cam != null)
        {
            cam.transform.localPosition = new Vector3(0f, 0f, -10f);
        }
        Fx.Clear();
        Lighting.Clear();
        Arena.Dispose();
    }
}
