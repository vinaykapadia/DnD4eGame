using System;
using System.Linq;
using DnD4e.Core.Content;
using DnD4e.Core.Exploration;
using DnD4e.Core.Play;
using DnD4e.Core.Rules;
using DnD4e.Data;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    /// <summary>Which reactions the player answers and which the computer decides; saved with the game (game plumbing, no corpus rule).</summary>
    public class ReactionSettingsTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        private sealed class Fixed : IRandomProvider
        {
            public int NextInclusive(int min, int max) => Math.Max(min, Math.Min(max, 10));
        }

        private static PowerDefinition Power(PowerAction a) => PowerResolver.Synthetic("t-" + a, "Test " + a, a);

        [Test]
        public void Defaults_PlayerHandlesEverything()
        {
            var r = new ReactionSettings();
            foreach (var a in Enum.GetValues(typeof(PowerAction)).Cast<PowerAction>())
                Assert.That(r.PlayerHandles(Power(a)), Is.True, a.ToString());
        }

        [Test]
        public void SwitchedOffKind_GoesToTheComputer_OthersStayWithThePlayer()
        {
            var r = new ReactionSettings { AutoInterrupts = true };
            Assert.That(r.PlayerHandles(Power(PowerAction.ImmediateInterrupt)), Is.False);
            Assert.That(r.PlayerHandles(Power(PowerAction.ImmediateReaction)), Is.True);
            Assert.That(r.PlayerHandles(Power(PowerAction.Free)), Is.True);
            r = new ReactionSettings { AutoReactions = true };
            Assert.That(r.PlayerHandles(Power(PowerAction.ImmediateReaction)), Is.False);
            Assert.That(r.PlayerHandles(Power(PowerAction.ImmediateInterrupt)), Is.True);
        }

        private static (SwitchableDecisions sw, ScriptedDecisions player, ScriptedDecisions computer, DnD4e.Core.Combat.Combatant hero) Rig(ReactionSettings r)
        {
            var s = new ExplorationSession(Lib, "kobold-warren", new[] { Lib.Hero("example-fighter") }.ToList(), new Fixed());
            var player = new ScriptedDecisions { Trigger = _ => true, Opportunity = (a, t) => true };
            var computer = new ScriptedDecisions { Trigger = _ => false, Opportunity = (a, t) => false };
            var sw = new SwitchableDecisions(computer, player) { Manual = true, Reactions = r };
            return (sw, player, computer, s.Party[0].Creature);
        }

        [Test]
        public void Switchable_AsksThePlayerOnlyForTheKindsTheyChose()
        {
            var (sw, player, computer, hero) = Rig(new ReactionSettings { AutoOpportunityAttacks = true });
            var interrupt = new TriggerOffer(hero, Power(PowerAction.ImmediateInterrupt), hero);

            Assert.That(sw.UseTrigger(null, interrupt), Is.True, "interrupts still go to the player");
            Assert.That(player.Offers, Has.Count.EqualTo(1));

            Assert.That(sw.TakeOpportunityAttack(null, hero, hero), Is.False, "opportunity attacks go to the computer");
            Assert.That(computer.Offers, Is.Empty);
        }

        [Test]
        public void Switchable_ComputerAnswersTheReaction_AndItsFollowUpQuestions()
        {
            var (sw, player, computer, hero) = Rig(new ReactionSettings { AutoReactions = true });
            Assert.That(sw.UseTrigger(null, new TriggerOffer(hero, Power(PowerAction.ImmediateReaction), hero)), Is.False);
            Assert.That(computer.Offers, Has.Count.EqualTo(1));
            Assert.That(player.Offers, Is.Empty);

            // The player is not asked where to shift after the computer took the reaction.
            int askedPlayer = 0;
            player.Shift = (m, d) => { askedPlayer++; return Array.Empty<DnD4e.Core.Grid.GridPos>(); };
            sw.ShiftPath(hero, 1);
            Assert.That(askedPlayer, Is.EqualTo(0));

            // The next player-handled question goes back to the player.
            sw.TakeOpportunityAttack(null, hero, hero);
            sw.ShiftPath(hero, 1);
            Assert.That(askedPlayer, Is.EqualTo(1), "a question the player handles goes back to the player");
        }

        [Test]
        public void NullSettings_AskThePlayerAboutEverything()
        {
            var (sw, player, _, hero) = Rig(null);
            Assert.That(sw.UseTrigger(null, new TriggerOffer(hero, Power(PowerAction.ImmediateInterrupt), hero)), Is.True);
            Assert.That(sw.TakeOpportunityAttack(null, hero, hero), Is.True);
            Assert.That(player.Offers, Has.Count.EqualTo(1));
        }

        [Test]
        public void Settings_AreSavedAndLoadedWithTheGame()
        {
            var s = new ExplorationSession(Lib, "kobold-warren", new[] { Lib.Hero("example-fighter") }.ToList(), new Fixed());
            s.Reactions = new ReactionSettings { AutoOpportunityAttacks = true, AutoReactions = true };
            var loaded = ExplorationSession.FromSave(Lib, GameSaveFile.Parse(GameSaveFile.Serialize(s.Capture())), new Fixed());
            Assert.That(loaded.Reactions.AutoOpportunityAttacks, Is.True);
            Assert.That(loaded.Reactions.AutoInterrupts, Is.False);
            Assert.That(loaded.Reactions.AutoReactions, Is.True);
        }

        [Test]
        public void OlderSaveWithoutSettings_LoadsWithEverythingOn()
        {
            var s = new ExplorationSession(Lib, "kobold-warren", new[] { Lib.Hero("example-fighter") }.ToList(), new Fixed());
            var save = s.Capture();
            save.Reactions = null;
            var loaded = ExplorationSession.FromSave(Lib, GameSaveFile.Parse(GameSaveFile.Serialize(save)), new Fixed());
            Assert.That(loaded.Reactions.AutoOpportunityAttacks || loaded.Reactions.AutoInterrupts || loaded.Reactions.AutoReactions, Is.False);
        }
    }
}
