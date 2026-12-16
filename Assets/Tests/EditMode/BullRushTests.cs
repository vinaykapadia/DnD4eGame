using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Play;
using DnD4e.Core.Rules;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    /// <summary>
    /// Bull rush and charging with it. Ref: Docs/RulesCorpus/02_combat_and_conditions.md "Bull Rush (RC p. 239)" and "Charge (RC pp. 240–241)";
    /// Powerful Charge: 05_feats_and_rituals/02_feats_heroic_part2of3.md "Powerful Charge (PHB p. 199)".
    /// </summary>
    public class BullRushTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        /// <summary>Every d20 rolls 19 (a hit, not a critical); every other die rolls 4.</summary>
        private sealed class AlwaysHit : IRandomProvider
        {
            public int NextInclusive(int min, int max) => max == 20 ? 19 : Math.Max(min, Math.Min(max, 4));
        }

        private static Combatant Hero(BattleGrid g, int x, int y)
        {
            var h = HeroFactory.Create(Lib.Hero("example-fighter"), Lib, Scenario.PartySide, "F");
            g.Place(h, new GridPos(x, y));
            return h;
        }

        private static Combatant Kobold(BattleGrid g, int x, int y)
        {
            var k = MonsterFactory.Create(Lib.Monster("kobold-dragonshield"), "K", Scenario.MonsterSide);
            g.Place(k, new GridPos(x, y));
            k.HasActed = true;
            return k;
        }

        [Test]
        public void HeroesHaveBullRush_AndTheMeleeBasicAttackIsStillTheBasicOne()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, 1, 1);
            Assert.IsTrue(h.PowerDefinitions.Any(p => p.Id == "bull-rush"));
            Assert.AreEqual("melee-basic-attack", h.MeleeBasicAttack.Id);
        }

        [Test]
        public void BullRush_HitPushesOneSquareAndTheUserShiftsIntoTheVacatedSquare()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, 1, 1);
            var k = Kobold(g, 2, 1);
            var choices = new TestChoices { Forced = (t, kind, d) => new[] { new GridPos(3, 1) } };
            var outcome = PowerResolver.Resolve(g, h, Lib.Power("bull-rush"), new[] { k }, new AlwaysHit(), choices, h.Id);
            Assert.IsTrue(outcome.Used, outcome.Reason);
            Assert.AreEqual(new GridPos(3, 1), g.PositionOf(k));
            Assert.AreEqual(new GridPos(2, 1), g.PositionOf(h));
            Assert.AreEqual(0, outcome.Targets[0].Damage.Sum(d => d.Final), "a bull rush does no damage");
        }

        [Test]
        public void PowerfulCharge_AddsTwoToTheBullRushAttackOnlyWhenCharging()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, 1, 1);
            var rush = Lib.Power("bull-rush");
            int plain = PowerResolver.AttackBonus(h, rush, new ResolveOptions { Charge = true });
            Assert.AreEqual(PowerResolver.AttackBonus(h, rush) + 1, plain, "a charge gives +1");
            h.Feats.Add(new FeatPick { Id = "powerful-charge" });
            h.FeatDefinitions.Add(Lib.Feat("powerful-charge"));
            Assert.AreEqual(plain + 2, PowerResolver.AttackBonus(h, rush, new ResolveOptions { Charge = true }));
            Assert.AreEqual(PowerResolver.AttackBonus(h, rush), PowerResolver.AttackBonus(h, rush, new ResolveOptions()), "no bonus without a charge");
        }

        [Test]
        public void ChargeWithBullRush_MovesThenPushesAndShifts()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, 1, 1);
            var k = Kobold(g, 5, 1);
            var party = new ScriptedDecisions { Forced = (t, kind, d) => new[] { new GridPos(6, 1) } };
            var s = new CombatSession(g, new[] { h, k }, new AlwaysHit(), new Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = party,
                [Scenario.MonsterSide] = new ScriptedDecisions(),
            });
            s.Start();
            party.Commands.Enqueue(CombatCommand.ChargeWith("bull-rush", new[] { new GridPos(2, 1), new GridPos(3, 1), new GridPos(4, 1) }, k));
            for (int i = 0; i < 6 && party.Commands.Count > 0; i++) s.RunTurn();
            Assert.IsEmpty(party.Commands, "the hero took its turn");
            Assert.IsEmpty(party.Refusals, string.Join("\n", party.Refusals));
            Assert.AreEqual(new GridPos(6, 1), g.PositionOf(k));
            Assert.AreEqual(new GridPos(5, 1), g.PositionOf(h));
        }
    }
}
