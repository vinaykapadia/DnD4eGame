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
    /// Effects that wait for an event (Brief 08 step 3, G5, G6). Ref: rogue.md "Riposte Strike", "Trick Strike"; warlock.md
    /// "Hellish Rebuke", "Dire Radiance", "Armor of Agathys"; paladin.md "On Pain of Death"; cleric.md "Avenging Flame";
    /// warlord.md "Viper's Strike", "Pin the Foe"; ranger.md "Hit and Run".
    /// </summary>
    public class EventRiderTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        /// <summary>The given values first, then <c>rest</c> for every roll (clamped to the die).</summary>
        private sealed class Rolls : IRandomProvider
        {
            private readonly Queue<int> _first;
            private readonly int _rest;
            public Rolls(int rest, params int[] first)
            {
                _rest = rest;
                _first = new Queue<int>(first);
            }
            public int NextInclusive(int min, int max) => Math.Max(min, Math.Min(max, _first.Count > 0 ? _first.Dequeue() : _rest));
        }

        /// <summary>Every d20 rolls 19 (a hit, not a critical); every other die rolls <c>value</c>.</summary>
        private sealed class HitWith : IRandomProvider
        {
            private readonly int _value;
            public HitWith(int value) => _value = value;
            public int NextInclusive(int min, int max) => max == 20 ? 19 : Math.Max(min, Math.Min(max, _value));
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
            k.HasActed = true;
            return k;
        }

        private static PowerOutcome Use(BattleGrid g, Combatant user, string power, Combatant target, int dice = 3, string turn = null)
        {
            var outcome = PowerResolver.Resolve(g, user, Lib.Power(power), target == null ? null : new[] { target }, new HitWith(dice),
                new TestChoices(), turn ?? user.Id);
            Assert.IsTrue(outcome.Used, outcome.Reason);
            return outcome;
        }

        private static GridRect At(int x, int y) => new GridRect(x, y, 1, 1);

        private static void Learn(Combatant c, string power)
        {
            var p = Lib.Power(power);
            c.PowerDefinitions.Add(p);
            c.Powers.Register(p.Id, p.Usage);
        }

        [Test]
        public void HellishRebuke_TheFirstDamageToTheWarlockBurnsTheTarget()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlock", "W", 1, 1);
            var k = Kobold(g, "K", 5, 1);
            Use(g, w, "warlock-hellish-rebuke", k);
            int hp = k.HitPoints.Current;
            Assert.IsEmpty(EffectHooks.CheckDamaged(new[] { w, k }, new HitWith(3)), "no damage taken yet");
            w.TakeDamage(new DamageInstance(4, DamageTypes.None));
            EffectHooks.CheckDamaged(new[] { w, k }, new HitWith(3));
            Assert.AreEqual(hp - (3 + w.AbilityModifier(Ability.Constitution)), k.HitPoints.Current);
            w.TakeDamage(new DamageInstance(4, DamageTypes.None));
            Assert.IsEmpty(EffectHooks.CheckDamaged(new[] { w, k }, new HitWith(3)), "only the first time");
        }

        [Test]
        public void DireRadiance_MovingNearerOnItsTurnHurts()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlock", "W", 1, 1);
            var k = Kobold(g, "K", 6, 1);
            Use(g, w, "warlock-dire-radiance", k);
            int hp = k.HitPoints.Current;
            Assert.IsEmpty(EffectHooks.Moved(g, k, At(5, 1), ownTurn: true, new HitWith(3)), "moved away: from 5 to 6");
            Assert.IsEmpty(EffectHooks.Moved(g, k, At(8, 1), ownTurn: false, new HitWith(3)), "not on its turn");
            Assert.IsNotEmpty(EffectHooks.Moved(g, k, At(8, 1), ownTurn: true, new HitWith(3)));
            int mod = Math.Max(w.AbilityModifier(Ability.Charisma), w.AbilityModifier(Ability.Constitution));
            Assert.AreEqual(hp - (3 + mod), k.HitPoints.Current);
            Assert.IsEmpty(EffectHooks.Moved(g, k, At(8, 1), ownTurn: true, new HitWith(3)), "the first time only");
        }

        [Test]
        public void OnPainOfDeath_DamageAtTheEndOfATurnInWhichTheTargetAttacked()
        {
            var g = new BattleGrid(12, 12);
            var p = Hero(g, "example-paladin", "P", 1, 1);
            var k = Kobold(g, "K", 3, 1);
            Use(g, p, "paladin-on-pain-of-death", k);
            int hp = k.HitPoints.Current;
            Assert.IsEmpty(EffectHooks.EndOfTurn(k, new HitWith(5)), "it didn't attack");
            k.AttackedThisTurn = true;
            EffectHooks.EndOfTurn(k, new HitWith(5));
            Assert.AreEqual(hp - 5, k.HitPoints.Current, "1d8");
        }

        [Test]
        public void AvengingFlame_NoSaveAfterATurnInWhichTheTargetAttacked()
        {
            var g = new BattleGrid(12, 12);
            var c = Hero(g, "example-cleric", "C", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            Use(g, c, "cleric-avenging-flame", k);
            var ongoing = k.Effects.Single(e => e.Duration == DurationKind.SaveEnds);
            Assert.IsTrue(ongoing.NoSaveIfAttacked);
            k.AttackedThisTurn = true;
            TurnBoundaries.EndOfTurn(k, new[] { c, k }, new Rolls(19));
            Assert.Contains(ongoing, k.Effects.ToList(), "no saving throw this turn");
            k.AttackedThisTurn = false;
            TurnBoundaries.EndOfTurn(k, new[] { c, k }, new Rolls(19));
            Assert.IsFalse(k.Effects.Contains(ongoing), "saved");
        }

        [Test]
        public void ArmorOfAgathys_EnemiesStartingTheirTurnAdjacentTakeCold()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlock", "W", 1, 1);
            var near = Kobold(g, "Near", 2, 1);
            var far = Kobold(g, "Far", 6, 6);
            var o = PowerResolver.Resolve(g, w, Lib.Power("warlock-armor-of-agathys"), null, new HitWith(3), new TestChoices(), w.Id);
            Assert.IsTrue(o.Used, o.Reason);
            Assert.AreEqual(10 + w.AbilityModifier(Ability.Intelligence), w.HitPoints.Temporary);
            int hp = near.HitPoints.Current;
            EffectHooks.StartOfTurn(g, near, new HitWith(3));
            Assert.AreEqual(hp - (3 + w.AbilityModifier(Ability.Constitution)), near.HitPoints.Current);
            Assert.IsEmpty(EffectHooks.StartOfTurn(g, far, new HitWith(3)));
            Assert.IsEmpty(EffectHooks.StartOfTurn(g, w, new HitWith(3)), "not the warlock itself");
        }

        [Test]
        public void PinTheFoe_NoShiftWhileTwoOfTheWarlordsSideAreAdjacent()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlord", "W", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            Use(g, w, "warlord-pin-the-foe", k);
            Assert.IsTrue(Movement.Validate(g, k, new[] { new GridPos(3, 1) }, MoveMode.Shift).Legal, "only the warlord adjacent");
            var f = Hero(g, "example-fighter", "F", 3, 2);
            Assert.IsFalse(Movement.Validate(g, k, new[] { new GridPos(3, 0) }, MoveMode.Shift).Legal);
            Assert.IsTrue(Movement.Validate(g, k, new[] { new GridPos(3, 0) }, MoveMode.Walk).Legal, "it can still move");
            g.Place(f, new GridPos(8, 8));
            Assert.IsTrue(Movement.Validate(g, k, new[] { new GridPos(3, 0) }, MoveMode.Shift).Legal);
        }

        [Test]
        public void HitAndRun_TheFirstOpportunityAttackFromTheTargetDoesntHappen()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            var other = Kobold(g, "Other", 1, 2);
            Use(g, r, "ranger-hit-and-run", k);
            Assert.IsFalse(EffectHooks.IgnoresOpportunityAttack(r, other));
            Assert.IsTrue(EffectHooks.IgnoresOpportunityAttack(r, k));
            Assert.IsFalse(EffectHooks.IgnoresOpportunityAttack(r, k), "the first square only");
        }

        [Test]
        public void TrickStrike_EachHitOnTheTargetSlidesIt()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-rogue", "R", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            var other = Kobold(g, "Other", 1, 2);
            Use(g, r, "rogue-trick-strike", k);
            Assert.AreEqual(1, EffectHooks.SlideOnHit(r, k));
            Assert.AreEqual(0, EffectHooks.SlideOnHit(r, other));
        }

        // ---- Other riders (Brief 08 step 3c) ----

        [Test]
        public void Eyebite_TheTargetCantSeeTheWarlock()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlock", "W", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            Assert.IsTrue(Movement.Validate(g, w, new[] { new GridPos(0, 1) }, MoveMode.Walk).Provoked.Count == 1, "before: leaving provokes");
            Use(g, w, "warlock-eyebite", k);
            Assert.IsFalse(k.CanSeeCreature(w));
            Assert.IsTrue(w.CanSeeCreature(k));
            Assert.AreEqual(ConcealmentLevel.Total, Targeting.Concealment(g, k, w, AttackKind.Melee), "total concealment");
            Assert.AreEqual(ConcealmentLevel.None, Targeting.Concealment(g, k, w, AttackKind.Close), "not against close attacks");
            Assert.IsTrue(AttackContext.HasCombatAdvantage(g, w, k, AttackKind.Ranged));
            Assert.IsEmpty(Movement.Validate(g, w, new[] { new GridPos(0, 1) }, MoveMode.Walk).Provoked, "no opportunity attack from K");
            TurnBoundaries.StartOfTurn(w, new[] { w, k });
            Assert.IsTrue(k.CanSeeCreature(w), "until the start of the warlock's next turn");
        }

        [Test]
        public void CascadeOfLight_TheClericsAttacksDealFiveMore()
        {
            var g = new BattleGrid(12, 12);
            var c = Hero(g, "example-cleric", "C", 1, 1);
            var f = Hero(g, "example-fighter", "F", 3, 2);
            var k = Kobold(g, "K", 3, 1);
            Use(g, c, "cleric-cascade-of-light", k);
            Assert.AreEqual(5, k.AttackVulnerabilityTo(c.Id));
            Assert.AreEqual(0, k.AttackVulnerabilityTo(f.Id));
            k.HitPoints.Heal(100);
            int hp = k.HitPoints.Current;
            var o = Use(g, c, "cleric-lance-of-faith", k, dice: 4);
            int lance = 4 + c.AbilityModifier(Ability.Wisdom);
            Assert.AreEqual(hp - lance - 5, k.HitPoints.Current, o.ToString());
            hp = k.HitPoints.Current;
            Use(g, f, "melee-basic-attack", k, dice: 4);
            var plain = Kobold(g, "Plain", 4, 2);
            int plainHp = plain.HitPoints.Current;
            Use(g, f, "melee-basic-attack", plain, dice: 4);
            Assert.AreEqual(plainHp - plain.HitPoints.Current, hp - k.HitPoints.Current, "only the cleric's attacks");
        }

        [Test]
        public void BeaconOfHope_HealsTheBurst_AndBoostsLaterHealing()
        {
            var g = new BattleGrid(12, 12);
            var c = Hero(g, "example-cleric", "C", 4, 4);
            var f = Hero(g, "example-fighter", "F", 5, 4);
            var far = Hero(g, "example-rogue", "R", 10, 10);
            var k = Kobold(g, "K", 3, 4);
            foreach (var h in new[] { c, f, far }) h.TakeDamage(new DamageInstance(12, DamageTypes.None, DamageSource.Other));
            int cBefore = c.HitPoints.Current, fBefore = f.HitPoints.Current, rBefore = far.HitPoints.Current;
            var power = Lib.Power("cleric-beacon-of-hope");
            var area = PowerResolver.AreaChoices(g, c, power).First();
            var o = PowerResolver.Resolve(g, c, power, PowerResolver.AreaTargets(g, c, power, area), new HitWith(3), new TestChoices(), c.Id,
                new ResolveOptions { Area = area });
            Assert.IsTrue(o.Used, o.Reason);
            int regain = 5; // no Healer's Lore: no healing surge is spent (cleric.md PHB p. 61, 08/2012 errata)
            Assert.AreEqual(cBefore + regain, c.HitPoints.Current, o.ToString());
            Assert.AreEqual(fBefore + regain, f.HitPoints.Current);
            Assert.AreEqual(rBefore, far.HitPoints.Current, "outside the burst");
            Assert.IsTrue(k.Conditions.IsWeakened);
            Assert.AreEqual(5, c.HealingPowerBonus);
            Assert.AreEqual(1, c.Effects.Count(e => e.HealingPowerBonus > 0));
            // Weakened until the end of the kobold's next turn, not the cleric's.
            TurnBoundaries.EndOfTurn(c, new[] { c, f, k }, new Rolls(10));
            Assert.IsTrue(k.Conditions.IsWeakened);
            TurnBoundaries.EndOfTurn(k, new[] { c, f, k }, new Rolls(10));
            Assert.IsFalse(k.Conditions.IsWeakened);
        }

        [Test]
        public void FleePath_EveryStepFartherAway_AvoidingDifficultTerrain()
        {
            var g = new BattleGrid(12, 12);
            var c = Hero(g, "example-cleric", "C", 1, 5);
            var k = Kobold(g, "K", 2, 5);
            g[new GridPos(3, 5)] = new TerrainCell { Difficult = true };
            var path = Movement.FleePath(g, k, g.SpaceOf(c), 2);
            Assert.AreEqual(k.Speed + 2, path.Count);
            var me = g.SpaceOf(c);
            int last = GridGeometry.PlainDistance(me, g.SpaceOf(k));
            foreach (var p in path)
            {
                int d = GridGeometry.PlainDistance(me, BattleGrid.SpaceAt(k, p));
                Assert.Greater(d, last);
                last = d;
                Assert.IsFalse(g[p].Difficult);
            }
        }

        [Test]
        public void CauseFear_TheTargetFlees_AndProvokes()
        {
            var g = new BattleGrid(12, 12);
            var c = Hero(g, "example-cleric", "C", 1, 5);
            var k = Kobold(g, "K", 2, 5);
            var f = Hero(g, "example-fighter", "F", 2, 6);
            Learn(c, "cleric-cause-fear");
            var (s, party, monsters) = Session(g, new Rolls(15, 20, 1, 1), c, f, k);
            s.Start();
            Assert.AreEqual(c, s.Encounter.Initiative.Order[0]);
            party.Commands.Enqueue(CombatCommand.Power("cleric-cause-fear", k));
            s.RunTurn();
            var log = string.Join("\n", s.Log);
            StringAssert.Contains("K flees", log);
            StringAssert.Contains("F makes an opportunity attack against K", log);
            StringAssert.Contains("K's move stops", log, "the fighter's hit stops the flight (Combat Superiority)");
            Assert.IsTrue(f.OpportunityActionUsedThisTurn, "the fighter gets its opportunity attack\n" + log);
        }

        [Test]
        public void CurseOfTheDarkDream_SlideAsAMinorAction_FromTheNextTurn()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlock", "W", 1, 1);
            var k = Kobold(g, "K", 4, 4);
            Learn(w, "warlock-curse-of-the-dark-dream");
            var (s, party, monsters) = Session(g, new Rolls(5, 20, 1), w, k);
            s.Start();
            party.Commands.Enqueue(CombatCommand.Power("warlock-curse-of-the-dark-dream", k));
            party.Commands.Enqueue(CombatCommand.Dream(k));
            party.Forced = (t, kind, d) => new[] { g.PositionOf(t).Offset(1, 0) };
            s.RunTurn();
            Assert.IsNotNull(EffectHooks.DreamSlide(w, k));
            Assert.IsTrue(party.Refusals.Any(r => r.Contains("already used")), string.Join("\n", party.Refusals));
            s.RunTurn(); // the kobold
            var before = g.PositionOf(k);
            party.Forced = (t, kind, d) => new[] { before.Offset(1, 0) };
            party.Commands.Enqueue(CombatCommand.Dream(k));
            party.Commands.Enqueue(CombatCommand.Dream(k));
            s.RunTurn();
            Assert.AreEqual(before.Offset(1, 0), g.PositionOf(k), string.Join("\n", s.Log));
            Assert.IsTrue(party.Refusals.Count(r => r.Contains("already used")) >= 2, "once per round");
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

        [Test]
        public void RiposteStrike_TheRogueStrikesFirstWhenTheTargetAttacksIt()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-rogue", "R", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            Use(g, r, "rogue-riposte-strike", k, turn: r.Id);
            Assert.IsTrue(k.Effects.Any(e => e.Hook == EffectHook.Riposte));
            // Initiative: the rogue rolls 1, the kobold 20; then every roll is 10.
            var (s, party, monsters) = Session(g, new Rolls(10, 1, 20), r, k);
            s.Start();
            Assert.AreEqual(k, s.Encounter.Initiative.Order[0]);
            monsters.Commands.Enqueue(CombatCommand.Power(k.MeleeBasicAttack.Id, r));
            s.RunTurn();
            var log = string.Join("\n", s.Log);
            Assert.IsTrue(party.Offers.Any(o => o.Power.Name.Contains("riposte")), log);
            Assert.Less(log.IndexOf("R ripostes", StringComparison.Ordinal), log.IndexOf("K attacks R", StringComparison.Ordinal), log);
            Assert.IsFalse(r.ImmediateActionAvailable);
            Assert.IsFalse(k.Effects.Any(e => e.Hook == EffectHook.Riposte), "one riposte");
        }

        [Test]
        public void VipersStrike_AShiftProvokesAnOpportunityAttackFromAnAlly()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlord", "W", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            var f = Hero(g, "example-fighter", "F", 3, 1);
            Use(g, w, "warlord-vipers-strike", k);
            var (s, party, monsters) = Session(g, new Rolls(10, 1, 1, 20), w, f, k);
            s.Start();
            Assert.AreEqual(k, s.Encounter.Initiative.Order[0]);
            monsters.Commands.Enqueue(CombatCommand.Move(new[] { new GridPos(2, 2) }, MoveMode.Shift));
            s.RunTurn();
            var log = string.Join("\n", s.Log);
            StringAssert.Contains("provokes an opportunity attack from F", log);
            Assert.IsTrue(f.OpportunityActionUsedThisTurn, log);
        }
    }
}
