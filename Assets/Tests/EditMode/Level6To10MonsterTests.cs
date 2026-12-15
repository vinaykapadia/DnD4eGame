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
    /// The level 6–10 monsters: ogre (MV p. 216), ogre mercenary (MV p. 218), orc pummeler (MV p. 228), gnoll blood caller, gorger
    /// and far fang (MV pp. 144–146), young owlbear (MV p. 234), sabertooth tiger (MVNV p. 103), minotaur soldier (MV p. 208),
    /// skeletal tomb guardian (MV p. 257), troll (MV p. 272), and the party encounters built from them.
    /// Ref: 07_monsters_and_traps/10_heroic_part*.md.
    /// </summary>
    public class Level6To10MonsterTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        /// <summary>Every d20 rolls <c>d20</c>; every other die rolls <c>value</c>.</summary>
        private sealed class Fixed : IRandomProvider
        {
            private readonly int _d20, _value;
            public Fixed(int d20, int value) { _d20 = d20; _value = value; }
            public int NextInclusive(int min, int max) => max == 20 ? _d20 : Math.Max(min, Math.Min(max, _value));
        }

        private static Combatant Monster(BattleGrid g, string id, string name, int x, int y)
        {
            var m = MonsterFactory.Create(Lib.Monster(id), name, Scenario.MonsterSide);
            g.Place(m, new GridPos(x, y));
            m.HasActed = true;
            return m;
        }

        private static Combatant Hero(BattleGrid g, string name, int x, int y)
        {
            var h = HeroFactory.Create(Lib.Hero("example-fighter"), Lib, Scenario.PartySide, name);
            g.Place(h, new GridPos(x, y));
            return h;
        }

        private static PowerDefinition Power(Combatant c, string id) => c.PowerDefinitions.Single(p => p.Id == id);

        private static PowerOutcome Use(BattleGrid g, Combatant user, string power, Combatant target, int d20 = 19, int dice = 3)
        {
            var o = PowerResolver.Resolve(g, user, Power(user, power), new[] { target }, new Fixed(d20, dice), new TestChoices { Forced = EastOf(g) }, user.Id);
            Assert.IsTrue(o.Used, o.Reason);
            return o;
        }

        /// <summary>A push or pull path straight east (or west for a pull) from where the target stands.</summary>
        private static Func<Combatant, ForcedMoveKind, int, IReadOnlyList<GridPos>> EastOf(BattleGrid g) => (t, kind, d) =>
        {
            var at = g.PositionOf(t);
            int step = kind == ForcedMoveKind.Pull ? -1 : 1;
            return Enumerable.Range(1, d).Select(i => new GridPos(at.X + step * i, at.Y)).ToList();
        };

        private static int Taken(Combatant c, Action act)
        {
            int before = c.HitPoints.Current;
            act();
            return before - c.HitPoints.Current;
        }

        public static readonly string[] Ids =
        {
            "ogre", "ogre-mercenary", "orc-pummeler", "gnoll-blood-caller", "gnoll-gorger", "gnoll-far-fang", "young-owlbear",
            "sabertooth-tiger", "minotaur-soldier", "skeletal-tomb-guardian", "troll",
        };

        [TestCaseSource(nameof(Ids))]
        public void Monster_LoadsWithItsLevelRangeAndAnAttack(string id)
        {
            var m = Lib.Monster(id);
            Assert.IsNotNull(m);
            Assert.AreEqual("MM3/MV", m.MathEra);
            Assert.That(m.Level, Is.InRange(6, 10));
            Assert.That(m.Powers.Any(p => p.Attack != null || p.Effect.Count > 0));
            Assert.IsNotNull(m.Source?.Heading);
        }

        [Test]
        public void Ogre_GrandSlamPushesAndKnocksProne_AMissIsHalfDamageAndProne()
        {
            var g = new BattleGrid(10, 10);
            var hero = Hero(g, "H", 4, 3);
            var ogre = Monster(g, "ogre", "O", 2, 3);
            Assert.AreEqual(11, Use(g, ogre, "greatclub", hero).Targets[0].AttackBonus);
            int dealt = Taken(hero, () => Use(g, ogre, "grand-slam", hero));
            Assert.AreEqual(3 * 4 + 4, dealt, "4d10 + 4 at reach 2");
            Assert.IsTrue(hero.Conditions.Has(Condition.Prone));
            Assert.AreEqual(6, g.PositionOf(hero).X, "pushed 2 squares");
            var other = Hero(g, "H2", 4, 6);
            int half = Taken(other, () => Use(g, ogre, "grand-slam", other, d20: 1));
            Assert.AreEqual((3 * 4 + 4) / 2, half);
            Assert.IsTrue(other.Conditions.Has(Condition.Prone));
        }

        [Test]
        public void OgreMercenary_MarksOnTheMorningstar_AndSweepsProne()
        {
            var g = new BattleGrid(10, 10);
            var h1 = Hero(g, "H1", 4, 3);
            var h2 = Hero(g, "H2", 4, 4);
            var ogre = Monster(g, "ogre-mercenary", "O", 2, 3);
            Use(g, ogre, "morningstar", h1);
            Assert.AreEqual(ogre.Id, h1.MarkedBy);
            var area = PowerResolver.AreaChoices(g, ogre, Power(ogre, "brutal-sweep"))
                .First(a => PowerResolver.AreaTargets(g, ogre, Power(ogre, "brutal-sweep"), a).Count == 2);
            var o = PowerResolver.Resolve(g, ogre, Power(ogre, "brutal-sweep"), PowerResolver.AreaTargets(g, ogre, Power(ogre, "brutal-sweep"), area),
                new Fixed(19, 3), new TestChoices(), ogre.Id, new ResolveOptions { Area = area });
            Assert.IsTrue(o.Used, o.Reason);
            Assert.IsTrue(h1.Conditions.Has(Condition.Prone) && h2.Conditions.Has(Condition.Prone));
        }

        [Test]
        public void OrcPummeler_SlamPushesAndDazes_AndHasSavageDemise()
        {
            var g = new BattleGrid(10, 10);
            var h1 = Hero(g, "H1", 3, 3);
            var h2 = Hero(g, "H2", 3, 4);
            var orc = Monster(g, "orc-pummeler", "P", 2, 3);
            Assert.IsTrue(orc.SavageDemise);
            var power = Power(orc, "earthshaking-slam");
            var area = PowerResolver.AreaChoices(g, orc, power).Single();
            var targets = PowerResolver.AreaTargets(g, orc, power, area);
            Assert.AreEqual(2, targets.Count);
            var o = PowerResolver.Resolve(g, orc, power, targets, new Fixed(19, 3), new TestChoices { Forced = EastOf(g) }, orc.Id, new ResolveOptions { Area = area });
            Assert.IsTrue(o.Used, o.Reason);
            Assert.IsTrue(h1.Conditions.Has(Condition.Dazed) && h2.Conditions.Has(Condition.Dazed));
            Assert.AreEqual(5, g.PositionOf(h1).X, "pushed 2 squares");
            Assert.AreEqual(5, g.PositionOf(h2).X);
        }

        [Test]
        public void GnollPackAttack_AddsFiveDamageOnlyAgainstAnEnemyWithTwoGnollAlliesAdjacent()
        {
            var g = new BattleGrid(10, 10);
            var hero = Hero(g, "H", 4, 4);
            var gorger = Monster(g, "gnoll-gorger", "G", 3, 4);
            int alone = Taken(hero, () => Use(g, gorger, "bite", hero));
            Assert.AreEqual(3 * 3 + 8, alone, "3d6 + 8");
            Monster(g, "gnoll-blood-caller", "B1", 5, 4);
            Assert.AreEqual(alone, Taken(hero, () => Use(g, gorger, "bite", hero)), "one other gnoll next to it isn't enough");
            Monster(g, "gnoll-far-fang", "F", 4, 5);
            Assert.AreEqual(alone + 5, Taken(hero, () => Use(g, gorger, "bite", hero)), "two gnoll allies adjacent: 5 extra");
        }

        [Test]
        public void GnollGorger_BloodiedBitesHarder_AndGorgeEatsAnAllyToHeal()
        {
            var g = new BattleGrid(10, 10);
            var hero = Hero(g, "H", 4, 4);
            var gorger = Monster(g, "gnoll-gorger", "G", 3, 4);
            var ally = Monster(g, "gnoll-blood-caller", "B", 2, 4);
            gorger.TakeDamage(new DamageInstance(gorger.HitPoints.Maximum / 2 + 5, DamageTypes.None));
            Assert.IsTrue(gorger.HitPoints.IsBloodied);
            Assert.AreEqual(3 * 3 + 10, Taken(hero, () => Use(g, gorger, "bite", hero)), "3d6 + 10 while bloodied");
            int gorgerBefore = gorger.HitPoints.Current, allyTaken = Taken(ally, () => Use(g, gorger, "gorge", ally));
            Assert.AreEqual(5, allyTaken);
            Assert.AreEqual(gorgerBefore + 5, gorger.HitPoints.Current);
        }

        [Test]
        public void GnollBloodCaller_MarksWithClaws_PullsOnlyMarkedCreatures_AndFrenzyNeedsBloodied()
        {
            var g = new BattleGrid(14, 10);
            var marked = Hero(g, "M", 3, 4);
            var other = Hero(g, "O", 3, 5);
            var caller = Monster(g, "gnoll-blood-caller", "B", 2, 4);
            Use(g, caller, "claws", marked);
            Assert.AreEqual(caller.Id, marked.MarkedBy);
            var far = Hero(g, "F", 9, 4);
            var power = Power(caller, "blood-call");
            var area = PowerResolver.AreaChoices(g, caller, power).Single();
            var targets = PowerResolver.AreaTargets(g, caller, power, area);
            CollectionAssert.AreEquivalent(new[] { marked }, targets, "only creatures marked by the gnoll");
            Assert.That(PowerResolver.CheckUse(g, caller, Power(caller, "blood-frenzy"), PowerResolver.AreaTargets(g, caller, Power(caller, "blood-frenzy"), PowerResolver.AreaChoices(g, caller, Power(caller, "blood-frenzy")).Single()),
                PowerResolver.AreaChoices(g, caller, Power(caller, "blood-frenzy")).Single()), Is.Not.Null, "not bloodied");
            caller.TakeDamage(new DamageInstance(caller.HitPoints.Maximum / 2 + 1, DamageTypes.None));
            var frenzy = Power(caller, "blood-frenzy");
            var farea = PowerResolver.AreaChoices(g, caller, frenzy).Single();
            var ftargets = PowerResolver.AreaTargets(g, caller, frenzy, farea);
            Assert.AreEqual(2, ftargets.Count);
            Assert.That(PowerResolver.CheckUse(g, caller, frenzy, ftargets, farea), Is.Null);
            int dealt = Taken(other, () =>
            {
                var o = PowerResolver.Resolve(g, caller, frenzy, ftargets, new Fixed(19, 3), new TestChoices(), caller.Id, new ResolveOptions { Area = farea });
                Assert.IsTrue(o.Used, o.Reason);
            });
            Assert.AreEqual(5, dealt);
            Assert.AreEqual(caller.Id, other.MarkedBy);
            Assert.IsNotNull(far);
        }

        [Test]
        public void YoungOwlbear_GrabsWhenBothClawsHit_AndSnapsOnlyAGrabbedCreature()
        {
            var g = new BattleGrid(10, 10);
            var hero = Hero(g, "H", 4, 4);
            var owl = Monster(g, "young-owlbear", "O", 2, 4);
            Assert.That(PowerResolver.CheckUse(g, owl, Power(owl, "beak-snap"), new[] { hero }), Is.Not.Null, "nobody is grabbed yet");
            Use(g, owl, "double-attack", hero);
            Assert.IsTrue(hero.Conditions.Has(Condition.Grabbed));
            Assert.That(PowerResolver.CheckUse(g, owl, Power(owl, "beak-snap"), new[] { hero }), Is.Null);
            Assert.AreEqual(2 * 3 + 11, Taken(hero, () => Use(g, owl, "beak-snap", hero)), "2d8 + 11");
        }

        [Test]
        public void SabertoothTiger_BiteGrabs_ChargeAddsADie_AndFangsNeedAGrab()
        {
            var g = new BattleGrid(10, 10);
            var hero = Hero(g, "H", 4, 4);
            var tiger = Monster(g, "sabertooth-tiger", "T", 2, 4);
            Assert.That(PowerResolver.CheckUse(g, tiger, Power(tiger, "puncturing-fangs"), new[] { hero }), Is.Not.Null);
            Assert.AreEqual(2 * 3 + 3, Taken(hero, () => Use(g, tiger, "bite", hero)), "2d8 + 3");
            Assert.IsTrue(hero.Conditions.Has(Condition.Grabbed));
            Assert.That(PowerResolver.CheckUse(g, tiger, Power(tiger, "puncturing-fangs"), new[] { hero }), Is.Null);
            Assert.AreEqual(2 * 3, Taken(hero, () => Use(g, tiger, "puncturing-fangs", hero)), "2d10");
            Assert.IsTrue(hero.Effects.Any(e => e.Ongoing.Any(o => o.Amount == 5)), "ongoing 5 damage");
            Assert.IsTrue(Lib.Monster("sabertooth-tiger").Powers.Single(p => p.Id == "bite").Hit.Any(s => s.Kind == StepKind.Conditional && s.When == StepCondition.UserCharged));
        }

        [Test]
        public void MinotaurSoldier_BattleaxeFollowsWithAShieldBash_AndGoresAnEnemyThatShifts()
        {
            var g = new BattleGrid(10, 10);
            var hero = Hero(g, "H", 3, 3);
            var minotaur = Monster(g, "minotaur-soldier", "M", 2, 3);
            Use(g, minotaur, "battleaxe", hero);
            Assert.IsTrue(hero.Conditions.Has(Condition.Prone), "the shield bash knocked it prone");
            var offers = PowerResolver.MovementTriggers(g, hero, new GridPos(3, 3), new[] { new GridPos(3, 4) }, shifted: true).ToList();
            Assert.That(offers.Any(o => o.Owner == minotaur && o.Power.Id == "goring-toss"));
            var walked = PowerResolver.MovementTriggers(g, hero, new GridPos(3, 3), new[] { new GridPos(3, 4) }, shifted: false).ToList();
            Assert.That(walked.Any(o => o.Power.Id == "goring-toss"), Is.False, "only a shift triggers it");
            var toss = Use(g, minotaur, "goring-toss", hero);
            Assert.IsTrue(toss.Targets[0].Hit);
            Assert.IsTrue(hero.Conditions.Has(Condition.Immobilized));
        }

        [Test]
        public void SkeletalTombGuardian_AttacksTwice_CascadeFourTimes_AndStrikesAnEnemyThatShifts()
        {
            var g = new BattleGrid(10, 10);
            var hero = Hero(g, "H", 3, 3);
            var guardian = Monster(g, "skeletal-tomb-guardian", "G", 2, 3);
            Assert.AreEqual(10, guardian.Traits.ResistanceAgainst(DamageTypes.Necrotic));
            int dealt = Taken(hero, () => Use(g, guardian, "twin-scimitars", hero));
            Assert.AreEqual(2 * (3 + 2), dealt, "two attacks of 1d8 + 2");
            PowerOutcome o = null;
            int cascade = Taken(hero, () => o = Use(g, guardian, "cascade-of-steel", hero));
            Assert.AreEqual(2 * 2 * (3 + 2), cascade, "twin scimitars twice");
            Assert.AreEqual(2, o.FollowUps.Count);
            var offers = PowerResolver.MovementTriggers(g, hero, new GridPos(3, 3), new[] { new GridPos(3, 4) }, shifted: true).ToList();
            Assert.That(offers.Any(x => x.Owner == guardian && x.Power.Id == "sudden-strike"));
        }

        [Test]
        public void Troll_ClawAttacksAgainOnlyWhenItBloodiesItsTarget()
        {
            var g = new BattleGrid(10, 10);
            var hero = Hero(g, "H", 4, 4);
            var troll = Monster(g, "troll", "T", 2, 4);
            // Just above the bloodied value: the claw (3d6 + 7 = 16 with every die at 3) bloodies the hero.
            hero.TakeDamage(new DamageInstance(hero.HitPoints.Current - (hero.HitPoints.Maximum / 2 + 5), DamageTypes.None));
            Assert.IsFalse(hero.HitPoints.IsBloodied);
            var first = Use(g, troll, "claw", hero);
            Assert.IsTrue(hero.HitPoints.IsBloodied);
            Assert.AreEqual(1, first.FollowUps.Count, "the troll claws again");
            Assert.AreEqual(0, first.FollowUps[0].Outcome.FollowUps.Count, "the second claw finds it already bloodied");
            var third = Use(g, troll, "claw", hero);
            Assert.AreEqual(0, third.FollowUps.Count);
        }

        [Test]
        public void Troll_RegeneratesEachTurn_ButNotAfterFireOrAcid()
        {
            var g = new BattleGrid(10, 10);
            var troll = Monster(g, "troll", "T", 2, 4);
            troll.TakeDamage(new DamageInstance(30, DamageTypes.None));
            int hp = troll.HitPoints.Current;
            TurnBoundaries.StartOfTurn(troll, new[] { troll });
            Assert.AreEqual(hp + 5, troll.HitPoints.Current, "regenerates 5");
            troll.TakeDamage(new DamageInstance(10, DamageTypes.Fire));
            hp = troll.HitPoints.Current;
            var log = TurnBoundaries.StartOfTurn(troll, new[] { troll });
            Assert.AreEqual(hp, troll.HitPoints.Current, "fire damage stops regeneration at its next turn");
            StringAssert.Contains("does not function", log.ToString());
            TurnBoundaries.StartOfTurn(troll, new[] { troll });
            Assert.AreEqual(hp + 5, troll.HitPoints.Current, "and it works again after that");
        }

        [Test]
        public void Troll_FallsUnconsciousAtZero_ReturnsWith15_AndFireWhileDownKillsIt()
        {
            var g = new BattleGrid(10, 10);
            var troll = Monster(g, "troll", "T", 2, 4);
            troll.TakeDamage(new DamageInstance(troll.HitPoints.Current + 5, DamageTypes.None));
            Assert.AreEqual(LifeState.KnockedOut, troll.HitPoints.State);
            Assert.IsTrue(troll.RevivePending);
            troll.TakeDamage(new DamageInstance(40, DamageTypes.None));
            Assert.AreEqual(LifeState.KnockedOut, troll.HitPoints.State, "other damage does nothing while it is down");
            TurnBoundaries.StartOfTurn(troll, new[] { troll });
            Assert.AreEqual(LifeState.Conscious, troll.HitPoints.State);
            Assert.IsFalse(troll.RevivePending);
            Assert.AreEqual(15 + 5, troll.HitPoints.Current, "15 hit points, then regeneration");

            troll.TakeDamage(new DamageInstance(troll.HitPoints.Current, DamageTypes.None));
            Assert.IsTrue(troll.RevivePending, "it falls again: troll healing repeats");
            troll.TakeDamage(new DamageInstance(3, DamageTypes.Acid));
            Assert.AreEqual(LifeState.Dead, troll.HitPoints.State);
            Assert.IsFalse(troll.RevivePending);
        }

        [Test]
        public void Troll_FireThatDropsItKillsItOutright()
        {
            var g = new BattleGrid(10, 10);
            var troll = Monster(g, "troll", "T", 2, 4);
            troll.TakeDamage(new DamageInstance(troll.HitPoints.Current + 5, DamageTypes.Fire));
            Assert.AreEqual(LifeState.Dead, troll.HitPoints.State);
        }

        [TestCase("party-l6-ogres", 6)]
        [TestCase("party-l7-gnoll-pack", 7)]
        [TestCase("party-l8-mercenaries", 8)]
        [TestCase("party-l8-beasts", 8)]
        [TestCase("party-l9-guardians", 9)]
        [TestCase("party-l9-troll", 9)]
        [TestCase("party-l10-tombs", 10)]
        [TestCase("party-l10-troll-hunt", 10)]
        public void PartyEncounters_BuildAtTheirLevel_AndComputerVsComputerFinish(string id, int level)
        {
            var def = Lib.Encounter(id);
            Assert.AreEqual(level, def.PartyLevel);
            var scenario = Scenario.Build(Lib, id);
            Assert.That(scenario.Combatants.Where(c => c.Side == Scenario.PartySide).Select(c => c.Level), Is.All.EqualTo(level));
            Assert.That(def.Monsters.Select(m => Lib.Monster(m.Id).Level), Is.All.InRange(6, 10));
            var s = CombatSession.FromScenario(scenario, new SeededRandomProvider(7), new TacticalAI(), new TacticalAI());
            var result = s.RunToEnd(600);
            Assert.AreNotEqual(CombatResult.Ongoing, result, string.Join("\n", s.Log.Skip(Math.Max(0, s.Log.Count - 60))));
        }
    }
}
