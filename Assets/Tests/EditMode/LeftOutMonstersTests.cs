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
    /// The monsters earlier rosters left out and the engine pieces they need: auras (troglodytes, gnoll war fang, ghast), effects that
    /// stop or halve healing (shambling mummy, troglodyte mauler), recharge when an ally drops (gnoll pack lord), the leave-square
    /// interrupt (dragonborn soldier), death burst (ghast), berserk flailing (orc rampager), the end-of-turn zone (orc storm shaman),
    /// intercepting swat (orc pummeler), the goring toss slide and the tiger's bite restriction.
    /// Ref: 07_monsters_and_traps/10_heroic_part3of10.md, part4of10.md, part7of10.md, part9of10.md.
    /// </summary>
    public class LeftOutMonstersTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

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
            return m;
        }

        private static Combatant Hero(BattleGrid g, string name, int x, int y)
        {
            var h = HeroFactory.Create(Lib.Hero("example-fighter"), Lib, Scenario.PartySide, name);
            g.Place(h, new GridPos(x, y));
            return h;
        }

        private static PowerDefinition Power(Combatant c, string id) => c.PowerDefinitions.Single(p => p.Id == id);

        private static PowerOutcome Use(BattleGrid g, Combatant user, string power, int d20, int dice, params Combatant[] targets)
        {
            var o = PowerResolver.Resolve(g, user, Power(user, power), targets, new Fixed(d20, dice), new TestChoices(), user.Id);
            Assert.IsTrue(o.Used, o.Reason);
            return o;
        }

        private static CombatSession Session(BattleGrid g, ICombatDecisions party, ICombatDecisions monsters, IRandomProvider random, params Combatant[] all) =>
            new CombatSession(g, all, random, new Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = party,
                [Scenario.MonsterSide] = monsters,
            });

        // ---------------------------------------------------------------- Content

        [Test]
        public void TheLeftOutMonstersAreInTheLibrary()
        {
            foreach (var id in new[] { "shambling-mummy", "ghast", "gnoll-pack-lord", "gnoll-war-fang", "troglodyte-grunt", "troglodyte-mauler",
                                       "troglodyte-impaler", "troglodyte-thrasher", "orc-rampager", "orc-storm-shaman", "ogre-hunter" })
                Assert.IsNotNull(Lib.Monster(id), id);
            Assert.AreEqual(1, Lib.Monster("troglodyte-grunt").HitPoints);
            Assert.AreEqual(104, Lib.Monster("shambling-mummy").HitPoints);
            Assert.AreEqual(2, Lib.Monster("ogre-hunter").Reach);
        }

        // ---------------------------------------------------------------- Auras

        [Test]
        public void TroglodyteStench_GivesLivingEnemiesInTheAuraAMinusTwoPenaltyToAttackRolls()
        {
            int Bonus(int hx)
            {
                var g = new BattleGrid(14, 10);
                var trog = Monster(g, "troglodyte-mauler", "T", 5, 5);
                var hero = Hero(g, "F", hx, 5);
                var other = Monster(g, "kobold-tunneler", "K", hx + 1, 5);
                var o = PowerResolver.Resolve(g, hero, hero.MeleeBasicAttack, new[] { other }, new Fixed(10, 3), new TestChoices(), hero.Id);
                Assert.IsTrue(o.Used, o.Reason);
                return o.Targets[0].AttackBonus;
            }
            Assert.AreEqual(Bonus(8) - 2, Bonus(6), "adjacent to the troglodyte (aura 1) vs three squares away");
        }

        [Test]
        public void GnollWarFang_GivesAlliesWithinOneSquareAPlusTwoBonusToAc_ButNotItself()
        {
            int Ac(int x)
            {
                var g = new BattleGrid(14, 10);
                Monster(g, "gnoll-war-fang", "W", 5, 5);
                var lord = Monster(g, "gnoll-pack-lord", "L", x, 5);
                var hero = Hero(g, "F", x, 6);
                var o = PowerResolver.Resolve(g, hero, hero.MeleeBasicAttack, new[] { lord }, new Fixed(10, 3), new TestChoices(), hero.Id);
                return o.Targets[0].Defense;
            }
            Assert.AreEqual(Ac(9) + 2, Ac(6));
            var g2 = new BattleGrid(14, 10);
            var fang = Monster(g2, "gnoll-war-fang", "W", 5, 5);
            var h2 = Hero(g2, "F", 5, 6);
            var o2 = PowerResolver.Resolve(g2, h2, h2.MeleeBasicAttack, new[] { fang }, new Fixed(10, 3), new TestChoices(), h2.Id);
            Assert.AreEqual(22, o2.Targets[0].Defense, "the war fang's own AC is the printed 22");
        }

        [Test]
        public void GhastStench_SlowsALivingCreatureThatStartsItsTurnNextToIt_UntilTheEndOfTheGhastsNextTurn()
        {
            var g = new BattleGrid(12, 10);
            var ghast = Monster(g, "ghast", "G", 5, 5);
            var hero = Hero(g, "F", 6, 5);
            hero.InitiativeModifier = 20;
            var s = Session(g, new ScriptedDecisions(), new ScriptedDecisions(), new Fixed(10, 3), ghast, hero);
            s.Start();
            s.RunTurn();
            Assert.IsTrue(hero.Conditions.Has(Condition.Slowed), string.Join("\n", s.Log));
        }

        // ---------------------------------------------------------------- Healing

        [Test]
        public void ShamblingMummy_RottingGraspStopsHealing_AndFlammableCorpusCatchesFire()
        {
            var g = new BattleGrid(12, 10);
            var mummy = Monster(g, "shambling-mummy", "M", 5, 5);
            var hero = Hero(g, "F", 6, 5);
            hero.HitPoints.TakeDamage(20);
            Assert.Greater(hero.Heal(5), 0);
            Use(g, mummy, "rotting-grasp", 19, 3, hero);
            Assert.AreEqual(0, hero.Heal(5), "it can't regain hit points");
            // Fire damage sets the mummy alight; other damage doesn't.
            mummy.TakeDamage(new DamageInstance(3, DamageTypes.Radiant));
            Assert.IsFalse(mummy.Effects.Any(e => e.Ongoing.Count > 0));
            mummy.TakeDamage(new DamageInstance(3, DamageTypes.Fire));
            Assert.IsTrue(mummy.Effects.Any(e => e.Ongoing.Any(o => o.Amount == 5 && (o.Types & DamageTypes.Fire) != 0)));
        }

        [Test]
        public void TroglodyteMauler_BiteNeedsCombatAdvantage_AndHalvesHealing()
        {
            var g = new BattleGrid(12, 10);
            var trog = Monster(g, "troglodyte-mauler", "T", 5, 5);
            var hero = Hero(g, "F", 6, 5);
            var bite = Power(trog, "bite");
            Assert.IsNotNull(PowerResolver.CheckUse(g, trog, bite, new[] { hero }), "no combat advantage: no bite");
            hero.AddEffect(new Effect("dazed-ish", "x", DurationKind.UntilRemoved) { GrantsCombatAdvantage = true }, "x");
            Assert.IsNull(PowerResolver.CheckUse(g, trog, bite, new[] { hero }));
            hero.HitPoints.TakeDamage(15);
            Use(g, trog, "bite", 19, 3, hero);
            int before = hero.HitPoints.Current;
            Assert.AreEqual(5, hero.Heal(10), "half of the normal hit points");
            Assert.AreEqual(before + 5, hero.HitPoints.Current);
        }

        // ---------------------------------------------------------------- Curses and marks (session)

        [Test]
        public void WardingCurse_HurtsTheTargetEachTimeItAttacks_AndMovesWhenUsedAgain()
        {
            var g = new BattleGrid(12, 10);
            var mummy = Monster(g, "shambling-mummy", "M", 5, 5);
            var hero = Hero(g, "F", 6, 5);
            var hero2 = Hero(g, "G", 6, 6);
            hero.InitiativeModifier = 20;
            Use(g, mummy, "warding-curse", 10, 3, hero);
            var party = new ScriptedDecisions();
            party.Commands.Enqueue(CombatCommand.Power("melee-basic-attack", mummy));
            var s = Session(g, party, new ScriptedDecisions(), new Fixed(10, 3), mummy, hero, hero2);
            s.Start();
            int before = hero.HitPoints.Current;
            s.RunTurn();
            Assert.Less(hero.HitPoints.Current, before, string.Join("\n", s.Log));
            Assert.IsTrue(s.Log.Any(l => l.Contains("takes 5 damage") && l.Contains("Warding Curse")), string.Join("\n", s.Log));
            // Using it on another creature ends the first curse.
            Use(g, mummy, "warding-curse", 10, 3, hero2);
            Assert.IsFalse(hero.Effects.Any(e => e.Hook == EffectHook.DamagedWhenAttacks));
            Assert.IsTrue(hero2.Effects.Any(e => e.Hook == EffectHook.DamagedWhenAttacks));
        }

        [Test]
        public void DemonicChallenge_HurtsTheMarkedEnemyForAttackingAnyoneButTheWarFang()
        {
            var g = new BattleGrid(12, 10);
            var fang = Monster(g, "gnoll-war-fang", "W", 5, 5);
            var lord = Monster(g, "gnoll-pack-lord", "L", 6, 4);
            var hero = Hero(g, "F", 6, 5);
            hero.InitiativeModifier = 20;
            Use(g, fang, "demonic-challenge", 10, 3, hero);
            var party = new ScriptedDecisions();
            party.Commands.Enqueue(CombatCommand.Power("melee-basic-attack", lord));
            party.Commands.Enqueue(CombatCommand.Power("melee-basic-attack", fang));
            var s = Session(g, party, new ScriptedDecisions(), new Fixed(10, 3), fang, lord, hero);
            s.Start();
            s.RunTurn();
            Assert.AreEqual(1, s.Log.Count(l => l.Contains("Demonic Challenge") && l.Contains("takes 10")), string.Join("\n", s.Log));
        }

        [Test]
        public void NoMercy_AnAllyAttacksAnEnemyThatMissesTheWarFangInMelee()
        {
            var g = new BattleGrid(12, 10);
            var fang = Monster(g, "gnoll-war-fang", "W", 5, 5);
            var lord = Monster(g, "gnoll-pack-lord", "L", 6, 4);
            var hero = Hero(g, "F", 6, 5);
            hero.InitiativeModifier = 20;
            var party = new ScriptedDecisions();
            party.Commands.Enqueue(CombatCommand.Power("melee-basic-attack", fang));
            var s = Session(g, party, new ScriptedDecisions(), new Fixed(1, 3), fang, lord, hero);
            s.Start();
            s.RunTurn();
            Assert.IsTrue(s.Log.Any(l => l.Contains("no mercy")), string.Join("\n", s.Log));
        }

        // ---------------------------------------------------------------- Pack lord

        [Test]
        public void PackLord_DemonicFrenzyRechargesWhenAnAllyDropsToZero_AndForcesTwoBasicAttacks()
        {
            var g = new BattleGrid(14, 10);
            var lord = Monster(g, "gnoll-pack-lord", "L", 8, 5);
            var caller = Monster(g, "gnoll-blood-caller", "C", 5, 5);
            var hero = Hero(g, "F", 6, 5);
            var hero2 = Hero(g, "G", 6, 6);
            hero.InitiativeModifier = 20;
            caller.HitPoints.TakeDamage(caller.HitPoints.Current - 1);
            lord.Powers.TryUse("demonic-frenzy");
            Assert.IsFalse(lord.Powers.IsAvailable("demonic-frenzy"));
            var party = new ScriptedDecisions();
            party.Commands.Enqueue(CombatCommand.Power("melee-basic-attack", caller));
            var s = Session(g, party, new ScriptedDecisions(), new Fixed(19, 3), lord, caller, hero, hero2);
            s.Start();
            s.RunTurn();
            Assert.IsTrue(lord.Powers.IsAvailable("demonic-frenzy"), string.Join("\n", s.Log));
            // Demonic frenzy: the charmed hero makes two basic attacks against its adjacent ally.
            var g2 = new BattleGrid(14, 10);
            var lord2 = Monster(g2, "gnoll-pack-lord", "L", 8, 5);
            var a = Hero(g2, "A", 7, 5);
            var b = Hero(g2, "B", 7, 6);
            var o = Use(g2, lord2, "demonic-frenzy", 19, 3, a);
            Assert.AreEqual(2, o.FollowUps.Count, "two basic attacks");
            Assert.IsTrue(o.FollowUps.All(f => f.User == a));
            Assert.IsTrue(a.Conditions.Has(Condition.Dazed));
        }

        [Test]
        public void FeedOnTheWeak_GivesCombatAdvantage_AndOneAllyAttacksForFree()
        {
            var g = new BattleGrid(14, 10);
            var lord = Monster(g, "gnoll-pack-lord", "L", 9, 5);
            var caller = Monster(g, "gnoll-blood-caller", "C", 5, 6);
            var hero = Hero(g, "F", 5, 5);
            var power = Power(lord, "feed-on-the-weak");
            var area = PowerResolver.AreaChoices(g, lord, power).First(r => r.Overlaps(g.SpaceOf(hero)) && r.Overlaps(g.SpaceOf(caller)));
            var targets = PowerResolver.AreaTargets(g, lord, power, area);
            var o = PowerResolver.Resolve(g, lord, power, targets, new Fixed(19, 3), new TestChoices(), lord.Id,
                new ResolveOptions { Area = area });
            Assert.IsTrue(o.Used, o.Reason);
            Assert.IsTrue(hero.Effects.Any(e => e.GrantsCombatAdvantage), "grants combat advantage");
            Assert.AreEqual(1, o.FollowUps.Count, "one ally attacks");
            Assert.AreEqual(caller, o.FollowUps[0].User);
        }

        // ---------------------------------------------------------------- Ghast

        [Test]
        public void Ghast_DeathBurstHurtsCreaturesNextToItWhenItDrops()
        {
            var g = new BattleGrid(12, 10);
            var ghast = Monster(g, "ghast", "G", 5, 5);
            var hero = Hero(g, "F", 6, 5);
            hero.InitiativeModifier = 20;
            ghast.HitPoints.TakeDamage(ghast.HitPoints.Current - 1);
            var party = new ScriptedDecisions();
            party.Commands.Enqueue(CombatCommand.Power("melee-basic-attack", ghast));
            var s = Session(g, party, new ScriptedDecisions(), new Fixed(19, 4), ghast, hero);
            s.Start();
            int before = hero.HitPoints.Current;
            s.RunTurn();
            Assert.AreEqual(LifeState.Dead, ghast.HitPoints.State);
            Assert.IsTrue(s.Log.Any(l => l.Contains("bursts")), string.Join("\n", s.Log));
            Assert.Less(hero.HitPoints.Current, before);
            Assert.IsTrue(ghast.DeathBurstDone);
        }

        [Test]
        public void Ghast_RabidClawsNeedAnImmobilizedTarget()
        {
            var g = new BattleGrid(12, 10);
            var ghast = Monster(g, "ghast", "G", 5, 5);
            var hero = Hero(g, "F", 6, 5);
            Assert.IsNotNull(PowerResolver.CheckUse(g, ghast, Power(ghast, "rabid-claws"), new[] { hero }));
            Use(g, ghast, "bite", 19, 3, hero);
            Assert.IsTrue(hero.Conditions.Has(Condition.Immobilized));
            var o = Use(g, ghast, "rabid-claws", 19, 3, hero);
            Assert.AreEqual(2, o.FollowUps.Count);
        }

        // ---------------------------------------------------------------- Orcs

        [Test]
        public void OrcRampager_BerserkFlailingHurtsAnEnemyStartingItsTurnNextToTheBloodiedOrc()
        {
            foreach (var bloodied in new[] { true, false })
            {
                var g = new BattleGrid(12, 10);
                var orc = Monster(g, "orc-rampager", "O", 5, 5);
                var hero = Hero(g, "F", 6, 5);
                hero.InitiativeModifier = 20;
                if (bloodied) orc.HitPoints.TakeDamage(orc.HitPoints.Current - 40);
                var s = Session(g, new ScriptedDecisions(), new ScriptedDecisions(), new Fixed(10, 3), orc, hero);
                s.Start();
                s.RunTurn();
                Assert.AreEqual(bloodied, s.Log.Any(l => l.Contains("berserk flailing")), string.Join("\n", s.Log));
            }
        }

        [Test]
        public void StormShaman_LightningStrikeHurtsAnotherEnemyNearTheTarget_AndTheWhirlwindZoneBurnsAtTheEndOfATurn()
        {
            var g = new BattleGrid(20, 10);
            var shaman = Monster(g, "orc-storm-shaman", "S", 2, 5);
            var a = Hero(g, "A", 12, 5);
            var b = Hero(g, "B", 14, 5);
            int bBefore = b.HitPoints.Current;
            Use(g, shaman, "lightning-strike", 19, 3, a);
            Assert.AreEqual(bBefore - 5, b.HitPoints.Current, "one enemy within 5 squares takes 5 lightning damage");
            var power = Power(shaman, "vengeful-whirlwind");
            var area = PowerResolver.AreaChoices(g, shaman, power).First(r => r.Overlaps(g.SpaceOf(a)));
            var o = PowerResolver.Resolve(g, shaman, power, PowerResolver.AreaTargets(g, shaman, power, area), new Fixed(19, 3), new TestChoices(), shaman.Id,
                new ResolveOptions { Area = area });
            Assert.IsTrue(o.Used, o.Reason);
            Assert.AreEqual(1, g.Zones.Count());
            int before = a.HitPoints.Current;
            var lines = Zones.TurnEnds(g, a, new Fixed(10, 3));
            Assert.AreEqual(1, lines.Count, string.Join("\n", lines));
            Assert.AreEqual(before - 10, a.HitPoints.Current);
            Assert.AreEqual(0, Zones.TurnStarts(g, a, new Fixed(10, 3)).Count, "it burns at the end of the turn only");
        }

        [Test]
        public void OrcPummeler_InterceptingSwatStrikesAnEnemyThatMakesAnOpportunityAttackAgainstIt()
        {
            var g = new BattleGrid(12, 10);
            var orc = Monster(g, "orc-pummeler", "P", 5, 5);
            var hero = Hero(g, "F", 6, 5);
            var monsters = new ScriptedDecisions();
            monsters.Commands.Enqueue(CombatCommand.Move(new[] { new GridPos(4, 5) }));
            var party = new ScriptedDecisions();
            hero.InitiativeModifier = -20;
            orc.InitiativeModifier = 20;
            var s = Session(g, party, monsters, new Fixed(19, 3), orc, hero);
            s.Start();
            s.RunTurn();
            Assert.IsTrue(s.Log.Any(l => l.Contains("intercepts")), string.Join("\n", monsters.Refusals) + string.Join("\n", s.Log));
        }

        // ---------------------------------------------------------------- Dragonborn, minotaur, tiger

        [Test]
        public void DragonbornSoldier_ImpetuousSpiritIsOfferedWhenAnEnemyLeavesAdjacency_ShiftsIncluded()
        {
            foreach (var shift in new[] { false, true })
            {
                var g = new BattleGrid(12, 10);
                var soldier = Monster(g, "dragonborn-soldier", "D", 5, 5);
                var hero = Hero(g, "F", 6, 5);
                hero.InitiativeModifier = 20;
                var monsters = new ScriptedDecisions();
                var party = new ScriptedDecisions();
                party.Commands.Enqueue(CombatCommand.Move(new[] { new GridPos(7, 5) }, shift ? MoveMode.Shift : MoveMode.Walk));
                var s = Session(g, party, monsters, new Fixed(19, 3), soldier, hero);
                s.Start();
                s.RunTurn();
                Assert.IsTrue(monsters.Offers.Any(o => o.Power.Id == "impetuous-spirit"), $"shift: {shift}\n" + string.Join("\n", party.Refusals) + string.Join("\n", s.Log));
            }
        }

        [Test]
        public void DragonbornSoldier_MartialRecoveryRepeatsAMissedMeleeAttack_ThenWaitsForImpetuousSpirit()
        {
            var g = new BattleGrid(12, 10);
            var soldier = Monster(g, "dragonborn-soldier", "D", 5, 5);
            var hero = Hero(g, "F", 6, 5);
            var s = Session(g, new ScriptedDecisions(), new ScriptedDecisions(), new Fixed(1, 3), soldier, hero);
            soldier.InitiativeModifier = 20;
            s.Start();
            int attacks = 0;
            s.Happened += e => { if (e.Kind == CombatEventKind.Attack && e.Actor == soldier) attacks++; };
            var cmd = new ScriptedDecisions();
            cmd.Commands.Enqueue(CombatCommand.Power("longsword", hero));
            var s2 = Session(g, new ScriptedDecisions(), cmd, new Fixed(1, 3), soldier, hero);
            soldier.InitiativeModifier = 20;
            s2.Happened += e => { if (e.Kind == CombatEventKind.Attack && e.Actor == soldier) attacks++; };
            attacks = 0;
            s2.Start();
            s2.RunTurn();
            Assert.AreEqual(2, attacks, "the missed longsword and the free martial recovery\n" + string.Join("\n", s2.Log));
            Assert.IsFalse(soldier.Powers.IsAvailable("martial-recovery"), "used up until impetuous spirit is used");
        }

        [Test]
        public void MinotaurSoldier_GoringTossHitsAShiftingEnemy_AndLeavesItNextToTheMinotaur()
        {
            var g = new BattleGrid(12, 10);
            var mino = Monster(g, "minotaur-soldier", "M", 5, 5);
            var hero = Hero(g, "F", 6, 5);
            hero.InitiativeModifier = 20;
            var party = new ScriptedDecisions();
            party.Commands.Enqueue(CombatCommand.Move(new[] { new GridPos(6, 6) }, MoveMode.Shift));
            var ai = new TacticalAI();
            var s = Session(g, party, ai, new Fixed(19, 3), mino, hero);
            s.Start();
            s.RunTurn();
            Assert.IsTrue(s.Log.Any(l => l.Contains("Goring Toss")), string.Join("\n", party.Refusals) + string.Join("\n", s.Log));
            Assert.IsTrue(hero.Conditions.Has(Condition.Immobilized));
            Assert.IsTrue(GridGeometry.Adjacent(g.SpaceOf(mino), g.SpaceOf(hero)), $"hero at {g.PositionOf(hero)}\n" + string.Join("\n", s.Log));
        }

        [Test]
        public void SabertoothTiger_BiteMustTargetTheCreatureItIsGrabbing()
        {
            var g = new BattleGrid(12, 10);
            var tiger = Monster(g, "sabertooth-tiger", "T", 5, 5);
            var a = Hero(g, "A", 6, 5);
            var b = Hero(g, "B", 4, 5);
            Assert.IsNull(PowerResolver.CheckUse(g, tiger, Power(tiger, "bite"), new[] { b }), "not grabbing anyone: free choice");
            Use(g, tiger, "bite", 19, 3, a);
            Assert.IsTrue(Grabs.GrabsOn(a).Any(e => e.SourceId == tiger.Id));
            Assert.IsNotNull(PowerResolver.CheckUse(g, tiger, Power(tiger, "bite"), new[] { b }));
            Assert.IsNull(PowerResolver.CheckUse(g, tiger, Power(tiger, "bite"), new[] { a }));
        }
    }
}
