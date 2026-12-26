/// <summary>The three knight variants from the craftpix knight pack. Knight 1 is the default hero.</summary>
public class HeroDef
{
    public string Key;      // art folder under Art/Characters/
    public string Name;
    public string Blurb;
    public int MaxHp;
    public float Speed;     // world units per second

    public static readonly HeroDef[] All =
    {
        new HeroDef { Key = "knight1", Name = "Sir Aldric", Blurb = "Balanced. Steady shield, reliable blade.", MaxHp = 8, Speed = 3.2f },
        new HeroDef { Key = "knight2", Name = "Sir Bran", Blurb = "Heavy armour. Tougher, a little slower.", MaxHp = 10, Speed = 2.7f },
        new HeroDef { Key = "knight3", Name = "Sir Corin", Blurb = "Light and quick. Fragile but fast.", MaxHp = 6, Speed = 3.8f },
    };
}
