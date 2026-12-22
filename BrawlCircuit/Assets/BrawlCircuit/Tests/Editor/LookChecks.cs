// Every stage's look profile (stage JSON "look": Runtime/Render/StageLook) inside what the picture can take
// (StageLook.InRange), so a new map's block can't ship with a value that blows the picture out.
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Render;
using BrawlCircuit.Sim;
using NUnit.Framework;
using UnityEngine;

namespace BrawlCircuit.Tests
{
    public class LookChecks
    {
        [OneTimeSetUp]
        public void LoadData() => GameData.LoadFromDirectory(Path.Combine(Application.streamingAssetsPath, "data"));

        static IEnumerable<TestCaseData> Stages()
        {
            foreach (var f in Directory.GetFiles(Path.Combine(Application.streamingAssetsPath, "data", "stages"), "*.json"))
                yield return new TestCaseData(Path.GetFileNameWithoutExtension(f)).SetName("Look profile: " + Path.GetFileNameWithoutExtension(f));
        }

        [TestCaseSource(nameof(Stages))]
        public void InRange(string id)
        {
            var st = GameData.Stage(id);
            if (st == null || st.look == null) return; // (no profile: the older lighting / grade, unchanged)
            Assert.IsTrue(StageLook.InRange(st.look, out string why), id + ": " + why);
        }
    }
}
