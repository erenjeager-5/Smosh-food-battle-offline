using System;
using System.Collections.Generic;
using UnityEngine;

// All the hand-built looks of the Donut Time Warp: scenery per era, enemy costumes, trap props and weapons.
// Scenery is drawn standing on the origin. Costumes are drawn in "enemy units": feet at y=0, top at y=1, facing +z.
public static class FBEraArt
{
    static Color H(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }
    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    static Vector2 P(float x, float y) { return new Vector2(x, y); }

    static readonly Color Bone = H("F3E6C8"), Stone = H("8D8078"), StoneD = H("6A5F5B"), Moss = H("7C9440"), Lava = H("FF7A1A"), LavaY = H("FFC53A"),
        Sand = H("E6C07A"), SandD = H("C39653"), Gold = H("FFC93C"), Blue = H("2467B5"), Teal = H("2BB5A5"), Red = H("D8383A"), Wood = H("8A5A34"), WoodD = H("5F3C22"),
        Castle = H("9A9AA6"), CastleD = H("74747F"), Iron = H("B9C3D0"), IronD = H("5C6672"), Green = H("4E9A45"), Cactus = H("4FA35A"), Rock = H("C2623A"), RockD = H("96452A"),
        Steel = H("3A4666"), SteelD = H("232B45"), Neon = H("35E6FF"), Pink = H("FF4FC3"), Purple = H("7A3FC4"), PurpleD = H("46237A"), Brass = H("D9A441"), White = H("F7F7FF"), Black = H("26222B");

    public static readonly Dictionary<string, string[]> Small = new Dictionary<string, string[]>
    {
        {"stone", new[] {"rock", "bones", "mushroom", "fern", "skull"}}, {"egypt", new[] {"urn", "stump", "scarab", "sandrock"}},
        {"medieval", new[] {"barrel", "hay", "bush", "shieldstand"}}, {"west", new[] {"cowskull", "barrel", "cactusS", "wheel"}},
        {"future", new[] {"crate", "holo", "cable"}}, {"rift", new[] {"gear", "crystal", "hourglass", "skull", "urn"}},
    };
    public static readonly Dictionary<string, string[]> Tall = new Dictionary<string, string[]>
    {
        {"stone", new[] {"menhir", "rib", "trilithon", "totem", "menhir"}}, {"egypt", new[] {"pillar", "obelisk", "palm", "brokenpillar", "jackal"}},
        {"medieval", new[] {"banner", "pine", "wallseg", "pine", "torch"}}, {"west", new[] {"cactus", "fence", "post", "cactus", "spire"}},
        {"future", new[] {"pylon", "rack", "antenna", "pylon"}}, {"rift", new[] {"clock", "pillar", "menhir", "pylon", "banner", "cactus"}},
    };
    public static readonly Dictionary<string, string[]> Land = new Dictionary<string, string[]>
    {
        {"stone", new[] {"volcano", "mammoth", "henge"}}, {"egypt", new[] {"pyramid", "sphinx", "temple"}},
        {"medieval", new[] {"castle", "windmill", "tower"}}, {"west", new[] {"saloon", "watertower", "mesa"}},
        {"future", new[] {"city", "dish", "reactor"}}, {"rift", new[] {"bigclock", "pyramid", "castle", "volcano", "saloon", "city"}},
    };

    public static readonly HashSet<string> Hats = new HashSet<string> { "crown", "jester", "conehat", "cowboy", "sheriff", "genie", "catapult", "helmet" };

    static void Flame(FBMesh b, float x, float y, float z, float s)
    {
        b.Col(Lava, true).Cyl(x, y, z, 0.26f * s, 0f, 0.8f * s, 6).Cyl(x + 0.14f * s, y, z + 0.08f * s, 0.16f * s, 0f, 0.5f * s, 5);
        b.Col(LavaY, true).Cyl(x - 0.12f * s, y, z - 0.12f * s, 0.15f * s, 0f, 0.55f * s, 5);
    }

    static void Donut(FBMesh b, Vector3 o, float R, float r, Color dough, Color icing)
    {
        b.Push(o, Quaternion.Euler(90f, 0f, 0f), Vector3.one);
        b.Col(dough).Torus(Vector3.zero, R, r, 20, 8);
        b.Col(icing).Torus(V(0, r * 0.28f, 0), R, r * 0.86f, 20, 8).Torus(V(0, -r * 0.28f, 0), R, r * 0.86f, 20, 8);
        b.Pop();
    }

    // Draws a prop. Roughly: small < 1 m, tall 1.5-3 m, landmarks 6-12 m.
    public static void Prop(FBMesh b, string kind, Func<float, float, float> R)
    {
        int seed = (int)R(1, 9999);
        switch (kind)
        {
            // ---- Stone Age
            case "rock": b.Col(Stone).Ball(0, 0.15f, 0, 0.5f, 7, 0.3f, seed).Col(Moss).Ball(0.25f, 0.1f, -0.2f, 0.28f, 6, 0.3f, seed + 1); break;
            case "sandrock": b.Col(SandD).Ball(0, 0.1f, 0, 0.5f, 7, 0.3f, seed).Col(Sand).Ball(0.4f, 0.05f, 0.1f, 0.25f, 6, 0.3f, seed + 1); break;
            case "bones":
                b.Col(Bone);
                foreach (float a in new[] { 20f, 100f }) { b.Push(V(0, 0.13f, 0), a); b.Rod(V(-0.5f, 0, 0), V(0.5f, 0, 0), 0.07f); foreach (float s in new[] { -1f, 1f }) b.Ball(0.5f * s, 0.04f, 0.07f, 0.11f, 6).Ball(0.5f * s, 0.04f, -0.07f, 0.11f, 6); b.Pop(); }
                break;
            case "mushroom":
                for (int i = 0; i < 3; i++) { float s = 0.6f + 0.35f * i, x = -0.35f + 0.35f * i, z = i == 1 ? 0.2f : -0.1f; b.Col(Bone).Cyl(x, 0, z, 0.09f * s, 0.07f * s, 0.4f * s, 6).Col(Red).Cyl(x, 0.36f * s, z, 0.3f * s, 0.05f, 0.24f * s, 8).Col(White).Ball(x, 0.5f * s, z - 0.16f * s, 0.05f * s, 5); }
                break;
            case "fern":
                for (int i = 0; i < 7; i++) { b.Push(Vector3.zero, i * 51f); b.Col(i % 2 == 0 ? Green : Moss).Horn(0.09f, 0.01f, V(0, 0, 0), V(0.25f, 0.45f, 0), V(0.6f, 0.55f, 0), V(0.85f, 0.3f, 0)); b.Pop(); }
                break;
            case "skull":
                b.Col(Bone).Ball(V(0, 0.42f, 0), V(0.42f, 0.38f, 0.4f), 8).Box(0, 0.14f, -0.22f, 0.42f, 0.2f, 0.26f);
                b.Col(Black).Ball(-0.16f, 0.42f, -0.32f, 0.11f, 6).Ball(0.16f, 0.42f, -0.32f, 0.11f, 6);
                b.Col(Bone).Horn(0.1f, 0.02f, V(0.35f, 0.5f, 0), V(0.65f, 0.6f, -0.05f), V(0.75f, 0.9f, -0.1f)).Horn(0.1f, 0.02f, V(-0.35f, 0.5f, 0), V(-0.65f, 0.6f, -0.05f), V(-0.75f, 0.9f, -0.1f));
                break;
            case "menhir": b.Col(Stone).Box(V(0, 1.1f, 0), V(1f, 2.4f, 0.7f), 0.7f).Col(StoneD).Box(0.5f, 0.35f, -0.1f, 0.5f, 0.8f, 0.5f, 0.6f).Col(Lava, true).Box(0, 1.5f, -0.33f, 0.36f, 0.07f, 0.1f).Box(0, 1.3f, -0.36f, 0.07f, 0.4f, 0.1f); break;
            case "rib":
                b.Col(Bone);
                for (int i = 0; i < 3; i++) foreach (float s in new[] { -1f, 1f }) b.Horn(0.15f, 0.03f, V(0.9f * s, 0, i * 0.6f - 0.6f), V(1.05f * s, 1.1f, i * 0.6f - 0.6f), V(0.7f * s, 1.9f, i * 0.6f - 0.6f), V(0.15f * s, 2.2f, i * 0.6f - 0.6f));
                break;
            case "trilithon": b.Col(Stone).Box(-0.75f, 1f, 0, 0.55f, 2f, 0.55f, 0.85f).Box(0.75f, 1f, 0, 0.55f, 2f, 0.55f, 0.85f).Col(StoneD).Box(0, 2.2f, 0, 2.4f, 0.45f, 0.65f).Col(Moss).Box(0.3f, 2.45f, 0, 1.1f, 0.1f, 0.6f); break;
            case "totem":
                for (int i = 0; i < 3; i++) { b.Col(i == 1 ? Red : i == 0 ? Wood : Teal).Cyl(0, i * 0.75f, 0, 0.42f, 0.42f, 0.74f, 8).Col(White).Box(-0.15f, i * 0.75f + 0.48f, -0.4f, 0.16f, 0.16f, 0.08f).Box(0.15f, i * 0.75f + 0.48f, -0.4f, 0.16f, 0.16f, 0.08f).Col(Black).Box(0, i * 0.75f + 0.2f, -0.4f, 0.4f, 0.1f, 0.08f); }
                b.Col(Gold).Horn(0.12f, 0.03f, V(0.35f, 1.9f, 0), V(0.9f, 2.2f, 0)).Horn(0.12f, 0.03f, V(-0.35f, 1.9f, 0), V(-0.9f, 2.2f, 0));
                break;
            case "volcano":
                b.Col(StoneD).Cyl(0, 0, 0, 5f, 1.6f, 6.5f, 11).Col(Lava, true).Cyl(0, 6.2f, 0, 1.35f, 1.1f, 0.45f, 11);
                for (int i = 0; i < 5; i++) { b.Push(Vector3.zero, i * 72f + 15f); b.Col(i % 2 == 0 ? Lava : LavaY, true).Horn(0.28f, 0.1f, V(1.6f, 6.5f, 0), V(2.5f, 4.9f, 0.1f), V(3.3f, 3.2f, -0.1f), V(4.4f, 1.1f, 0.2f)); b.Pop(); }
                b.Col(H("5A5560")).Ball(0.4f, 8f, 0, 1f, 8, 0.25f, seed).Ball(1.3f, 9.2f, 0.3f, 1.4f, 8, 0.25f, seed + 1);
                break;
            case "mammoth":
                var fur = H("7B4A2B");
                b.Col(fur).Ball(V(0, 3.2f, 0), V(2.6f, 1.9f, 1.7f), 10, 0.06f).Ball(V(-2.6f, 4.2f, 0), V(1.35f, 1.35f, 1.2f), 9).Ball(V(-2.5f, 5.4f, 0), V(0.8f, 0.6f, 0.8f), 7);
                foreach (float x in new[] { -1.5f, 1.5f }) foreach (float z in new[] { -0.9f, 0.9f }) b.Cyl(x, 0, z, 0.55f, 0.65f, 2.4f, 7);
                b.Horn(0.5f, 0.2f, V(-3.7f, 4f, 0), V(-4.4f, 2.8f, 0), V(-4.5f, 1.5f, 0), V(-5.1f, 1.1f, 0));
                foreach (float z in new[] { -0.7f, 0.7f }) b.Col(Bone).Horn(0.25f, 0.05f, V(-3.5f, 3.4f, z), V(-4.6f, 2.5f, z * 1.5f), V(-5.6f, 2.8f, z * 1.4f), V(-6f, 3.8f, z)).Col(Black).Ball(-3.6f, 4.6f, z, 0.15f, 5);
                break;
            case "henge":
                for (int i = 0; i < 7; i++) { b.Push(Quaternion.Euler(0, i * 51.4f, 0) * V(0, 0, 3.4f), i * 51.4f, 1.5f); Prop(b, "trilithon", R); b.Pop(); }
                b.Col(Lava, true).Cyl(0, 0, 0, 1.2f, 1f, 0.3f, 8); Flame(b, 0, 0.3f, 0, 2.4f);
                break;

            // ---- Ancient Egypt
            case "urn": b.Col(Rock).Cyl(0, 0, 0, 0.22f, 0.4f, 0.4f, 9).Cyl(0, 0.4f, 0, 0.4f, 0.2f, 0.35f, 9).Col(Blue).Cyl(0, 0.36f, 0, 0.42f, 0.42f, 0.1f, 9).Col(Gold).Cyl(0, 0.75f, 0, 0.26f, 0.26f, 0.1f, 9); break;
            case "stump": b.Col(Sand).Cyl(0, 0, 0, 0.5f, 0.46f, 0.6f, 9).Col(SandD).Cyl(0, 0.6f, 0, 0.4f, 0.2f, 0.16f, 7).Box(0.7f, 0.15f, -0.1f, 0.4f, 0.3f, 0.4f); break;
            case "scarab": b.Col(Teal).Ball(V(0, 0.25f, 0), V(0.4f, 0.28f, 0.5f), 8).Col(Gold).Ball(0, 0.22f, -0.5f, 0.2f, 7).Box(0, 0.5f, 0.05f, 0.05f, 0.06f, 0.8f); for (int i = -1; i <= 1; i++) b.Rod(V(-0.65f, 0, i * 0.3f), V(0.65f, 0, i * 0.3f), 0.05f); break;
            case "pillar":
                b.Col(SandD).Box(0, 0.15f, 0, 1.1f, 0.3f, 1.1f).Col(Sand).Cyl(0, 0.3f, 0, 0.42f, 0.36f, 2.1f, 10).Col(Blue).Cyl(0, 1.9f, 0, 0.41f, 0.41f, 0.16f, 10).Col(Red).Cyl(0, 0.7f, 0, 0.44f, 0.44f, 0.16f, 10);
                b.Col(Gold).Cyl(0, 2.4f, 0, 0.36f, 0.62f, 0.4f, 10).Col(SandD).Box(0, 2.9f, 0, 1.1f, 0.22f, 1.1f);
                break;
            case "brokenpillar": b.Col(SandD).Box(0, 0.15f, 0, 1.1f, 0.3f, 1.1f).Col(Sand).Cyl(0, 0.3f, 0, 0.42f, 0.4f, 1.1f, 10).Col(Red).Cyl(0, 0.7f, 0, 0.44f, 0.44f, 0.16f, 10).Col(Sand).Rod(V(0.7f, 0.36f, -0.4f), V(1.7f, 0.36f, 0.1f), 0.38f, 0.36f, 9); break;
            case "obelisk": b.Col(SandD).Box(0, 0.2f, 0, 1.1f, 0.4f, 1.1f).Col(Sand).Box(V(0, 1.6f, 0), V(0.7f, 2.5f, 0.7f), 0.7f).Col(Gold).Cyl(0, 2.85f, 0, 0.35f, 0f, 0.5f, 4); for (int i = 0; i < 4; i++) b.Col(i % 2 == 0 ? Blue : Red).Box(0, 0.8f + i * 0.45f, -0.33f + i * 0.02f, 0.26f, 0.2f, 0.06f); break;
            case "palm":
                b.Col(Wood).Horn(0.2f, 0.13f, V(0, 0, 0), V(0.15f, 1f, 0), V(0.1f, 1.9f, 0), V(0.3f, 2.7f, 0));
                for (int i = 0; i < 7; i++) { b.Push(V(0.3f, 2.7f, 0), i * 51.4f); b.Col(i % 2 == 0 ? Green : Moss).Horn(0.16f, 0.02f, V(0, 0, 0), V(0.6f, 0.3f, 0), V(1.2f, 0.1f, 0), V(1.5f, -0.45f, 0)); b.Pop(); }
                b.Col(WoodD).Ball(0.15f, 2.6f, -0.15f, 0.14f, 6).Ball(0.45f, 2.58f, -0.1f, 0.14f, 6);
                break;
            case "jackal":
                b.Col(SandD).Box(0, 0.3f, 0, 0.9f, 0.6f, 1.3f).Col(Black).Box(0, 1.15f, 0.15f, 0.5f, 1.1f, 0.6f, 0.8f).Ball(V(0, 1.9f, 0), V(0.28f, 0.3f, 0.34f), 7).Box(0, 1.82f, -0.4f, 0.2f, 0.18f, 0.42f, 0.8f).Box(-0.15f, 2.35f, 0.1f, 0.12f, 0.55f, 0.1f, 0.2f).Box(0.15f, 2.35f, 0.1f, 0.12f, 0.55f, 0.1f, 0.2f).Box(0, 0.75f, -0.3f, 0.5f, 0.2f, 0.6f);
                b.Col(Gold).Cyl(0, 1.5f, 0.1f, 0.4f, 0.32f, 0.16f, 8).Box(-0.1f, 1.95f, -0.3f, 0.08f, 0.06f, 0.05f).Box(0.1f, 1.95f, -0.3f, 0.08f, 0.06f, 0.05f);
                break;
            case "pyramid":
                for (int i = 0; i < 8; i++) b.Col(i % 2 == 0 ? Sand : SandD).Box(0, 0.45f + i * 0.9f, 0, 10f - i * 1.15f, 0.9f, 10f - i * 1.15f);
                b.Col(Gold).Cyl(0, 7.2f, 0, 1.1f, 0f, 1.4f, 4).Col(Black).Box(0, 1.1f, -5f, 1.5f, 2.2f, 0.3f);
                Donut(b, V(0, 3.4f, -4.1f), 0.75f, 0.3f, Wood, Gold);
                break;
            case "sphinx":
                b.Col(Sand).Box(0, 1f, 1f, 3f, 2f, 6f, 0.9f).Box(-0.9f, 0.4f, -3f, 0.8f, 0.8f, 2.8f).Box(0.9f, 0.4f, -3f, 0.8f, 0.8f, 2.8f).Box(0, 2.4f, -1.3f, 1.8f, 1.4f, 1.4f);
                b.Col(Blue).Box(0, 4f, -1.1f, 2.6f, 2.2f, 1.1f, 0.65f).Col(Gold).Box(0, 4.6f, -1.15f, 2.2f, 0.25f, 1.15f).Box(0, 3.7f, -1.15f, 2.6f, 0.25f, 1.15f);
                Donut(b, V(0, 3.9f, -1.8f), 0.6f, 0.3f, H("D9965A"), Gold);
                break;
            case "temple":
                b.Col(SandD).Box(0, 0.4f, 0, 9f, 0.8f, 5f).Col(Sand).Box(0, 5.2f, 0, 9f, 0.9f, 4.6f).Col(Gold).Box(0, 5.8f, 0, 9.3f, 0.25f, 4.9f).Col(Black).Box(0, 2.6f, 1.5f, 7f, 3.8f, 1f);
                for (int i = 0; i < 5; i++) { b.Push(V(-3.6f + i * 1.8f, 0.8f, -1.6f), 0f, 1.35f); Prop(b, "pillar", R); b.Pop(); }
                break;

            // ---- Medieval
            case "barrel": b.Col(Wood).Cyl(0, 0, 0, 0.32f, 0.4f, 0.42f, 9).Cyl(0, 0.42f, 0, 0.4f, 0.32f, 0.42f, 9).Col(IronD).Cyl(0, 0.2f, 0, 0.39f, 0.4f, 0.08f, 9).Cyl(0, 0.58f, 0, 0.4f, 0.39f, 0.08f, 9); break;
            case "hay": b.Col(Gold).Rod(V(-0.5f, 0.42f, 0), V(0.5f, 0.42f, 0), 0.42f, 0.42f, 10).Col(H("D9A030")).Rod(V(-0.52f, 0.42f, 0), V(0.52f, 0.42f, 0), 0.26f, 0.26f, 8).Col(Red).Torus(V(0, 0.42f, 0), 0.01f, 0.01f, 3, 3); break;
            case "bush": b.Col(Green).Ball(0, 0.35f, 0, 0.5f, 7, 0.15f, seed).Ball(0.45f, 0.25f, 0.1f, 0.35f, 7, 0.15f, seed + 1).Col(Pink).Ball(-0.2f, 0.7f, -0.3f, 0.08f, 5).Ball(0.3f, 0.55f, -0.3f, 0.08f, 5).Ball(0.05f, 0.4f, -0.5f, 0.08f, 5); break;
            case "shieldstand": b.Col(Wood).Rod(V(-0.3f, 0, 0.2f), V(0, 0.9f, 0), 0.05f).Rod(V(0.3f, 0, 0.2f), V(0, 0.9f, 0), 0.05f); b.Push(V(0, 0.55f, -0.08f)); b.Col(Blue).Plate(0.1f, P(-0.36f, 0.35f), P(0.36f, 0.35f), P(0.33f, -0.1f), P(0, -0.45f), P(-0.33f, -0.1f)).Pop(); b.Col(Gold).Star(V(0, 0.58f, -0.15f), 0.2f, 0.08f); break;
            case "banner": b.Col(WoodD).Cyl(0, 0, 0, 0.08f, 0.07f, 3f, 6).Rod(V(-0.5f, 2.8f, -0.05f), V(0.5f, 2.8f, -0.05f), 0.05f); b.Push(V(0, 2.1f, -0.1f)); b.Col(seed % 2 == 0 ? Red : Blue).Plate(0.06f, P(-0.45f, 0.7f), P(0.45f, 0.7f), P(0.45f, -0.6f), P(0, -0.95f), P(-0.45f, -0.6f)).Pop(); Donut(b, V(0, 2.2f, -0.15f), 0.2f, 0.08f, Gold, White); b.Col(Gold).Ball(0, 3.05f, 0, 0.13f, 6); break;
            case "pine": b.Col(WoodD).Cyl(0, 0, 0, 0.16f, 0.14f, 0.7f, 6); for (int i = 0; i < 3; i++) b.Col(i % 2 == 0 ? H("2F6B3A") : H("3C8246")).Cyl(0, 0.55f + i * 0.65f, 0, 0.95f - i * 0.24f, 0.1f, 1.05f, 8); break;
            case "wallseg": b.Col(Castle).Box(0, 0.75f, 0, 2.2f, 1.5f, 0.6f); for (int i = -1; i <= 1; i++) b.Col(CastleD).Box(i * 0.8f, 1.7f, 0, 0.5f, 0.4f, 0.6f); b.Col(H("84848F")).Box(-0.5f, 0.5f, -0.31f, 0.5f, 0.28f, 0.04f).Box(0.45f, 1f, -0.31f, 0.5f, 0.28f, 0.04f); break;
            case "torch": b.Col(IronD).Cyl(0, 0, 0, 0.22f, 0.05f, 0.2f, 6).Cyl(0, 0, 0, 0.05f, 0.05f, 1.5f, 6).Cyl(0, 1.45f, 0, 0.1f, 0.24f, 0.25f, 7); Flame(b, 0, 1.65f, 0, 0.8f); break;
            case "tower":
                b.Col(Castle).Cyl(0, 0, 0, 2f, 1.8f, 7f, 10).Col(CastleD).Cyl(0, 7f, 0, 1.8f, 2.3f, 0.7f, 10).Cyl(0, 7.7f, 0, 2.3f, 2.3f, 0.6f, 10).Col(Blue).Cyl(0, 8.2f, 0, 2.5f, 0f, 3.6f, 10).Col(LavaY, true).Box(0, 5f, -1.85f, 0.5f, 1f, 0.2f).Box(0.2f, 2.5f, -1.95f, 0.4f, 0.8f, 0.2f);
                b.Col(Red).Box(0.6f, 12.2f, 0, 1.2f, 0.6f, 0.06f).Col(WoodD).Cyl(0, 11.6f, 0, 0.06f, 0.06f, 1f, 5);
                break;
            case "castle":
                foreach (float x in new[] { -3.6f, 3.6f }) { b.Push(V(x, 0, 0), 0f, 0.8f); Prop(b, "tower", R); b.Pop(); }
                b.Col(Castle).Box(0, 2.2f, 0, 6f, 4.4f, 1.4f); for (int i = -2; i <= 2; i++) b.Col(CastleD).Box(i * 1.2f, 4.7f, 0, 0.7f, 0.7f, 1.4f);
                b.Col(Black).Box(0, 1.2f, -0.65f, 1.8f, 2.4f, 0.3f).Col(WoodD).Box(0, 0.1f, -2f, 1.8f, 0.2f, 2.8f);
                break;
            case "windmill":
                b.Col(White).Cyl(0, 0, 0, 1.9f, 1.3f, 5f, 8).Col(Red).Cyl(0, 5f, 0, 1.6f, 0f, 1.8f, 8).Col(WoodD).Box(0, 0.8f, -1.75f, 0.8f, 1.6f, 0.3f);
                for (int i = 0; i < 4; i++) { b.Push(V(0, 5f, -1.7f), Quaternion.Euler(0, 0, i * 90f + 25f), Vector3.one); b.Col(WoodD).Box(0, 1.8f, 0, 0.14f, 3.6f, 0.14f).Col(Bone).Box(0.42f, 2.1f, 0, 0.75f, 2.7f, 0.05f); b.Pop(); }
                break;

            // ---- Wild West
            case "cowskull": b.Col(Bone).Box(0, 0.25f, 0, 0.3f, 0.5f, 0.25f, 1.5f).Horn(0.09f, 0.02f, V(0.15f, 0.45f, 0), V(0.5f, 0.5f, 0), V(0.65f, 0.8f, 0)).Horn(0.09f, 0.02f, V(-0.15f, 0.45f, 0), V(-0.5f, 0.5f, 0), V(-0.65f, 0.8f, 0)).Col(Black).Box(-0.1f, 0.36f, -0.15f, 0.09f, 0.12f, 0.08f).Box(0.1f, 0.36f, -0.15f, 0.09f, 0.12f, 0.08f); break;
            case "cactusS": b.Col(Cactus).Ball(V(0, 0.35f, 0), V(0.35f, 0.42f, 0.35f), 8).Ball(V(0.35f, 0.2f, 0.1f), V(0.2f, 0.25f, 0.2f), 6).Col(Pink).Ball(0, 0.8f, 0, 0.12f, 6); break;
            case "wheel": b.Push(V(0, 0.6f, 0), Quaternion.Euler(75f, 0, 0), Vector3.one); b.Col(WoodD).Torus(Vector3.zero, 0.55f, 0.07f, 14, 5).Col(Wood); for (int i = 0; i < 4; i++) { b.Push(Vector3.zero, i * 45f); b.Rod(V(-0.52f, 0, 0), V(0.52f, 0, 0), 0.04f, 0.04f, 5); b.Pop(); } b.Col(IronD).Ball(0, 0, 0, 0.11f, 6).Pop(); break;
            case "cactus":
                b.Col(Cactus).Cyl(0, 0, 0, 0.32f, 0.3f, 2.1f, 8).Ball(0, 2.1f, 0, 0.3f, 8).Horn(0.2f, 0.2f, V(0.2f, 0.9f, 0), V(0.75f, 1f, 0), V(0.8f, 1.7f, 0)).Ball(0.8f, 1.7f, 0, 0.2f, 7).Horn(0.18f, 0.18f, V(-0.2f, 1.2f, 0), V(-0.7f, 1.25f, 0), V(-0.72f, 1.9f, 0)).Ball(-0.72f, 1.9f, 0, 0.18f, 7);
                b.Col(Pink).Ball(0, 2.42f, 0, 0.12f, 6).Ball(0.8f, 1.92f, 0, 0.09f, 5);
                break;
            case "fence": b.Col(Wood); for (int i = -1; i <= 1; i++) b.Box(i * 0.9f, 0.5f, 0, 0.16f, 1f, 0.16f); b.Col(WoodD).Box(0, 0.75f, -0.06f, 2.3f, 0.14f, 0.08f).Box(0, 0.4f, -0.06f, 2.3f, 0.14f, 0.08f); break;
            case "post": b.Col(WoodD).Cyl(0, 0, 0, 0.1f, 0.1f, 2.2f, 6).Box(0.3f, 2.1f, 0, 0.8f, 0.1f, 0.1f).Col(Wood).Box(0.1f, 1.45f, -0.12f, 1.1f, 0.35f, 0.08f).Col(LavaY, true).Box(0.6f, 1.82f, 0, 0.2f, 0.28f, 0.2f).Col(IronD).Box(0.6f, 2f, 0, 0.26f, 0.08f, 0.26f); break;
            case "spire": b.Col(Rock).Cyl(0, 0, 0, 0.75f, 0.55f, 1f, 7).Col(RockD).Cyl(0, 1f, 0, 0.6f, 0.48f, 0.5f, 7).Col(Rock).Cyl(0, 1.5f, 0, 0.5f, 0.7f, 0.6f, 7).Col(H("E08A55")).Cyl(0, 2.1f, 0, 0.7f, 0.5f, 0.3f, 7); break;
            case "saloon":
                b.Col(Wood).Box(0, 2.2f, 1f, 7f, 4.4f, 4f).Col(H("B4713F")).Box(0, 4.6f, -1.05f, 7.4f, 2.6f, 0.25f).Col(WoodD).Box(0, 2.7f, -2f, 7.4f, 0.2f, 2f).Box(0, 0.1f, -2f, 7.4f, 0.2f, 2f);
                foreach (float x in new[] { -3.4f, -1.2f, 1.2f, 3.4f }) b.Box(x, 1.4f, -2.9f, 0.18f, 2.6f, 0.18f);
                b.Col(LavaY, true).Box(-2.3f, 1.5f, -1.05f, 1.1f, 1.1f, 0.1f).Box(2.3f, 1.5f, -1.05f, 1.1f, 1.1f, 0.1f).Col(Red).Box(0, 4.9f, -1.22f, 5f, 1.2f, 0.1f);
                for (int i = -2; i <= 2; i++) Donut(b, V(i * 0.95f, 4.9f, -1.32f), 0.26f, 0.12f, Gold, i % 2 == 0 ? Pink : White);
                b.Col(Black).Box(0, 1.2f, -1.05f, 1.2f, 2.2f, 0.1f).Col(H("B4713F")).Box(-0.3f, 1.2f, -1.15f, 0.5f, 1.1f, 0.08f).Box(0.3f, 1.2f, -1.15f, 0.5f, 1.1f, 0.08f);
                break;
            case "watertower":
                foreach (float x in new[] { -1.3f, 1.3f }) foreach (float z in new[] { -1.3f, 1.3f }) b.Col(WoodD).Rod(V(x, 0, z), V(x * 0.7f, 5f, z * 0.7f), 0.15f);
                b.Col(Wood).Cyl(0, 5f, 0, 1.8f, 1.8f, 2.6f, 10).Col(IronD).Cyl(0, 5.4f, 0, 1.85f, 1.85f, 0.15f, 10).Cyl(0, 7f, 0, 1.85f, 1.85f, 0.15f, 10).Col(Red).Cyl(0, 7.6f, 0, 2.1f, 0f, 1.5f, 10); Donut(b, V(0, 6.3f, -1.85f), 0.5f, 0.2f, Gold, Pink);
                break;
            case "mesa":
                b.Col(Rock).Cyl(0, 0, 0, 4.2f, 3.3f, 2.6f, 9).Col(RockD).Cyl(0, 2.6f, 0, 3.4f, 3.2f, 0.9f, 9).Col(H("E08A55")).Cyl(0, 3.5f, 0, 3.2f, 2.8f, 2.4f, 9).Col(RockD).Cyl(0, 5.9f, 0, 2.9f, 2.8f, 0.5f, 9).Col(Rock).Cyl(3.6f, 0, 1.5f, 1.4f, 1f, 4f, 7);
                b.Push(V(0, 6.4f, 0)); Prop(b, "cactus", R); b.Pop();
                break;

            // ---- Future
            case "crate": b.Col(Steel).Box(0, 0.4f, 0, 0.8f, 0.8f, 0.8f).Col(Neon, true).Box(0, 0.4f, 0, 0.84f, 0.06f, 0.84f).Box(0, 0.4f, 0, 0.06f, 0.84f, 0.84f); break;
            case "holo": b.Col(SteelD).Cyl(0, 0, 0, 0.35f, 0.25f, 0.2f, 8).Col(seed % 2 == 0 ? Pink : Neon, true); b.Push(V(0, 0.95f, 0), Quaternion.Euler(70f, seed, 0), Vector3.one); b.Torus(Vector3.zero, 0.28f, 0.1f, 12, 5).Pop(); break;
            case "cable": b.Col(Steel).Box(0, 0.2f, 0, 0.5f, 0.4f, 0.4f).Col(Pink, true).Horn(0.05f, 0.05f, V(0.2f, 0.2f, 0), V(0.6f, 0.35f, 0.1f), V(0.9f, 0.05f, 0)).Col(Neon, true).Horn(0.05f, 0.05f, V(-0.2f, 0.2f, 0), V(-0.5f, 0.4f, -0.1f), V(-0.9f, 0.05f, 0)); break;
            case "pylon": b.Col(SteelD).Cyl(0, 0, 0, 0.5f, 0.35f, 0.3f, 6).Col(Steel).Box(V(0, 1.3f, 0), V(0.45f, 2.2f, 0.45f), 0.6f).Col(Neon, true).Torus(V(0, 1f, 0), 0.42f, 0.05f, 12, 4).Torus(V(0, 1.5f, 0), 0.38f, 0.05f, 12, 4).Torus(V(0, 2f, 0), 0.34f, 0.05f, 12, 4).Ball(0, 2.65f, 0, 0.22f, 8); break;
            case "rack": b.Col(SteelD).Box(0, 1.05f, 0, 1.1f, 2.1f, 0.7f); for (int i = 0; i < 6; i++) { b.Col(Steel).Box(0, 0.3f + i * 0.31f, -0.36f, 0.95f, 0.22f, 0.05f); b.Col(i % 3 == 0 ? Pink : i % 3 == 1 ? Neon : Gold, true).Box(-0.3f + (i * 37 % 5) * 0.14f, 0.3f + i * 0.31f, -0.4f, 0.22f, 0.07f, 0.04f); } break;
            case "antenna": b.Col(Steel).Cyl(0, 0, 0, 0.3f, 0.1f, 0.3f, 6).Cyl(0, 0.3f, 0, 0.08f, 0.05f, 2.2f, 6); b.Push(V(0, 1.8f, 0), Quaternion.Euler(-50f, 30f, 0), Vector3.one); b.Col(White).Cyl(0, 0, 0, 0.1f, 0.6f, 0.3f, 10).Col(Pink, true).Ball(0, 0.5f, 0, 0.1f, 6).Pop(); break;
            case "city":
                for (int i = 0; i < 7; i++)
                {
                    float a = i * 2.4f, r = i == 0 ? 0f : 2.6f, h = i == 0 ? 11f : R(4.5f, 8.5f); var o = V(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                    b.Push(o); b.Col(i % 2 == 0 ? Steel : SteelD).Box(0, h / 2, 0, 1.7f, h, 1.7f, i % 3 == 0 ? 0.7f : 1f);
                    for (float y = 0.8f; y < h - 0.5f; y += 0.9f) b.Col(((int)(y * 7) + i) % 3 == 0 ? Pink : Neon, true).Box(0, y, 0, 1.76f, 0.1f, 1.76f, 1f);
                    b.Col(Pink, true).Ball(0, h + 0.2f, 0, 0.18f, 6).Pop();
                }
                break;
            case "dish": b.Col(Steel).Cyl(0, 0, 0, 1.8f, 0.8f, 3f, 8).Col(Neon, true).Torus(V(0, 1.5f, 0), 1.4f, 0.1f, 14, 4); b.Push(V(0, 3.4f, 0), Quaternion.Euler(-50f, 20f, 0), Vector3.one); b.Col(White).Cyl(0, 0, 0, 0.5f, 3.2f, 1.5f, 14).Col(Neon, true).Torus(V(0, 1.5f, 0), 3.2f, 0.12f, 20, 4).Col(Pink, true).Ball(0, 3f, 0, 0.35f, 8).Pop(); break;
            case "reactor": b.Col(SteelD).Cyl(0, 0, 0, 3f, 2.4f, 1.6f, 10).Cyl(0, 5.6f, 0, 2.4f, 3f, 1.2f, 10).Col(Neon, true).Cyl(0, 1.6f, 0, 1.2f, 1.2f, 4f, 10).Col(Pink, true); for (int i = 0; i < 4; i++) b.Torus(V(0, 2f + i, 0), 1.7f, 0.12f, 16, 5); break;

            // ---- Time Rift
            case "gear": b.Push(V(0, 0.45f, 0), Quaternion.Euler(70f, seed, 0), Vector3.one); b.Col(Brass).Torus(Vector3.zero, 0.42f, 0.12f, 14, 4); for (int i = 0; i < 8; i++) { b.Push(Vector3.zero, i * 45f); b.Box(0.6f, 0, 0, 0.18f, 0.18f, 0.16f); b.Pop(); } b.Pop(); break;
            case "crystal": for (int i = 0; i < 4; i++) { b.Push(V((i % 2) * 0.35f - 0.2f, 0, (i / 2) * 0.3f - 0.15f), Quaternion.Euler(i * 9f - 12f, i * 80f, i * 8f - 10f), Vector3.one); b.Col(i % 2 == 0 ? Pink : Purple, true).Cyl(0, 0, 0, 0.14f, 0.16f, 0.5f + i * 0.12f, 5).Cyl(0, 0.5f + i * 0.12f, 0, 0.16f, 0f, 0.25f, 5).Pop(); } break;
            case "hourglass": b.Col(Brass).Cyl(0, 0, 0, 0.4f, 0.4f, 0.1f, 9).Cyl(0, 1.1f, 0, 0.4f, 0.4f, 0.1f, 9); for (int i = 0; i < 3; i++) { b.Push(Vector3.zero, i * 120f); b.Cyl(0.34f, 0.1f, 0, 0.04f, 0.04f, 1f, 5); b.Pop(); } b.Col(H("BFE6FF")).Cyl(0, 0.1f, 0, 0.3f, 0.05f, 0.5f, 8).Cyl(0, 0.6f, 0, 0.05f, 0.3f, 0.5f, 8).Col(Gold, true).Cyl(0, 0.1f, 0, 0.31f, 0.12f, 0.22f, 8); break;
            case "clock": b.Col(PurpleD).Box(0, 1.1f, 0, 0.8f, 2.2f, 0.5f).Col(Purple).Box(0, 2.35f, 0, 1f, 0.4f, 0.6f, 0.6f); b.Push(V(0, 1.75f, -0.27f), Quaternion.Euler(-90f, 0, 0), Vector3.one); b.Col(Bone).Cyl(0, 0, 0, 0.32f, 0.32f, 0.05f, 14).Pop(); b.Col(Black).Box(0.03f, 1.85f, -0.34f, 0.05f, 0.24f, 0.03f).Box(0.1f, 1.75f, -0.34f, 0.2f, 0.05f, 0.03f).Col(Gold, true).Box(0, 0.8f, -0.27f, 0.16f, 0.6f, 0.05f).Ball(0, 0.5f, -0.28f, 0.13f, 7); break;
            case "bigclock":
                b.Push(V(0, 5f, 0), Quaternion.Euler(-72f, 12f, 8f), Vector3.one);
                b.Col(Brass).Torus(Vector3.zero, 4.4f, 0.5f, 28, 6).Col(H("F4E7FF")).Cyl(0, -0.2f, 0, 4.2f, 4.2f, 0.3f, 28);
                for (int i = 0; i < 12; i++) { b.Push(Vector3.zero, i * 30f); b.Col(i % 3 == 0 ? Pink : Purple, i % 3 == 0).Box(3.5f, 0.2f, 0, i % 3 == 0 ? 1f : 0.6f, 0.2f, 0.3f); b.Pop(); }
                b.Push(V(0, 0.35f, 0), 35f); b.Col(Black).Box(1.3f, 0, 0, 2.8f, 0.16f, 0.35f).Pop(); b.Push(V(0, 0.45f, 0), 130f); b.Box(0.9f, 0, 0, 2f, 0.16f, 0.45f).Pop(); b.Col(Gold).Ball(0, 0.45f, 0, 0.45f, 8).Pop();
                break;
            default: Debug.LogWarning("[FBEraArt] no prop " + kind); break;
        }
    }

    // What stands next to a switch you have to activate: `lit` draws only the part that appears once it's on.
    public static void Beacon(FBMesh b, string era, bool lit)
    {
        switch (era)
        {
            case "stone":
                if (!lit) { b.Col(StoneD); for (int i = 0; i < 7; i++) { b.Push(Vector3.zero, i * 51.4f); b.Ball(0.5f, 0.1f, 0, 0.18f, 6, 0.2f, i + 1); b.Pop(); } b.Col(WoodD).Rod(V(-0.4f, 0.1f, 0), V(0.3f, 0.5f, 0.1f), 0.08f).Rod(V(0.4f, 0.1f, 0.1f), V(-0.3f, 0.5f, 0), 0.08f); }
                else Flame(b, 0, 0.25f, 0, 1.7f);
                break;
            case "egypt":
                if (!lit) b.Col(SandD).Box(0, 0.15f, 0, 0.8f, 0.3f, 0.8f).Col(Sand).Cyl(0, 0.3f, 0, 0.22f, 0.18f, 0.8f, 8).Col(Gold).Cyl(0, 1.1f, 0, 0.2f, 0.55f, 0.35f, 10);
                else { Flame(b, 0, 1.4f, 0, 1.3f); b.Col(Gold, true).Torus(V(0, 1.45f, 0), 0.56f, 0.05f, 14, 4); }
                break;
            case "medieval":
                if (!lit) b.Col(WoodD).Cyl(0, 0, 0, 0.1f, 0.09f, 3.2f, 6).Col(Castle).Cyl(0, 0, 0, 0.4f, 0.3f, 0.35f, 8).Col(Gold).Ball(0, 3.3f, 0, 0.15f, 7);
                else { b.Push(V(0.65f, 2.5f, 0)); b.Col(Pink).Plate(0.07f, P(-0.6f, 0.5f), P(0.8f, 0.5f), P(0.5f, 0f), P(0.8f, -0.5f), P(-0.6f, -0.5f)).Pop(); Donut(b, V(0.55f, 2.5f, 0), 0.22f, 0.1f, Gold, White); }
                break;
            case "west":
                if (!lit) { b.Col(WoodD).Box(-0.6f, 1f, 0, 0.16f, 2f, 0.16f).Box(0.6f, 1f, 0, 0.16f, 2f, 0.16f).Box(0, 2.05f, 0, 1.6f, 0.16f, 0.2f).Col(Brass).Cyl(0, 1.25f, 0, 0.42f, 0.16f, 0.6f, 10).Cyl(0, 1.15f, 0, 0.5f, 0.42f, 0.12f, 10).Col(IronD).Ball(0, 1.1f, 0, 0.12f, 6); }
                else b.Col(Gold, true).Torus(V(0, 1.4f, 0), 0.75f, 0.04f, 18, 4).Torus(V(0, 1.4f, 0), 1.05f, 0.03f, 20, 4);
                break;
            case "future":
                if (!lit) b.Col(Steel).Box(0, 0.5f, 0, 0.8f, 1f, 0.5f, 0.8f).Col(SteelD).Box(0, 1.1f, -0.05f, 0.9f, 0.14f, 0.6f);
                else b.Col(Neon, true).Box(0, 1.7f, 0, 1.1f, 0.8f, 0.04f).Col(Green, true).Box(-0.15f, 1.62f, -0.05f, 0.12f, 0.3f, 0.04f).Box(0.12f, 1.75f, -0.05f, 0.12f, 0.55f, 0.04f);
                break;
            default:
                if (!lit) Prop(b, "hourglass", (x, y) => x);
                else b.Col(Pink, true).Torus(V(0, 0.6f, 0), 0.6f, 0.06f, 16, 4).Torus(V(0, 1.3f, 0), 0.45f, 0.05f, 16, 4);
                break;
        }
    }

    // ---------------------------------------------------------------- traps
    public static void Trap(FBMesh b, string kind)
    {
        switch (kind)
        {
            case "boulder": b.Col(Stone).Ball(0, 0, 0, 1.15f, 9, 0.12f, 5).Col(StoneD).Ball(0.4f, 0.5f, 0.5f, 0.55f, 6, 0.2f, 3).Ball(-0.5f, -0.4f, -0.5f, 0.55f, 6, 0.2f, 4); break;
            case "tumbleweed": for (int i = 0; i < 7; i++) { b.Push(Vector3.zero, Quaternion.Euler(i * 53f, i * 97f, i * 31f), Vector3.one); b.Col(i % 2 == 0 ? H("C99A55") : H("A77A3E")).Torus(Vector3.zero, 0.8f + 0.05f * (i % 3), 0.07f, 12, 4).Pop(); } break;
            case "cart":   // faces +z
                b.Col(IronD).Box(0, 0.75f, 0, 1.5f, 0.8f, 2.1f, 1.2f).Col(Iron).Box(0, 1.2f, 0, 1.9f, 0.14f, 2.6f).Col(WoodD).Box(0, 0.35f, 0, 1.2f, 0.15f, 2.2f);
                foreach (float x in new[] { -0.75f, 0.75f }) foreach (float z in new[] { -0.7f, 0.7f }) b.Col(Black).Rod(V(x - 0.08f, 0.25f, z), V(x + 0.08f, 0.25f, z), 0.28f, 0.28f, 9);
                b.Col(Gold).Ball(-0.35f, 1.3f, 0.4f, 0.45f, 7, 0.2f, 2).Ball(0.35f, 1.3f, -0.2f, 0.5f, 7, 0.2f, 3).Ball(-0.2f, 1.3f, -0.7f, 0.4f, 7, 0.2f, 4).Col(LavaY, true).Ball(0, 0.8f, 1.25f, 0.2f, 7);
                break;
            case "lava": b.Col(Lava, true).Cyl(0, 0, 0, 0.75f, 0.45f, 2.4f, 9).Ball(0, 2.5f, 0, 0.7f, 8, 0.2f, 2).Col(LavaY, true); for (int i = 0; i < 5; i++) { b.Push(Vector3.zero, i * 72f); b.Horn(0.18f, 0.03f, V(0.4f, 1.6f, 0), V(0.9f, 2.6f, 0), V(1.2f, 2.1f, 0)); b.Pop(); } break;
            case "spikes": b.Col(Gold); for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++) b.Cyl(x * 0.55f, 0, z * 0.55f, 0.2f, 0f, 1.5f + 0.3f * ((x + z) & 1), 5); b.Col(SandD).Box(0, 0.04f, 0, 1.9f, 0.08f, 1.9f); break;
            case "fireball": b.Col(StoneD).Ball(0, 0, 0, 0.5f, 7, 0.25f, 3); for (int i = 0; i < 6; i++) { b.Push(Vector3.zero, Quaternion.Euler(i * 60f, i * 40f, 0), Vector3.one); Flame(b, 0, 0.3f, 0, 0.9f); b.Pop(); } break;
            case "rock": b.Col(Stone).Ball(0, 0, 0, 0.75f, 7, 0.3f, 8); break;
            case "laser":   // both arms, 1 unit = full length each way (scaled by the trap's reach)
                b.Col(Red, true).Box(0, 0, 0, 0.22f, 0.22f, 2f).Col(H("FFC0D0"), true).Box(0, 0, 0, 0.1f, 0.3f, 2f); break;
            case "hands":   // clock hands for the Time Rift
                b.Col(Gold, true).Box(0, 0, 0, 0.3f, 0.2f, 2f).Col(Pink, true).Box(0, 0.02f, 0, 0.12f, 0.24f, 2f); break;
            default: Debug.LogWarning("[FBEraArt] no trap " + kind); break;
        }
    }

    // Marks on the ground that show where a trap lives.
    public static void TrapMark(FBMesh b, FBHazard.Kind kind, string visual, Vector3[] pts, float radius)
    {
        if (kind == FBHazard.Kind.Roller)
        {
            Vector3 d = pts[1] - pts[0]; float len = d.magnitude;
            b.Push((pts[0] + pts[1]) / 2f, Quaternion.LookRotation(d), Vector3.one);
            if (visual == "cart") { for (float z = -len / 2; z < len / 2; z += 0.9f) b.Col(WoodD).Box(0, 0.02f, z, 2.2f, 0.06f, 0.3f); b.Col(Iron).Box(-0.75f, 0.07f, 0, 0.12f, 0.1f, len).Box(0.75f, 0.07f, 0, 0.12f, 0.1f, len); }
            else for (float z = -len / 2 + 1f; z < len / 2; z += 2.2f) b.Col(visual == "boulder" ? StoneD : H("A77A3E")).Box(-0.35f, 0.01f, z, 0.9f, 0.04f, 0.22f).Box(0.35f, 0.01f, z + 0.8f, 0.9f, 0.04f, 0.22f);
            b.Pop();
        }
        else if (kind == FBHazard.Kind.Geyser)
            foreach (var p in pts)
            {
                if (visual == "lava") b.Col(StoneD).Torus(p + Vector3.up * 0.02f, 0.85f, 0.14f, 12, 5).Col(Lava, true).Cyl(p, 0.8f, 0.8f, 0.05f, 12);
                else { b.Col(SandD).Box(p + Vector3.up * 0.03f, V(2.1f, 0.06f, 2.1f)).Col(Black); for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++) b.Cyl(p + V(x * 0.55f, 0.04f, z * 0.55f), 0.2f, 0.2f, 0.04f, 6); }
            }
        else if (kind == FBHazard.Kind.Laser)
        {
            b.Push(pts[0]);
            if (visual == "hands") b.Col(Brass).Torus(V(0, 0.05f, 0), 0.9f, 0.14f, 16, 5).Col(PurpleD).Cyl(0, 0, 0, 0.45f, 0.3f, 0.9f, 9).Col(Gold).Ball(0, 0.95f, 0, 0.3f, 8);
            else b.Col(SteelD).Cyl(0, 0, 0, 0.6f, 0.4f, 0.4f, 8).Col(Steel).Cyl(0, 0.4f, 0, 0.25f, 0.25f, 0.6f, 8).Col(Red, true).Ball(0, 1.05f, 0, 0.26f, 8);
            b.Pop();
        }
        // Rain has no mark: its rings show up where it lands.
    }

    // Props the enemy moves and weapon specials use (see FBFxBank).
    public static void Fx(FBMesh b, string kind, string era)
    {
        switch (kind)
        {
            case "spike":
                for (int i = 0; i < 5; i++)
                {
                    b.Push(Quaternion.Euler(0, i * 72f, 0) * V(i == 0 ? 0f : 0.4f, -0.1f, 0), Quaternion.Euler(i * 7f - 14f, i * 50f, 12f), Vector3.one);
                    if (era == "stone" || era == "west") b.Col(i % 2 == 0 ? Stone : StoneD); else if (era == "egypt") b.Col(i % 2 == 0 ? Sand : Gold); else if (era == "future") b.Col(i % 2 == 0 ? Neon : Pink, true); else b.Col(i % 2 == 0 ? Purple : Pink, era == "rift");
                    b.Cyl(0, 0, 0, 0.28f, 0f, i == 0 ? 1.5f : 0.95f, 5).Pop();
                }
                break;
            case "bomb": b.Col(Red); foreach (float x in new[] { -0.16f, 0f, 0.16f }) b.Cyl(x, -0.3f, x == 0f ? 0.12f : -0.04f, 0.1f, 0.1f, 0.62f, 7); b.Col(Black).Box(0, 0, 0.02f, 0.5f, 0.12f, 0.36f).Col(Bone).Horn(0.03f, 0.02f, V(0, 0.32f, 0), V(0.06f, 0.48f, 0), V(0.16f, 0.55f, 0)).Col(LavaY, true).Ball(0.18f, 0.57f, 0, 0.1f, 6); break;
            case "tornado": for (int i = 0; i < 7; i++) b.Col(era == "west" ? Color.Lerp(H("C99A55"), H("F0D8A8"), i / 7f) : Color.Lerp(SandD, H("FFF0C0"), i / 7f)).Torus(V(Mathf.Sin(i * 1.3f) * 0.12f, 0.2f + i * 0.42f, Mathf.Cos(i * 1.3f) * 0.12f), 0.25f + i * 0.17f, 0.13f + i * 0.012f, 12, 5, 300f); break;
            case "beam": b.Col(era == "egypt" ? Gold : Red, true).Box(0, 0, 0.5f, 0.3f, 0.3f, 1f).Col(White, true).Box(0, 0, 0.5f, 0.14f, 0.36f, 1f); break;
        }
    }

    // ---------------------------------------------------------------- weapons: 1 unit long, handle at the bottom
    public static void Weapon(FBMesh b, int kind)
    {
        switch (kind)
        {
            case 0: b.Col(Bone).Cyl(0, 0.04f, 0, 0.05f, 0.06f, 0.5f, 8).Ball(-0.06f, 0.04f, 0, 0.08f, 7).Ball(0.06f, 0.04f, 0, 0.08f, 7).Col(Stone).Ball(V(0, 0.72f, 0), V(0.25f, 0.3f, 0.25f), 9, 0.15f, 3).Col(Lava, true).Box(0, 0.78f, -0.22f, 0.2f, 0.04f, 0.1f).Box(0.05f, 0.66f, -0.22f, 0.04f, 0.16f, 0.1f); break;
            case 1: b.Col(Blue).Cyl(0, 0, 0, 0.05f, 0.05f, 0.25f, 8).Col(Gold).Cyl(0, 0.23f, 0, 0.1f, 0.1f, 0.06f, 8).Ball(V(0, 0.62f, 0), V(0.12f, 0.4f, 0.1f), 9).Col(H("FFE9A0")); for (int i = 0; i < 4; i++) b.Push(V(0, 0.42f + i * 0.13f, -0.08f), Quaternion.Euler(0, 0, 25f), Vector3.one).Box(0, 0, 0, 0.16f, 0.03f, 0.05f).Pop(); break;
            case 2: for (int i = 0; i < 8; i++) b.Col(i % 2 == 0 ? Red : White).Cyl(0, i * 0.11f, 0, 0.055f, 0.055f, 0.111f, 8); b.Col(White).Horn(0.055f, 0.05f, V(0, 0.86f, 0), V(0.03f, 0.95f, 0), V(0.13f, 0.99f, 0)).Col(Red).Horn(0.05f, 0.05f, V(0.13f, 0.99f, 0), V(0.22f, 0.94f, 0), V(0.23f, 0.84f, 0)).Col(Gold).Cyl(0, 0.2f, 0, 0.06f, 0.16f, 0.1f, 8); break;
            case 3: foreach (float x in new[] { -0.08f, 0.02f, 0.1f }) { b.Col(H("D98E4A")).Cyl(x, 0.02f, x * 0.5f, 0.05f, 0.05f, 0.8f, 6); b.Col(Red).Cyl(x, 0.5f, x * 0.5f, 0.056f, 0.056f, 0.34f, 6); } b.Col(Black).Box(0.01f, 0.3f, 0, 0.3f, 0.08f, 0.2f).Col(Bone).Horn(0.015f, 0.012f, V(0.02f, 0.82f, 0), V(0.05f, 0.92f, 0), V(0.12f, 0.96f, 0)).Col(LavaY, true).Ball(0.13f, 0.97f, 0, 0.05f, 6); break;
            case 4: b.Col(Steel).Cyl(0, 0, 0, 0.055f, 0.05f, 0.38f, 8).Col(Pink, true).Cyl(0, 0.3f, 0, 0.065f, 0.065f, 0.04f, 8); for (int i = 0; i < 6; i++) { b.Push(Vector3.zero, i * 60f); b.Col(i % 2 == 0 ? Neon : Pink, true).Horn(0.02f, 0.02f, V(0.03f, 0.38f, 0), V(0.17f, 0.62f, 0), V(0.16f, 0.84f, 0), V(0, 1f, 0)); b.Pop(); } break;
            default: b.Col(PurpleD).Cyl(0, 0, 0, 0.045f, 0.045f, 0.18f, 8).Cyl(0, 0.84f, 0, 0.045f, 0.045f, 0.16f, 8).Col(Brass).Cyl(0, 0.18f, 0, 0.13f, 0.13f, 0.66f, 12).Col(Pink, true); for (int i = 0; i < 3; i++) b.Torus(V(0, 0.3f + i * 0.21f, 0), 0.13f, 0.02f, 14, 4); break;
        }
    }

    // ---------------------------------------------------------------- costumes
    // w = half width, d = half depth of the enemy, both as a share of its height.
    public static void Costume(FBMesh b, string kind, float w, float d)
    {
        float f = d * 1.02f;   // front surface
        switch (kind)
        {
            case "bone": b.Col(Bone).Rod(V(-w * 0.75f, 0.98f, 0), V(w * 0.75f, 1.02f, 0), 0.05f); foreach (float s in new[] { -1f, 1f }) b.Ball(w * 0.78f * s, 1.05f, 0, 0.075f, 6).Ball(w * 0.78f * s, 0.95f, 0, 0.075f, 6); b.Col(WoodD).Ball(0, 1.04f, 0, 0.11f, 7, 0.3f, 2); break;
            case "sabertooth":
                foreach (float s in new[] { -1f, 1f }) { b.Col(Bone).Horn(0.05f, 0.005f, V(0.13f * s, 0.42f, f), V(0.15f * s, 0.25f, f + 0.06f), V(0.13f * s, 0.06f, f + 0.03f)); b.Col(H("E08A2E")).Push(V(w * 0.6f * s, 0.95f, 0), Quaternion.Euler(0, 0, -25f * s), Vector3.one).Cyl(0, 0, 0, 0.11f, 0f, 0.22f, 4).Pop(); b.Col(Black); for (int i = 0; i < 3; i++) b.Box(w * 0.95f * s, 0.35f + i * 0.17f, 0, 0.06f, 0.05f, d * 1.5f); }
                b.Col(H("E08A2E")).Horn(0.06f, 0.04f, V(0, 0.2f, -d), V(0, 0.3f, -d - 0.25f), V(0, 0.6f, -d - 0.35f));
                break;
            case "volcano": b.Col(StoneD).Cyl(0, 0.86f, 0, w * 0.85f, w * 0.35f, 0.42f, 9).Col(Lava, true).Cyl(0, 1.2f, 0, w * 0.33f, w * 0.25f, 0.12f, 9); for (int i = 0; i < 4; i++) { b.Push(Vector3.zero, i * 90f + 45f); b.Col(i % 2 == 0 ? Lava : LavaY, true).Horn(0.05f, 0.03f, V(w * 0.36f, 1.27f, 0), V(w * 0.65f, 1.05f, 0), V(w * 0.9f, 0.86f, 0)); b.Pop(); } break;
            case "tusks": foreach (float s in new[] { -1f, 1f }) b.Col(Bone).Horn(0.07f, 0.01f, V(0.22f * s, 0.3f, f * 0.8f), V(0.34f * s, 0.16f, f + 0.2f), V(0.32f * s, 0.2f, f + 0.4f), V(0.22f * s, 0.4f, f + 0.5f)); b.Col(H("7B4A2B")).Ball(V(0, 1f, 0), V(w * 0.6f, 0.17f, d), 8, 0.3f, 4).Horn(0.09f, 0.05f, V(0, 0.45f, f * 0.9f), V(0, 0.25f, f + 0.16f), V(0, 0.08f, f + 0.12f), V(0, 0.06f, f + 0.26f)); break;
            case "rockcrown": for (int i = 0; i < 7; i++) { b.Push(V(0, 0.92f, 0), i * 51.4f); b.Col(i % 2 == 0 ? Stone : StoneD).Box(V(w * 0.55f, 0.12f, 0), V(0.16f, 0.34f + 0.1f * (i % 3), 0.14f), 0.5f); b.Pop(); } b.Col(Lava, true).Cyl(0, 0.94f, 0, w * 0.45f, w * 0.4f, 0.07f, 9); foreach (float s in new[] { -1f, 1f }) b.Col(Stone).Ball(w * s, 0.78f, 0, 0.2f, 7, 0.25f, 6); break;

            case "wraps": b.Col(H("F1E8D2")); for (int i = 0; i < 4; i++) { b.Push(V(0, 0.2f + i * 0.2f, 0), Quaternion.Euler(0, 0, i % 2 == 0 ? 9f : -11f), V(w * 1.02f, 1f, d * 1.06f)); b.Torus(Vector3.zero, 1f, 0.05f, 16, 4).Pop(); } b.Box(w * 0.9f, 0.18f, -d, 0.09f, 0.34f, 0.02f).Box(-w * 0.5f, 0.1f, f, 0.08f, 0.26f, 0.02f); break;
            case "nemes":
                b.Col(Blue).Ball(V(0, 0.95f, -0.03f), V(w * 0.8f, 0.2f, d * 1.05f), 10); foreach (float s in new[] { -1f, 1f }) for (int i = 0; i < 5; i++) b.Col(i % 2 == 0 ? Gold : Blue).Box(w * (0.82f + i * 0.04f) * s, 0.9f - i * 0.1f, 0, 0.13f, 0.1f, d * 1.5f);
                b.Col(Gold).Box(0, 0.94f, d * 0.95f, w * 1.3f, 0.06f, 0.05f).Horn(0.045f, 0.03f, V(0, 0.96f, d), V(0, 1.12f, d + 0.08f), V(0, 1.2f, d + 0.04f)).Ball(0, 1.22f, d + 0.06f, 0.06f, 6);
                break;
            case "cobra":
                b.Col(Teal); b.Push(V(0, 0.75f, -d)); b.Plate(0.06f, P(0, -0.35f), P(w * 0.9f, 0f), P(w * 1.15f, 0.3f), P(w * 0.6f, 0.52f), P(-w * 0.6f, 0.52f), P(-w * 1.15f, 0.3f), P(-w * 0.9f, 0f)).Pop();
                b.Col(Gold); for (int i = 0; i < 3; i++) foreach (float s in new[] { -1f, 1f }) b.Box(w * (0.75f + 0.1f * i) * s, 0.72f + i * 0.15f, -d + 0.04f, 0.2f, 0.05f, 0.03f);
                b.Col(Red).Rod(V(0, 0.3f, f), V(0, 0.22f, f + 0.2f), 0.02f).Rod(V(0, 0.22f, f + 0.2f), V(0.05f, 0.17f, f + 0.28f), 0.015f).Rod(V(0, 0.22f, f + 0.2f), V(-0.05f, 0.17f, f + 0.28f), 0.015f).Col(Teal).Horn(0.08f, 0.01f, V(0, 0.1f, -d), V(0.2f, 0.06f, -d - 0.25f), V(-0.1f, 0.06f, -d - 0.45f));
                break;
            case "genie": b.Col(White).Torus(V(0, 0.95f, 0), w * 0.5f, 0.12f, 14, 6).Ball(V(0, 1.04f, 0), V(w * 0.45f, 0.18f, w * 0.45f), 9).Col(Red, true).Ball(0, 1.02f, w * 0.62f, 0.07f, 7).Col(Teal).Horn(0.04f, 0.06f, V(0, 1.1f, w * 0.5f), V(0, 1.35f, w * 0.45f), V(0.03f, 1.5f, w * 0.2f)).Col(Purple).Box(-w * 0.8f, 0.45f, f * 0.6f, 0.1f, 0.6f, 0.06f).Box(w * 0.8f, 0.45f, f * 0.6f, 0.1f, 0.6f, 0.06f); break;
            case "horns": foreach (float s in new[] { -1f, 1f }) b.Col(Teal).Horn(0.07f, 0.015f, V(w * 0.35f * s, 0.9f, f * 0.4f), V(w * 0.7f * s, 1.12f, f * 0.7f), V(w * 0.25f * s, 1.32f, f)); b.Col(Gold).Ball(V(0, 0.95f, -d * 0.2f), V(w * 0.5f, 0.1f, d * 0.8f), 8); break;

            case "helmet": b.Col(Iron).Ball(V(0, 0.92f, 0), V(w * 0.78f, 0.24f, d * 1.1f), 10).Col(IronD).Box(0, 0.9f, d * 0.98f, w * 1.1f, 0.06f, 0.07f).Box(0, 0.98f, d * 0.9f, 0.06f, 0.2f, 0.09f).Col(Red).Horn(0.05f, 0.09f, V(0, 1.12f, 0), V(0, 1.32f, -0.05f), V(0, 1.36f, -0.22f), V(0, 1.2f, -0.36f)); break;
            case "knight":
                Costume(b, "helmet", w, d); b.Push(V(-w * 1.15f, 0.42f, d * 0.8f), -20f); b.Col(IronD).Plate(0.06f, P(-0.24f, 0.28f), P(0.24f, 0.28f), P(0.22f, -0.08f), P(0, -0.32f), P(-0.22f, -0.08f)).Col(Pink).Push(V(0, 0.02f, 0.02f), 0f, 0.8f).Plate(0.06f, P(-0.24f, 0.28f), P(0.24f, 0.28f), P(0.22f, -0.08f), P(0, -0.32f), P(-0.22f, -0.08f)).Pop();
                for (int i = 0; i < 6; i++) b.Col(i % 3 == 0 ? Gold : i % 3 == 1 ? White : Neon).Box(-0.1f + (i % 3) * 0.1f, 0.14f - (i / 3) * 0.2f, 0.07f, 0.07f, 0.025f, 0.02f); b.Pop();
                foreach (float s in new[] { -1f, 1f }) b.Col(Iron).Ball(V(w * 0.95f * s, 0.72f, 0), V(0.17f, 0.13f, 0.17f), 8);
                break;
            case "crown": b.Col(Gold).Torus(V(0, 0.97f, 0), w * 0.5f, 0.05f, 14, 5); for (int i = 0; i < 6; i++) { b.Push(V(0, 0.98f, 0), i * 60f); b.Col(Gold).Cyl(w * 0.5f, 0, 0, 0.07f, 0f, 0.22f, 4).Col(i % 2 == 0 ? Red : Blue).Ball(w * 0.5f, 0.24f, 0, 0.035f, 5); b.Pop(); } break;
            case "jester": for (int i = 0; i < 3; i++) { b.Push(V(0, 0.92f, 0), i * 120f + 90f); b.Col(i == 0 ? Pink : i == 1 ? Green : Gold).Horn(0.17f, 0.04f, V(0, 0, 0), V(0.22f, 0.26f, 0), V(0.46f, 0.18f, 0)).Col(Gold).Ball(0.48f, 0.13f, 0, 0.06f, 6); b.Pop(); } break;
            case "conehat": b.Col(Pink).Cyl(0, 0.93f, 0, w * 0.45f, 0f, 0.55f, 10).Col(Gold).Torus(V(0, 0.95f, 0), w * 0.45f, 0.035f, 12, 4).Col(White).Horn(0.03f, 0.07f, V(0, 1.46f, 0), V(0, 1.4f, -0.2f), V(0, 1.1f, -0.35f)); break;
            case "dragon":
                foreach (float s in new[] { -1f, 1f }) { b.Col(Bone).Horn(0.07f, 0.01f, V(w * 0.35f * s, 0.92f, 0), V(w * 0.6f * s, 1.15f, -0.1f), V(w * 0.55f * s, 1.35f, -0.28f)); b.Push(V(w * 0.7f * s, 0.6f, -d), Quaternion.Euler(0, 25f * s, 0), V(s, 1, 1)); b.Col(Red).Plate(0.04f, P(0, -0.1f), P(0.35f, -0.18f), P(0.62f, 0f), P(0.75f, 0.35f), P(0.5f, 0.5f), P(0, 0.15f)).Pop(); }
                b.Col(Green); for (int i = 0; i < 4; i++) b.Push(V(0, 1.02f - i * 0.2f, -d * (0.4f + 0.25f * i)), Quaternion.Euler(-35f - i * 25f, 0, 0), Vector3.one).Cyl(0, 0, 0, 0.08f, 0f, 0.2f, 4).Pop();
                b.Horn(0.1f, 0.03f, V(0, 0.18f, -d), V(0, 0.1f, -d - 0.35f), V(0.2f, 0.14f, -d - 0.6f)).Col(Red).Cyl(0.2f, 0.1f, -d - 0.62f, 0.1f, 0f, 0.2f, 4);
                break;
            case "catapult": b.Col(WoodD).Box(0, 1f, -0.05f, w * 1.3f, 0.09f, d * 1.6f).Rod(V(-w * 0.5f, 1f, 0), V(-w * 0.5f, 1.35f, 0), 0.04f).Rod(V(w * 0.5f, 1f, 0), V(w * 0.5f, 1.35f, 0), 0.04f).Rod(V(-w * 0.55f, 1.33f, 0), V(w * 0.55f, 1.33f, 0), 0.035f).Col(Wood).Rod(V(0, 1.1f, d * 1.2f), V(0, 1.6f, -d * 1.4f), 0.045f).Col(IronD).Cyl(0, 1.58f, -d * 1.4f, 0.08f, 0.17f, 0.1f, 8).Col(Stone).Ball(0, 1.74f, -d * 1.4f, 0.14f, 7, 0.25f, 3); break;

            case "cowboy": b.Col(H("7A4A26")).Torus(V(0, 0.97f, 0), w * 0.62f, 0.07f, 14, 4).Cyl(0, 0.94f, 0, w * 0.66f, w * 0.66f, 0.05f, 14).Cyl(0, 0.97f, 0, w * 0.4f, w * 0.34f, 0.3f, 10).Col(Red).Cyl(0, 0.99f, 0, w * 0.43f, w * 0.42f, 0.07f, 10); break;
            case "sheriff": Costume(b, "cowboy", w, d); b.Col(Gold).Star(V(w * 0.62f, 0.32f, f), 0.13f, 0.05f); break;
            case "bandit": b.Col(Black).Torus(V(0, 0.97f, 0), w * 0.62f, 0.07f, 14, 4).Cyl(0, 0.94f, 0, w * 0.66f, w * 0.66f, 0.05f, 14).Cyl(0, 0.97f, 0, w * 0.4f, w * 0.3f, 0.26f, 10).Col(Red); b.Push(V(0, w < 0.3f ? 0.5f : 0.42f, f)); b.Plate(0.04f, P(-w * 0.75f, 0.1f), P(w * 0.75f, 0.1f), P(0, -0.26f)).Pop(); break;
            case "dynamite": Costume(b, "cowboy", w, d); for (int i = 0; i < 5; i++) b.Col(Red).Cyl((i - 2) * w * 0.36f, 0.16f, f, 0.055f, 0.055f, 0.26f, 7).Col(LavaY, true).Ball((i - 2) * w * 0.36f, 0.46f, f, 0.03f, 5); b.Col(WoodD).Box(0, 0.28f, f, w * 1.9f, 0.06f, 0.13f); break;
            case "rattle": b.Col(H("C9A25A")).Horn(0.1f, 0.06f, V(0, 0.12f, -d), V(0.3f, 0.1f, -d - 0.2f), V(0.1f, 0.2f, -d - 0.45f), V(0, 0.55f, -d - 0.4f)); for (int i = 0; i < 4; i++) b.Col(i % 2 == 0 ? Bone : H("E5C98A")).Ball(0, 0.6f + i * 0.085f, -d - 0.39f, 0.085f - i * 0.012f, 6); b.Col(H("8C5A2B")); for (int i = 0; i < 4; i++) b.Push(V(0, 0.18f + i * 0.2f, 0), Quaternion.identity, V(w * 1.02f, 1f, d * 1.05f)).Torus(Vector3.zero, 1f, 0.03f, 4, 4).Pop(); foreach (float s in new[] { -1f, 1f }) b.Col(Bone).Cyl(0.1f * s, 0.2f, f, 0.005f, 0.035f, 0.17f, 5); break;

            case "antenna": foreach (float s in new[] { -1f, 1f }) b.Col(Iron).Rod(V(w * 0.35f * s, 0.9f, 0), V(w * 0.5f * s, 1.25f, 0), 0.025f).Col(s < 0 ? Pink : Neon, true).Ball(w * 0.5f * s, 1.28f, 0, 0.07f, 7); b.Col(Iron).Cyl(w * 0.95f, 0.5f, 0, 0.09f, 0.09f, 0.12f, 6).Cyl(-w * 0.95f, 0.5f, 0, 0.09f, 0.09f, 0.12f, 6); break;
            case "visor": b.Col(SteelD).Box(0, 0.68f, f * 0.95f, w * 1.75f, 0.2f, 0.1f).Col(Neon, true).Box(0, 0.68f, f * 0.95f + 0.04f, w * 1.6f, 0.1f, 0.06f); break;
            case "drone": b.Col(SteelD).Cyl(0, 0.95f, 0, 0.06f, 0.06f, 0.22f, 7); for (int i = 0; i < 4; i++) { b.Push(V(0, 1.12f, 0), i * 90f + 45f); b.Col(Steel).Rod(V(0, 0, 0), V(0.5f, 0.05f, 0), 0.035f).Col(Neon, true).Torus(V(0.6f, 0.06f, 0), 0.2f, 0.025f, 12, 4).Col(Iron).Box(0.6f, 0.06f, 0, 0.36f, 0.02f, 0.06f); b.Pop(); } b.Col(Red, true).Ball(0, 0.12f, f, 0.08f, 7); break;
            case "hologram": b.Col(Neon, true).Torus(V(0, 0.1f, 0), w * 1.2f, 0.03f, 18, 4).Torus(V(0, 0.55f, 0), w * 1.35f, 0.025f, 18, 4).Torus(V(0, 1f, 0), w * 1.2f, 0.03f, 18, 4).Col(Pink, true).Torus(V(0, 0.78f, 0), w * 1.3f, 0.02f, 18, 4).Torus(V(0, 0.32f, 0), w * 1.3f, 0.02f, 18, 4); break;
            case "chrome": b.Col(White); for (int i = 0; i < 4; i++) b.Cyl(0, 0.94f, d * (0.8f - i * 0.5f), 0.07f, 0f, 0.28f - i * 0.02f, 4); b.Col(Neon, true); foreach (float s in new[] { -1f, 1f }) b.Box(w * 0.98f * s, 0.5f, 0, 0.04f, 0.6f, 0.07f); break;
            case "cyber":
                b.Push(V(0, 0.07f, 0)); Costume(b, "visor", w, d); b.Pop(); b.Col(Steel).Cyl(0, 0.92f, 0, w * 0.5f, w * 0.35f, 0.14f, 8).Col(Pink, true).Torus(V(0, 1.22f, 0), w * 0.5f, 0.035f, 18, 4); foreach (float s in new[] { -1f, 1f }) b.Col(Steel).Box(w * 1.1f * s, 0.78f, 0, 0.26f, 0.2f, 0.36f, 0.7f).Col(SteelD).Rod(V(w * 1.1f * s, 0.92f, -0.1f), V(w * 1.1f * s, 0.95f, 0.36f), 0.07f).Col(Red, true).Ball(w * 1.1f * s, 0.95f, 0.38f, 0.06f, 7);
                break;
            case "reaper":
                b.Col(PurpleD).Ball(V(0, 0.9f, -d * 0.3f), V(w * 0.95f, 0.34f, d * 1.4f), 10).Cyl(0, 1.12f, -d * 0.6f, w * 0.5f, 0f, 0.35f, 8); foreach (float s in new[] { -1f, 1f }) b.Box(w * 0.95f * s, 0.5f, -0.02f, 0.12f, 0.8f, d * 2f, 0.8f); b.Box(0, 0.45f, -d * 1.1f, w * 1.9f, 0.85f, 0.08f, 0.8f);
                b.Col(WoodD).Rod(V(w * 1.35f, 0f, d * 0.5f), V(w * 1.35f, 1.45f, d * 0.5f), 0.035f); b.Col(Pink, true).Horn(0.07f, 0.01f, V(w * 1.35f, 1.42f, d * 0.5f), V(w * 0.8f, 1.6f, d * 0.6f), V(w * 0.1f, 1.45f, d * 0.7f)); b.Push(V(0, 0.2f, f), Quaternion.Euler(90f, 0, 0), Vector3.one); b.Col(Brass).Torus(Vector3.zero, 0.13f, 0.03f, 14, 4).Col(Bone).Cyl(0, -0.02f, 0, 0.12f, 0.12f, 0.04f, 12).Pop();
                break;
            default: Debug.LogWarning("[FBEraArt] no costume " + kind); break;
        }
    }
}
