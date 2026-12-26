using System.Collections.Generic;
using UnityEngine;

/// <summary>Playable character stats and look.</summary>
public class HeroDef
{
    public string name;
    public string title;
    public string description;
    public int maxHp;
    public float moveSpeed;
    public float attackCooldown;
    public Color primary;
    public Color secondary;
    public Color skin;
    public bool knight;

    public static readonly List<HeroDef> All = new List<HeroDef>
    {
        new HeroDef
        {
            name = "Sir Aldric",
            title = "Knight of Oakmere",
            description = "Steady and strong. Six hearts, a shield and a sword that never wavers.",
            maxHp = 6,
            moveSpeed = 4.0f,
            attackCooldown = 0.55f,
            primary = new Color(0.62f, 0.68f, 0.78f),
            secondary = new Color(0.18f, 0.3f, 0.72f),
            skin = new Color(0.95f, 0.8f, 0.66f),
            knight = true
        },
        new HeroDef
        {
            name = "Kaede",
            title = "Shadow of the Pines",
            description = "Quick and fragile. Four hearts, a dagger and a dancer's speed.",
            maxHp = 4,
            moveSpeed = 5.6f,
            attackCooldown = 0.32f,
            primary = new Color(0.14f, 0.13f, 0.18f),
            secondary = new Color(0.65f, 0.12f, 0.18f),
            skin = new Color(0.9f, 0.74f, 0.6f),
            knight = false
        }
    };
}
