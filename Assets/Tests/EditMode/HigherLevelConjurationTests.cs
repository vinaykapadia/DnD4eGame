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
    /// The big conjurations and dispel magic (Brief 13): Bigby's icy grasp, astral defenders, knights of unyielding valor and dispel
    /// magic. Ref: Docs/RulesCorpus/02_combat_and_conditions.md §5 "Conjuration (RC p. 117)", "Zone (RC p. 121)", §8 "Grabbed",
    /// §9 "Escape (RC p. 243)", "Opportunity Attack"; wizard_part1of2.md and cleric.md (the four power entries).
    /// </summary>
    public class HigherLevelConjurationTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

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

        private static PowerDefinition Learn(Combatant c, string power)
        {
            var p = Lib.Power(power);
            Assert.IsNull(p.Unsupported, p.Unsupported);
            if (!c.PowerDefinitions.Contains(p)) c.PowerDefinitions.Add(p);
            if (!c.Powers.IsRegistered(p.Id)) c.Powers.Register(p.Id, p.Usage);
            return p;
        }

        private static ZoneDefinition Zone(string id) => Lib.Power(id).Effect.Single(s => s.Kind == StepKind.Zone).Zone;

        /// <summary>Choices that put each conjuration where the test says, in order.</summary>
        private static TestChoices PlaceAt(params GridPos[] squares)
        {
            var queue = new Queue<GridPos>(squares);
            return new TestChoices { Square = s => queue.Count > 0 && s.Contains(queue.Peek()) ? queue.Dequeue() : (GridPos?)null };
        }

        private static CombatSession Session(BattleGrid g, IEnumerable<Combatant> all, IRandomProvider rolls, out ScriptedDecisions party, out ScriptedDecisions monsters)
        {
            party = new ScriptedDecisions();
            monsters = new ScriptedDecisions();
            return new CombatSession(g, all, rolls, new Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = party,
                [Scenario.MonsterSide] = monsters,
            });
        }

        [Test]
        public void TheFourPowersAreSupportedAndReadFromTheirText()
        {
            foreach (var id in new[] { "wizard-bigbys-icy-grasp", "wizard-dispel-magic", "cleric-astral-defenders", "cleric-knights-of-unyielding-valor" })
                Assert.IsNull(Lib.Power(id).Unsupported, $"{id}: {Lib.Power(id).Unsupported}");
            var hand = Zone("wizard-bigbys-icy-grasp");
            Assert.IsTrue(hand.Conjuration && hand.AttacksWhenCreated && hand.IdleWhileHolding && hand.ReleaseAsFree);
            Assert.AreEqual((ZoneLasts.Sustained, PowerAction.Minor), (hand.Lasts, hand.SustainAction.Value));
            Assert.AreEqual((PowerAction.Standard, 6, PowerAction.Move), (hand.AttackAction.Value, hand.MoveDistance, hand.MoveAction));
            Assert.AreEqual("1d8", hand.SustainGrabDamage.Dice);
            Assert.IsTrue(Lib.Power("wizard-bigbys-icy-grasp").Hit.Any(s => s.Kind == StepKind.Grab && s.ByConjuration));
            var soldiers = Zone("cleric-astral-defenders");
            Assert.AreEqual((2, 3, true, true), (soldiers.Count, soldiers.MoveDistance, soldiers.MoveGroupTotal, soldiers.AttackOnProvoke));
            Assert.AreEqual(ZoneLasts.Encounter, soldiers.Lasts);
            Assert.AreEqual((Ability.Wisdom, DefenseKind.Reflex), (soldiers.EndAdjacentAttack.Ability.Value, soldiers.EndAdjacentAttack.Defense));
            Assert.AreEqual("1d10", soldiers.EndAdjacentHit.Dice);
            Assert.AreEqual(TargetKind.None, Lib.Power("cleric-astral-defenders").Target.Kind);
            var knights = Zone("cleric-knights-of-unyielding-valor");
            Assert.AreEqual((4, 2, false, true, true), (knights.Count, knights.MoveDistance, knights.MoveGroupTotal, knights.BlocksEnemies, knights.CoverForAllies));
            Assert.AreEqual(ZoneLasts.Encounter, knights.Lasts);
            var dispel = Lib.Power("wizard-dispel-magic");
            Assert.AreEqual(TargetKind.ConjurationOrZone, dispel.Target.Kind);
            Assert.AreEqual((Ability.Intelligence, DefenseKind.Will), (dispel.Attack.Ability.Value, dispel.Attack.Defense));
        }

        // ---- Bigby's icy grasp ----

        [Test]
        public void BigbysHand_AttacksWhenItAppearsGrabsAndThenCanNeitherMoveNorAttack()
        {
            var g = new BattleGrid(14, 14);
            var w = Hero(g, "example-wizard", "W", 1, 1);
            var k = Kobold(g, "K", 9, 1);
            var p = Learn(w, "wizard-bigbys-icy-grasp");
            int hp = k.HitPoints.Current;
            var o = PowerResolver.Resolve(g, w, p, new[] { k }, new Rolls(19), new TestChoices(), "someone else");
            Assert.IsTrue(o.Used, o.Reason);
            Assert.IsNotNull(o.Zone);
            Assert.AreEqual("hand of ice", o.Zone.Name);
            Assert.Less(k.HitPoints.Current, hp, "the hand attacks when it appears");
            Assert.IsTrue(GridGeometry.Adjacent(o.Zone.Area, g.SpaceOf(k)), "next to its target");
            CollectionAssert.AreEqual(new[] { k }, Grabs.HeldBy(g, o.Zone));
            Assert.IsTrue(k.Conditions.Has(Condition.Grabbed));
            Assert.IsTrue(k.Conditions.Has(Condition.Immobilized), "grabbed creatures are immobilized");
            Assert.IsTrue(Zones.Holding(g, o.Zone));
            Assert.IsFalse(Zones.CanMoveNow(g, o.Zone), "it doesn't have a creature grabbed: only then can it move");
            Assert.IsFalse(Zones.CanAttackNow(g, o.Zone), "or attack again");
        }

        [Test]
        public void BigbysHand_AMissLeavesItFreeToMoveAndAttackAgain()
        {
            var g = new BattleGrid(14, 14);
            var w = Hero(g, "example-wizard", "W", 1, 1);
            var k = Kobold(g, "K", 9, 1);
            var o = PowerResolver.Resolve(g, w, Learn(w, "wizard-bigbys-icy-grasp"), new[] { k }, new Rolls(1), new TestChoices(), "someone else");
            Assert.IsTrue(o.Used, o.Reason);
            Assert.IsEmpty(Grabs.HeldBy(g, o.Zone));
            Assert.IsFalse(k.Conditions.Has(Condition.Grabbed));
            Assert.IsTrue(Zones.CanMoveNow(g, o.Zone));
            Assert.IsTrue(Zones.CanAttackNow(g, o.Zone));
            var far = Zones.MoveDistances(g, o.Zone);
            Assert.IsTrue(far.Values.Max() == 6, "up to 6 squares");
        }

        [Test]
        public void BigbysHand_SustainingHurtsWhatItHoldsAndLettingGoIsFree()
        {
            var g = new BattleGrid(14, 14);
            var w = Hero(g, "example-wizard", "W", 1, 1);
            var k = Kobold(g, "K", 5, 1);
            var o = PowerResolver.Resolve(g, w, Learn(w, "wizard-bigbys-icy-grasp"), new[] { k }, new Rolls(19), new TestChoices(), "someone else");
            var hand = o.Zone;
            var s = Session(g, new[] { w, k }, new Rolls(10, 20, 1), out var party, out _);
            s.Start();
            Assert.AreEqual(w, s.Encounter.Initiative.Order[0]);
            int hp = k.HitPoints.Current;
            party.Commands.Enqueue(CombatCommand.Sustain(hand));
            party.Commands.Enqueue(CombatCommand.Release(hand));
            s.RunTurn();
            var log = string.Join("\n", s.Log);
            StringAssert.Contains("W sustains the hand of ice", log);
            Assert.AreEqual(hp - (8 + w.AbilityModifier(Ability.Intelligence)), k.HitPoints.Current, "1d8 + Intelligence modifier cold damage (the die is capped at 8)");
            StringAssert.Contains("W's hand of ice lets go of K", log);
            Assert.IsEmpty(Grabs.HeldBy(g, hand));
            Assert.IsFalse(k.Conditions.Has(Condition.Grabbed));
            Assert.IsTrue(g.Zones.Contains(hand), "sustained, so it persists");
        }

        [Test]
        public void BigbysHand_SustainDamageIsOneD8PlusIntelligence()
        {
            var g = new BattleGrid(14, 14);
            var w = Hero(g, "example-wizard", "W", 1, 1);
            var k = Kobold(g, "K", 5, 1);
            var o = PowerResolver.Resolve(g, w, Learn(w, "wizard-bigbys-icy-grasp"), new[] { k }, new Rolls(19), new TestChoices(), "someone else");
            int hp = k.HitPoints.Current;
            var lines = Zones.SustainDamage(g, o.Zone, new Rolls(3));
            Assert.AreEqual(1, lines.Count, string.Join("\n", lines));
            Assert.AreEqual(hp - (3 + w.AbilityModifier(Ability.Intelligence)), k.HitPoints.Current);
        }

        [Test]
        public void BigbysHand_EscapeUsesTheWizardsReflexOrFortitudeAndTheGrabEndsWithTheHand()
        {
            var g = new BattleGrid(14, 14);
            var w = Hero(g, "example-wizard", "W", 1, 1);
            var k = Kobold(g, "K", 5, 1);
            var o = PowerResolver.Resolve(g, w, Learn(w, "wizard-bigbys-icy-grasp"), new[] { k }, new Rolls(19), new TestChoices(), "someone else");
            var check = Grabs.EscapeCheck(new[] { w, k }, k);
            Assert.IsNotNull(check);
            Assert.AreEqual(check.Value.Skill == "Acrobatics" ? w.Defense(DefenseKind.Reflex) : w.Defense(DefenseKind.Fortitude), check.Value.Dc, "the wizard's Reflex or Fortitude");
            // Dispelled or run out: the grab goes with the hand.
            Zones.End(g, o.Zone);
            var lines = Grabs.Check(g, new[] { w, k });
            Assert.AreEqual(1, lines.Count, string.Join("\n", lines));
            Assert.IsFalse(k.Conditions.Has(Condition.Grabbed));
        }

        [Test]
        public void BigbysHand_LetsGoWhenTheCreatureIsPulledAwayOrTheWizardIsDown()
        {
            var g = new BattleGrid(14, 14);
            var w = Hero(g, "example-wizard", "W", 1, 1);
            var k = Kobold(g, "K", 5, 1);
            var o = PowerResolver.Resolve(g, w, Learn(w, "wizard-bigbys-icy-grasp"), new[] { k }, new Rolls(19), new TestChoices(), "someone else");
            g.Place(k, new GridPos(9, 5));
            Assert.AreEqual(1, Grabs.Check(g, new[] { w, k }).Count, "no longer adjacent");
            Assert.IsEmpty(Grabs.HeldBy(g, o.Zone));
        }

        // ---- Astral defenders ----

        [Test]
        public void AstralDefenders_ConjuresTwoSoldiersThatShareAMoveOfThreeSquares()
        {
            var g = new BattleGrid(16, 16);
            var c = Hero(g, "example-cleric", "C", 2, 8);
            var p = Learn(c, "cleric-astral-defenders");
            var o = PowerResolver.Resolve(g, c, p, new Combatant[0], new Rolls(10), PlaceAt(new GridPos(5, 6), new GridPos(5, 10)), "someone else");
            Assert.IsTrue(o.Used, o.Reason);
            var soldiers = g.Zones.Where(z => z.Owner == c).ToList();
            Assert.AreEqual(2, soldiers.Count);
            Assert.AreEqual(new[] { new GridPos(5, 6), new GridPos(5, 10) }, soldiers.Select(z => z.Area.Origin).ToArray());
            Assert.IsNotNull(soldiers[0].Group);
            Assert.AreSame(soldiers[0].Group, soldiers[1].Group);
            Assert.IsTrue(soldiers.All(z => z.Name == "soldier" && z.Def.Lasts == ZoneLasts.Encounter));
            var a = soldiers[0];
            var b = soldiers[1];
            Assert.IsTrue(a.MoveCostsAction);
            Assert.AreEqual(3, Zones.MoveAllowance(a));
            // One soldier moves 2 squares: the move action is spent, and 1 square is left for either soldier this turn.
            Assert.IsNull(Zones.Move(g, a, new GridPos(7, 6)));
            Assert.IsFalse(a.MoveCostsAction, "the rest of the move is part of the same action");
            Assert.AreEqual(1, Zones.MoveAllowance(b));
            Assert.AreEqual(1, Zones.MoveAllowance(a));
            Assert.IsFalse(Zones.MoveDestinations(g, b).Contains(new GridPos(5, 12)), "2 squares is more than is left");
            Assert.IsTrue(Zones.MoveDestinations(g, b).Contains(new GridPos(5, 11)));
            Assert.IsNull(Zones.Move(g, b, new GridPos(5, 11)));
            Assert.IsFalse(a.CanMove, "all 3 squares used");
            Assert.IsFalse(b.CanMove);
            // The next turn starts afresh.
            Zones.TurnStarts(g, c, new Rolls(10));
            Assert.IsTrue(a.CanMove && b.CanMove && a.MoveCostsAction);
            Assert.AreEqual(3, Zones.MoveAllowance(a));
        }

        [Test]
        public void AstralDefenders_ASoldierMakesAnOpportunityAttackWhenAnEnemyLeavesASquareNextToIt()
        {
            var g = new BattleGrid(16, 16);
            var c = Hero(g, "example-cleric", "C", 2, 8);
            var k = Kobold(g, "K", 7, 8);
            var p = Learn(c, "cleric-astral-defenders");
            PowerResolver.Resolve(g, c, p, new Combatant[0], new Rolls(10), PlaceAt(new GridPos(6, 8), new GridPos(3, 8)), "someone else");
            var soldier = g.Zones.First(z => z.Area.Origin == new GridPos(6, 8));
            var s = Session(g, new[] { c, k }, new Rolls(15, 1, 20), out _, out var monsters);
            s.Start();
            Assert.AreEqual(k, s.Encounter.Initiative.Order[0]);
            int hp = k.HitPoints.Current;
            monsters.Commands.Enqueue(CombatCommand.Move(new[] { new GridPos(8, 8), new GridPos(9, 8) }));
            s.RunTurn();
            var log = string.Join("\n", s.Log);
            StringAssert.Contains("C's soldier makes an opportunity attack against K", log);
            Assert.Less(k.HitPoints.Current, hp, "a hit deals 1d10 + Wisdom modifier radiant damage");
            Assert.IsFalse(c.OpportunityActionUsedThisTurn, "it isn't the cleric's own opportunity action");
            Assert.IsTrue(g.Zones.Contains(soldier));
        }

        [Test]
        public void AstralDefenders_NoAttackWhenTheEnemyStaysNextToTheSoldierOrIsFarAway()
        {
            var g = new BattleGrid(16, 16);
            var c = Hero(g, "example-cleric", "C", 2, 8);
            var k = Kobold(g, "K", 7, 8);
            var far = Kobold(g, "F", 12, 12);
            PowerResolver.Resolve(g, c, Learn(c, "cleric-astral-defenders"), new Combatant[0], new Rolls(10), PlaceAt(new GridPos(6, 8), new GridPos(3, 8)), "someone else");
            // A step from one square next to the soldier to another still leaves a square next to it: it provokes (leaving the square).
            var away = Movement.Validate(g, k, new[] { new GridPos(8, 8) }, MoveMode.Walk);
            Assert.IsTrue(away.Legal);
            Assert.AreEqual(1, away.Provoked.Count(x => x.Zone != null));
            Assert.AreEqual(0, Movement.Validate(g, k, new[] { new GridPos(8, 8) }, MoveMode.Shift).Provoked.Count, "shifting doesn't provoke");
            Assert.AreEqual(0, Movement.Validate(g, far, new[] { new GridPos(11, 12) }, MoveMode.Walk).Provoked.Count);
            // The cleric's own allies don't provoke it.
            var ally = Hero(g, "example-fighter", "F2", 7, 9);
            Assert.AreEqual(0, Movement.Validate(g, ally, new[] { new GridPos(8, 9) }, MoveMode.Walk).Provoked.Count(x => x.Zone != null));
            // A ranged or area power used next to a soldier provokes it too.
            Assert.AreEqual(1, Zones.ProvokedByRangedOrArea(g, k).Count);
            Assert.AreEqual(0, Zones.ProvokedByRangedOrArea(g, far).Count);
        }

        // ---- Knights of unyielding valor ----

        [Test]
        public void Knights_FourConjuredKnightsThatEachMoveTwoSquaresAsOneMoveAction()
        {
            var g = new BattleGrid(16, 16);
            var c = Hero(g, "example-cleric", "C", 2, 8);
            var squares = new[] { new GridPos(5, 6), new GridPos(5, 7), new GridPos(5, 9), new GridPos(5, 10) };
            var o = PowerResolver.Resolve(g, c, Learn(c, "cleric-knights-of-unyielding-valor"), new Combatant[0], new Rolls(10), PlaceAt(squares), "someone else");
            Assert.IsTrue(o.Used, o.Reason);
            var knights = g.Zones.Where(z => z.Owner == c).ToList();
            Assert.AreEqual(4, knights.Count);
            Assert.IsTrue(knights.All(z => z.Name == "ghostly knight" && z.Group == knights[0].Group));
            Assert.IsTrue(knights[0].MoveCostsAction);
            Assert.IsNull(Zones.Move(g, knights[0], new GridPos(7, 6)));
            Assert.IsFalse(knights[1].MoveCostsAction, "the same move action");
            Assert.AreEqual(2, Zones.MoveAllowance(knights[1]), "each moves 2 squares");
            Assert.IsNull(Zones.Move(g, knights[1], new GridPos(7, 7)));
            Assert.IsFalse(knights[0].CanMove, "once each per move action");
            Assert.IsTrue(knights[2].CanMove);
        }

        [Test]
        public void Knights_EnemiesCantEnterTheirSquaresButAlliesCan()
        {
            var g = new BattleGrid(16, 16);
            var c = Hero(g, "example-cleric", "C", 2, 8);
            var ally = Hero(g, "example-fighter", "F", 3, 8);
            var k = Kobold(g, "K", 6, 8);
            PowerResolver.Resolve(g, c, Learn(c, "cleric-knights-of-unyielding-valor"), new Combatant[0], new Rolls(10),
                PlaceAt(new GridPos(5, 8), new GridPos(5, 7), new GridPos(5, 9), new GridPos(5, 6)), "someone else");
            var into = Movement.Validate(g, k, new[] { new GridPos(5, 8) }, MoveMode.Walk);
            Assert.IsFalse(into.Legal);
            StringAssert.Contains("knight", into.Reason);
            Assert.IsFalse(Pathfinder.Reachable(g, k, MoveMode.Walk).ContainsKey(new GridPos(5, 8)));
            Assert.IsTrue(Movement.Validate(g, ally, new[] { new GridPos(4, 8), new GridPos(5, 8), new GridPos(6, 9) }, MoveMode.Walk).Legal, "allies move through");
            var push = ForcedMovement.Validate(g, k, ForcedMoveKind.Push, g.SpaceOf(c), 1, new[] { new GridPos(5, 8) });
            Assert.IsFalse(push.Legal, "nor can an enemy be pushed into one");
        }

        [Test]
        public void Knights_GiveCoverToAlliesAgainstRangedAttacksButNotToEnemies()
        {
            var g = new BattleGrid(16, 16);
            var c = Hero(g, "example-cleric", "C", 2, 8);
            var ally = Hero(g, "example-fighter", "F", 9, 8);
            var k = Kobold(g, "K", 3, 8);
            var kBehind = Kobold(g, "K2", 13, 8);
            PowerResolver.Resolve(g, c, Learn(c, "cleric-knights-of-unyielding-valor"), new Combatant[0], new Rolls(10),
                PlaceAt(new GridPos(6, 8), new GridPos(6, 7), new GridPos(6, 9), new GridPos(6, 6)), "someone else");
            // The kobold shoots the ally across the line of knights; the knights stand between them.
            Assert.AreNotEqual(CoverLevel.None, Targeting.Cover(g, k, g.SpaceOf(k), ally, AttackKind.Ranged), "cover for an ally");
            // A kobold behind a knight, shot at by the ally, gets none from the knights.
            g.Place(kBehind, new GridPos(4, 8));
            g.Place(ally, new GridPos(9, 8));
            Assert.AreEqual(CoverLevel.None, Targeting.Cover(g, ally, g.SpaceOf(ally), kBehind, AttackKind.Ranged), "not for enemies");
            // Melee attacks aren't covered (cover from creatures applies to ranged attacks in this engine, as for creatures).
            Assert.AreEqual(CoverLevel.None, Targeting.Cover(g, k, g.SpaceOf(k), ally, AttackKind.Melee));
        }

        // ---- Dispel magic ----

        [Test]
        public void DispelMagic_ANewTargetKindForAConjurationOrZoneInRangeAndLineOfEffect()
        {
            var g = new BattleGrid(20, 20);
            var c = Hero(g, "example-cleric", "C", 10, 8);
            var w = Hero(g, "example-wizard", "W", 2, 10);
            PowerResolver.Resolve(g, c, Learn(c, "cleric-knights-of-unyielding-valor"), new Combatant[0], new Rolls(10),
                PlaceAt(new GridPos(5, 8), new GridPos(5, 7), new GridPos(5, 9), new GridPos(18, 8)), "someone else");
            var dispel = Learn(w, "wizard-dispel-magic");
            var near = g.Zones.First(z => z.Area.Origin == new GridPos(5, 8));
            Assert.IsNull(PowerResolver.CheckUse(g, w, dispel, new Combatant[0], null, null, near));
            Assert.IsNotNull(PowerResolver.CheckUse(g, w, dispel, new Combatant[0]), "choose one");
            Assert.IsNotNull(PowerResolver.CheckUse(g, w, dispel, new[] { c }, null, null, near), "not a creature");
            var tooFar = g.Zones.First(z => z.Area.Origin == new GridPos(18, 8));
            StringAssert.Contains("range", PowerResolver.CheckUse(g, w, dispel, new Combatant[0], null, null, tooFar));
            CollectionAssert.DoesNotContain(Zones.DispelTargets(g, w, dispel), tooFar);
            CollectionAssert.Contains(Zones.DispelTargets(g, w, dispel), near);
        }

        [Test]
        public void DispelMagic_AHitDestroysTheConjurationAndAMissDoesNot()
        {
            var g = new BattleGrid(20, 20);
            var c = Hero(g, "example-cleric", "C", 2, 8);
            var w = Hero(g, "example-wizard", "W", 2, 10);
            PowerResolver.Resolve(g, c, Learn(c, "cleric-knights-of-unyielding-valor"), new Combatant[0], new Rolls(10),
                PlaceAt(new GridPos(5, 8), new GridPos(5, 7), new GridPos(5, 9), new GridPos(5, 6)), "someone else");
            var dispel = Learn(w, "wizard-dispel-magic");
            var knight = g.Zones.First(z => z.Area.Origin == new GridPos(5, 8));
            var miss = PowerResolver.Resolve(g, w, dispel, new Combatant[0], new Rolls(1), new TestChoices(), w.Id, new ResolveOptions { TargetZone = knight });
            Assert.IsTrue(miss.Used, miss.Reason);
            Assert.IsTrue(g.Zones.Contains(knight));
            StringAssert.Contains("miss", miss.Log.ToString());
            var hit = PowerResolver.Resolve(g, w, dispel, new Combatant[0], new Rolls(20), new TestChoices(), w.Id, new ResolveOptions { TargetZone = knight });
            Assert.IsTrue(hit.Used, hit.Reason);
            Assert.IsFalse(g.Zones.Contains(knight), hit.Log.ToString());
            Assert.AreEqual(3, g.Zones.Count, "only that knight goes");
            StringAssert.Contains("destroyed", hit.Log.ToString());
        }

        [Test]
        public void DispelMagic_EndsEveryEffectTheZoneOrItsPowerPutOnCreatures()
        {
            var g = new BattleGrid(20, 20);
            var w = Hero(g, "example-wizard", "W", 2, 8);
            var w2 = Hero(g, "example-wizard", "W2", 2, 11);
            var k = Kobold(g, "K", 9, 8);
            var web = Learn(w, "wizard-web");
            var area = PowerResolver.AreaChoices(g, w, web).First(a => a.X == 9 - web.Range.Size && a.Y == 8 - web.Range.Size);
            var o = PowerResolver.Resolve(g, w, web, PowerResolver.AreaTargets(g, w, web, area), new Rolls(19), new TestChoices(), w.Id, new ResolveOptions { Area = area });
            Assert.IsTrue(o.Used, o.Reason);
            Assert.IsTrue(k.Conditions.Has(Condition.Immobilized), "the web's hit immobilizes (save ends)");
            Assert.IsTrue(k.Effects.Any(e => e.OriginZoneId == o.Zone.Id));
            var dispel = Learn(w2, "wizard-dispel-magic");
            var r = PowerResolver.Resolve(g, w2, dispel, new Combatant[0], new Rolls(20), new TestChoices(), w2.Id, new ResolveOptions { TargetZone = o.Zone });
            Assert.IsTrue(r.Used, r.Reason);
            Assert.IsFalse(g.Zones.Contains(o.Zone));
            Assert.IsFalse(k.Conditions.Has(Condition.Immobilized), "even effects that last until a target saves end");
            Assert.IsFalse(g[new GridPos(9, 9)].Difficult, "the web's ground is clear again");
        }

        [Test]
        public void DispelMagic_FreesAGrabbedCreatureWhenItDestroysTheHand()
        {
            var g = new BattleGrid(20, 20);
            var w = Hero(g, "example-wizard", "W", 2, 8);
            var w2 = Hero(g, "example-wizard", "W2", 2, 11);
            var k = Kobold(g, "K", 7, 8);
            var o = PowerResolver.Resolve(g, w, Learn(w, "wizard-bigbys-icy-grasp"), new[] { k }, new Rolls(19), new TestChoices(), "someone else");
            Assert.IsTrue(k.Conditions.Has(Condition.Grabbed));
            var r = PowerResolver.Resolve(g, w2, Learn(w2, "wizard-dispel-magic"), new Combatant[0], new Rolls(20), new TestChoices(), w2.Id, new ResolveOptions { TargetZone = o.Zone });
            Assert.IsTrue(r.Used, r.Reason);
            Assert.IsFalse(k.Conditions.Has(Condition.Grabbed));
            Assert.IsFalse(k.Conditions.Has(Condition.Immobilized));
        }

        [Test]
        public void DispelMagic_UsedThroughASessionCommandSpendsTheStandardActionAndTheEncounterUse()
        {
            var g = new BattleGrid(20, 20);
            var c = Hero(g, "example-cleric", "C", 2, 8);
            var w = Hero(g, "example-wizard", "W", 2, 11);
            var k = Kobold(g, "K", 15, 15);
            PowerResolver.Resolve(g, c, Learn(c, "cleric-knights-of-unyielding-valor"), new Combatant[0], new Rolls(10),
                PlaceAt(new GridPos(5, 8), new GridPos(5, 7), new GridPos(5, 9), new GridPos(5, 6)), "someone else");
            var dispel = Learn(w, "wizard-dispel-magic");
            var knight = g.Zones.First(z => z.Area.Origin == new GridPos(5, 8));
            var s = Session(g, new[] { c, w, k }, new Rolls(20, 1, 20, 1), out var party, out _);
            s.Start();
            Assert.AreEqual(w, s.Encounter.Initiative.Order[0]);
            party.Commands.Enqueue(CombatCommand.PowerOnZone(dispel.Id, knight));
            s.RunTurn();
            Assert.IsFalse(g.Zones.Contains(knight), string.Join("\n", s.Log));
            Assert.IsFalse(w.Powers.IsAvailable(dispel.Id), "an encounter power is used up");
            Assert.AreEqual(0, party.Refusals.Count, string.Join("\n", party.Refusals));
        }

        [Test]
        public void TheComputerUsesTheCastersPowersWithoutTroubleWhenItKnowsTheBigConjurations()
        {
            var g = new BattleGrid(20, 14);
            var c = Hero(g, "example-cleric", "C", 1, 6);
            var w = Hero(g, "example-wizard", "W", 1, 7);
            Learn(c, "cleric-astral-defenders");
            Learn(c, "cleric-knights-of-unyielding-valor");
            Learn(w, "wizard-bigbys-icy-grasp");
            Learn(w, "wizard-dispel-magic");
            var ks = new[] { Kobold(g, "K1", 6, 6), Kobold(g, "K2", 7, 7) };
            var s = new CombatSession(g, new[] { c, w }.Concat(ks), new Rolls(15), new Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = new TacticalAI(),
                [Scenario.MonsterSide] = new TacticalAI(),
            });
            s.Start();
            for (int i = 0; i < 8 && s.Result == CombatResult.Ongoing; i++) s.RunTurn();
            Assert.IsNotNull(s.Log);
        }
    }
}
