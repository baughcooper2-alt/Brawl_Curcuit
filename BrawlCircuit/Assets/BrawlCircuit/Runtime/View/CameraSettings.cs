// =============================================================================
// CameraSettings.cs - an asset holding the match camera's tuning (Runtime/View/CameraRig.cs): who it frames and how far
// ahead it leads, the framing box's padding, the zoom limits, the stage-bounds margin, the separate pan / zoom-out /
// zoom-in smoothing, the hold after a KO, the parallax tilt, the shake and the zoom punch. The game loads
// Resources/BrawlCircuit/CameraSettings (these defaults if it's missing). Create one with
// Assets > Create > Brawl Circuit > Camera Settings and put it there to tune the camera without touching code.
// Distances are game units: a fighter stands about 40 tall, the main floor is usually 400-800 wide.
// =============================================================================
using UnityEngine;

namespace BrawlCircuit.View
{
    [CreateAssetMenu(menuName = "Brawl Circuit/Camera Settings", fileName = "CameraSettings")]
    public class CameraSettings : ScriptableObject
    {
        [Header("Target acquisition")]
        [Tooltip("Seconds of each fighter's velocity added ahead of them: the frame leans the way fast movers travel.")]
        public float velocityLeadFactor = 0.12f;
        [Tooltip("The furthest the lead reaches (units), however fast they go.")]
        public float maxLead = 45f;
        [Tooltip("Tracking bounds: the blast zones pulled in by this much (units). A fighter outside them is as good as gone " +
                 "and stops widening the frame, so it doesn't yank away from the fighters still on stage.")]
        public float trackingInset = 45f;
        [Tooltip("A fighter launched faster than this (units a tick) may leave the frame; anyone slower is always kept in it.")]
        public float fastLaunch = 4f;

        [Header("Bounding box and focus")]
        [Tooltip("Room added each side of the fighters' box (units).")]
        public float paddingX = 16f;
        [Tooltip("Room added under the fighters' feet (units).")]
        public float paddingBottom = 8f;
        [Tooltip("Room added over the fighters' heads (units).")]
        public float paddingTop = 14f;
        [Tooltip("The smallest box framed (units wide / tall): two fighters close together don't fill the screen.")]
        public Vector2 minBox = new Vector2(84f, 48f);
        [Tooltip("Lifts the focus above the box's centre (units), so the floor sits in the lower part of the screen.")]
        public float verticalOffset = 6f;
        [Tooltip("How far the fighters' middle moves up or down before the camera follows (units): hops don't bob it.")]
        public float verticalDeadzone = 7f;
        [Tooltip("Floor kept in sight between the lowest fighter's feet and the top of the HUD's panels (units).")]
        public float hudClearance = 5f;
        [Tooltip("Room kept over the highest fighter's head when the HUD's panels take the bottom of the screen (units).")]
        public float hudHeadroom = 14f;
        [Tooltip("Share of the screen's height, from the top, under the match clock: an item lying on a high platform is kept below it.")]
        [Range(0f, 0.3f)] public float clockShare = 0.1f;

        [Header("Zoom")]
        [Tooltip("Vertical field of view (degrees). Stage art is sized for 38.")]
        public float fieldOfView = 38f;
        [Tooltip("Closest the camera comes (units from the fighters' plane), with the fighters touching: 75 shows a view about 52 tall, " +
                 "so Tuga standing beside someone is about a third of the screen.")]
        public float minDistance = 75f;
        [Tooltip("Fighters this near each other (units, feet to feet) are touching: the camera is at its closest.")]
        public float closeGap = 8f;
        [Tooltip("How much further out the camera goes for every unit they are apart beyond that: any knockback at all opens the view a little.")]
        public float zoomPerGap = 0.6f;
        [Tooltip("The closest it comes on a fighter with nobody else in play (units).")]
        public float aloneDistance = 113f;
        [Tooltip("Furthest it goes (units): the stage never shrinks to nothing.")]
        public float maxDistance = 800f;

        [Header("Stage bounds")]
        [Tooltip("The stage's camera rectangle grown by this much (units) is what the visible view may never go past. " +
                 "When the view is wider or taller than it, the camera holds its centre on that axis.")]
        public float stageBoundsMargin = 100f;

        [Header("Smoothing (seconds)")]
        [Tooltip("Time to catch up when panning (x / y).")]
        public float panSmoothTime = 0.16f;
        [Tooltip("Time to ease out while everyone is well inside the frame: slow, so a small knockback drifts the camera back.")]
        public float zoomOutEaseTime = 0.45f;
        [Tooltip("Time to pull out when somebody nears the edge of the frame: quick, so a launched fighter is never cut off.")]
        public float zoomOutSmoothTime = 0.15f;
        [Tooltip("Time to close back in: slow, so it settles gently after a KO or when they come back to the middle.")]
        public float zoomInSmoothTime = 0.65f;
        [Tooltip("Top speed of the zoom (units a second).")]
        public float maxZoomSpeed = 1400f;
        [Tooltip("After a KO the zoom is held this long before it may start closing in on whoever's left.")]
        public float koZoomHoldDelay = 0.5f;

        [Header("Duel (one on one)")]
        [Tooltip("One on one: this far off the stage (past its edge or under it) a fighter counts as fully away from the fight; one on the respawn pad always does.")]
        public float duelAwayFrom = 30f;
        [Tooltip("Share of the padding (and headroom) taken off the side of a fighter who is away.")]
        [Range(0f, 1f)] public float duelTighter = 0.45f;
        [Tooltip("One on one: nobody is framed further than this off the stage: past its edges, under its floor, over its floor. Beyond it their bubble shows them.")]
        public Vector3 duelReach = new Vector3(85f, 48f, 88f);

        [Header("Parallax tilt (2.5D)")]
        [Tooltip("The camera's own downward tip (degrees) looking onto the fighters.")]
        public float basePitch = 6.84f;
        [Tooltip("The most it turns left / right toward the stage's middle as it moves away from it (degrees).")]
        public float maxTiltYaw = 4f;
        [Tooltip("The most it tips up / down toward the stage's middle as it moves away from it (degrees).")]
        public float maxTiltPitch = 3f;
        [Tooltip("How far from the stage's middle (units) the tilt reaches its most.")]
        public Vector2 tiltReach = new Vector2(420f, 260f);
        [Tooltip("Time for the tilt to settle (seconds).")]
        public float tiltSmoothTime = 0.35f;

        [Header("Screen shake (trauma)")]
        [Tooltip("The furthest a full-trauma shake moves the camera (units).")]
        public float maxShakeOffset = 8f;
        [Tooltip("The most a full-trauma shake rolls the camera (degrees).")]
        public float maxShakeRoll = 1.6f;
        [Tooltip("Trauma lost a second (trauma is 0..1; the shake is trauma squared).")]
        public float traumaDecay = 1.9f;
        [Tooltip("How fast the shake's noise wobbles (a second).")]
        public float shakeFrequency = 25f;
        [Tooltip("A game shake of this size (Shake / the effects' requests) is full trauma.")]
        public float shakeForFullTrauma = 8f;

        [Header("Zoom punch")]
        [Tooltip("Share of the punch's time spent going in (the rest eases back out).")]
        [Range(0.02f, 0.9f)] public float punchInShare = 0.12f;
        [Tooltip("How far a punch may pull the focus toward its point (0..1).")]
        [Range(0f, 1f)] public float punchFocusPull = 0.35f;

        public static CameraSettings Load()
        {
            var s = Resources.Load<CameraSettings>("BrawlCircuit/CameraSettings");
            return s != null ? s : CreateInstance<CameraSettings>();
        }
    }
}
