// The match camera, a 2.5D platform-fighter camera (tuning in CameraSettings: Resources/BrawlCircuit/CameraSettings).
//
//   1. Targets: the fighters in play are registered (RegisterPlayer / UnregisterPlayer; Update keeps the list in step
//      with the sim: a KO unregisters, a respawn registers again). Each is framed where they are plus a little of where
//      they're going (velocityLeadFactor), and one outside the tracking bounds (the blast zones pulled in by
//      trackingInset: as good as gone) no longer widens the frame.
//   2. Box: an axis-aligned box round them (feet to head, any move's own body), padded, at least minBox; the focus its
//      centre lifted by verticalOffset, with a small vertical deadzone so hops don't bob it.
//      The HUD's panels cover the bottom of the screen (hudCover): the view sinks until everyone's feet are above them,
//      and pulls out only when that would cut off the highest head.
//   3. Zoom: the distance that fits the box in the view (both ways, by the field of view and the screen's aspect),
//      clamped to minDistance..maxDistance (a stage can hold it further back: StageDef.minCamDist). It is at its closest
//      only while they touch: every unit apart beyond closeGap takes it zoomPerGap further out, so any knockback opens
//      the view. Somebody alone in play is framed from aloneDistance.
//      One on one (duel), whoever is off the stage getting back, or waiting on the respawn pad, may sit close to the edge
//      of the screen: less padding on their side and no lead, so the fight stays large (CameraSettings: Duel).
//   4. Stage bounds: the visible view (at its distance) never goes past the stage's camera rectangle grown by
//      stageBoundsMargin; a view wider / taller than it holds the rectangle's centre on that axis.
//   5. Smoothing: SmoothDamp, panning on panSmoothTime, easing out slowly while everyone is well inside the frame
//      (zoomOutEaseTime), fast as someone nears its edge (zoomOutSmoothTime), and closing in slow
//      (zoomInSmoothTime); after a KO the zoom holds koZoomHoldDelay before it may close in. Whoever isn't flying off
//      from a hard launch is kept on screen whatever the smoothing and the stage bounds leave (KeepInFrame, run last).
//   6. Tilt: away from the stage's middle it turns and tips a few degrees back toward it, round the focus (the frame
//      stays where it was; the 3D set shows its sides).
//   7. Feedback: trauma-based shake (AddTrauma / Shake: decayed Perlin noise on position and roll, plus a kick along the
//      hit that springs back), added after all the framing so it never moves the target; TriggerZoomPunch (Punch) pushes
//      in toward a point for a moment; Focus is the finishing blow's close-up; Hold lets a stage's opening or an entrance
//      take the shot.
//   8. Debug: CameraRigGizmos (on the camera) draws the tracking bounds, the stage bounds, the fighters' box and the view.
// The VFX arena can take it over (Free): a camera the developer moves by hand (pan, zoom, orbit), shake still on top.
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public class CameraRig
    {
        public readonly Camera cam;
        public readonly CameraSettings set;
        static CameraSettings current;
        static readonly int FillId = Shader.PropertyToID("_BC_Fill");
        public static float Fov => current != null ? current.fieldOfView : 38f; // (StageView sizes painted backdrops by it)
        public static float Distance { get; private set; } = 240; // how far out the camera is now (hitstop shake grows with it)

        Vector3 pos = new Vector3(0, 30, 240); // the framing: focus x, y and distance (before tilt, shake and punch)
        Vector2 panVel;
        float zoomVel;
        float holdY = float.NaN;   // the height aimed at (it lags inside the vertical deadzone)
        float koHold;              // seconds left of the zoom held after a KO
        Vector2 tilt, tiltVel;     // yaw, pitch (degrees) on top of the base pitch

        // --- 1. targets ---------------------------------------------------------------------------------------------------
        readonly HashSet<int> registered = new HashSet<int>();
        public IReadOnlyCollection<int> Registered => registered;

        public void RegisterPlayer(int port) => registered.Add(port);

        // A fighter out of play (KO'd): no longer framed, and the zoom held a moment so it doesn't snap in on the rest.
        public void UnregisterPlayer(int port)
        {
            if (registered.Remove(port)) koHold = set.koZoomHoldDelay;
        }

        // --- debug: the last frame's working (CameraRigGizmos) ----------------------------------------------------------------
        public int follow = -1; // >= 0: this player alone is framed (Home-Run's bag on its way)
        public Rect DebugTracking { get; private set; }
        public Rect DebugStageBounds { get; private set; }
        public Rect DebugBox { get; private set; }
        public bool DebugHasBox { get; private set; }

        // --- 7. feedback --------------------------------------------------------------------------------------------------
        float trauma;              // 0..1; the shake is trauma²
        float shakeT;
        public float rumble;       // a steady tremble under a very heavy runner (thousandths of the picture's height: the same however far out the camera is)
        float rumbleNow, rumbleT;
        Vector2 shakeDir = Vector2.right; float lean; // the last hard hit's direction: the shake leans along it
        Vector2 jolt, joltVel;     // a kick along the hit that springs back
        Vector2 punchAt; float punchAmt, punchDur = 0.25f, punchT = 99;
        Vector2 focusAt; float focusDist = CloseUp, focusFor = -99, focusK; const float FocusSnap = 0.3f;
        Vector3 holdPose; float holdWeight;

        // Trauma 0..1 (it adds up, capped at 1): the shake is its square, so small knocks are faint and big ones violent.
        public void AddTrauma(float amount) => trauma = Mathf.Clamp01(trauma + Mathf.Max(0, amount));

        // The game's shake sizes (a light hit ~0.5, a smash ~3.5, a mesa landing ~6): as trauma, so the shake's size follows
        // the request in proportion (trauma² = amount / shakeForFullTrauma).
        public float shake
        {
            get => trauma * trauma * set.shakeForFullTrauma;
            set { float want = Mathf.Sqrt(Mathf.Clamp01(value / Mathf.Max(0.01f, set.shakeForFullTrauma))); if (want > trauma) trauma = want; }
        }

        // A hit's shake, leaning the way it sends them: the camera kicks a little along `dir` and springs back.
        public void Shake(float amount, Vector2 dir)
        {
            if (amount <= 0) return;
            shake = amount;
            if (dir.sqrMagnitude < 1e-6f) return;
            dir.Normalize();
            if (amount >= lean * 0.8f) { shakeDir = dir; lean = amount; }
            joltVel += dir * amount * 0.64f;
        }

        // Punch the camera in toward `focusPoint` (x, y in the fighters' plane) by `intensity` (share of the distance) for
        // `duration` seconds: quickly in, eased back out.
        public void TriggerZoomPunch(Vector3 focusPoint, float intensity, float duration)
        {
            float now = punchT < punchDur ? PunchCurve() * punchAmt : 0;
            if (intensity <= now) return;
            punchAt = new Vector2(focusPoint.x, focusPoint.y);
            punchAmt = Mathf.Clamp01(intensity);
            punchDur = Mathf.Max(0.05f, duration);
            punchT = 0;
        }

        // A hard hit's quick zoom-in on the current focus (the effects' punch requests).
        public void Punch(float amount) => TriggerZoomPunch(new Vector3(pos.x, pos.y, 0), amount, 16f / 60f);

        float PunchCurve()
        {
            float inT = punchDur * set.punchInShare;
            if (punchT < inT) return Mathf.SmoothStep(0, 1, punchT / inT);
            return 1 - Mathf.SmoothStep(0, 1, (punchT - inT) / Mathf.Max(0.01f, punchDur - inT));
        }

        // A stage's opening or an entrance takes the camera for this frame: target x, y and distance, weight 1 all its own.
        public void Hold(Vector3 pose, float weight)
        {
            holdPose = pose;
            holdWeight = Mathf.Clamp01(weight);
        }

        const float CloseUp = 55; // (well inside CameraSettings.minDistance, or a close-up from up close would pull back)

        // Zoom in on a point for a moment (the finishing blow).
        public void Focus(Vector2 at, float seconds, float distance = CloseUp)
        {
            focusDist = distance;
            focusAt = at;
            focusFor = seconds;
        }

        public CameraRig(Camera camera)
        {
            cam = camera;
            set = current = CameraSettings.Load();
            cam.fieldOfView = set.fieldOfView;
            cam.nearClipPlane = 1;
            cam.farClipPlane = 3000;
            var gz = cam.GetComponent<CameraRigGizmos>() ?? cam.gameObject.AddComponent<CameraRigGizmos>();
            gz.rig = this;
        }

        // --- The free camera (the VFX arena) ----------------------------------------------------------------------------
        public bool Free { get; private set; }
        Vector3 freeAt;
        float freeDist, freeYaw, freePitch;
        public const float FreeMinDist = 12, FreeMaxDist = 1500;

        public void SetFree(bool on)
        {
            if (on == Free) return;
            Free = on;
            if (on)
            {
                freeAt = new Vector3(pos.x, pos.y, 0);
                freeDist = pos.z;
                freeYaw = -tilt.x;
                freePitch = set.basePitch + tilt.y;
            }
        }

        public void FreeZoom(float factor, Vector2 screenPx)
        {
            SetFree(true);
            float d = Mathf.Clamp(freeDist * factor, FreeMinDist, FreeMaxDist);
            if (PlanePoint(screenPx, out var p)) freeAt += (p - freeAt) * (1 - d / freeDist);
            freeDist = d;
        }

        public void FreePan(Vector2 pixels, float viewHeightPx)
        {
            SetFree(true);
            float perPx = 2 * freeDist * Mathf.Tan(Fov * Mathf.Deg2Rad / 2) / Mathf.Max(1, viewHeightPx);
            freeAt -= (cam.transform.right * pixels.x + cam.transform.up * pixels.y) * perPx;
        }

        public void FreeOrbit(Vector2 pixels)
        {
            SetFree(true);
            freeYaw = Mathf.Clamp(freeYaw + pixels.x * 0.25f, -85, 85);
            freePitch = Mathf.Clamp(freePitch - pixels.y * 0.25f, -60, 85);
        }

        public void FreeReset()
        {
            Free = false;
            SetFree(true);
        }

        bool PlanePoint(Vector2 screenPx, out Vector3 p)
        {
            var ray = cam.ScreenPointToRay(new Vector3(screenPx.x, screenPx.y, 0));
            p = Vector3.zero;
            if (Mathf.Abs(ray.direction.z) < 1e-4f) return false;
            float t = -ray.origin.z / ray.direction.z;
            if (t <= 0) return false;
            p = ray.origin + ray.direction * t;
            return true;
        }

        // A new match: straight to a wide middle shot, everything at rest, everyone registered afresh by the next Update.
        public void Snap()
        {
            pos = new Vector3(0, 24, 170);
            panVel = Vector2.zero; zoomVel = 0; holdY = float.NaN; koHold = 0; follow = -1;
            tilt = tiltVel = Vector2.zero;
            jolt = joltVel = Vector2.zero; trauma = 0; punchT = 99;
            registered.Clear();
            awayNow.Clear();
            seen.Clear();
        }

        // The part of the fighters' plane (z = 0) on screen, for effects that must stay visible (the KO blast).
        public Rect ViewRect()
        {
            float halfH = pos.z * Mathf.Tan(Fov * Mathf.Deg2Rad / 2), halfW = halfH * cam.aspect;
            return new Rect(pos.x - halfW, pos.y - halfH, halfW * 2, halfH * 2);
        }

        readonly Dictionary<int, bool> seen = new Dictionary<int, bool>(); // port -> in play last frame

        // The share of the screen's height, from the bottom, under the HUD's panels (GameUI.HudCover): nobody is framed there.
        public float hudCover;

        public bool duel = true; // one on one: closer while one of them is off the stage or on the respawn pad (Away)

        readonly Dictionary<int, float> awayNow = new Dictionary<int, float>(); // port -> Away, eased (no jump as they leave the pad)

        // How far off the fight this one is (0 on or over the stage .. 1): out past its edge, under it, or on the respawn pad.
        float Away(Fighter f, StageDef st, float fx, float fy)
        {
            if (f.state == FState.RESPAWN) return 1;
            if (st.solids == null || st.solids.Count == 0) return 0;
            var deck = st.solids[0];
            float past = Mathf.Max(fx - (float)deck.x2, (float)deck.x1 - fx), under = (float)deck.y2 - fy;
            return Mathf.Clamp01(Mathf.Max(past, under) / Mathf.Max(1, set.duelAwayFrom));
        }

        // alpha: how far the render is between the last two sim ticks (fighters are drawn there too), so the framing
        // glides with them on a screen faster than 60 Hz. dtFrames: 60ths of a second since the last frame.
        public void Update(SimWorld w, float dtFrames, float alpha = 1)
        {
            float dt = Mathf.Max(0, dtFrames / 60f);
            var st = w.Stage;
            var blast = st.blast;
            float tanH = Mathf.Tan(Fov * Mathf.Deg2Rad / 2), aspect = Mathf.Max(0.1f, cam.aspect);

            // 1. keep the registered list in step with who's in play
            foreach (var f in w.fighters)
            {
                bool inPlay = f.state != FState.KO && f.state != FState.ELIMINATED && f.IsActive;
                if (!seen.TryGetValue(f.port, out bool was) || was != inPlay)
                {
                    if (inPlay) RegisterPlayer(f.port); else UnregisterPlayer(f.port);
                    seen[f.port] = inPlay;
                }
            }

            var tracking = blast != null
                ? Rect.MinMaxRect((float)blast.left + set.trackingInset, (float)blast.bottom + set.trackingInset,
                                  (float)blast.right - set.trackingInset, (float)blast.top - set.trackingInset)
                : Rect.MinMaxRect(-1e5f, -1e5f, 1e5f, 1e5f);
            DebugTracking = tracking;

            // 2. the box round them (and their lead), and the box nobody slow is allowed out of
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            float keepL = float.MaxValue, keepR = float.MinValue, keepB = float.MaxValue, keepT = float.MinValue, keepShown = float.MaxValue;
            float feet = float.MaxValue, heads = float.MinValue; // (for the HUD: no lead through the floor)
            float gapL = float.MaxValue, gapR = float.MinValue, gapB = float.MaxValue, gapT = float.MinValue; // (where they stand: how far apart they are)
            int n = 0, sides = 0;
            foreach (var f in w.fighters) if (f.state != FState.ELIMINATED) sides++;
            bool two = duel && sides == 2 && follow < 0;
            float awayL = 0, awayR = 0, awayB = 0, awayT = 0; // (how far off the fight whoever is outermost on each side is)
            foreach (var f in w.fighters)
            {
                if (!registered.Contains(f.port) || follow >= 0 && f.port != follow) continue;
                var def = GameData.Character(f);
                float fx = Mathf.Lerp((float)f.prevX, (float)f.x, alpha), fy = Mathf.Lerp((float)f.prevY, (float)f.y, alpha);
                float h = (float)def.height;
                if (!tracking.Contains(new Vector2(fx, fy + h * 0.5f))) continue; // (flying out: let them go)
                // where they're heading: a little of their speed (units a second), capped
                var vel = new Vector2((float)(f.x - f.prevX), (float)(f.y - f.prevY)) * 60f;
                var lead = Vector2.ClampMagnitude(vel * set.velocityLeadFactor, set.maxLead);
                float away = 0;
                if (two)
                {
                    awayNow.TryGetValue(f.port, out away);
                    awayNow[f.port] = away = Mathf.MoveTowards(away, Away(f, st, fx, fy), 0.05f * dtFrames);
                }
                if (away > 0 && f.state != FState.RESPAWN && st.solids != null && st.solids.Count > 0)
                {
                    // framed no further out than this: past it their picture in a bubble shows them (Bubbles)
                    var deck = st.solids[0];
                    fx = Mathf.Lerp(fx, Mathf.Clamp(fx, (float)deck.x1 - set.duelReach.x, (float)deck.x2 + set.duelReach.x), away);
                    fy = Mathf.Lerp(fy, Mathf.Clamp(fy, (float)deck.y2 - set.duelReach.y, (float)deck.y2 + set.duelReach.z), away);
                }
                if (away > 0)
                {
                    lead *= 1 - away;
                    if (fx < minX) awayL = away;
                    if (fx > maxX) awayR = away;
                    if (fy < minY) awayB = away;
                    if (fy + h > maxY) awayT = away;
                }
                else if (two)
                {
                    if (fx <= minX) awayL = 0;
                    if (fx >= maxX) awayR = 0;
                    if (fy <= minY) awayB = 0;
                    if (fy + h >= maxY) awayT = 0;
                }
                gapL = Mathf.Min(gapL, fx); gapR = Mathf.Max(gapR, fx); gapB = Mathf.Min(gapB, fy); gapT = Mathf.Max(gapT, fy);
                minX = Mathf.Min(minX, fx, fx + lead.x);
                maxX = Mathf.Max(maxX, fx, fx + lead.x);
                minY = Mathf.Min(minY, fy, fy + lead.y);
                maxY = Mathf.Max(maxY, fy + h, fy + h + lead.y);
                feet = Mathf.Min(feet, fy, fy >= 0 ? Mathf.Max(0, fy + lead.y) : fy + lead.y);
                heads = Mathf.Max(heads, fy + h);
                // a move with a body of its own (Beast Boy's elephant at twice its size): all of it in the shot
                var bm = f.state == FState.SPECIAL || f.state == FState.ATTACK || f.state == FState.AIR_ATTACK ? Actions.MoveOf(f) : null;
                if (bm != null && bm.body != null && f.stateFrame >= bm.bodyFrom && f.stateFrame <= bm.bodyTo)
                    foreach (var c in Combat.GetHurtboxes(f, def))
                    {
                        float ox = fx - (float)f.x, oy = fy - (float)f.y;
                        minX = Mathf.Min(minX, Mathf.Min((float)c.ax, (float)c.bx) + ox - (float)c.r);
                        maxX = Mathf.Max(maxX, Mathf.Max((float)c.ax, (float)c.bx) + ox + (float)c.r);
                        maxY = Mathf.Max(maxY, Mathf.Max((float)c.ay, (float)c.by) + oy + (float)c.r);
                    }
                // a Final Smash that fills a good part of the stage (Morana's cloud): out far enough to see where it ends
                float cloud = (float)w.CloudR(f, def, f.stateFrame);
                if (cloud > 0)
                {
                    minX = Mathf.Min(minX, fx - cloud);
                    maxX = Mathf.Max(maxX, fx + cloud);
                    maxY = Mathf.Max(maxY, fy + cloud * 0.6f);
                }
                n++;
                if (f.kbx * f.kbx + f.kby * f.kby < set.fastLaunch * set.fastLaunch)
                {
                    float edge = 1 - 0.75f * away;
                    keepL = Mathf.Min(keepL, fx - 12 * edge);
                    keepR = Mathf.Max(keepR, fx + 12 * edge);
                    keepB = Mathf.Min(keepB, fy - 6 * edge);
                    keepShown = Mathf.Min(keepShown, fy + h * 0.4f);
                    keepT = Mathf.Max(keepT, fy + h + 8 * edge);
                }
            }
            DebugHasBox = n > 0;
            if (n == 0)
            {
                // nobody to frame (everyone KO'd at once, the moment before the match): the middle of the stage
                var cr = st.camera;
                float mx = cr != null ? (float)(cr.left + cr.right) / 2 : 0;
                minX = mx - 60; maxX = mx + 60; minY = feet = 0; maxY = heads = 40;
            }
            minX -= set.paddingX * (1 - set.duelTighter * awayL); maxX += set.paddingX * (1 - set.duelTighter * awayR);
            minY -= set.paddingBottom * (1 - set.duelTighter * awayB); maxY += set.paddingTop * (1 - set.duelTighter * awayT);
            float width = Mathf.Max(maxX - minX, set.minBox.x), height = Mathf.Max(maxY - minY, set.minBox.y);
            float cx = (minX + maxX) / 2, cy = (minY + maxY) / 2;
            DebugBox = new Rect(cx - width / 2, cy - height / 2, width, height);

            // 3. the distance that fits the box both ways
            float distY = height * 0.5f / tanH;
            float distX = width * 0.5f / (tanH * aspect);
            float minD = Mathf.Max(set.minDistance, (float)st.minCamDist);
            if (n < 2) minD = Mathf.Max(minD, set.aloneDistance);
            float targetD = Mathf.Clamp(Mathf.Max(distX, distY), minD, Mathf.Max(minD, set.maxDistance));

            // the focus: the box's centre lifted, inside a vertical deadzone
            float tx = cx, ty = cy + set.verticalOffset;
            if (float.IsNaN(holdY)) holdY = ty;
            if (Mathf.Abs(ty - holdY) > set.verticalDeadzone) holdY = ty - Mathf.Sign(ty - holdY) * set.verticalDeadzone;
            holdY += (ty - holdY) * (1 - Mathf.Pow(0.97f, dtFrames));
            ty = holdY;

            // after a KO: no closing in until the hold is up
            if (koHold > 0)
            {
                koHold -= dt;
                targetD = Mathf.Max(targetD, pos.z);
            }

            // clear of the HUD's panels: out as far as feet to head needs above them, then down until the feet clear them
            float cover = Mathf.Clamp(hudCover, 0, 0.4f);
            if (cover > 0)
            {
                float low = feet - set.hudClearance * (1 - set.duelTighter * awayB);
                targetD = Mathf.Min(Mathf.Max(targetD, (heads + set.hudHeadroom * (1 - set.duelTighter * awayT) - low) / (2 * tanH * (1 - cover))), Mathf.Max(minD, set.maxDistance));
                ty = Mathf.Min(ty, low + targetD * tanH * (1 - 2 * cover));
            }

            // the further apart they are the further out, from the first step: a small knockback opens the view a little
            float fitD = targetD; // (what it takes to hold them all)
            if (n > 1)
            {
                float gap = new Vector2(gapR - gapL, gapT - gapB).magnitude;
                targetD = Mathf.Min(Mathf.Max(targetD, minD + Mathf.Max(0, gap - set.closeGap) * set.zoomPerGap), Mathf.Max(minD, set.maxDistance));
            }

            // an item lying up on a high platform: far enough out, and high enough, that it's under the clock and not behind it
            if (n > 0 && follow < 0)
            {
                float itemTop = float.MinValue;
                foreach (var it in w.stageItems)
                    if (it.grounded && it.holder < 0) itemTop = Mathf.Max(itemTop, (float)(it.y + 2 * StageItems.All[it.kind].r) + 2);
                if (itemTop > heads)
                {
                    float low = feet - set.hudClearance, free = 1 - cover - set.clockShare;
                    targetD = Mathf.Min(Mathf.Max(targetD, (itemTop - low) / (2 * tanH * free)), Mathf.Max(minD, set.maxDistance));
                    ty = Mathf.Max(ty, itemTop - targetD * tanH * (1 - 2 * set.clockShare));
                    ty = Mathf.Min(ty, low + targetD * tanH * (1 - 2 * cover));
                }
            }

            // the finishing blow's close-up: swings in fast on the one hit, and back out as fast after
            focusFor -= dt;
            focusK = Mathf.MoveTowards(focusK, focusFor > 0 ? 1 : 0, dtFrames * (focusFor > 0 ? 0.25f : 0.14f));
            float panTime = set.panSmoothTime, outTime = Mathf.Lerp(set.zoomOutEaseTime, set.zoomOutSmoothTime, Mathf.InverseLerp(0.85f, 1.05f, fitD / pos.z)), inTime = set.zoomInSmoothTime, zoomMax = set.maxZoomSpeed;
            bool focusing = focusK > 0 || focusFor > -FocusSnap;
            if (focusing)
            {
                float e = Mathf.SmoothStep(0, 1, focusK);
                float quick = focusFor > -FocusSnap ? 1 : e;
                tx = Mathf.Lerp(tx, focusAt.x, e);
                ty = Mathf.Lerp(ty, focusAt.y, e);
                targetD = Mathf.Lerp(targetD, focusDist, e);
                panTime = Mathf.Lerp(panTime, 0.03f, quick);
                outTime = Mathf.Lerp(outTime, 0.06f, quick);
                inTime = Mathf.Lerp(inTime, 0.06f, quick);
                zoomMax = Mathf.Lerp(zoomMax, 20000, quick);
            }

            // 4. the stage bounds on the target, at the distance it's heading for
            var sb = StageBounds(st);
            DebugStageBounds = sb;
            if (!focusing) ClampToBounds(ref tx, ref ty, targetD, sb, tanH, aspect);

            // 5. smoothing: pan, and zoom out fast / in slow
            if (dt > 0)
            {
                pos.x = Mathf.SmoothDamp(pos.x, tx, ref panVel.x, panTime, Mathf.Infinity, dt);
                pos.y = Mathf.SmoothDamp(pos.y, ty, ref panVel.y, panTime, Mathf.Infinity, dt);
                pos.z = Mathf.SmoothDamp(pos.z, targetD, ref zoomVel, targetD > pos.z ? outTime : inTime, zoomMax, dt);
            }
            // the view stays inside the stage's bounds as it stands
            if (!focusing) { float x = pos.x, y = pos.y; ClampToBounds(ref x, ref y, pos.z, sb, tanH, aspect); pos.x = x; pos.y = y; }
            // and nobody slow leaves the frame, whatever the smoothing and the bounds left (out as far as it takes, then
            // across). Last, so it wins: tight stage bounds used to push a grounded fighter off screen.
            if (!focusing && keepL <= keepR) KeepInFrame(keepL, keepR, keepB, keepT, keepShown, tanH, aspect, cover);

            // a stage's opening / an entrance takes the shot
            if (holdWeight > 0)
            {
                pos = Vector3.Lerp(pos, holdPose, holdWeight);
                if (holdWeight >= 1) { zoomVel = 0; panVel = Vector2.zero; holdY = pos.y; }
                holdWeight = 0;
            }

            // 6. the parallax tilt toward the stage's middle
            float midX = sb.center.x, midY = Mathf.Max(30, sb.center.y);
            var tiltTarget = new Vector2(
                Mathf.Clamp((pos.x - midX) / Mathf.Max(1, set.tiltReach.x), -1, 1) * set.maxTiltYaw,
                Mathf.Clamp((pos.y - midY) / Mathf.Max(1, set.tiltReach.y), -1, 1) * set.maxTiltPitch);
            if (dt > 0) tilt = Vector2.SmoothDamp(tilt, tiltTarget, ref tiltVel, set.tiltSmoothTime, Mathf.Infinity, dt);

            // 7. feedback, after all the framing
            trauma = Mathf.Max(0, trauma - set.traumaDecay * dt);
            lean *= Mathf.Pow(0.86f, dtFrames);
            shakeT += dt * set.shakeFrequency;
            float s2 = trauma * trauma;
            var off = new Vector2(Mathf.PerlinNoise(shakeT, 0.3f) * 2 - 1, Mathf.PerlinNoise(7.1f, shakeT) * 2 - 1) * set.maxShakeOffset * s2;
            float roll = (Mathf.PerlinNoise(3.7f, shakeT * 0.8f) * 2 - 1) * set.maxShakeRoll * s2;
            if (s2 > 1e-4f && lean > 0) // wider along the hit's direction, narrower across it
            {
                float along = Vector2.Dot(off, shakeDir);
                var across = off - along * shakeDir;
                float lk = Mathf.Clamp01(lean / Mathf.Max(0.01f, shake));
                off = along * (1 + 0.45f * lk) * shakeDir + across * (1 - 0.4f * lk);
            }
            for (float left = dtFrames; left > 0; left -= 1) // the kick along the hit (a stiff, well-damped spring)
            {
                float stp = Mathf.Min(1, left);
                joltVel += -jolt * 0.45f * stp;
                joltVel *= Mathf.Pow(0.6f, stp);
                jolt += joltVel * stp;
            }
            off += jolt;
            off *= Mathf.Min(1, pos.z / set.aloneDistance); // (closer in, the same shake would look bigger)
            rumbleNow = Mathf.MoveTowards(rumbleNow, rumble, dtFrames * (rumble > rumbleNow ? 0.25f : 0.12f));
            if (rumbleNow > 0)
            {
                rumbleT = (rumbleT + dt) % 100;
                float high = 2 * pos.z * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 0.001f * rumbleNow;
                off += new Vector2(0.35f * Mathf.Sin(rumbleT * 97), 0.7f * Mathf.Sin(rumbleT * 82) + 0.3f * Mathf.Sin(rumbleT * 134)) * high;
            }
            punchT += dt;
            float pk = punchT < punchDur ? PunchCurve() * punchAmt : 0;
            var focus = new Vector2(pos.x, pos.y);
            if (pk > 0) focus = Vector2.Lerp(focus, punchAt, pk * set.punchFocusPull);
            float dist = pos.z * (1 - pk);

            if (Free)
            {
                var frot = Quaternion.Euler(freePitch, -freeYaw, 0);
                var shakeOff = frot * new Vector3(off.x, off.y, 0) * Mathf.Clamp(freeDist / 170f, 0.2f, 2f);
                cam.transform.position = freeAt + frot * new Vector3(0, 0, -freeDist) * (1 - pk * 0.5f) + shakeOff;
                cam.transform.rotation = frot * Quaternion.Euler(0, 0, roll);
                return;
            }
            // how far out it is, for the fighters' shading (Toon: _BC_Fill: far, more contrast and rim; Smash's distance fill)
            Shader.SetGlobalFloat(FillId, Mathf.InverseLerp(260, 680, pos.z));
            Distance = pos.z;
            // round the focus: tipped down by the base pitch plus the tilt, turned by the tilt's yaw (Unity looks down +Z)
            var rot = Quaternion.Euler(set.basePitch + tilt.y, -tilt.x, 0);
            var at = new Vector3(focus.x, focus.y, 0);
            cam.transform.position = at + rot * new Vector3(0, 0, -dist) + rot * new Vector3(off.x, off.y, 0);
            cam.transform.rotation = rot * Quaternion.Euler(0, 0, roll);
        }

        // The stage's camera rectangle grown by the margin: what the view may show.
        Rect StageBounds(StageDef st)
        {
            var b = st.camera;
            if (b == null) return Rect.MinMaxRect(-1e5f, -1e5f, 1e5f, 1e5f);
            float m = set.stageBoundsMargin;
            return Rect.MinMaxRect((float)b.left - m, (float)b.bottom - m, (float)b.right + m, (float)b.top + m);
        }

        // Keep a view centred on (x, y) at distance d inside the bounds; a view bigger than them holds their centre.
        static void ClampToBounds(ref float x, ref float y, float d, Rect sb, float tanH, float aspect)
        {
            float halfH = d * tanH, halfW = halfH * aspect;
            x = halfW * 2 >= sb.width ? sb.center.x : Mathf.Clamp(x, sb.xMin + halfW, sb.xMax - halfW);
            y = halfH * 2 >= sb.height ? sb.center.y : Mathf.Clamp(y, sb.yMin + halfH, sb.yMax - halfH);
        }

        // Whatever the smoothing left, the box is on screen: out as far as it takes, then across. (The zoom's speed is
        // kept, so it carries on easing from there.) `shown`: the lowest point kept above the HUD's panels, which cover
        // `cover` of the screen: part way up a fighter, so feet that dip behind them for a moment are eased back into
        // sight by the framing, never snapped.
        void KeepInFrame(float l, float r, float bot, float top, float shown, float tanH, float aspect, float cover)
        {
            if (l > r || bot > top) return;
            const float use = 0.94f; // (a little in from the very edge)
            float above = Mathf.Min(use, 1 - 2 * cover); // (how far under the middle is above the panels)
            float needZ = Mathf.Max((top - bot) / (2 * tanH * use), (r - l) / (2 * tanH * aspect * use), (top - shown) / (tanH * (use + above)));
            if (needZ > pos.z) pos.z = Mathf.Min(needZ, set.maxDistance);
            float halfH = pos.z * tanH * use, halfW = halfH * aspect, high = Mathf.Min(bot + halfH, shown + pos.z * tanH * above);
            if (r - l <= halfW * 2) pos.x = Mathf.Clamp(pos.x, r - halfW, l + halfW);
            if (top - halfH <= high) pos.y = Mathf.Clamp(pos.y, top - halfH, high);
        }
    }
}
