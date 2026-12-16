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
    /// The last PHB level 1-10 powers that didn't run: ranger expeditious stride, undaunted stride and open the range (ranger.md PHB pp. 108-109),
    /// cleric rune of peace, weapon of the gods and astral refuge (cleric.md PHB pp. 65-67), rogue close quarters (rogue.md PHB p. 122) and
    /// wizard arcane gate (wizard_part1of2.md PHB p. 163).
    /// </summary>
    public class LastPowerTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        /// <summary>Scripted first rolls, then every die rolls <see cref="Rest"/>.</summary>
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

        private static PowerDefinition Learn(Combatant c, string power)
        {
            var p = Lib.Power(power);
            Assert.IsNull(p.Unsupported, $"{power}: {p.Unsupported}");
            if (!c.PowerDefinitions.Contains(p)) c.PowerDefinitions.Add(p);
            if (!c.Powers.IsRegistered(p.Id)) c.Powers.Register(p.Id, p.Usage);
            return p;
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

        private static PowerOutcome Use(BattleGrid g, Combatant user, string power, IRandomProvider dice, IPowerChoices choices, params Combatant[] targets)
        {
            var p = Learn(user, power);
            var outcome = PowerResolver.Resolve(g, user, p, targets, dice, choices, user.Id);
            Assert.IsTrue(outcome.Used, outcome.Reason);
            return outcome;
        }

        // ---------------------------------------------------------------- Ranger

        [Test]
        public void ExpeditiousStride_AddsFourToSpeedAndOneToShifts_UntilTheEndOfTheRangersNextTurn()
        {
            var g = new BattleGrid(16, 8);
            var r = Hero(g, "example-ranger", "R", 2, 3);
            int speed = Movement.Allowance(r, MoveMode.Walk);
            Assert.AreEqual(1, Movement.Allowance(r, MoveMode.Shift));
            Use(g, r, "ranger-expeditious-stride", new Dial(10), null);
            Assert.AreEqual(speed + 4, Movement.Allowance(r, MoveMode.Walk), "speed +4");
            Assert.AreEqual(2, Movement.Allowance(r, MoveMode.Shift), "a shift is 2 squares");
            Assert.IsTrue(Movement.Validate(g, r, new[] { new GridPos(3, 3), new GridPos(4, 3) }, MoveMode.Shift).Legal);
            Assert.IsFalse(Movement.Validate(g, r, new[] { new GridPos(3, 3), new GridPos(4, 3), new GridPos(5, 3) }, MoveMode.Shift).Legal);
            Assert.IsTrue(r.Effects.All(e => e.Duration == DurationKind.EndOfNextTurn));
            // The shift can even go through one square of difficult terrain. (The elf's Wild Step would ignore it.)
            r.WildStep = false;
            g[new GridPos(4, 3)] = new TerrainCell { Difficult = true };
            Assert.IsTrue(Movement.Validate(g, r, new[] { new GridPos(3, 3), new GridPos(4, 3) }, MoveMode.Shift).Legal == false, "difficult terrain costs 2 for the second square: 3 > 2");
            foreach (var e in r.Effects.ToList()) r.RemoveEffect(e);
            Assert.AreEqual(1, Movement.Allowance(r, MoveMode.Shift));
        }

        [Test]
        public void UndauntedStride_DifficultTerrainCostsNothingExtra_ForTheEncounter()
        {
            var g = new BattleGrid(16, 8);
            var r = Hero(g, "example-ranger", "R", 1, 3);
            for (int x = 2; x <= 7; x++) g[new GridPos(x, 3)] = new TerrainCell { Difficult = true };
            var path = Enumerable.Range(2, 5).Select(x => new GridPos(x, 3)).ToList();
            Assert.IsFalse(Movement.Validate(g, r, path, MoveMode.Walk).Legal, "5 squares of difficult terrain cost 10");
            Use(g, r, "ranger-undaunted-stride", new Dial(10), null);
            Assert.IsTrue(Movement.Validate(g, r, path, MoveMode.Walk).Legal, "not hindered by difficult terrain");
            Assert.AreEqual(DurationKind.EndOfEncounter, r.Effects.Single(e => e.IgnoreDifficultTerrain).Duration);
            // The computer's pathfinder follows the same rule.
            var reach = Pathfinder.Reachable(g, r, MoveMode.Walk, 0);
            Assert.IsTrue(reach.ContainsKey(new GridPos(6, 3)), "the pathfinder finds the squares across the difficult ground");
        }

        [Test]
        public void OpenTheRange_ShiftsOneThenMovesAwayFromTheEnemyThatCameAdjacent()
        {
            var g = new BattleGrid(16, 12);
            var r = Hero(g, "example-ranger", "R", 5, 5);
            var k = Kobold(g, "K", 9, 5);
            var p = Learn(r, "ranger-open-the-range");
            int move = 1 + r.AbilityModifier(Ability.Wisdom);
            var (s, party, monsters) = Session(g, new Dial(10, 1, 20), r, k);
            s.Start();
            Assert.AreEqual(k, s.Encounter.Initiative.Order[0], "the kobold goes first");
            party.Shift = (m, d) => d <= 1
                ? new[] { new GridPos(4, 5) }
                : Enumerable.Range(1, Math.Min(d, 3)).Select(i => new GridPos(4 - i, 5)).ToList();
            // The kobold moves next to the ranger.
            monsters.Commands.Enqueue(CombatCommand.Move(new[] { new GridPos(8, 5), new GridPos(7, 5), new GridPos(6, 5) }, MoveMode.Walk));
            s.RunTurn();
            Assert.IsTrue(party.Offers.Any(o => o.Power == p), "open the range is offered\n" + string.Join("\n", s.Log));
            var end = g.PositionOf(r);
            Assert.AreEqual(4 - Math.Min(move, 3), end.X, $"shifted 1 and moved {Math.Min(move, 3)} more\n" + string.Join("\n", s.Log));
            Assert.IsFalse(GridGeometry.Adjacent(g.SpaceOf(r), g.SpaceOf(k)), "not adjacent to the kobold");
        }

        [Test]
        public void OpenTheRange_CantEndTheMoveNextToTheTriggeringEnemy()
        {
            var g = new BattleGrid(16, 12);
            var r = Hero(g, "example-ranger", "R", 5, 5);
            var k = Kobold(g, "K", 9, 5);
            var p = Learn(r, "ranger-open-the-range");
            var (s, party, monsters) = Session(g, new Dial(10, 1, 20), r, k);
            s.Start();
            // The move would end next to the kobold's square (6,5): the ranger stays after its 1-square shift.
            party.Shift = (m, d) => d <= 1 ? new[] { new GridPos(5, 4) } : new[] { new GridPos(5, 3), new GridPos(6, 4) };
            monsters.Commands.Enqueue(CombatCommand.Move(new[] { new GridPos(8, 5), new GridPos(7, 5), new GridPos(6, 5) }, MoveMode.Walk));
            s.RunTurn();
            Assert.AreEqual(new GridPos(5, 4), g.PositionOf(r), "only the shift happened\n" + string.Join("\n", s.Log));
        }

        // ---------------------------------------------------------------- Cleric

        [Test]
        public void RuneOfPeace_HitStopsTheTargetFromAttacking_UntilItSaves()
        {
            var g = new BattleGrid(12, 12);
            var c = Hero(g, "example-cleric", "C", 3, 3);
            var f = Hero(g, "example-fighter", "F", 3, 5);
            var k = Kobold(g, "K", 4, 3);
            Use(g, c, "cleric-rune-of-peace", new Dial(20), null, k);
            var cant = k.Effects.Single(e => e.CannotAttack);
            Assert.AreEqual(DurationKind.SaveEnds, cant.Duration);
            Assert.IsNotNull(PowerResolver.CheckUse(g, k, k.MeleeBasicAttack, new[] { c }), "can't attack the cleric");
            g.Place(f, new GridPos(5, 3));
            Assert.IsNotNull(PowerResolver.CheckUse(g, k, k.MeleeBasicAttack, new[] { f }), "can't attack anyone");
            k.RemoveEffect(cant);
            Assert.IsNull(PowerResolver.CheckUse(g, k, k.MeleeBasicAttack, new[] { c }), "attacks again once the effect ends");
        }

        [Test]
        public void RuneOfPeace_MissOnlyStopsTheTargetAttackingTheCleric_UntilTheEndOfTheClericsNextTurn()
        {
            var g = new BattleGrid(12, 12);
            var c = Hero(g, "example-cleric", "C", 3, 3);
            var f = Hero(g, "example-fighter", "F", 4, 4);
            var k = Kobold(g, "K", 4, 3);
            Use(g, c, "cleric-rune-of-peace", new Dial(1), null, k);
            Assert.IsFalse(k.Effects.Any(e => e.CannotAttack), "no general ban on a miss");
            var ban = k.Effects.Single(e => e.CannotAttackId != null);
            Assert.AreEqual(c.Id, ban.CannotAttackId);
            Assert.AreEqual(DurationKind.EndOfNextTurn, ban.Duration);
            Assert.AreEqual(c.Id, ban.DurationCreatureId);
            Assert.IsNotNull(PowerResolver.CheckUse(g, k, k.MeleeBasicAttack, new[] { c }), "can't attack the cleric");
            Assert.IsNull(PowerResolver.CheckUse(g, k, k.MeleeBasicAttack, new[] { f }), "can attack the fighter");
        }

        [Test]
        public void WeaponOfTheGods_ExtraRadiantDamageAndAcPenaltyOnHits_ForTheWeaponHolder()
        {
            var g = new BattleGrid(12, 12);
            var c = Hero(g, "example-cleric", "C", 3, 3);
            var f = Hero(g, "example-fighter", "F", 4, 4);
            var k = Kobold(g, "K", 5, 4);
            var p = Learn(c, "cleric-weapon-of-the-gods");
            Assert.AreEqual(PowerAction.Minor, p.Action);
            // The fighter's weapon is blessed by the cleric (touch: the fighter is adjacent).
            Use(g, c, "cleric-weapon-of-the-gods", new Dial(10), null, f);
            var blessing = f.Effects.Single(e => e.BlessedWeapon != null);
            Assert.AreSame(f.MainWeapon, blessing.BlessedWeapon);
            int ac = k.Defense(DefenseKind.AC);
            // A critical hit: maximum damage, so the extra 1d6 is 6.
            var attack = PowerResolver.Resolve(g, f, f.MeleeBasicAttack, new[] { k }, new Dial(20), null, f.Id);
            Assert.IsTrue(attack.Used, attack.Reason);
            var damage = attack.Targets.Single().Damage;
            var extra = damage.Single(d => (d.Types & DamageTypes.Radiant) != 0);
            Assert.AreEqual(6, extra.Rolled, "the extra 1d6 radiant damage (a critical hit maximizes it)");
            Assert.AreEqual(ac - 2, k.Defense(DefenseKind.AC), "-2 to AC");
            var penalty = k.Effects.Single(e => e.DefenseModifier == -2);
            Assert.AreEqual(DurationKind.EndOfNextTurn, penalty.Duration);
            Assert.AreEqual(f.Id, penalty.DurationCreatureId, "until the end of the weapon wielder's next turn");
        }

        [Test]
        public void WeaponOfTheGods_OnlyTheBlessedWeaponCounts_AndTheCleric_CanBlessItsOwn()
        {
            var g = new BattleGrid(12, 12);
            var c = Hero(g, "example-cleric", "C", 3, 3);
            var k = Kobold(g, "K", 4, 3);
            Use(g, c, "cleric-weapon-of-the-gods", new Dial(10), null, c);
            Assert.IsTrue(c.Effects.Any(e => e.BlessedWeapon != null));
            var attack = PowerResolver.Resolve(g, c, c.MeleeBasicAttack, new[] { k }, new Dial(20), null, c.Id);
            Assert.IsTrue(attack.Targets.Single().Damage.Any(d => (d.Types & DamageTypes.Radiant) != 0), "the cleric's own mace deals the extra damage");
            // A different weapon in hand: no extra damage.
            c.MainWeapon = Lib.Weapon("dagger");
            k.HitPoints.Heal(100);
            var other = PowerResolver.Resolve(g, c, c.MeleeBasicAttack, new[] { k }, new Dial(20), null, c.Id);
            Assert.IsFalse(other.Targets.Single().Damage.Any(d => (d.Types & DamageTypes.Radiant) != 0));
        }

        [Test]
        public void AstralRefuge_TheAllyLeavesTheBattleForThreeTurns_SpendsSurgesAndComesBack()
        {
            var g = new BattleGrid(12, 12);
            var c = Hero(g, "example-cleric", "C", 3, 3);
            var f = Hero(g, "example-fighter", "F", 4, 3);
            var k = Kobold(g, "K", 9, 9);
            f.TakeDamage(new DamageInstance(30, DamageTypes.None));
            int surges = f.HitPoints.SurgesRemaining;
            int hp = f.HitPoints.Current;
            Use(g, c, "cleric-astral-refuge", new Dial(10), null, f);
            Assert.IsFalse(g.IsPlaced(f), "out of play");
            Assert.IsTrue(f.IsInAstralRefuge);
            var (s, party, monsters) = Session(g, new Dial(10), c, f, k);
            s.Start();
            for (int i = 0; i < 20 && f.IsInAstralRefuge; i++) s.RunTurn();
            Assert.IsFalse(f.IsInAstralRefuge, "back after three turns");
            Assert.IsTrue(g.IsPlaced(f));
            Assert.AreEqual(new GridPos(4, 3), g.PositionOf(f), "in the space it left");
            Assert.AreEqual(surges - 3, f.HitPoints.SurgesRemaining, "a healing surge each round (it was hurt enough for three)");
            Assert.Greater(f.HitPoints.Current, hp);
        }

        [Test]
        public void AstralRefuge_ReappearsInTheNearestFreeSquareWhenItsSpaceIsTaken()
        {
            var g = new BattleGrid(12, 12);
            var c = Hero(g, "example-cleric", "C", 3, 3);
            var f = Hero(g, "example-fighter", "F", 4, 3);
            var k = Kobold(g, "K", 9, 9);
            Use(g, c, "cleric-astral-refuge", new Dial(10), null, f);
            g.Place(k, new GridPos(4, 3)); // the kobold stands where the fighter was
            var (s, party, monsters) = Session(g, new Dial(10), c, f, k);
            s.Start();
            for (int i = 0; i < 20 && f.IsInAstralRefuge; i++) s.RunTurn();
            Assert.IsTrue(g.IsPlaced(f));
            Assert.AreNotEqual(new GridPos(4, 3), g.PositionOf(f));
            Assert.IsTrue(GridGeometry.Adjacent(g.SpaceOf(f), g.SpaceOf(k)), "the nearest unoccupied space");
        }

        // ---------------------------------------------------------------- Wizard

        private static void OpenRift(BattleGrid g, Combatant w, GridPos a, GridPos b)
        {
            var choices = new TestChoices { Square = list => list.Contains(a) && !g.Zones.Any(z => z.Area.Contains(a)) ? a : list.Contains(b) ? b : (GridPos?)null };
            var o = Use(g, w, "wizard-arcane-gate", new Dial(10), choices);
            Assert.AreEqual(2, g.Zones.Count, string.Join(" / ", o.Log));
        }

        [Test]
        public void ArcaneGate_JoinsTwoSquares_AndACreatureStepsFromOneIntoTheOther()
        {
            var g = new BattleGrid(20, 8);
            var w = Hero(g, "example-wizard", "W", 2, 2);
            var f = Hero(g, "example-fighter", "F", 3, 4);
            OpenRift(g, w, new GridPos(4, 4), new GridPos(14, 4));
            Assert.AreEqual(2, g.Zones.Count);
            Assert.IsTrue(g.Zones.All(z => z.Group == g.Zones[0].Group && z.Def.Portal));
            // Step into the rift at (4,4), step out of its other end at (14,4), then one more square on.
            var path = new List<GridPos> { new GridPos(4, 4), new GridPos(14, 4), new GridPos(15, 4) };
            var res = Movement.Validate(g, f, path, MoveMode.Walk);
            Assert.IsTrue(res.Legal, res.Reason);
            Assert.AreEqual(3, res.Cost);
            var reach = Pathfinder.Reachable(g, f, MoveMode.Walk);
            Assert.IsTrue(reach.ContainsKey(new GridPos(15, 4)), "the path finder uses the rift");
        }

        [Test]
        public void ArcaneGate_IsBlockedWhileAnotherCreatureStandsInEitherSquare()
        {
            var g = new BattleGrid(20, 8);
            var w = Hero(g, "example-wizard", "W", 2, 2);
            var f = Hero(g, "example-fighter", "F", 3, 4);
            var k = Kobold(g, "K", 14, 4);
            OpenRift(g, w, new GridPos(4, 4), new GridPos(14, 5));
            Assert.AreEqual(2, g.Zones.Count);
            g.Remove(k);
            g.Place(k, new GridPos(14, 5));
            var res = Movement.Validate(g, f, new[] { new GridPos(4, 4), new GridPos(14, 5) }, MoveMode.Walk);
            Assert.IsFalse(res.Legal);
        }

        [Test]
        public void ArcaneGate_LastsUntilTheEndOfTheNextTurnUnlessSustained()
        {
            var g = new BattleGrid(20, 8);
            var w = Hero(g, "example-wizard", "W", 2, 2);
            var k = Kobold(g, "K", 12, 6);
            OpenRift(g, w, new GridPos(4, 4), new GridPos(14, 4));
            var (s, party, monsters) = Session(g, new Dial(10), w, k);
            s.Start();
            var rift = g.Zones.ToList();
            Assert.AreEqual(2, rift.Count);
            Assert.IsTrue(rift.All(z => z.Def.Lasts == ZoneLasts.Sustained && z.Def.SustainAction == PowerAction.Minor));
            // Not sustained: both ends go at the end of the wizard's next turn.
            Zones.OwnerTurnEnds(g, w);
            Zones.OwnerTurnEnds(g, w);
            Assert.AreEqual(0, g.Zones.Count);
        }

        [Test]
        public void ArcaneGate_NeedsBothSquares()
        {
            var g = new BattleGrid(2, 1); // only one free square: no rift
            var w = Hero(g, "example-wizard", "W", 0, 0);
            var p = Learn(w, "wizard-arcane-gate");
            PowerResolver.Resolve(g, w, p, Array.Empty<Combatant>(), new Dial(10), new TestChoices(), w.Id);
            Assert.AreEqual(0, g.Zones.Count);
        }

        // ---------------------------------------------------------------- Rogue

        private static Combatant Ogre(BattleGrid g, string name, int x, int y)
        {
            var o = MonsterFactory.Create(Lib.Monster("ogre"), name, Scenario.MonsterSide);
            g.Place(o, new GridPos(x, y));
            return o;
        }

        /// <summary>Plays turns until the rogue has taken the close quarters command.</summary>
        private static (CombatSession s, Combatant r, Combatant ogre, BattleGrid g) RideOgre()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-rogue", "R", 3, 4);
            var ogre = Ogre(g, "O", 4, 4); // Large: (4,4)-(5,5)
            Learn(r, "rogue-close-quarters");
            var (s, party, monsters) = Session(g, new Dial(10), r, ogre);
            monsters.Opportunity = (a, t) => false; // the ogre's opportunity attack is tested on its own
            party.Commands.Enqueue(CombatCommand.Power("rogue-close-quarters", ogre));
            s.Start();
            for (int i = 0; i < 4 && g.HostOf(r) == null; i++) s.RunTurn();
            Assert.AreEqual(ogre, g.HostOf(r), string.Join("; ", party.Refusals) + " / " + string.Join(" | ", s.Log.Take(30)));
            return (s, r, ogre, g);
        }

        [Test]
        public void CloseQuarters_TheRogueEntersTheOgresSpace_WithCombatAdvantageAndAFourPointPenaltyOnTheOgre()
        {
            var (s, r, ogre, g) = RideOgre();
            Assert.AreEqual(ogre, g.HostOf(r));
            Assert.IsTrue(g.SpaceOf(ogre).Contains(g.PositionOf(r)), "inside the ogre's space");
            var host = ogre.Effects.Single(e => e.Name == CloseQuarters.HostEffect);
            Assert.AreEqual(-4, host.AttackModifier);
            Assert.AreEqual("R", host.AgainstId, "-4 to attack rolls against the rogue only");
            Assert.AreEqual("R", host.GrantsCombatAdvantageTo, "combat advantage for the rogue");
            Assert.IsTrue(ogre.PowerDefinitions.Any(p => p.Id == CloseQuarters.ShakeOffId));
        }

        [Test]
        public void CloseQuarters_TheRiderMovesWithTheHostAndKeepsItsPlaceInTheHostsSpace()
        {
            var (s, r, ogre, g) = RideOgre();
            Assert.AreEqual(ogre, g.HostOf(r));
            var offset = (g.PositionOf(r).X - g.PositionOf(ogre).X, g.PositionOf(r).Y - g.PositionOf(ogre).Y);
            g.Place(ogre, new GridPos(7, 7));
            Assert.AreEqual(new GridPos(7 + offset.Item1, 7 + offset.Item2), g.PositionOf(r), "the same portion of the space");
            // The ogre walks one square (the rider is in the way of nothing).
            var res = Movement.Validate(g, ogre, new[] { new GridPos(8, 7) }, MoveMode.Walk);
            Assert.IsTrue(res.Legal, res.Reason);
        }

        [Test]
        public void CloseQuarters_TheRogueGetsFreeOfTheOgreWhenItLeavesItsSpace()
        {
            var (s, r, ogre, g) = RideOgre();
            g.Place(r, new GridPos(1, 1)); // by any means
            Assert.IsNull(g.HostOf(r));
            CloseQuarters.Sweep(g, g.Combatants.ToList());
            Assert.IsFalse(r.Effects.Any(e => e.ShareSpaceWith != null));
            Assert.IsFalse(ogre.Effects.Any(e => e.Name == CloseQuarters.HostEffect));
        }

        [Test]
        public void CloseQuarters_TheOgreShakesTheRogueOff_AndTheEffectEnds()
        {
            var (s, r, ogre, g) = RideOgre();
            Assert.AreEqual(ogre, g.HostOf(r));
            var shake = ogre.PowerDefinitions.Single(p => p.Id == CloseQuarters.ShakeOffId);
            var res = PowerResolver.Resolve(g, ogre, shake, new[] { r }, new Dial(20), new TestChoices(), ogre.Id);
            Assert.IsTrue(res.Used, res.Reason);
            Assert.IsNull(g.HostOf(r));
            Assert.IsFalse(g.SpaceOf(ogre).Contains(g.PositionOf(r)), "slid out of the ogre's space");
            Assert.IsFalse(r.Effects.Any(e => e.ShareSpaceWith != null));
            Assert.IsFalse(ogre.Effects.Any(e => e.Name == CloseQuarters.HostEffect));
            Assert.IsFalse(ogre.PowerDefinitions.Any(p => p.Id == CloseQuarters.ShakeOffId));
        }

        [Test]
        public void CloseQuarters_TheHostGetsItsOpportunityAttackAsTheRogueMovesIn()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-rogue", "R", 3, 4);
            var ogre = Ogre(g, "O", 4, 4);
            Learn(r, "rogue-close-quarters");
            var (s, party, monsters) = Session(g, new Dial(1), r, ogre); // every roll is a 1: the attack misses
            int attacks = 0;
            monsters.Opportunity = (a, t) => { attacks++; return true; };
            party.Commands.Enqueue(CombatCommand.Power("rogue-close-quarters", ogre));
            s.Start();
            for (int i = 0; i < 4 && g.HostOf(r) == null; i++) s.RunTurn();
            Assert.AreEqual(1, attacks);
            Assert.AreEqual(ogre, g.HostOf(r), string.Join(" | ", s.Log.Take(30)));
        }

        [Test]
        public void CloseQuarters_TheComputerControlledOgreShakesTheRogueOffOnItsTurn()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-rogue", "R", 3, 4);
            var ogre = Ogre(g, "O", 4, 4);
            Learn(r, "rogue-close-quarters");
            r.HitPoints.GainTemporary(500); // the ogre hits hard
            var party = new ScriptedDecisions();
            party.Commands.Enqueue(CombatCommand.Power("rogue-close-quarters", ogre));
            var s = new CombatSession(g, new[] { r, ogre }, new Dial(10, 20, 1), new Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = party,
                [Scenario.MonsterSide] = new TacticalAI(),
            });
            s.Start();
            for (int i = 0; i < 8 && !s.Log.Any(l => l.Contains("Shake Off Rider")); i++) s.RunTurn();
            StringAssert.Contains("O uses Shake Off Rider on R", string.Join("\n", s.Log));
        }

        [Test]
        public void CloseQuarters_NeedsAnAdjacentEnemyThatIsLargeAndBiggerThanTheRogue()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-rogue", "R", 3, 4);
            var kobold = Kobold(g, "K", 4, 4);
            var ogre = Ogre(g, "O", 8, 8);
            var p = Learn(r, "rogue-close-quarters");
            Assert.IsNotNull(PowerResolver.CheckUse(g, r, p, new[] { kobold }), "a small creature");
            Assert.IsNotNull(PowerResolver.CheckUse(g, r, p, new[] { ogre }), "not adjacent");
        }
    }
}
