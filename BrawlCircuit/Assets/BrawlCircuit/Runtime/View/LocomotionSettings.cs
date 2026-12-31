// How each fighter's steps look and land (docs/locomotion-2026-12-27.md), for tuning in the Inspector: Resources/BrawlCircuit/
// LocomotionSettings.asset. Presentation only: speeds, acceleration and braking are rules, in data/characters/<id>.json.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace BrawlCircuit.View
{
    [CreateAssetMenu(menuName = "Brawl Circuit/Locomotion Settings", fileName = "LocomotionSettings")]
    public class LocomotionSettings : ScriptableObject
    {
        [Serializable]
        public class Fighter
        {
            public string id;
            [Tooltip("How high a foot swings through at a full run (share of their height). Lower for a walk by itself.")]
            [Range(0, 0.3f)] public float stepHeight = 0.09f;
            [Tooltip("How far a planted foot may be from where the clip has it before it lifts (1: a third of their height). 0: feet aren't held.")]
            [Range(0, 1.5f)] public float footLock = 1;
            [Tooltip("How much of the legs' correction is drawn (1: all of it; 0: the clips as they are).")]
            [Range(0, 1)] public float footIk = 1;
            [Tooltip("How far a run's stride carries them against the clip as made. Higher: slower legs and arms for the same speed.")]
            [Range(0.5f, 3)] public float strideLength = 1;
            [Tooltip("The same for a walk.")]
            [Range(0.5f, 3)] public float walkStride = 1;
            [Tooltip("For legs slowed a long way: a foot whose leg runs out before its swing trails behind until then, instead of coming down a second time.")]
            public bool trailFoot;
            [Tooltip("The fewest and most frames one full stride (two steps) may be played over, whatever the speed.")]
            public Vector2 strideFrames = new Vector2(8, 120);
            [Tooltip("How far the body tips into its speed, and back as it brakes (1: up to 9 degrees).")]
            [Range(0, 2)] public float lean = 1;
            [Tooltip("How far the knees give on a hard landing (share of their height).")]
            [Range(0, 0.3f)] public float landCompression = 0.05f;
            [Tooltip("How far they sink onto each step at a run (share of their height).")]
            [Range(0, 0.1f)] public float stepCompression = 0.02f;
            [Tooltip("How much lower than the clip they run (share of their height): bent legs keep a foot down for longer.")]
            [Range(0, 0.15f)] public float runCrouch;
            [Tooltip("How far they gather before a dash and dig in as they brake (share of their height).")]
            [Range(0, 0.15f)] public float brakeCompression = 0.04f;
            [Tooltip("Frames the body takes to come back up: a heavy body slower.")]
            [Range(3, 30)] public float settleFrames = 9;
            [Tooltip("Dust raised by a running step (1: as drawn). 0: none.")]
            [Range(0, 3)] public float stepDust = 1;
            [Tooltip("How hard a running step shakes the ground (camera shake: a light hit is about 0.5). 0: not at all.")]
            [Range(0, 1)] public float stepShake;
            [Tooltip("...and how hard a landing from high up does.")]
            [Range(0, 2)] public float landShake;
            [Tooltip("The ground rumbling the whole time they run, between the steps too (camera; thousandths of the picture's height). 0: not at all.")]
            [Range(0, 4)] public float runRumble;
            [Tooltip("How much of a run comes in its steps: 0.3 is 30% faster than the run on a push-off and 30% slower on a landing. 0: an even glide.")]
            [Range(0, 0.6f)] public float stepPush = 0.28f;
            [Tooltip("Where in the run cycle the push-off is, after the left foot has landed (0 to 1).")]
            [Range(0, 1)] public float pushAt = 0.22f;
            [Tooltip("One bound in a run cycle, not two steps (four legs).")]
            public bool gallop;
        }

        public Fighter everyone = new Fighter { id = "*" };
        public List<Fighter> fighters = new List<Fighter>();

        static LocomotionSettings current;
        public static LocomotionSettings Current
        {
            get
            {
                if (current == null) current = Resources.Load<LocomotionSettings>("BrawlCircuit/LocomotionSettings");
                if (current == null) current = CreateInstance<LocomotionSettings>();
                return current;
            }
        }

        public static Fighter For(string id)
        {
            foreach (var f in Current.fighters) if (f.id == id) return f;
            return Current.everyone;
        }
    }
}
