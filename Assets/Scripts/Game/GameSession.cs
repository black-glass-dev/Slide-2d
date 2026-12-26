using System.Collections.Generic;
using UnityEngine;

/// <summary>One playthrough of a world: builds it, spawns waves of enemies and decides win/lose.</summary>
public class GameSession
{
    public enum State { Running, Won, Lost }

    const int MaxAlive = 5;
    const float SpawnRadius = 15f;

    public State Current { get; private set; }
    public bool Running { get { return Current == State.Running; } }
    public float SinceEnd { get; private set; }
    public float Elapsed { get; private set; }
    public int Kills { get; private set; }
    public Hero Player { get; private set; }
    public WorldSettings World { get; private set; }
    public readonly List<Enemy> Enemies = new List<Enemy>();
    public string Message { get; private set; }
    public float MessageTime { get; private set; }

    public int Remaining { get { return toSpawn + AliveCount(); } }

    Transform root;
    int toSpawn;
    float spawnTimer;
    bool lowHpWarned;

    public GameSession(WorldSettings world, HeroDef heroDef)
    {
        World = world;
        Current = State.Running;

        GameObject rootGo = new GameObject("Session");
        root = rootGo.transform;

        WorldBuilder.Build(world, root);
        Player = Hero.Spawn(root, heroDef, this);

        toSpawn = world.enemyCount;
        spawnTimer = 1.5f;
        Say(Themes.Intro(world.theme), 7f);
    }

    public void Tick(float dt)
    {
        Elapsed += dt;
        if (MessageTime > 0f)
        {
            MessageTime -= dt;
        }

        Player.Tick(dt);

        for (int i = Enemies.Count - 1; i >= 0; i--)
        {
            Enemy e = Enemies[i];
            if (!e.Tick(dt))
            {
                Enemies.RemoveAt(i);
                Object.Destroy(e.gameObject);
            }
        }

        if (!Running)
        {
            SinceEnd += dt;
            return;
        }

        if (toSpawn > 0 && AliveCount() < MaxAlive)
        {
            spawnTimer -= dt;
            if (spawnTimer <= 0f)
            {
                SpawnOne();
                spawnTimer = Mathf.Max(0.7f, 1.6f - Kills * 0.05f);
            }
        }

        if (toSpawn == 0 && AliveCount() == 0)
        {
            Current = State.Won;
            SinceEnd = 0f;
            Say(Themes.Outro(World.theme), 8f);
        }
    }

    public void OnEnemyKilled(Enemy enemy)
    {
        Kills++;
        if (Kills == 1)
        {
            Say("The first one falls. Keep your guard up.", 3f);
        }
    }

    public void OnHeroHurt(int hp, int maxHp)
    {
        if (!lowHpWarned && hp <= Mathf.Max(1, maxHp / 3))
        {
            lowHpWarned = true;
            Say("Stay strong. The village is counting on you.", 4f);
        }
    }

    public void OnHeroDied()
    {
        Current = State.Lost;
        SinceEnd = 0f;
        Say("Darkness takes the field, but dawn always returns. Rise again.", 5f);
    }

    public void Dispose()
    {
        if (root != null)
        {
            Object.Destroy(root.gameObject);
        }
    }

    void SpawnOne()
    {
        toSpawn--;
        float angle = Random.Range(0f, Mathf.PI * 2f);
        Vector3 pos = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * SpawnRadius;
        bool goblin = Random.Range(0, 100) < World.goblinPercent;
        Enemies.Add(Enemy.Spawn(root, pos, goblin, Player, this));
    }

    int AliveCount()
    {
        int count = 0;
        for (int i = 0; i < Enemies.Count; i++)
        {
            if (Enemies[i].IsAlive)
            {
                count++;
            }
        }
        return count;
    }

    void Say(string text, float seconds)
    {
        Message = text;
        MessageTime = seconds;
    }
}
