// Runs every sim check (SimChecks.All, which pulls in the rules, training, online and roster
// checks) through Unity's Test Runner, so they show up in Window > General > Test Runner and
// in batch-mode -runTests. A check passes when it returns null; otherwise the string is the reason.
using System;
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Sim;
using NUnit.Framework;
using UnityEngine;

namespace BrawlCircuit.Tests
{
    public class AllChecks
    {
        [OneTimeSetUp]
        public void LoadData()
        {
            GameData.LoadFromDirectory(Path.Combine(Application.streamingAssetsPath, "data"));
        }

        static IEnumerable<TestCaseData> Cases()
        {
            foreach (var (name, check) in SimChecks.All())
                yield return new TestCaseData(check).SetName(name);
        }

        [TestCaseSource(nameof(Cases))]
        public void Check(Func<string> check)
        {
            string err = check();
            Assert.IsNull(err, err);
        }
    }
}
