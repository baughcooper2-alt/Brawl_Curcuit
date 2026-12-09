// =============================================================================
// EffectsView.Breaker.cs - the fighters' own Circuit Breakers on the stage (EffectsView's part; Sim/Engine/Breaker.cs):
//   * Donny's Volcano Bong: the volcano coming up out of the ground behind the stage while he rips ("volcanoRise": over its
//     frames), rumbling and steaming; erupting as he exhales (his "storm" from the sky): a glare off the crater, a column of
//     black smoke, lava thrown up out of it; sinking back down once the rain is over ("stormEnd"). His huge exhale ("bigExhale").
//   * Beast Boy's T. rex roar ("trexRoar"): rings of air rolling out of its jaws, dust off the floor, the camera shaken.
//   * Aang's Avatar State ("avatarState": its frames): a sphere of wind round him, light pulsing off him; every rock the floor
//     throws up (avatarRock) rocks the stage and kicks up dust.
//   * WALL-E's TRASH COMPACTOR ("compactorChurn", twice a turn): smoke out of his top, sparks and scraps, a jolt.
//   * Pops' cosmic god form ("godFlames": its frames): pink fire licking up off his whole body.
//   * Bill's final form ("billFinal": its frames): EffectsView.BillFinal.cs.
//   * Cuphead's giant: his blip ("chBlip"), its coming up, hits on it, beaten, him back (the giant itself: GiantView.cs).
//   * Mike Nolan's pummel: the stage dark behind the fight ("nolanDark"), its blows growing ("nolanHit"), his flashes ("zip").
//   * Jonesy's AIR DROP: EffectsView.AirDrop.cs.
// The volcano is assets/models/props/volcano.glb (tools/props/build_breaker_props.py), 1 tall, its crater on top.
// =============================================================================
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        const float VolcanoHeight = 520, VolcanoZ = 260, VolcanoSink = 150;
        GameObject volcano;
        Vector3 volcanoAt;            // where it stands once it's up (its foot; its crater VolcanoHeight above)
        float volcanoAge = -1, volcanoRise = 150, volcanoSinking = -1, eruptAge = -1, volcanoPuff;
        int avatarPort = -1;
        float avatarLeft, avatarPuff;
        GameObject avatarOrb;
        Material avatarMat;
        static readonly Color AvatarBlue = new Color(0.72f, 0.92f, 1f);

        static float Smooth01(float u) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(u));

        bool BreakerFx(SimWorld w, SimEvent e)
        {
            switch (e.type)
            {
                case "volcanoRise": StartVolcano(w, e.r > 0 ? (float)e.r : 150); return true;
                case "storm":
                    if (e.id == "sky" && volcano != null) Erupt();
                    return true;
                case "stormEnd":
                    if (e.id == "sky" && volcano != null && volcanoSinking < 0) volcanoSinking = 0;
                    return true;
                case "bigExhale":
                {
                    float x = (float)(e.x + e.dx), y = (float)(e.y + e.dy), dir = e.dx >= 0 ? 1 : -1;
                    for (int i = 0; i < 4; i++) Smoke(x + dir * i * 22, y + i * 7, 34 + i * 9);
                    return true;
                }
                case "trexRoar":
                {
                    float x = (float)(e.x + e.dx), y = (float)(e.y + e.dy);
                    var air = new Color(1, 1, 1, 0.55f);
                    Ring(x, y, air, 70, 18);
                    Ring(x, y, air, 120, 26);
                    Ring(x, y, air, 180, 34);
                    Dust((float)e.x, (float)e.y, 10, 30);
                    shakeRequest = Mathf.Max(shakeRequest, 4);
                    return true;
                }
                // Cuphead's giant (Sim/Engine/Giant.cs; GiantView draws it): his shrink to a blip with a twinkle; its coming up
                // (a rumble); hits on it; beaten (a burst of stars); him back
                case "chBlip": case "giantBack":
                    Flash((float)e.x, (float)e.y + 20, Color.white, 26, 10);
                    Sparks((float)e.x, (float)e.y + 20, new Color(1f, 0.95f, 0.7f), 8, 1.4f, 16);
                    return true;
                case "giant": shakeRequest = Mathf.Max(shakeRequest, 3.5f); return true;
                case "giantHit":
                    Sparks((float)e.x, (float)e.y, Color.white, 6, 1.8f, 12);
                    Flash((float)e.x, (float)e.y, new Color(1f, 0.9f, 0.6f), 22, 6);
                    return true;
                case "giantBeaten":
                    Ring((float)e.x, (float)e.y, Color.white, 160, 24);
                    Sparks((float)e.x, (float)e.y + 60, new Color(1f, 0.95f, 0.5f), 16, 2.4f, 30);
                    shakeRequest = Mathf.Max(shakeRequest, 3);
                    return true;
                case "giantPunch": shakeRequest = Mathf.Max(shakeRequest, 1.5f); return true;
                // Mike Nolan's pummel: the stage going dark behind them while it lasts ("nolanDark": its frames); each blow's
                // flash and ring, bigger the further into it ("nolanHit"; v 3: the slam); a streak where he flashed from ("zip")
                case "nolanDark":
                    StartNolanDark((float)e.x, (float)e.y, Mathf.Max(1, (float)e.r));
                    return true;
                case "nolanHit":
                {
                    float grow = 1 + (nolanDarkFrames > 0 ? Mathf.Clamp01(nolanDarkAge / nolanDarkFrames) * 1.6f : 0) + (e.r >= 3 ? 1.5f : 0);
                    float x = (float)(e.x + e.dx), y = (float)(e.y + e.dy) + 28;
                    Flash(x, y, Color.white, 30 * grow, 8);
                    Ring(x, y, new Color(1f, 0.85f, 0.5f), 40 * grow, 12);
                    Sparks(x, y, new Color(1f, 0.9f, 0.6f), (int)(6 * grow), 1.6f * grow, 14);
                    shakeRequest = Mathf.Max(shakeRequest, 1.2f * grow);
                    return true;
                }
                case "zip":
                    for (int i = 1; i <= 4; i++) Flash((float)(e.x + e.dx * i / 5), (float)(e.y + e.dy * i / 5) + 30, new Color(1f, 1f, 1f, 0.5f), 14, 5);
                    return true;
                case "godFlames": // Pops' cosmic god form: pink fire all over him for its frames
                    godPort = e.port;
                    godLeft = (float)e.r;
                    Flash((float)e.x, (float)e.y + 30, GodPink, 70, 18);
                    Ring((float)e.x, (float)e.y + 30, GodPink, 100, 22);
                    shakeRequest = Mathf.Max(shakeRequest, 2.5f);
                    return true;
                case "avatarState":
                    avatarPort = e.port;
                    avatarLeft = (float)e.r;
                    Flash((float)e.x, (float)e.y + 24, AvatarBlue, 60, 18);
                    Ring((float)e.x, (float)e.y + 24, AvatarBlue, 90, 24);
                    shakeRequest = Mathf.Max(shakeRequest, 2.5f);
                    return true;
                case "compactorChurn": // WALL-E's compactor crushing whoever's in it: smoke out of his top, sparks, scraps, a jolt
                {
                    float x = (float)(e.x + e.dx), y = (float)(e.y + e.dy);
                    Smoke(x, y + 6, 12);
                    Sparks(x, y, new Color(1f, 0.75f, 0.3f), 8, 1.8f, 14);
                    Sparks(x, y, new Color(0.55f, 0.45f, 0.35f), 6, 1.3f, 22);
                    Flash(x, y, new Color(1f, 0.9f, 0.6f), 10, 6, 0.5f);
                    shakeRequest = Mathf.Max(shakeRequest, 1.2f);
                    return true;
                }
                case "projectile" when e.id == "avatarRock": // (and on to the usual shot handling)
                    shakeRequest = Mathf.Max(shakeRequest, 1.4f);
                    Dust((float)e.x, (float)e.y, 6, 8);
                    return false;
            }
            return false;
        }

        // --- Donny's volcano ------------------------------------------------------------------------------------------
        void StartVolcano(SimWorld w, float frames)
        {
            ClearVolcano();
            var asset = ModelLibrary.Get("assets/models/props/volcano.glb");
            if (asset == null) return;
            var st = w.Stage;
            float floor = st.solids.Count > 0 ? (float)st.solids[0].y2 : 0;
            volcano = new GameObject("Volcano");
            volcano.transform.SetParent(root, false);
            Mats.GlowParts(asset.Instantiate(volcano.transform));
            volcano.transform.localScale = Vector3.one * VolcanoHeight;
            volcanoAt = new Vector3((float)(st.camera.left + st.camera.right) / 2, floor - VolcanoHeight * 0.5f, VolcanoZ);
            volcanoAge = 0;
            volcanoRise = Mathf.Max(1, frames);
            volcanoSinking = eruptAge = -1;
            PlaceVolcano();
        }

        void Erupt()
        {
            eruptAge = 0;
            var crater = volcano.transform.localPosition + Vector3.up * VolcanoHeight;
            var glare = MeshFx(GlowDiscMesh(), new Color(1f, 0.6f, 0.2f), true, 50, (fx, t) =>
            {
                fx.go.transform.localPosition = crater + Vector3.back * 5;
                fx.go.transform.localScale = Vector3.one * Mathf.Lerp(120, 320, t);
                fx.mat.SetColor("_Color", new Color(1f, 0.6f, 0.2f, 1 - t));
            }, false, true);
            shakeRequest = Mathf.Max(shakeRequest, 5);
        }

        void PlaceVolcano()
        {
            float up = Smooth01(volcanoAge / volcanoRise), down = volcanoSinking >= 0 ? Smooth01(volcanoSinking / VolcanoSink) : 0;
            float k = up * (1 - down);
            var p = volcanoAt + Vector3.down * VolcanoHeight * 1.05f * (1 - k);
            if (up < 1 || (down > 0 && down < 1)) p.x += Mathf.Sin(clock * 1.9f) * 2.5f; // (rumbling as it moves)
            volcano.transform.localPosition = p;
        }

        void UpdateVolcano(float dt)
        {
            if (volcano == null) return;
            volcanoAge += dt;
            if (volcanoSinking >= 0) volcanoSinking += dt;
            PlaceVolcano();
            bool moving = volcanoAge < volcanoRise || (volcanoSinking >= 0 && volcanoSinking < VolcanoSink);
            if (moving) shakeRequest = Mathf.Max(shakeRequest, 0.6f);
            var crater = volcano.transform.localPosition + Vector3.up * VolcanoHeight * 0.98f;
            volcanoPuff += dt;
            float every = eruptAge >= 0 && volcanoSinking < 0 ? 2.5f : 9;
            while (volcanoPuff >= every)
            {
                volcanoPuff -= every;
                bool erupting = eruptAge >= 0 && volcanoSinking < 0;
                var r = Random.insideUnitSphere;
                // the smoke: fire-lit at the crater, cooling to black as it billows up and spreads
                puffs.Add(new PuffBatch.Puff
                {
                    pos = crater + new Vector3(r.x * 26, r.y * 6, r.z * 8), vel = new Vector3(r.x * 0.5f, erupting ? 2.2f + Random.value : 0.6f, 0),
                    drag = 0.985f, rise = erupting ? 0.5f : 0.25f, size = erupting ? Random.Range(38f, 64f) : Random.Range(20f, 30f), grow = 2.6f,
                    life = erupting ? 170 : 90, erodeFrom = 0.55f, cool = 0.35f, spin = Random.Range(-0.01f, 0.01f),
                    lit0 = erupting ? new Color(1f, 0.6f, 0.25f) : new Color(0.85f, 0.82f, 0.8f), lit1 = new Color(0.3f, 0.28f, 0.29f),
                    shade0 = erupting ? new Color(0.55f, 0.15f, 0.05f) : new Color(0.55f, 0.55f, 0.6f), shade1 = new Color(0.1f, 0.09f, 0.1f),
                });
                // and lava thrown up out of it
                if (erupting && !lowFx && Random.value < 0.6f)
                    puffs.Add(new PuffBatch.Puff
                    {
                        pos = crater, vel = new Vector3(Random.Range(-2.2f, 2.2f), Random.Range(4f, 7f), 0), drag = 0.97f, rise = -0.5f,
                        size = Random.Range(8f, 14f), grow = -0.4f, life = 40, erodeFrom = 0.6f, cool = 0.8f,
                        lit0 = FireHot, lit1 = new Color(1f, 0.35f, 0.08f), shade0 = FireOrange, shade1 = new Color(0.5f, 0.08f, 0.02f),
                    });
            }
            if (eruptAge >= 0) eruptAge += dt;
            if (volcanoSinking >= VolcanoSink) ClearVolcano();
        }

        void ClearVolcano()
        {
            if (volcano != null) Object.Destroy(volcano);
            volcano = null;
            volcanoAge = eruptAge = volcanoSinking = -1;
        }

        // --- Aang's Avatar State --------------------------------------------------------------------------------------
        void UpdateAvatar(float dt)
        {
            var w = fxWorld;
            var f = avatarPort >= 0 && w != null && avatarPort < w.fighters.Count ? w.fighters[avatarPort] : null;
            var def = f != null ? GameData.Character(f.charId) : null;
            if (f != null && (avatarLeft <= 0 || !f.IsActive || def.breaker == null || f.move != def.breaker.move)) f = null;
            if (f == null)
            {
                if (avatarOrb != null) Object.Destroy(avatarOrb);
                if (avatarMat != null) Object.Destroy(avatarMat);
                avatarOrb = null;
                avatarMat = null;
                avatarPort = -1;
                return;
            }
            avatarLeft -= dt;
            float h = (float)def.height;
            var c = new Vector3((float)f.x, (float)f.y + h * 0.5f, 0);
            if (avatarOrb == null)
            {
                avatarMat = Mats.Unlit(new Color(AvatarBlue.r, AvatarBlue.g, AvatarBlue.b, 0.2f), true);
                avatarOrb = Mats.Primitive(PrimitiveType.Sphere, root, avatarMat);
                avatarOrb.name = "Avatar State wind";
            }
            float pulse = 0.5f + 0.5f * Mathf.Sin(clock * 0.12f);
            avatarOrb.transform.localPosition = c;
            avatarOrb.transform.localScale = Vector3.one * h * (2.1f + 0.12f * pulse);
            avatarOrb.transform.localRotation = Quaternion.Euler(0, clock * 3, clock * 1.3f);
            avatarMat.SetColor("_Color", new Color(AvatarBlue.r, AvatarBlue.g, AvatarBlue.b, 0.12f + 0.1f * pulse));
            // the wind tearing round him
            avatarPuff += dt;
            while (avatarPuff >= 3)
            {
                avatarPuff -= 3;
                float a = Random.value * Mathf.PI * 2;
                var p = c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * h * 1.05f;
                puffs.Add(new PuffBatch.Puff
                {
                    pos = p, vel = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0) * 2.4f, drag = 0.95f, rise = 0, size = h * 0.1f, grow = 1.2f, life = 18,
                    erodeFrom = 0.3f, lit0 = Color.white, lit1 = AvatarBlue, shade0 = AvatarBlue, shade1 = AvatarBlue,
                });
            }
        }

        // --- Pops' cosmic god form ------------------------------------------------------------------------------------
        static readonly Color GodPink = new Color(1f, 0.35f, 0.85f), GodHot = new Color(1f, 0.8f, 0.97f);
        int godPort = -1;
        float godLeft, godPuff;

        void UpdateGodFlames(float dt)
        {
            var w = fxWorld;
            var f = godPort >= 0 && w != null && godPort < w.fighters.Count ? w.fighters[godPort] : null;
            if (f == null || godLeft <= 0 || !f.IsActive) { godPort = -1; return; }
            godLeft -= dt;
            float h = (float)GameData.Character(f.charId).height;
            godPuff += dt;
            while (godPuff >= 1.5f)
            {
                godPuff -= 1.5f;
                // tongues of pink fire licking up off his whole body
                var p = new Vector3((float)f.x + Random.Range(-0.4f, 0.4f) * h, (float)f.y + Random.Range(0.05f, 0.95f) * h, -2);
                puffs.Add(new PuffBatch.Puff
                {
                    pos = p, vel = new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(0.8f, 1.6f), 0), drag = 0.96f, rise = 0.3f,
                    size = h * Random.Range(0.06f, 0.11f), grow = -0.5f, life = 22, erodeFrom = 0.4f, cool = 0.5f,
                    lit0 = GodHot, lit1 = GodPink, shade0 = GodPink, shade1 = new Color(0.55f, 0.1f, 0.45f),
                });
            }
        }

        void UpdateBreakerFx(float dt)
        {
            UpdateVolcano(dt);
            UpdateAvatar(dt);
            UpdateGodFlames(dt);
            UpdateNolanDark(dt);
        }

        void ClearBreakerFx()
        {
            ClearVolcano();
            if (avatarOrb != null) Object.Destroy(avatarOrb);
            if (avatarMat != null) Object.Destroy(avatarMat);
            avatarOrb = null;
            avatarMat = null;
            avatarPort = -1;
            ClearNolanDark();
        }

        // --- Mike Nolan's pummel: the stage dark behind the fight -----------------------------------------------------------
        GameObject nolanDark;
        Material nolanDarkMat;
        float nolanDarkAge, nolanDarkFrames;

        void StartNolanDark(float x, float y, float frames)
        {
            ClearNolanDark();
            nolanDarkMat = Mats.Unlit(new Color(0.02f, 0.01f, 0.04f, 0));
            nolanDark = Mats.Primitive(PrimitiveType.Quad, root, nolanDarkMat);
            nolanDark.transform.localPosition = new Vector3(x, y, 14); // (just behind the fighters: they stay lit)
            nolanDark.transform.localScale = new Vector3(9000, 6000, 1);
            nolanDarkAge = 0;
            nolanDarkFrames = frames;
        }

        void UpdateNolanDark(float dt)
        {
            if (nolanDark == null) return;
            nolanDarkAge += dt;
            float a = Mathf.Min(Smooth01(nolanDarkAge / (nolanDarkFrames * 0.8f)) * 0.72f, Smooth01((nolanDarkFrames + 40 - nolanDarkAge) / 40f) * 0.72f);
            Mats.SetUnlit(nolanDarkMat, new Color(0.02f, 0.01f, 0.04f, a), false);
            if (nolanDarkAge >= nolanDarkFrames + 40) ClearNolanDark();
        }

        void ClearNolanDark()
        {
            if (nolanDark != null) Object.Destroy(nolanDark);
            if (nolanDarkMat != null) Object.Destroy(nolanDarkMat);
            nolanDark = null;
            nolanDarkMat = null;
            nolanDarkFrames = 0;
        }
    }
}
