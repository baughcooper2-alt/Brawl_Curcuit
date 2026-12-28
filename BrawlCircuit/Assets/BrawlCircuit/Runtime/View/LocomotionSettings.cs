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
