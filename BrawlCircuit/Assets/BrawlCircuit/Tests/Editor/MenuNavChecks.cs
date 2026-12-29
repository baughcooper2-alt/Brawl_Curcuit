// Checks for the controller-first menus' focus rules and the character select's pick / ready / back steps
// (Sim/UI/FocusNav.cs). Run with the sim checks (SimChecks.All).
using System.Collections.Generic;
using BrawlCircuit.Sim;

namespace BrawlCircuit.Tests
{
    public static class MenuNavChecks
    {
        public static IEnumerable<(string, System.Func<string>)> All()
        {
            yield return ("menu focus: nearest box in the pushed direction, no wrap", ConePick);
            yield return ("character select: blank slots are never focused", GridSkipsBlanks);
            yield return ("character select: pick, ready, back steps", PickReadyBack);
            yield return ("character select: P1 picks for the CPU, then starts", CpuPick);
            yield return ("character select: add and remove players, up to four", AddRemove);
        }

        static string ConePick()
        {
            // two columns of three buttons, like the main menu
            var items = new List<FocusNav.Item>();
            for (int c = 0; c < 2; c++) for (int r = 0; r < 3; r++) items.Add(new FocusNav.Item(c * 800, r * 120, 400, 90));
            if (FocusNav.Step(items, 0, 0, 1) != 1) return "down from PLAY should reach CUSTOMIZE";
            if (FocusNav.Step(items, 0, 1, 0) != 3) return "right from PLAY should reach ONLINE";
            if (FocusNav.Step(items, 2, 1, 0) != 5) return "right from STATS should reach TRAINING";
            if (FocusNav.Step(items, 0, 0, -1) != -1) return "up from the top must not wrap";
            if (FocusNav.Step(items, 0, -1, 0) != -1) return "left from the left column must not wrap";
            // a wide button below two narrow ones (FIND MATCH under the mode cards)
            var wide = new List<FocusNav.Item> { new FocusNav.Item(0, 0, 500, 150), new FocusNav.Item(560, 0, 500, 150), new FocusNav.Item(300, 200, 460, 80) };
            if (FocusNav.Step(wide, 0, 0, 1) != 2 || FocusNav.Step(wide, 1, 0, 1) != 2) return "both cards should reach the wide button below";
            return null;
        }

        static string GridSkipsBlanks()
        {
            var flow = new PickFlow(new[] { "a", "b" });
            var s = flow.seats[0];
            s.focus = 0;
            if (flow.Move(0, 1, 0) != PickFlow.Out.Moved || s.focus != 1) return "right from slot 1 should reach slot 2";
            if (flow.Move(0, 1, 0) != PickFlow.Out.Blocked || s.focus != 1) return "right from the last fighter should stay put";
            if (flow.Move(0, 0, 1) != PickFlow.Out.Blocked || s.focus != 1) return "down onto blank slots should stay put";
            if (flow.Confirm(0) != PickFlow.Out.Picked) return "A should pick";

            // the whole honeycomb: every cell can be reached, and going back the other way always comes home
            var all = new string[PickFlow.Slots];
            for (int i = 0; i < all.Length; i++) all[i] = "f" + i;
            var full = new PickFlow(all);
            var seen = new HashSet<int> { 0 };
            var open = new Queue<int>(seen);
            while (open.Count > 0)
            {
                int at = open.Dequeue();
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int to = full.CellStep(at, dx, dy);
                    if (to == at) continue;
                    if (dx != 0 && System.Math.Abs(PickFlow.CellX(to) - PickFlow.CellX(at)) != 1) return "left and right go to the next column";
                    if (dy != 0 && full.CellStep(to, 0, -dy) != at) return "down then up should come back";
                    if (seen.Add(to)) open.Enqueue(to);
                }
            }
            if (seen.Count != PickFlow.Slots) return "every fighter should be reachable, not " + seen.Count;
            // along the top line: across all five columns and back without slipping a line
            int c = 0;
            for (int i = 0; i < 4; i++) c = full.CellStep(c, 1, 0);
            if (c != 2) return "right along the first line should end on its last cell";
            for (int i = 0; i < 4; i++) c = full.CellStep(c, -1, 0);
            if (c != 0) return "and left should come back";
            return null;
        }

        static string PickReadyBack()
        {
            var flow = new PickFlow(new[] { "a", "b" });
            flow.Join(1);
            var p1 = flow.seats[0];
            if (flow.Back(0) != PickFlow.Out.Leave) return "B with nothing picked should leave";
            if (flow.Confirm(0) != PickFlow.Out.Picked || p1.pick != "a") return "A should pick the focused fighter";
            flow.Move(0, 1, 0);
            if (p1.pick != "a") return "moving the focus must keep the pick";
            if (flow.Confirm(0) != PickFlow.Out.Picked || p1.pick != "b" || p1.ready) return "A on another fighter should repick, not ready";
            if (flow.Confirm(0) != PickFlow.Out.Readied || !p1.ready) return "A on the picked fighter should ready";
            if (flow.Move(0, -1, 0) != PickFlow.Out.Blocked) return "a ready player's focus is held";
            if (flow.AllReady) return "P2 hasn't picked: not all ready";
            flow.seats[1].focus = 1;
            flow.Confirm(1); // both on the same fighter is allowed
            if (flow.Confirm(1) != PickFlow.Out.Readied || flow.seats[1].pick != "b") return "P2 may pick P1's fighter too";
            if (!flow.AllReady) return "both ready";
            if (flow.Confirm(0) != PickFlow.Out.Start) return "A with everyone ready should start";
            if (flow.Back(0) != PickFlow.Out.Unreadied || flow.Back(0) != PickFlow.Out.Unpicked || flow.Back(0) != PickFlow.Out.Leave)
                return "B should unready, then unpick, then leave";
            return null;
        }

        static string CpuPick()
        {
            var flow = new PickFlow(new[] { "a", "b" });
            if (flow.Active(0) != 0) return "P1 drives their own seat first";
            flow.Confirm(0); flow.Confirm(0);
            if (flow.Active(0) != 1) return "a ready P1 should pick for the CPU";
            if (flow.Back(1) != PickFlow.Out.Unreadied || flow.seats[0].ready) return "B before picking for the CPU hands back to P1";
            flow.Confirm(0);
            if (flow.Confirm(1) != PickFlow.Out.Readied || !flow.AllReady) return "one A picks and readies the CPU";
            if (flow.Confirm(1) != PickFlow.Out.Start) return "A again starts";
            if (flow.Back(1) != PickFlow.Out.Unpicked || flow.seats[1].pick != null) return "B unpicks the CPU";
            return null;
        }

        static string AddRemove()
        {
            var flow = new PickFlow(new[] { "a", "b", "c" });
            if (flow.Count != 2) return "two seats to begin with";
            if (flow.Remove(1)) return "never fewer than two";
            if (flow.Add() != 2 || flow.Add() != 3 || flow.Add() != -1 || flow.Count != 4) return "two more seats, then no more";
            flow.Join(3);
            flow.Confirm(0); flow.Confirm(0);
            if (flow.Active(0) != 1) return "a ready P1 picks for the first CPU";
            flow.Confirm(1);
            if (flow.AllReady || flow.Active(0) != 2) return "then for the next CPU";
            if (flow.Back(2) != PickFlow.Out.Unpicked || flow.Active(0) != 1) return "B goes back to the CPU before it";
            flow.Confirm(1); flow.Confirm(2);
            if (flow.AllReady) return "P4 (a player) hasn't picked";
            flow.Confirm(3); flow.Confirm(3);
            if (!flow.AllReady || flow.Confirm(3) != PickFlow.Out.Start) return "all four ready: A starts";
            var p4 = flow.seats[3];
            if (!flow.Remove(1) || flow.Count != 3 || flow.seats[2] != p4) return "the seats after a removed one move up";
            if (!flow.AllReady) return "the ones left are still ready";
            if (flow.Remove(0)) return "P1 stays";
            return null;
        }
    }
}
