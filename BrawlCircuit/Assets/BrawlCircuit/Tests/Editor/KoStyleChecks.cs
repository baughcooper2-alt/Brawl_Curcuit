// The KO effects (Runtime/View/KoStyles, KoBurst3D): every fighter on the roster has one of their own, everybody can have the
// standard ones, and every burst can be drawn at any moment of its life, both fans of it, whichever side it comes from.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BrawlCircuit.Sim;
using BrawlCircuit.View;
using NUnit.Framework;
using UnityEngine;

namespace BrawlCircuit.Tests
{
    public class KoStyleChecks
    {
        [OneTimeSetUp]
        public void LoadData() => GameData.LoadFromDirectory(Path.Combine(Application.streamingAssetsPath, "data"));

        [Test]
        public void EveryFighterHasTheirOwn()
        {
            foreach (var id in GameData.CharacterOrder)
            {
                var all = KoStyles.For(id);
                Assert.AreEqual(1, all.Count(k => k.fighter == id), id + " needs one KO effect of their own (KoStyles.All)");
                Assert.AreSame(all.Find(k => k.fighter == id), KoStyles.Of(KoStyles.Own, id), id);
                Assert.IsFalse(all.Exists(k => k.fighter != null && k.fighter != id), id + " can have somebody else's");
            }
        }

        [Test]
        public void Table()
        {
            var any = KoStyles.All.Where(k => k.fighter == null).ToList();
            Assert.GreaterOrEqual(any.Count, 6, "standard effects");
            Assert.AreEqual(any.Count, any.Select(k => k.id).Distinct().Count(), "two standard effects under one id");
            Assert.AreEqual(KoStyles.All.Length, KoStyles.All.Select(k => k.burst).Distinct().Count(), "two effects with one burst");
            Assert.AreEqual(KoStyles.All.Length, KoStyles.All.Select(k => k.name).Distinct().Count(), "two effects under one name");
            Assert.AreEqual(1, KoStyles.All[0].level, "the first is what everybody starts with");
            foreach (var bad in new[] { null, "", "nothing" }) Assert.AreSame(KoStyles.All[0], KoStyles.Of(bad, "darwin"));
            Assert.AreSame(KoStyles.All[0], KoStyles.Of(KoStyles.Own, "nobody"));
        }

        static IEnumerable<TestCaseData> Bursts()
        {
            foreach (var k in KoStyles.All) yield return new TestCaseData(k).SetName("KO burst: " + k.name);
        }

        [TestCaseSource(nameof(Bursts))]
        public void Draws(KoStyle ko)
        {
            foreach (var down in new[] { Vector3.down, Vector3.up, Vector3.right, new Vector3(0.6f, -0.6f, 0.5f).normalized })
                foreach (bool lite in new[] { false, true })
                {
                    var b = new KoBurst3D(ko.burst, 7, down, lite);
                    int most = 0;
                    for (float age = 0; age <= KoBurst3D.Life; age += 4)
                    {
                        b.Build(age);
                        int n = b.verts.Count, far = 0, wild = 0;
                        most = Mathf.Max(most, n);
                        Assert.IsTrue(b.normals.Count == n && b.hull.Count == n && b.colors.Count == n && b.tris.Count % 3 == 0, "lists out of step at " + age);
                        foreach (var v in b.verts) if (!(v.sqrMagnitude < 25)) far++; // (not a number: counted as well)
                        foreach (int t in b.tris) if (t < 0 || t >= n) wild++;
                        Assert.IsTrue(far == 0 && wild == 0, far + " corners nowhere near it, " + wild + " that aren't there, at " + age);
                    }
                    Assert.Greater(most, 100, "nothing to see");
                    Assert.Less(most, 20000, "too much to rebuild every frame");
                }
        }
    }
}
