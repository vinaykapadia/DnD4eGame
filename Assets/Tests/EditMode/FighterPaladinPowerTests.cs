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
    /// The PHB level 2-10 fighter and paladin powers that needed new engine pieces (Brief 13): rain of blows, sudden surge, into the
    /// fray, come and get it, rain of steel, battle awareness, stalwart guard, divine bodyguard, benign transposition, one stands alone,
    /// crown of glory, radiant pulse. Ref: fighter.md PHB pp. 79-84; paladin.md PHB pp. 92-98; 02_combat_and_conditions.md.
    /// </summary>
    public class FighterPaladinPowerTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        private sealed class SameRoll : IRandomProvider
        {
            private readonly int _value;
            public SameRoll(int value) => _value = value;
            public int NextInclusive(int min, int max) => Math.Max(min, Math.Min(max, _value));
        }

        /// <summary>Scripted first rolls, then every die rolls <see cref="Rest"/>.</summary>
        private sealed class Dial : IRandomProvider
        {
            private readonly Queue<int> _first;
            public int Rest;
            public Dial(int rest, params int[] first) { Rest = rest; _first = new Queue<int>(first); }
            public void Flush() => _first.Clear();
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

        private static void Hold(Combatant c, string main)
        {
            c.MainWeapon = Lib.Weapon(main);
            c.OffHandWeapon = null;
            Hands.Regrip(c);
        }

        private static PowerOutcome Use(BattleGrid g, Combatant user, string power, IRandomProvider random, IPowerChoices choices, ResolveOptions options,
            params Combatant[] targets)
        {
            var p = Lib.Power(power);
            Assert.IsNull(p.Unsupported, $"{power}: {p.Unsupported}");
            var outcome = PowerResolver.Resolve(g, user, p, targets, random, choices ?? new TestChoices(), user.Id, options);
            Assert.IsTrue(outcome.Used, outcome.Reason);
            return outcome;
        }

        private static (CombatSession s, ScriptedDecisions party, ScriptedDecisions monsters) Session(BattleGrid g, IRandomProvider random, params Combatant[] combatants)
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

        // ---------------------------------------------------------------- Rain of blows

        [Test]
        public void RainOfBlows_AThirdAttackNeedsTheRightWeaponAndDexterity15()
        {
            foreach (var (weapon, dex, attacks) in new[] { ("spear", 15, 3), ("flail", 16, 3), ("short-sword", 15, 3), ("spear", 14, 2), ("longsword", 18, 2) })
            {
                var g = new BattleGrid(12, 12);
                var f = Hero(g, "example-fighter", "F", 5, 5);
                f.AbilityScores[Ability.Dexterity] = dex;
                Hold(f, weapon);
                var k = Kobold(g, "K", 6, 5);
                var outcome = Use(g, f, "fighter-rain-of-blows", new SameRoll(1), new TestChoices(), null, k);
                Assert.AreEqual(attacks, outcome.Targets.Count, $"{weapon}, Dexterity {dex}");
            }
        }

        [Test]
        public void RainOfBlows_TheThirdAttackCanGoToADifferentCreature()
        {
            var g = new BattleGrid(12, 12);
            var f = Hero(g, "example-fighter", "F", 5, 5);
            f.AbilityScores[Ability.Dexterity] = 15;
            Hold(f, "spear");
            var a = Kobold(g, "A", 6, 5);
            var b = Kobold(g, "B", 6, 6);
            var far = Kobold(g, "Far", 9, 9);
            var choices = new TestChoices { Choose = c => c.Single(x => x.Id == "B") };
            var outcome = Use(g, f, "fighter-rain-of-blows", new SameRoll(1), choices, null, a);
            Assert.AreEqual(new[] { "A", "A", "B" }, outcome.Targets.Select(t => t.Target.Id).ToArray(), "two attacks on the target, a third on another creature in reach");
            Assert.AreNotEqual(far, outcome.Targets.Last().Target);
        }

        [Test]
        public void RainOfBlows_EveryAttackUsesTheMainWeapon()
        {
            var g = new BattleGrid(12, 12);
            var f = Hero(g, "example-fighter", "F", 5, 5);
            f.AbilityScores[Ability.Dexterity] = 15;
            Hold(f, "spear");
            f.OffHandWeapon = Lib.Weapon("dagger");
            var k = Kobold(g, "K", 6, 5);
            var log = Use(g, f, "fighter-rain-of-blows", new SameRoll(1), new TestChoices(), null, k).Log.Lines;
            Assert.IsFalse(log.Any(l => l.Contains("off-hand")), string.Join("\n", log));
        }

        // ---------------------------------------------------------------- Sudden surge, into the fray

        [Test]
        public void SuddenSurge_MovesDexterityModifierSquaresAfterTheAttack_AtLeastOne()
        {
            foreach (var (dex, squares) in new[] { (11, 1), (18, 4) })
            {
                var g = new BattleGrid(14, 14);
                var f = Hero(g, "example-fighter", "F", 3, 3);
                f.AbilityScores[Ability.Dexterity] = dex;
                var k = Kobold(g, "K", 4, 3);
                Learn(f, "fighter-sudden-surge");
                var (s, party, _) = Session(g, new Dial(15, 20, 1), f, k);
                int offered = -1;
                party.Maneuver = (m, d, before) =>
                {
                    offered = d;
                    Assert.IsFalse(before);
                    return Enumerable.Range(1, d).Select(i => new GridPos(3, 3 + i)).ToList();
                };
                s.Start();
                Assert.AreEqual(f, s.Encounter.Initiative.Order[0]);
                party.Commands.Enqueue(CombatCommand.Power("fighter-sudden-surge", k));
                s.RunTurn();
                Assert.AreEqual(squares, offered, $"Dexterity {dex}");
                Assert.AreEqual(new GridPos(3, 3 + squares), g.PositionOf(f), string.Join("\n", s.Log));
            }
        }

        [Test]
        public void IntoTheFray_TheMoveMustEndNextToAnEnemy()
        {
            var g = new BattleGrid(14, 14);
            var f = Hero(g, "example-fighter", "F", 1, 1);
            var k = Kobold(g, "K", 5, 1);
            Learn(f, "fighter-into-the-fray");
            var (s, party, _) = Session(g, new Dial(15, 20, 1), f, k);
            party.Maneuver = (m, d, before) => new[] { new GridPos(1, 2), new GridPos(1, 3), new GridPos(1, 4) };
            s.Start();
            party.Commands.Enqueue(CombatCommand.Power("fighter-into-the-fray"));
            s.RunTurn();
            Assert.AreEqual(new GridPos(1, 1), g.PositionOf(f), "a move that ends away from every enemy isn't made");
            Assert.IsTrue(s.Log.Any(l => l.Contains("next to an enemy")), string.Join("\n", s.Log));

            g = new BattleGrid(14, 14);
            f = Hero(g, "example-fighter", "F", 1, 1);
            k = Kobold(g, "K", 5, 1);
            Learn(f, "fighter-into-the-fray");
            (s, party, _) = Session(g, new Dial(15, 20, 1), f, k);
            party.Maneuver = (m, d, before) => new[] { new GridPos(2, 1), new GridPos(3, 1), new GridPos(4, 1) };
            s.Start();
            party.Commands.Enqueue(CombatCommand.Power("fighter-into-the-fray"));
            s.RunTurn();
            Assert.AreEqual(new GridPos(4, 1), g.PositionOf(f), string.Join("\n", s.Log));
        }

        // ---------------------------------------------------------------- Come and get it

        [Test]
        public void ComeAndGetIt_PullsEachEnemyThatCanEndNextToYou_AndHurtsIt()
        {
            var g = new BattleGrid(14, 14);
            var f = Hero(g, "example-fighter", "F", 5, 5);
            var near = Kobold(g, "Near", 7, 5);   // 2 away: pulled 1 square, next to the fighter
            var far = Kobold(g, "Far", 5, 8);     // 3 away: pulled 2 squares
            var adjacent = Kobold(g, "Adj", 4, 5);
            var outside = Kobold(g, "Out", 12, 12);
            var choices = new TestChoices
            {
                Forced = (t, kind, d) =>
                {
                    Assert.AreEqual(ForcedMoveKind.Pull, kind);
                    return t.Id == "Near" ? new[] { new GridPos(6, 5) } : t.Id == "Far" ? new[] { new GridPos(5, 7), new GridPos(5, 6) } : Array.Empty<GridPos>();
                },
            };
            int nearHp = near.HitPoints.Current, farHp = far.HitPoints.Current, adjHp = adjacent.HitPoints.Current;
            Assert.IsNotNull(outside);
            var area = Targeting.CloseBurst(g, f, 3);
            var targets = PowerResolver.AreaTargets(g, f, Lib.Power("fighter-come-and-get-it"), area).ToArray();
            CollectionAssert.AreEquivalent(new[] { near, far, adjacent }, targets);
            Use(g, f, "fighter-come-and-get-it", new SameRoll(20), choices, new ResolveOptions { Area = area }, targets);
            Assert.AreEqual(new GridPos(6, 5), g.PositionOf(near), "pulled 1 square, now adjacent");
            Assert.Less(near.HitPoints.Current, nearHp, "adjacent after the pull: 1[W] damage");
            Assert.Less(adjacent.HitPoints.Current, adjHp, "already adjacent: it takes the damage");
            Assert.AreEqual(new GridPos(5, 6), g.PositionOf(far), "pulled 2 squares");
            Assert.Less(far.HitPoints.Current, farHp);
        }

        [Test]
        public void ComeAndGetIt_APullThatCannotEndAdjacentIsNotMade()
        {
            var g = new BattleGrid(14, 14);
            var f = Hero(g, "example-fighter", "F", 5, 5);
            var far = Kobold(g, "Far", 8, 5);
            var choices = new TestChoices { Forced = (t, kind, d) => new[] { new GridPos(7, 5), new GridPos(6, 5) }.Take(1).ToList() };
            var area = Targeting.CloseBurst(g, f, 3);
            int hp = far.HitPoints.Current;
            Use(g, f, "fighter-come-and-get-it", new SameRoll(20), choices, new ResolveOptions { Area = area }, far);
            Assert.AreEqual(new GridPos(8, 5), g.PositionOf(far), "it would have ended 2 squares away");
            Assert.AreEqual(hp, far.HitPoints.Current, "no damage when it isn't adjacent after the pull");
        }

        // ---------------------------------------------------------------- Rain of steel

        [Test]
        public void RainOfSteel_EnemiesStartingTheirTurnsNextToYouTakeAWeaponDie_WhileYouCanMakeOpportunityAttacks()
        {
            var g = new BattleGrid(12, 12);
            var f = Hero(g, "example-fighter", "F", 5, 5);
            var k = Kobold(g, "K", 6, 5);
            var far = Kobold(g, "Far", 9, 9);
            Use(g, f, "fighter-rain-of-steel", new SameRoll(5), new TestChoices(), null);
            var effect = f.Effects.Single(e => e.Hook == EffectHook.StartsTurnAdjacentDamage);
            Assert.AreEqual(DurationKind.EndOfEncounter, effect.Duration, "a stance lasts the encounter");
            int hp = k.HitPoints.Current;
            var log = EffectHooks.StartOfTurn(g, k, new SameRoll(5));
            Assert.AreEqual(hp - 5, k.HitPoints.Current, "1[W] of the longsword (1d8, rolled 5)\n" + string.Join("\n", log));
            int farHp = far.HitPoints.Current;
            EffectHooks.StartOfTurn(g, far, new SameRoll(5));
            Assert.AreEqual(farHp, far.HitPoints.Current, "not adjacent");
            f.AddEffect(new Effect("dazed", null, DurationKind.UntilRemoved).With(Condition.Dazed), null);
            hp = k.HitPoints.Current;
            EffectHooks.StartOfTurn(g, k, new SameRoll(5));
            Assert.AreEqual(hp, k.HitPoints.Current, "a dazed fighter can't make opportunity attacks");
        }

        // ---------------------------------------------------------------- Battle awareness

        [Test]
        public void BattleAwareness_APlusTenToInitiative_OnceAfterTheRoll()
        {
            foreach (bool use in new[] { true, false })
            {
                var g = new BattleGrid(12, 12);
                var f = Hero(g, "example-fighter", "F", 1, 1);
                var k = Kobold(g, "K", 6, 6);
                Learn(f, "fighter-battle-awareness");
                // The fighter rolls a 2 and the kobold a 1 (+4): the kobold would go first.
                var (s, party, _) = Session(g, new Dial(5, 2, 1), f, k);
                party.UseFeatures = use;
                s.Start();
                Assert.AreEqual(use ? f : k, s.Encounter.Initiative.Order[0], string.Join("\n", s.Log));
                Assert.AreEqual(!use, f.Powers.IsAvailable("fighter-battle-awareness"), "a daily power is spent only when used");
                if (use) Assert.AreEqual(2 + f.InitiativeModifier + 10, s.Encounter.Initiative.InitiativeOf(f));
            }
        }

        // ---------------------------------------------------------------- Stalwart guard

        [Test]
        public void StalwartGuard_AlliesNextToTheFighterGainAShieldBonus()
        {
            var g = new BattleGrid(12, 12);
            var f = Hero(g, "example-fighter", "F", 5, 5);
            var ally = Hero(g, "example-paladin", "P", 6, 5);
            var apart = Hero(g, "example-cleric", "C", 9, 9);
            Use(g, f, "fighter-stalwart-guard", new SameRoll(5), new TestChoices(), null);
            Assert.IsNotNull(f.Shield);
            Assert.AreEqual(2, EffectHooks.AdjacentAllyDefense(g, ally, DefenseKind.AC).Bonus, "+2 with a shield");
            Assert.AreEqual(2, EffectHooks.AdjacentAllyDefense(g, ally, DefenseKind.Reflex).Bonus, "and to Reflex");
            Assert.AreEqual(0, EffectHooks.AdjacentAllyDefense(g, ally, DefenseKind.Will).Bonus);
            Assert.AreEqual(0, EffectHooks.AdjacentAllyDefense(g, apart, DefenseKind.AC).Bonus, "not adjacent");
            Assert.AreEqual(0, EffectHooks.AdjacentAllyDefense(g, f, DefenseKind.AC).Bonus, "the fighter itself is not 'an ally'");
            // It shows in the attack against the ally.
            var k = Kobold(g, "K", 6, 6);
            var basic = k.MeleeBasicAttack;
            var outcome = PowerResolver.Resolve(g, k, basic, new[] { ally }, new SameRoll(1), new TestChoices(), k.Id);
            Assert.AreEqual(ally.Defense(DefenseKind.AC) + 2, outcome.Targets[0].Defense);
        }

        [Test]
        public void StalwartGuard_WithoutAShieldItIsPlusOneToACOnly()
        {
            var g = new BattleGrid(12, 12);
            var f = Hero(g, "example-fighter", "F", 5, 5);
            f.Shield = null;
            var ally = Hero(g, "example-paladin", "P", 6, 5);
            Use(g, f, "fighter-stalwart-guard", new SameRoll(5), new TestChoices(), null);
            Assert.AreEqual(1, EffectHooks.AdjacentAllyDefense(g, ally, DefenseKind.AC).Bonus);
            Assert.AreEqual(0, EffectHooks.AdjacentAllyDefense(g, ally, DefenseKind.Reflex).Bonus);
        }

        // ---------------------------------------------------------------- Divine bodyguard

        [Test]
        public void DivineBodyguard_YouTakeHalfOfTheAllysDamage()
        {
            var g = new BattleGrid(12, 12);
            var p = Hero(g, "example-paladin", "P", 5, 5);
            var f = Hero(g, "example-fighter", "F", 8, 5);
            Use(g, p, "paladin-divine-bodyguard", new SameRoll(5), new TestChoices(), null, f);
            int pHp = p.HitPoints.Current, fHp = f.HitPoints.Current;
            f.TakeDamage(new DamageInstance(7));
            Assert.AreEqual(fHp - 4, f.HitPoints.Current, "the ally takes the rest");
            Assert.AreEqual(pHp - 3, p.HitPoints.Current, "half of 7, rounded down");
            // Damage the guard takes itself isn't shared back.
            p.TakeDamage(new DamageInstance(6));
            Assert.AreEqual(pHp - 9, p.HitPoints.Current);
            Assert.AreEqual(fHp - 4, f.HitPoints.Current);
        }

        [Test]
        public void DivineBodyguard_NothingReducesWhatTheGuardTakes_AndAFallenGuardStopsSharing()
        {
            var g = new BattleGrid(12, 12);
            var p = Hero(g, "example-paladin", "P", 5, 5);
            var f = Hero(g, "example-fighter", "F", 8, 5);
            Use(g, p, "paladin-divine-bodyguard", new SameRoll(5), new TestChoices(), null, f);
            p.AddEffect(new Effect("resistant", null, DurationKind.UntilRemoved), null);
            int pHp = p.HitPoints.Current;
            f.TakeDamage(new DamageInstance(10, DamageTypes.Fire));
            Assert.AreEqual(pHp - 5, p.HitPoints.Current);
            p.TakeDamage(new DamageInstance(p.HitPoints.Current + 3));
            Assert.AreNotEqual(LifeState.Conscious, p.HitPoints.State);
            int fHp = f.HitPoints.Current;
            f.TakeDamage(new DamageInstance(6));
            Assert.AreEqual(fHp - 6, f.HitPoints.Current, "an unconscious guard takes none");
        }

        // ---------------------------------------------------------------- Benign transposition

        [Test]
        public void BenignTransposition_SwapsWithAnAllyWithinWisdomModifierSquares_ThenAttacksAnEnemyInReach()
        {
            var g = new BattleGrid(14, 14);
            var p = Hero(g, "example-paladin", "P", 2, 2);   // Wisdom 14: 2 squares
            var f = Hero(g, "example-fighter", "F", 4, 2);
            var k = Kobold(g, "K", 5, 3);
            int hp = k.HitPoints.Current;
            var power = Lib.Power("paladin-benign-transposition");
            Assert.IsNull(PowerResolver.CheckUse(g, p, power, new[] { f }), "2 squares away is within Wisdom modifier 2");
            Use(g, p, "paladin-benign-transposition", new SameRoll(15), new TestChoices(), null, f);
            Assert.AreEqual(new GridPos(4, 2), g.PositionOf(p));
            Assert.AreEqual(new GridPos(2, 2), g.PositionOf(f));
            Assert.Less(k.HitPoints.Current, hp, "the secondary attack: 2[W] + Charisma modifier damage");
        }

        [Test]
        public void BenignTransposition_AnAllyBeyondWisdomModifierSquaresIsOutOfRange()
        {
            var g = new BattleGrid(14, 14);
            var p = Hero(g, "example-paladin", "P", 2, 2);
            var f = Hero(g, "example-fighter", "F", 5, 2);
            var enemy = Kobold(g, "K", 9, 9);
            Assert.IsNotNull(PowerResolver.CheckUse(g, p, Lib.Power("paladin-benign-transposition"), new[] { f }));
            Assert.IsNotNull(PowerResolver.CheckUse(g, p, Lib.Power("paladin-benign-transposition"), new[] { enemy }), "the primary target is an ally");
        }

        // ---------------------------------------------------------------- One stands alone

        [Test]
        public void OneStandsAlone_CannotBeUsedWithAnAllyWithin5Squares()
        {
            var g = new BattleGrid(14, 14);
            var p = Hero(g, "example-paladin", "P", 5, 5);
            var k = Kobold(g, "K", 6, 5);
            var power = Lib.Power("paladin-one-stands-alone");
            var area = Targeting.CloseBurst(g, p, 1);
            Assert.IsNull(PowerResolver.CheckUse(g, p, power, new[] { k }, area), "no ally near");
            var f = Hero(g, "example-fighter", "F", 5, 10);
            Assert.IsNotNull(PowerResolver.CheckUse(g, p, power, new[] { k }, area), "an ally exactly 5 squares away");
            g.Place(f, new GridPos(5, 11));
            Assert.IsNull(PowerResolver.CheckUse(g, p, power, new[] { k }, area), "6 squares away is fine");
        }

        [Test]
        public void OneStandsAlone_WeakensEveryEnemyItHits()
        {
            var g = new BattleGrid(14, 14);
            var p = Hero(g, "example-paladin", "P", 5, 5);
            var a = Kobold(g, "A", 6, 5);
            var b = Kobold(g, "B", 5, 4);
            var area = Targeting.CloseBurst(g, p, 1);
            Use(g, p, "paladin-one-stands-alone", new SameRoll(20), new TestChoices(), new ResolveOptions { Area = area }, a, b);
            Assert.IsTrue(a.Conditions.Has(Condition.Weakened));
            Assert.IsTrue(b.Conditions.Has(Condition.Weakened));
            Assert.AreEqual(DurationKind.SaveEnds, a.Effects.First(e => e.Conditions.Contains(Condition.Weakened)).Duration);
        }

        // ---------------------------------------------------------------- Crown of glory, radiant pulse

        [Test]
        public void CrownOfGlory_SlowsEnemiesThatStartTheirTurnsNextToThePaladin()
        {
            var g = new BattleGrid(14, 14);
            var p = Hero(g, "example-paladin", "P", 5, 5);
            var near = Kobold(g, "Near", 6, 5);
            var far = Kobold(g, "Far", 9, 5);
            var area = Targeting.CloseBurst(g, p, 1);
            var o = Use(g, p, "paladin-crown-of-glory", new SameRoll(20), new TestChoices(), new ResolveOptions { Area = area }, near);
            Assert.IsNotNull(o.Zone, "the aura is in play");
            Assert.AreEqual(ZoneLasts.Sustained, o.Zone.Def.Lasts);
            Zones.TurnStarts(g, far, new SameRoll(10));
            Assert.IsFalse(far.Conditions.Has(Condition.Slowed), "not adjacent");
            Zones.TurnStarts(g, near, new SameRoll(10));
            Assert.IsTrue(near.Conditions.Has(Condition.Slowed), "adjacent at the start of its turn");
            // The aura moves with the paladin.
            g.Remove(p); g.Place(p, new GridPos(9, 6));
            Zones.TurnStarts(g, far, new SameRoll(10));
            Assert.IsTrue(far.Conditions.Has(Condition.Slowed), "now next to the paladin");
        }

        [Test]
        public void CrownOfGlory_EndsWhenThePaladinFalls()
        {
            var g = new BattleGrid(14, 14);
            var p = Hero(g, "example-paladin", "P", 5, 5);
            var near = Kobold(g, "Near", 6, 5);
            var o = Use(g, p, "paladin-crown-of-glory", new SameRoll(20), new TestChoices(), new ResolveOptions { Area = Targeting.CloseBurst(g, p, 1) }, near);
            p.TakeDamage(new DamageInstance(500));
            Zones.TurnStarts(g, near, new SameRoll(10));
            Assert.IsFalse(near.Conditions.Has(Condition.Slowed));
            Assert.IsFalse(g.Zones.Contains(o.Zone));
        }

        [Test]
        public void RadiantPulse_HurtsAndPushesTheEnemiesNextToThePrimaryTarget_AndASustainRepeatsIt()
        {
            var g = new BattleGrid(16, 16);
            var p = Hero(g, "example-paladin", "P", 2, 5);
            var prime = Kobold(g, "Prime", 8, 5);
            var side = Kobold(g, "Side", 9, 5);
            var power = Lib.Power("paladin-radiant-pulse");
            Assert.IsNull(power.Unsupported);
            Func<Combatant, ForcedMoveKind, int, IReadOnlyList<GridPos>> east = (t, k, d) =>
                Enumerable.Range(1, d).Select(i => new GridPos(g.PositionOf(t).X + i, g.PositionOf(t).Y)).ToList();
            var o = PowerResolver.Resolve(g, p, power, new[] { prime }, new SameRoll(20), new TestChoices { Forced = east }, "someone-else");
            Assert.IsTrue(o.Used, o.Reason);
            Assert.IsNotNull(o.Zone, string.Join("\n", o.Log));
            Assert.IsTrue(o.Targets.Any(t => t.Target == side), string.Join("\n", o.Log));
            Assert.AreEqual(new GridPos(12, 5), g.PositionOf(side), "pushed 3 squares: " + string.Join(" | ", o.Log));
            Assert.AreEqual(prime, o.Zone.Anchor);
            // Sustained: the secondary attack again, against whoever is next to the primary target now.
            g.Remove(side); g.Place(side, new GridPos(9, 5));
            var dial = new Dial(20, 20, 1, 1);
            var (s, party, _) = Session(g, dial, p, prime, side);
            party.Forced = east;
            s.Start();
            dial.Flush();
            var first = s.Encounter.Initiative.Order[0];
            Assert.AreEqual(p, first, "the paladin acts first with these dice");
            Assert.IsFalse(o.Zone.CreatedThisTurn, "made off the paladin's own turn, so it can be sustained at once");
            int hp = side.HitPoints.Current;
            party.Commands.Enqueue(CombatCommand.Sustain(o.Zone));
            s.RunTurn();
            Assert.Less(side.HitPoints.Current, hp, string.Join("\n", s.Log));
            Assert.AreEqual(new GridPos(12, 5), g.PositionOf(side), "pushed again");
        }
    }
}
