// =============================================================================
// GameUI.MoveRecipes.cs - the STUDIO's QUICK START (docs/MOVE_LAB.md): the easiest way to make a move.
//   1 pick what it is (a recipe: JAB, UPPERCUT, FRONT KICK...);
//   2 pick how it feels (side, speed, power, reach, wind-up, launch): the fighter on the right shows it at once, and every
//     change remakes it;
//   3 PUT IT IN <move> AND TRY IT: it becomes that move (animation, timing, hit zone, damage, launch) and the fighter does
//     it on the dummy.
// The move made is an ordinary studio animation (Sim/Data/MoveRecipes.cs), so the steps under it (drag the dots, hit
// points...) can change it further.
// =============================================================================
using System;
using BrawlCircuit.Arena;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        const string QuickSection = "★  QUICK START: MAKE A MOVE IN 3 CLICKS";
        string quickRecipe;                 // the recipe picked (null: none yet)
        string quickAnim;                   // the animation it made (remade while it's the one open)
        string quickFighter;
        readonly RecipeChoices quickChoices = new RecipeChoices();

        // What each of a fighter's moves is, in plain words (the button / direction that does it).
        static string MoveSlotName(string id)
        {
            switch (id)
            {
                case "jab1": return "JAB 1  (attack)";
                case "jab2": return "JAB 2  (attack again)";
                case "jab3": return "JAB 3  (attack a third time)";
                case "dashAttack": return "RUNNING ATTACK  (attack while running)";
                case "ftilt": return "SIDE ATTACK  (side + attack)";
                case "utilt": return "UP ATTACK  (up + attack)";
                case "dtilt": return "LOW ATTACK  (down + attack)";
                case "fsmash": return "SIDE SMASH  (side smash / hold to charge)";
                case "usmash": return "UP SMASH  (up smash)";
                case "dsmash": return "DOWN SMASH  (down smash)";
                case "nair": return "AIR ATTACK  (attack in the air)";
                case "fair": return "FORWARD AIR  (side + attack in the air)";
                case "bair": return "BACK AIR  (back + attack in the air)";
                case "uair": return "UP AIR  (up + attack in the air)";
                case "dair": return "DOWN AIR  (down + attack in the air)";
                default: return id.ToUpper();
            }
        }

        void StudioQuick(VfxArena arena, MoveStudio st, MoveLabDoc doc, float iw, ref float ry)
        {
            if (!LabSection(QuickSection, iw, ref ry)) return;
            if (quickFighter != st.fighter) { quickFighter = st.fighter; quickAnim = null; quickRecipe = null; }
            GUI.Label(new Rect(0, ry, iw, 34), "1  Pick what the move is.   2  Pick how it feels (the fighter shows it).   3  Put it in a move and try it.", arenaNote);
            ry += 36;

            // 1: the recipes
            var all = MoveRecipes.All;
            float bw = (iw - 6) / 2;
            for (int i = 0; i < all.Length; i++)
            {
                var r = all[i];
                bool on = quickRecipe == r.id && QuickOpen(st);
                if (GUI.Button(new Rect((i % 2) * (bw + 6), ry + (i / 2) * 28, bw, 26), new GUIContent(r.name, r.tip), on ? arenaTabOn : arenaTabStyle))
                {
                    quickRecipe = r.id;
                    quickAnim = null; // (a new one, so an earlier one you changed by hand is kept)
                    if (doc != null) studioMove = MoveRecipes.Slot(r, doc.MoveIds());
                    QuickMake(st);
                }
            }
            ry += ((all.Length + 1) / 2) * 28 + 6;
            if (quickRecipe == null) { GUI.Label(new Rect(0, ry, iw, 20), "(Pick one above to start.)", arenaNote); ry += 26; return; }

            // 2: how it feels (each change remakes the move)
            var c = quickChoices;
            bool changed = false;
            changed |= QuickChoice("SIDE", "Which hand or foot does it.", MoveRecipes.Sides, ref c.side, iw, ref ry);
            changed |= QuickChoice("SPEED", "QUICK: fast but weaker. HEAVY: slow but hits much harder.", MoveRecipes.Speeds, ref c.speed, iw, ref ry);
            changed |= QuickChoice("POWER", "How much damage and how far it launches.", MoveRecipes.Powers, ref c.power, iw, ref ry);
            changed |= QuickChoice("REACH", "How far it reaches, and how big the hit is.", MoveRecipes.Reaches, ref c.reach, iw, ref ry);
            changed |= QuickChoice("WIND-UP", "How far it pulls back before the hit. BIG looks more cartoony and is easier to see coming.", MoveRecipes.Windups, ref c.windup, iw, ref ry);
            changed |= QuickChoice("LAUNCH", "Which way it sends them. AUTO: what suits the move.", MoveRecipes.Launches, ref c.launch, iw, ref ry);
            if (changed) QuickMake(st);
            var recipe = MoveRecipes.Find(quickRecipe);
            if (QuickOpen(st)) { GUI.Label(new Rect(0, ry, iw, 20), MoveRecipes.Describe(recipe, c, st.edit), arenaNote); ry += 22; }
            else
            {
                GUI.Label(new Rect(0, ry, iw, 36), "You opened another animation. Pick a recipe again to make a new one.", arenaNote);
                ry += 40;
                return;
            }

            // 3: put it in a move and try it
            if (doc == null) return;
            var ids = doc.MoveIds();
            if (ids.Count == 0) return;
            if (studioMove == null || !ids.Contains(studioMove)) studioMove = MoveRecipes.Slot(recipe, ids);
            int mi = ids.IndexOf(studioMove);
            GUI.Label(new Rect(0, ry, iw, 18), "PUT IT IN", arenaHead);
            ry += 20;
            if (GUI.Button(new Rect(0, ry, 26, 26), "◄", button)) studioMove = ids[(mi - 1 + ids.Count) % ids.Count];
            GUI.Label(new Rect(28, ry, iw - 56, 26), new GUIContent(MoveSlotName(studioMove), "Which of " + GameData.Character(st.fighter).name + "'s moves it replaces (◄ ► for another). The old one comes back with REVERT until you save."), arenaValue);
            if (GUI.Button(new Rect(iw - 26, ry, 26, 26), "►", button)) studioMove = ids[(mi + 1) % ids.Count];
            ry += 30;
            bool doable = arena.Moves().Contains(studioMove);
            if (GUI.Button(new Rect(0, ry, iw, 36), new GUIContent("▶  PUT IT IN AND TRY IT", "It becomes that move (animation, timing, hit zone, damage, launch)" + (Application.isEditor ? ", saved to the files," : "") + " and the fighter does it on the dummy."), buttonOn))
            {
                studioStatus = StudioPutIn(st, doc, studioMove, true, true);
                if (doable)
                {
                    labPage = 1;
                    labMove = studioMove;
                    arena.testMove = studioMove;
                    arena.Attack(studioMove);
                }
            }
            ry += 40;
            GUI.Label(new Rect(0, ry, iw, 48), "Want to change the shape? Drag the coloured dots on the fighter (step 2 below). Changing a choice above starts the shape again.", arenaNote);
            ry += 52;
        }

        bool QuickOpen(MoveStudio st) => quickAnim != null && st.edit != null && st.edit.name == quickAnim;

        // The recipe's move with the choices: a new animation, or the one made before remade.
        void QuickMake(MoveStudio st)
        {
            var r = MoveRecipes.Find(quickRecipe);
            string name = QuickOpen(st) ? quickAnim : StudioNewName(r.id);
            var a = MoveRecipes.Make(r, quickChoices, name, st.view.StateClipName("idle"));
            CustomAnims.Put(GameData.Dir, st.fighter, a);
            st.Edit(a);
            st.loop = true;
            st.playing = true;
            quickAnim = name;
            studioStatus = "Made \"" + name + "\". Change how it feels, then PUT IT IN AND TRY IT.";
        }

        // One row of choices as buttons; true when one was picked.
        bool QuickChoice(string label, string tip, string[] options, ref int value, float iw, ref float ry)
        {
            const float lw = 74;
            GUI.Label(new Rect(0, ry + 3, lw, 20), new GUIContent(label, tip), arenaHead);
            float w = (iw - lw - 2 * (options.Length - 1)) / options.Length;
            bool changed = false;
            for (int i = 0; i < options.Length; i++)
                if (GUI.Button(new Rect(lw + i * (w + 2), ry, w, 24), new GUIContent(options[i], tip), value == i ? arenaTabOn : arenaTabStyle) && value != i)
                {
                    value = i;
                    changed = true;
                }
            ry += 28;
            return changed;
        }
    }
}
