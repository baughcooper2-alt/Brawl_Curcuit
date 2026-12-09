// Elemental shots (ProjectilesView's part): fire, acid, ice and energy drawn as what they are instead of a glowing ball.
//   * "fireball" (Cartman's fireball, Aang's fire blast): a white-hot heart in layered tongues of flame streaming back
//     off it, shedding toon fire, embers and smoke as it goes; it bursts into a flare of flame. "bluefire" (Bill's final
//     form's): the same in blue, bursting in a blue flash
//   * "acid" (the crewmate's spit): a lumpy, wobbling glob of green goo with a wet shine, stretching along its flight,
//     dripping and bubbling as it flies; it splatters
//   * "icespike" (Frozone's ice spikes and his path's icicles) and "freeze" (Rick's freeze ray): a shard of ice point
//     first along its flight (the freeze ray's a spinning cluster of them in a frosty glow), shedding frost; it shatters
//   * "orb" (any shot without a look of its own): a crackling ball of energy in its colour, spiky light turning round a
//     white heart, sparks flying off it
//   * "beam" / "bullet" / "disintegrate": a bolt of light, a white-hot core in a glow of its colour, pointed at both ends
// The particles they shed and burst into are EffectsView's (EffectsView.Elements.cs).
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class ProjectilesView
    {
        enum ShotLook { None, Fire, Acid, Ice, Freeze, Energy, Bolt, Plain }

        static ShotLook LookOf(string visual)
        {
            switch (visual)
            {
                case "fireball": case "bluefire": return ShotLook.Fire;
                case "acid": return ShotLook.Acid;
                case "icespike": return ShotLook.Ice;
                case "freeze": return ShotLook.Freeze;
                case "beam": case "bullet": case "disintegrate": return ShotLook.Bolt;
                default: return ShotLook.Energy; // (only reached by shots no other look took)
            }
        }

        static readonly Color FlameRed = new Color(1f, 0.26f, 0.05f), FlameOrange = new Color(1f, 0.5f, 0.12f), FlameGold = new Color(1f, 0.8f, 0.25f), FlameHot = new Color(1f, 0.97f, 0.75f);
        static readonly Color BlueDeep = new Color(0.1f, 0.3f, 1f), BlueMid = new Color(0.25f, 0.6f, 1f), BlueLight = new Color(0.6f, 0.88f, 1f), BlueHot = new Color(0.9f, 0.98f, 1f);
        static readonly Color BlueFire = new Color(0.3f, 0.6f, 1f);
        static readonly Color AcidGreen = new Color(0.45f, 0.95f, 0.18f);
        static readonly Color IceTint = new Color(0.82f, 0.95f, 1f, 0.9f), FrostGlow = new Color(0.6f, 0.85f, 1f);

        // A part of a shot: a mesh child of `parent` with its own material.
        static Transform Part(Transform parent, Mesh mesh, Material mat, Vector3 pos, Vector3 scale)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go.transform;
        }

        // A streak left behind (vertex-coloured, so it fades along its length from head to tail).
        static TrailRenderer AddTrail(GameObject go, Color head, Color tail, float time, float startWidth, float endWidth, bool additive)
        {
            var tr = go.AddComponent<TrailRenderer>();
            tr.sharedMaterial = Shared(additive ? Mat.Glow : Mat.GlowAlpha, Color.white);
            tr.time = time;
            tr.startWidth = startWidth;
            tr.endWidth = endWidth;
            tr.minVertexDistance = 0.5f;
            tr.startColor = head;
            tr.endColor = tail;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return tr;
        }

        static Color A(Color c, float a) => new Color(c.r, c.g, c.b, a);

        // The shots' materials, one per kind and colour, shared (shots come and go dozens a match: none is ever recoloured).
        enum Mat { Glow, GlowAlpha, Additive, Ice, Flat }
        static readonly Dictionary<(Mat, Color), Material> sharedMats = new Dictionary<(Mat, Color), Material>();

        static Material Shared(Mat kind, Color c)
        {
            if (sharedMats.TryGetValue((kind, c), out var m) && m != null) return m;
            m = kind == Mat.Glow ? Mats.Glow(c) : kind == Mat.GlowAlpha ? Mats.Glow(c, false) : kind == Mat.Additive ? Mats.Unlit(c, true) : kind == Mat.Flat ? Mats.Unlit(c) : Mats.Ice(c);
            sharedMats[(kind, c)] = m;
            return m;
        }

        static Material Glow(Color c) => Shared(Mat.Glow, c);
        static Material gooMat, shineMat;

        // Low performance (lowFx): every one of these a plain glowing ball (a capsule along its flight for a bolt or an ice
        // spike), a halo round it and a trail.
        void CreatePlain(Entry e)
        {
            e.look = ShotLook.Plain;
            float r = e.r;
            bool along = e.visual == "beam" || e.visual == "bullet" || e.visual == "disintegrate" || e.visual == "icespike";
            e.model = e.go.transform;
            var shape = along ? PrimitiveType.Capsule : PrimitiveType.Sphere;
            Mats.Primitive(shape, e.go.transform, Shared(Mat.Flat, Color.Lerp(e.color, Color.white, 0.6f))).transform.localScale =
                along ? new Vector3(r * 1.1f, r * 3.2f, r * 1.1f) : Vector3.one * r * 1.5f;
            Mats.Primitive(shape, e.go.transform, Shared(Mat.Additive, A(e.color, 0.45f))).transform.localScale =
                along ? new Vector3(r * 2.6f, r * 4.6f, r * 2.6f) : Vector3.one * r * 3.2f;
            AddTrail(e.go, A(e.color, 0.7f), A(e.color, 0), along ? 0.12f : 0.2f, r * (along ? 1.8f : 2.4f), 0, true);
            e.parts = along ? null : new Transform[0]; // (null: turned along its flight; else pulsing)
        }

        void CreateElemental(Entry e)
        {
            if (lowFx) { CreatePlain(e); return; }
            e.look = LookOf(e.visual);
            float r = e.r;
            var t = e.go.transform;
            switch (e.look)
            {
                case ShotLook.Fire:
                {
                    // flames streaming back off a white-hot heart (the holder turns to face its flight: +X forward)
                    var flame = new GameObject("flame").transform;
                    flame.SetParent(t, false);
                    e.model = flame;
                    var m = ElementMeshes.Flame();
                    bool blue = e.visual == "bluefire";
                    Color c0 = blue ? BlueDeep : FlameRed, c1 = blue ? BlueMid : FlameOrange, c2 = blue ? BlueLight : FlameGold, hot = blue ? BlueHot : FlameHot;
                    e.parts = new[]
                    {
                        Part(flame, m, Glow(A(c0, 0.85f)), new Vector3(0.1f * r, 0, 0.2f), Vector3.one * r * 1.3f),
                        Part(flame, m, Glow(A(c1, 0.9f)), new Vector3(0, 0, 0.1f), Vector3.one * r * 1.0f),
                        Part(flame, m, Glow(A(c2, 0.95f)), new Vector3(-0.05f * r, 0, 0), Vector3.one * r * 0.72f),
                    };
                    Part(t, EffectsView.GlowDiscMesh(), Glow(A(c1, 0.45f)), new Vector3(0, 0, 0.4f), Vector3.one * r * 2.4f);
                    Part(t, EffectsView.GlowDiscMesh(), Glow(hot), new Vector3(0, 0, -0.3f), Vector3.one * r * 0.95f);
                    AddTrail(e.go, A(c1, 0.7f), A(c0, 0), 0.12f, r * 1.5f, 0, true);
                    break;
                }
                case ShotLook.Acid:
                {
                    // a glob of goo: a toon-lit ball with two lumps wobbling on it, glowing a little at its rim
                    if (gooMat == null)
                    {
                        gooMat = Mats.Toon(AcidGreen, null, 0.0035f);
                        gooMat.SetFloat("_Posterize", 7);
                        gooMat.SetColor("_Rim", new Color(0.65f, 1f, 0.3f));
                        gooMat.SetColor("_Emission", new Color(0.08f, 0.22f, 0.02f));
                        shineMat = Mats.Unlit(new Color(0.92f, 1f, 0.8f, 0.85f));
                    }
                    var goo = gooMat;
                    var blob = new GameObject("blob").transform;
                    blob.SetParent(t, false);
                    e.model = blob;
                    var main = Mats.Primitive(PrimitiveType.Sphere, blob, goo).transform;
                    main.localScale = Vector3.one * r * 2;
                    var lump1 = Mats.Primitive(PrimitiveType.Sphere, blob, goo).transform;
                    lump1.localScale = Vector3.one * r * 1.1f;
                    var lump2 = Mats.Primitive(PrimitiveType.Sphere, blob, goo).transform;
                    lump2.localScale = Vector3.one * r * 0.8f;
                    e.parts = new[] { main, lump1, lump2 };
                    // its wet shine, up and to the left (outside the blob, so it stays there as the blob turns)
                    var shine = Mats.Primitive(PrimitiveType.Sphere, t, shineMat).transform;
                    shine.localPosition = new Vector3(-0.38f * r, 0.42f * r, -1.05f * r);
                    shine.localScale = new Vector3(0.42f, 0.26f, 0.1f) * r;
                    shine.localRotation = Quaternion.Euler(0, 0, 35);
                    AddTrail(e.go, A(AcidGreen, 0.75f), A(AcidGreen, 0), 0.14f, r * 1.3f, r * 0.2f, false);
                    break;
                }
                case ShotLook.Ice:
                case ShotLook.Freeze:
                {
                    // a shard of ice along its flight (the holder's +Y), its tip forward; the freeze ray's a cluster
                    bool freeze = e.look == ShotLook.Freeze;
                    var shard = new GameObject("shard").transform;
                    shard.SetParent(t, false);
                    e.model = shard;
                    var ice = Shared(Mat.Ice, IceTint);
                    var crystal = ElementMeshes.Crystal();
                    if (freeze)
                    {
                        Part(shard, crystal, ice, Vector3.zero, new Vector3(r * 1.3f, r * 3.4f, r * 1.3f));
                        for (int i = 0; i < 3; i++) // three smaller ones raked back off it, round its axis
                        {
                            var p = Part(shard, crystal, ice, Vector3.zero, new Vector3(r * 0.7f, r * 2f, r * 0.7f));
                            p.localRotation = Quaternion.Euler(0, i * 120, 0) * Quaternion.Euler(0, 0, 38);
                            p.localPosition = p.localRotation * new Vector3(0, -r * 0.2f, 0) + new Vector3(0, -r * 0.5f, 0);
                        }
                        Part(t, EffectsView.GlowDiscMesh(), Glow(A(FrostGlow, 0.55f)), new Vector3(0, 0, 1), Vector3.one * r * 2.8f);
                        Part(t, EffectsView.GlowDiscMesh(), Glow(A(Color.white, 0.7f)), new Vector3(0, 0, -1.5f), Vector3.one * r * 1.1f);
                    }
                    else
                    {
                        Part(shard, crystal, ice, Vector3.zero, new Vector3(r * 1.35f, r * 5f, r * 1.35f));
                        Part(t, EffectsView.GlowDiscMesh(), Glow(A(FrostGlow, 0.3f)), new Vector3(0, 0, 1), Vector3.one * r * 2.2f);
                    }
                    AddTrail(e.go, A(FrostGlow, freeze ? 0.6f : 0.4f), A(Color.white, 0), 0.1f, r * (freeze ? 1.6f : 0.9f), 0, true);
                    break;
                }
                case ShotLook.Bolt:
                {
                    // a bolt of light along its flight (the go turns: its +Y forward): a white-hot core in a glow of its colour
                    var lens = ElementMeshes.GlowLens();
                    bool small = e.visual == "bullet";
                    Part(t, lens, Glow(A(e.color, 0.85f)), new Vector3(0, 0, 0.2f), new Vector3(r * 3f, r * (small ? 2.8f : 3.6f), 1));
                    Part(t, lens, Glow(Color.Lerp(e.color, Color.white, 0.75f)), new Vector3(0, 0.2f * r, 0), new Vector3(r * 1.1f, r * (small ? 2.2f : 2.8f), 1));
                    Part(t, EffectsView.GlowDiscMesh(), Glow(A(e.color, 0.5f)), new Vector3(0, r * 1.2f, 0.3f), Vector3.one * r * 1.6f);
                    AddTrail(e.go, A(e.color, 0.7f), A(e.color, 0), 0.1f, r * 1.5f, 0, true);
                    break;
                }
                default:
                {
                    // crackling energy: two spiky stars of light turning opposite ways round a white heart, in a glow
                    Part(t, EffectsView.GlowDiscMesh(), Glow(A(e.color, 0.7f)), new Vector3(0, 0, 0.5f), Vector3.one * r * 2.8f);
                    e.parts = new[]
                    {
                        Part(t, EffectsView.StarMesh(), Shared(Mat.Additive, A(e.color, 0.9f)), new Vector3(0, 0, 0.1f), Vector3.one * r * 2f),
                        Part(t, EffectsView.StarMesh(), Shared(Mat.Additive, A(Color.Lerp(e.color, Color.white, 0.6f), 0.9f)), Vector3.zero, Vector3.one * r * 1.5f),
                    };
                    Part(t, EffectsView.GlowDiscMesh(), Glow(Color.Lerp(e.color, Color.white, 0.75f)), new Vector3(0, 0, -0.2f), Vector3.one * r * 1.1f);
                    AddTrail(e.go, A(e.color, 0.65f), A(e.color, 0), 0.14f, r * 1.6f, 0, true);
                    break;
                }
            }
        }

        // Places and animates an elemental shot, and sheds its particles; false: not one (the switch in Update draws it).
        bool UpdateElemental(Entry e, Projectile p, float x, float y, Vector2 vel, float time, float dtFrames)
        {
            if (e.look == ShotLook.None) return false;
            if (vel.sqrMagnitude > 1e-6f) e.dir = vel.normalized;
            else if (e.dir == Vector2.zero) e.dir = new Vector2(p.facing, 0);
            float r = e.r, ang = Mathf.Atan2(e.dir.y, e.dir.x) * Mathf.Rad2Deg, ph = p.uid * 1.7f;
            e.go.transform.localPosition = new Vector3(x, y, -1);
            e.shed += dtFrames;
            int shed = 0;
            while (e.shed >= 1) { e.shed -= 1; shed++; }
            switch (e.look)
            {
                case ShotLook.Fire:
                    e.model.localRotation = Quaternion.Euler(0, 0, ang);
                    for (int i = 0; i < e.parts.Length; i++)
                    {
                        float fl = 1 + 0.16f * Mathf.Sin(time * 27 + i * 2.1f + ph) + 0.08f * Mathf.Sin(time * 41 + i);
                        float k = r * (i == 0 ? 1.3f : i == 1 ? 1f : 0.72f);
                        e.parts[i].localScale = new Vector3(k * fl, k * (1.5f - 0.5f * fl), 1);
                        e.parts[i].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(time * 13 + i * 1.3f + ph) * 7);
                    }
                    if (e.visual != "bluefire") for (int i = 0; i < shed; i++) effects.FireTrail(x, y, vel, r); // (blue: its trail alone)
                    break;
                case ShotLook.Acid:
                {
                    // stretched along its flight, wobbling; its lumps rolling round it
                    float s = Mathf.Min(1, vel.magnitude / 3), wob = Mathf.Sin(time * 17 + ph) * 0.08f;
                    e.model.localRotation = Quaternion.Euler(0, 0, ang - 90);
                    e.model.localScale = new Vector3(1 - 0.12f * s - wob, 1 + 0.28f * s + wob, 1 - 0.12f * s - wob);
                    float a1 = time * 3.1f + ph, a2 = -time * 2.3f + ph * 2;
                    e.parts[1].localPosition = new Vector3(Mathf.Cos(a1) * 0.5f * r, Mathf.Sin(a1) * 0.35f * r - 0.2f * r, -0.3f * r);
                    e.parts[2].localPosition = new Vector3(Mathf.Cos(a2) * 0.55f * r, Mathf.Sin(a2) * 0.5f * r + 0.25f * r, 0.2f * r);
                    for (int i = 0; i < shed; i++) effects.AcidTrail(x, y, vel, r);
                    break;
                }
                case ShotLook.Ice:
                case ShotLook.Freeze:
                {
                    bool freeze = e.look == ShotLook.Freeze;
                    e.model.localRotation = Quaternion.Euler(0, 0, ang - 90) * Quaternion.Euler(0, p.age * (freeze ? 14f : 5f) + ph * 30, 0);
                    for (int i = 0; i < shed; i++)
                        if (freeze || (p.age + i) % 2 == 0) effects.FrostTrail(x, y, vel, r);
                    break;
                }
                case ShotLook.Bolt:
                    e.go.transform.localRotation = Quaternion.Euler(0, 0, ang - 90);
                    if (e.visual == "disintegrate") for (int i = 0; i < shed; i++) effects.EnergyTrail(x, y, vel, e.color, r);
                    break;
                case ShotLook.Plain:
                    if (e.parts == null) e.go.transform.localRotation = Quaternion.Euler(0, 0, ang - 90);
                    else e.go.transform.localScale = Vector3.one * (1 + 0.12f * Mathf.Sin(time * 25 + p.uid));
                    break;
                default:
                {
                    float fl = 1 + 0.12f * Mathf.Sin(time * 31 + ph);
                    e.parts[0].localRotation = Quaternion.Euler(0, 0, time * 260 + ph * 40);
                    e.parts[0].localScale = Vector3.one * r * 2f * fl;
                    e.parts[1].localRotation = Quaternion.Euler(0, 0, -time * 380 + 22);
                    e.parts[1].localScale = Vector3.one * r * 1.5f * (2 - fl);
                    for (int i = 0; i < shed; i++) effects.EnergyTrail(x, y, vel, e.color, r);
                    break;
                }
            }
            return true;
        }

        // An elemental shot gone (it hit something or ran out): bursts the way its element does. False: the generic pop.
        bool GoneElemental(Entry e, Vector3 pos)
        {
            switch (e.look)
            {
                case ShotLook.Fire:
                    if (e.visual == "bluefire") effects.EnergyBurst(pos.x, pos.y, BlueFire, e.r * 1.4f);
                    else effects.FireBurst(pos.x, pos.y, e.r * 1.2f);
                    return true;
                case ShotLook.Acid: effects.AcidSplat(pos.x, pos.y, e.r); return true;
                case ShotLook.Ice: effects.IceBurst(pos.x, pos.y, e.r * 1.1f); return true;
                case ShotLook.Freeze: effects.IceBurst(pos.x, pos.y, e.r * 1.4f); return true;
                case ShotLook.Energy: effects.EnergyBurst(pos.x, pos.y, e.color, e.r); return true;
                default: return false;
            }
        }
    }
}
