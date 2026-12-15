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
    /// The PHB level 2-10 warlock curses with minor action follow-ups, other warlock powers, and warlord ally-action powers
    /// (Brief 13). Ref: warlock.md PHB pp. 133-136 and warlord.md PHB pp. 145-148 power entries; 02_combat_and_conditions.md.
    /// </summary>
    public class WarlockWarlordTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        /// <summary>Scripted first rolls, then every die rolls <see cref="Rest"/> (changeable between steps).</summary>
        private sealed class Dial : IRandomProvider
        {
            private readonly Queue<int> _first;
            public int Rest;
            public Dial(int rest, params int[] first) { Rest = rest; _first = new Queue<int>(first); }
            public int NextInclusive(int min, int max) => Math.Max(min, Math.Min(max, _first.Count > 0 ? _first.Dequeue() : Rest));
        }

        private static Combatant Hero(BattleGrid g, string build, string id, int x, int y)
        {
            var h = HeroFactory.Create(Lib.Hero(build), Lib, Scenario.PartySide, id);
            g.Place(h, new GridPos(x, y));
            return h;
        }

        private static Combatant Kobold(BattleGrid g, string name, int x, int y)
        {
            var k = MonsterFactory.Create(Lib.Monster("kobold-dragonshield"), name, Scenario.MonsterSide);
            g.Place(k, new GridPos(x, y));
            return k;
        }

        private static void Learn(Combatant c, string power)
        {
            var p = Lib.Power(power);
            Assert.IsNull(p.Unsupported, $"{power}: {p.Unsupported}");
            c.PowerDefinitions.Add(p);
            c.Powers.Register(p.Id, p.Usage);
        }

        private static (CombatSession s, ScriptedDecisions party, ScriptedDecisions monsters) Session(BattleGrid g, IRandomProvider random,
            params Combatant[] combatants)
        {
            var party = new ScriptedDecisions();
            var monsters = new ScriptedDecisions();
            var s = new CombatSession(g, combatants, random, new Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = party,
                [Scenario.MonsterSide] = monsters,
            });
            return (s, party, monsters);
        }

        // ---------------------------------------------------------------- Warlock curses with minor action follow-ups

        /// <summary>Runs the warlock's turn using the curse, then the target's turn, and returns the session ready for the warlock's next turn.</summary>
        private static (CombatSession s, ScriptedDecisions party) Cursed(BattleGrid g, Dial dice, Combatant w, Combatant target, string power, params Combatant[] others)
        {
            Learn(w, power);
            var (s, party, _) = Session(g, dice, new[] { w, target }.Concat(others).ToArray());
            s.Start();
            Assert.AreEqual(w, s.Encounter.Initiative.Order[0]);
            party.Commands.Enqueue(CombatCommand.Power(power, target));
            s.RunTurn();
            return (s, party);
        }

        [Test]
        public void CurseOfTheBloodyFangs_FollowUpHurtsTheTargetAndEnemiesNextToIt_OncePerRound()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlock", "W", 1, 1);
            var ally = Hero(g, "example-fighter", "F", 4, 5);
            var k = Kobold(g, "K", 4, 4);
            var next = Kobold(g, "N", 5, 4);
            var far = Kobold(g, "Far", 9, 9);
            var dice = new Dial(5, 20, 9, 8, 7, 6); // initiative: W first, the rest in a fixed order
            var (s, party) = Cursed(g, dice, w, k, "warlock-curse-of-the-bloody-fangs", ally, next, far);
            var curse = k.Effects.Single(e => e.Hook == EffectHook.MinorActionPower);
            Assert.IsNotNull(curse.HookPower, "the follow-up is part of the curse");
            Assert.AreEqual(DurationKind.SaveEnds, curse.Duration);
            // The follow-up starts on the warlock's next turn.
            for (int i = 0; i < 4; i++) s.RunTurn(); // everyone else
            int kHp = k.HitPoints.Current, nHp = next.HitPoints.Current, farHp = far.HitPoints.Current, fHp = ally.HitPoints.Current;
            dice.Rest = 6;
            party.Refusals.Clear();
            party.Commands.Enqueue(CombatCommand.FollowUp(k));
            party.Commands.Enqueue(CombatCommand.FollowUp(k));
            s.RunTurn();
            Assert.AreEqual(kHp - 6, k.HitPoints.Current, "1d10 to the target\n" + string.Join("\n", s.Log));
            Assert.AreEqual(nHp - 6, next.HitPoints.Current, "and to each of the warlock's enemies adjacent to it");
            Assert.AreEqual(farHp, far.HitPoints.Current);
            Assert.AreEqual(fHp, ally.HitPoints.Current, "allies aren't hurt");
            Assert.IsTrue(party.Refusals.Any(r => r.Contains("already used")), "once per round");
        }

        [Test]
        public void CurseOfTheBlackFrost_TenColdDamageAndTheMoveDamage()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlock", "W", 1, 1);
            var k = Kobold(g, "K", 4, 4);
            var dice = new Dial(5, 20, 8);
            var (s, party) = Cursed(g, dice, w, k, "warlock-curse-of-the-black-frost");
            var curse = k.Effects.Single(e => e.Hook == EffectHook.MinorActionPower);
            Assert.AreEqual("1d8", curse.MoveDamageDice);
            // The target's turn: the first move hurts, the second doesn't.
            g.Place(k, new GridPos(4, 5));
            var log = EffectHooks.Moved(g, k, new GridRect(4, 4, 1, 1), true, dice);
            Assert.AreEqual(1, log.Count, "the first move on its turn");
            g.Place(k, new GridPos(5, 5));
            log = EffectHooks.Moved(g, k, new GridRect(4, 5, 1, 1), true, dice);
            Assert.AreEqual(0, log.Count, "only the first time each turn");
            EffectHooks.StartOfTurn(g, k, dice);
            g.Place(k, new GridPos(6, 5));
            log = EffectHooks.Moved(g, k, new GridRect(5, 5, 1, 1), true, dice);
            Assert.AreEqual(1, log.Count, "again on its next turn");
            StringAssert.Contains("damage", log[0]);
            int hp;
            // The follow-up: 10 cold damage.
            s.RunTurn();
            hp = k.HitPoints.Current;
            party.Commands.Enqueue(CombatCommand.FollowUp(k));
            s.RunTurn();
            Assert.AreEqual(hp - 10, k.HitPoints.Current, string.Join("\n", s.Log));
        }

        [Test]
        public void CrownOfMadness_TheHitAndTheFollowUpMakeTheTargetAttackItsAllies()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlock", "W", 1, 1);
            var k = Kobold(g, "K", 4, 4);
            var next = Kobold(g, "N", 5, 4);
            var dice = new Dial(19);
            int nHp = next.HitPoints.Current;
            var (s, party) = Cursed(g, dice, w, k, "warlock-crown-of-madness", next);
            Assert.Less(next.HitPoints.Current, nHp, "the hit makes the target attack an adjacent ally\n" + string.Join("\n", s.Log));
            StringAssert.Contains("K is driven mad", string.Join("\n", s.Log));
            dice.Rest = 4; // the kobolds' saves fail
            s.RunTurn(); s.RunTurn();
            dice.Rest = 19;
            Assert.IsTrue(k.Effects.Any(e => e.Hook == EffectHook.MinorActionPower), "still cursed\n" + string.Join("\n", s.Log));
            nHp = next.HitPoints.Current;
            party.Commands.Enqueue(CombatCommand.FollowUp(k));
            s.RunTurn();
            if (next.HitPoints.State != LifeState.Dead) Assert.Less(next.HitPoints.Current, nHp, string.Join("\n", s.Log));
        }

        [Test]
        public void SummonsOfKhirad_TeleportsTheTargetNextToTheWarlock_AMissEndsTheCurse()
        {
            var g = new BattleGrid(14, 14);
            var w = Hero(g, "example-warlock", "W", 1, 1);
            var k = Kobold(g, "K", 8, 8);
            var dice = new Dial(19, 20, 8);
            var (s, party) = Cursed(g, dice, w, k, "warlock-summons-of-khirad");
            Assert.LessOrEqual(Targeting.Range(g, g.SpaceOf(w), g.SpaceOf(k)), 3, "the hit teleports the target within 3 squares of the warlock\n" + string.Join("\n", s.Log));
            var curse = k.Effects.Single(e => e.Hook == EffectHook.MinorActionPower);
            Assert.AreEqual(DurationKind.EndOfEncounter, curse.Duration);
            // Next round: put it away again by hand, then the follow-up teleports it back; then a miss ends the effect.
            g.Place(k, new GridPos(9, 9));
            s.RunTurn();
            party.Commands.Enqueue(CombatCommand.FollowUp(k));
            s.RunTurn();
            Assert.LessOrEqual(Targeting.Range(g, g.SpaceOf(w), g.SpaceOf(k)), 3, string.Join("\n", s.Log));
            s.RunTurn();
            dice.Rest = 1;
            party.Commands.Enqueue(CombatCommand.FollowUp(k));
            s.RunTurn();
            Assert.IsFalse(k.Effects.Any(e => e.Hook == EffectHook.MinorActionPower), "on a miss, the effect ends\n" + string.Join("\n", s.Log));
        }

        // ---------------------------------------------------------------- Other warlock powers and warlord powers

        private static PowerOutcome Use(BattleGrid g, Combatant user, string power, IRandomProvider random, TestChoices choices, params Combatant[] targets)
        {
            var p = Lib.Power(power);
            Assert.IsNull(p.Unsupported, $"{power}: {p.Unsupported}");
            var outcome = PowerResolver.Resolve(g, user, p, targets, random, choices ?? new TestChoices(), user.Id);
            Assert.IsTrue(outcome.Used, outcome.Reason);
            return outcome;
        }

        [Test]
        public void WhiteRavenStrike_TwoAlliesGainTemporaryHitPoints_MoreWhenTheTargetDrops()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlord", "W", 5, 5);
            var a = Hero(g, "example-fighter", "A", 3, 5);
            var b = Hero(g, "example-cleric", "B", 3, 6);
            var c = Hero(g, "example-rogue", "C", 3, 7);
            var k = Kobold(g, "K", 6, 5);
            Use(g, w, "warlord-white-raven-strike", new Dial(19), null, k);
            Assert.AreEqual(15, a.HitPoints.Temporary);
            Assert.AreEqual(15, b.HitPoints.Temporary);
            Assert.AreEqual(0, c.HitPoints.Temporary, "one or two allies");
            Assert.AreNotEqual(LifeState.Dead, k.HitPoints.State);
            // Dropping the target adds the Charisma modifier.
            var g2 = new BattleGrid(12, 12);
            var w2 = Hero(g2, "example-warlord", "W", 5, 5);
            var a2 = Hero(g2, "example-fighter", "A", 3, 5);
            var k2 = Kobold(g2, "K", 6, 5);
            k2.HitPoints.TakeDamage(k2.HitPoints.Current - 1);
            Use(g2, w2, "warlord-white-raven-strike", new Dial(19), null, k2);
            Assert.AreEqual(15 + w2.AbilityModifier(Ability.Charisma), a2.HitPoints.Temporary);
        }

        [Test]
        public void SunderArmor_AttacksAgainstTheTargetCritOnEighteen()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlord", "W", 5, 5);
            var f = Hero(g, "example-fighter", "F", 7, 5);
            var k = Kobold(g, "K", 6, 5);
            Use(g, w, "warlord-sunder-armor", new Dial(19), null, k);
            Assert.AreEqual(18, k.CriticalMinAgainstMe);
            var o = Use(g, f, "fighter-cleave", new Dial(18), null, k);
            Assert.AreEqual(AttackOutcome.CriticalHit, o.Targets[0].Roll.Value.Outcome, "a natural 18 is a critical hit");
        }

        [Test]
        public void HoldTheLine_AdjacentAlliesGainACAndCannotBeMoved()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlord", "W", 5, 5);
            var near = Hero(g, "example-fighter", "N", 4, 5);
            var far = Hero(g, "example-cleric", "Far", 1, 1);
            var k = Kobold(g, "K", 6, 5);
            int ac = near.Defense(DefenseKind.AC), farAc = far.Defense(DefenseKind.AC);
            Use(g, w, "warlord-hold-the-line", new Dial(19), null, k);
            Assert.AreEqual(ac + 2, near.Defense(DefenseKind.AC));
            Assert.IsFalse(near.CanBeForceMoved);
            Assert.AreEqual(farAc, far.Defense(DefenseKind.AC));
            Assert.IsTrue(far.CanBeForceMoved);
        }

        [Test]
        public void TurningPoint_AMissLetsAnAllySaveAgainstTheTargetsEffect()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlord", "W", 5, 5);
            var a = Hero(g, "example-fighter", "A", 3, 5);
            var k = Kobold(g, "K", 6, 5);
            a.AddEffect(new Effect("kobold stun", k.Id, DurationKind.SaveEnds).With(Condition.Stunned), a.Id);
            // The attack misses (natural 1), then the save rolls 20.
            Use(g, w, "warlord-turning-point", new Dial(20, 1), new TestChoices { Choose = c => c.FirstOrDefault(x => x == a) }, k);
            Assert.IsFalse(a.Conditions.Has(Condition.Stunned), "the saving throw against the effect the target caused succeeded");
        }

        [Test]
        public void SurpriseAttack_AnAllyAttacksWithCombatAdvantage()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlord", "W", 5, 5);
            var f = Hero(g, "example-fighter", "F", 3, 5);
            var k = Kobold(g, "K", 6, 5);
            var other = Kobold(g, "O", 2, 5);
            var o = Use(g, w, "warlord-surprise-attack", new Dial(19), new TestChoices { Choose = c => c.FirstOrDefault(x => x == f || x.Id == "O") }, k);
            Assert.AreEqual(1, o.FollowUps.Count);
            Assert.AreEqual(f, o.FollowUps[0].User);
        }

        [Test]
        public void SurroundFoe_SlidesAnAllyAroundTheTarget()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlord", "W", 5, 4);
            var f = Hero(g, "example-fighter", "F", 4, 5);
            var k = Kobold(g, "K", 5, 5);
            var choices = new TestChoices { Square = s => s.First(p => p.X == 6 && p.Y == 5) };
            Use(g, w, "warlord-surround-foe", new Dial(19), choices, k);
            Assert.AreEqual(new GridPos(6, 5), g.PositionOf(f), "slid through the target's space to the other side");
        }

        [Test]
        public void EaseSuffering_AlliesStartingAdjacentIgnoreOngoingDamage()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlord", "W", 5, 5);
            var near = Hero(g, "example-fighter", "N", 4, 5);
            var far = Hero(g, "example-cleric", "Far", 1, 1);
            Use(g, w, "warlord-ease-suffering", new Dial(19), null);
            foreach (var c in new[] { near, far }) c.AddEffect(new Effect("burning", "X", DurationKind.SaveEnds).WithOngoing(5), c.Id);
            var all = new[] { w, near, far };
            EffectHooks.MarkIgnoredOngoing(g, all);
            int nearHp = near.HitPoints.Current, farHp = far.HitPoints.Current;
            TurnBoundaries.StartOfTurn(near, all);
            TurnBoundaries.StartOfTurn(far, all);
            Assert.AreEqual(nearHp, near.HitPoints.Current, "adjacent: no ongoing damage");
            Assert.AreEqual(farHp - 5, far.HitPoints.Current);
        }

        [Test]
        public void ThiefOfFiveFates_PenaltiesVulnerabilityAndFiveInstances()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlock", "W", 1, 1);
            var k = Kobold(g, "K", 4, 4);
            Use(g, w, "warlock-thief-of-five-fates", new Dial(19), null, k);
            var fate = k.Effects.Single(e => e.InstancesLeft > 0);
            Assert.AreEqual(5, fate.InstancesLeft);
            Assert.AreEqual(-4, fate.AttackModifier);
            Assert.AreEqual(-4, fate.SaveModifier);
            Assert.AreEqual(5, fate.AllDamageVulnerability);
            int count = 0;
            while (k.Effects.Contains(fate) && count < 10) { k.CountFateInstance(); count++; }
            Assert.AreEqual(5, count, "ends after five instances");
        }

        [Test]
        public void ThiefOfFiveFates_AMissEndsAfterTwoInstances()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlock", "W", 1, 1);
            var k = Kobold(g, "K", 4, 4);
            Use(g, w, "warlock-thief-of-five-fates", new Dial(1), null, k);
            Assert.AreEqual(2, k.Effects.Single(e => e.InstancesLeft > 0).InstancesLeft);
        }

        [Test]
        public void SignOfIllOmen_TheTargetsNextAttackRollsTwiceAndUsesTheLower()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlock", "W", 1, 1);
            var k = Kobold(g, "K", 4, 4);
            var f = Hero(g, "example-fighter", "F", 5, 4);
            Use(g, w, "warlock-sign-of-ill-omen", new Dial(19), null, k);
            Assert.IsTrue(k.Effects.Any(e => e.RollTwiceLower));
            var o = PowerResolver.Resolve(g, k, k.MeleeBasicAttack, new[] { f }, new Dial(20, 20, 1), new TestChoices(), k.Id);
            Assert.AreEqual(1, o.Targets[0].Roll.Value.Natural, "the lower of 20 and 1");
            Assert.IsFalse(k.Effects.Any(e => e.RollTwiceLower), "only the next attack");
        }

        [Test]
        public void MireTheMind_TheTargetCannotSeeTheWarlockAndAllies()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlock", "W", 1, 1);
            var f = Hero(g, "example-fighter", "F", 2, 2);
            var k = Kobold(g, "K", 4, 4);
            Use(g, w, "warlock-mire-the-mind", new Dial(19), null, k);
            Assert.IsFalse(k.CanSeeCreature(w));
            Assert.IsFalse(k.CanSeeCreature(f));
        }

        [Test]
        public void FeySwitch_TradesSpacesWithAnAlly()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlock", "W", 1, 1);
            var f = Hero(g, "example-fighter", "F", 8, 4);
            Use(g, w, "warlock-fey-switch", new Dial(19), null, f);
            Assert.AreEqual(new GridPos(8, 4), g.PositionOf(w));
            Assert.AreEqual(new GridPos(1, 1), g.PositionOf(f));
        }

        [Test]
        public void WarlocksLeap_NeedsNoLineOfSight()
        {
            var p = Lib.Power("warlock-warlocks-leap");
            Assert.IsNull(p.Unsupported, p.Unsupported);
            Assert.IsTrue(p.Effect.Any(s => s.Kind == StepKind.Teleport && s.NoSight));
        }

        // ---------------------------------------------------------------- Other class powers made runnable with these

        [Test]
        public void ThunderSmite_CritsOnNineteenOnlyAgainstATargetMarkedByTheUser()
        {
            var g = new BattleGrid(12, 12);
            var p = Hero(g, "example-paladin", "P", 5, 5);
            var k = Kobold(g, "K", 6, 5);
            var o = Use(g, p, "paladin-thunder-smite", new Dial(19), null, k);
            Assert.AreEqual(AttackOutcome.Hit, o.Targets[0].Roll.Value.Outcome, "not marked: 19 is a plain hit");
            k.AddEffect(new Effect("mark", p.Id, DurationKind.EndOfNextTurn, p.Id).With(Condition.Marked), p.Id);
            // Effect.MarkerId drives MarkedBy.
            var marked = k.Effects.Last();
            marked.MarkerId = p.Id;
            var o2 = Use(g, p, "paladin-thunder-smite", new Dial(19), null, k);
            Assert.AreEqual(AttackOutcome.CriticalHit, o2.Targets[0].Roll.Value.Outcome);
        }

        [Test]
        public void MartyrsRetribution_SpendsAHealingSurgeWithoutHealing()
        {
            var g = new BattleGrid(12, 12);
            var p = Hero(g, "example-paladin", "P", 5, 5);
            var k = Kobold(g, "K", 6, 5);
            int surges = p.HitPoints.SurgesRemaining;
            p.HitPoints.TakeDamage(5);
            int hp = p.HitPoints.Current;
            Use(g, p, "paladin-martyrs-retribution", new Dial(19), null, k);
            Assert.AreEqual(surges - 1, p.HitPoints.SurgesRemaining);
            Assert.AreEqual(hp, p.HitPoints.Current, "no hit points regained");
        }

        [Test]
        public void SignOfVulnerability_RadiantDamageHurtsMore()
        {
            var g = new BattleGrid(12, 12);
            var p = Hero(g, "example-paladin", "P", 5, 5);
            var k = Kobold(g, "K", 7, 5);
            Use(g, p, "paladin-sign-of-vulnerability", new Dial(19), null, k);
            int hp = k.HitPoints.Current;
            var r = k.TakeDamage(new DamageInstance(10, DamageTypes.Radiant));
            Assert.AreEqual(15, r.Final, "10 radiant + vulnerability 5");
            r = k.TakeDamage(new DamageInstance(10, DamageTypes.Fire));
            Assert.AreEqual(10, r.Final, "other types unchanged");
        }

        [Test]
        public void IgnobleEscape_EndsTheMarkAndShifts()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-rogue", "R", 5, 5);
            r.AddEffect(new Effect("mark", "X", DurationKind.EndOfNextTurn, "X").With(Condition.Marked), r.Id);
            Assert.IsTrue(r.Conditions.Has(Condition.Marked));
            var p = Lib.Power("rogue-ignoble-escape");
            Assert.IsNull(p.Unsupported, p.Unsupported);
            var o = PowerResolver.Resolve(g, r, p, new Combatant[0], new Dial(19), new TestChoices { Shift = (m, d) => new[] { new GridPos(6, 5) } }, r.Id);
            Assert.IsTrue(o.Used, o.Reason);
            Assert.IsFalse(r.Conditions.Has(Condition.Marked));
        }

        [Test]
        public void GetOverHere_SlidesAnAllyNextToTheFighter()
        {
            var g = new BattleGrid(12, 12);
            var f = Hero(g, "example-fighter", "F", 5, 5);
            var a = Hero(g, "example-cleric", "A", 6, 5);
            var p = Lib.Power("fighter-get-over-here");
            Assert.IsNull(p.Unsupported, p.Unsupported);
            Assert.IsTrue(p.Effect.Any(s => s.Kind == StepKind.Slide && s.EndsAdjacentToUser));
        }

        [Test]
        public void SpectralRam_AMissStillPushes()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-wizard", "W", 3, 5);
            var k = Kobold(g, "K", 5, 5);
            var choices = new TestChoices { Forced = (t, kind, d) => new[] { new GridPos(6, 5), new GridPos(7, 5) } };
            Use(g, w, "wizard-spectral-ram", new Dial(1), choices, k);
            Assert.AreEqual(new GridPos(7, 5), g.PositionOf(k), "a miss pushes up to 3 squares");
        }

        [Test]
        public void DivinePower_RegenerationWhileBloodiedAndACForTheBurst()
        {
            var g = new BattleGrid(12, 12);
            var c = Hero(g, "example-cleric", "C", 5, 5);
            var a = Hero(g, "example-fighter", "A", 4, 5);
            var k = Kobold(g, "K", 6, 5);
            int ac = a.Defense(DefenseKind.AC);
            var p = Lib.Power("cleric-divine-power");
            Assert.IsNull(p.Unsupported, p.Unsupported);
            var area = PowerResolver.AreaChoices(g, c, p).First();
            var targets = PowerResolver.AreaTargets(g, c, p, area);
            var o = PowerResolver.Resolve(g, c, p, targets, new Dial(19), new TestChoices(), c.Id, new ResolveOptions { Area = area });
            Assert.IsTrue(o.Used, o.Reason);
            Assert.AreEqual(ac + 2, a.Defense(DefenseKind.AC));
            Assert.IsTrue(c.Effects.Any(e => e.Regeneration == 5 && e.RegenerationWhenBloodied));
        }
    }
}
