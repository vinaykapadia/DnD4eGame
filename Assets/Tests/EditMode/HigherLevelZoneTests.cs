using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    /// <summary>
    /// The level 2-10 zones and walls (Brief 13): consecrated ground, stinking cloud, web, ice storm, winter's wrath, hunger of
    /// hadar, sacred circle, hallowed circle, wall of fire, wall of fog, blade barrier. Ref: Docs/RulesCorpus/02_combat_and_conditions.md
    /// §5 "Zone (RC p. 121)", "Conjuration (RC p. 117)", "Area wall N within M"; the class files' power entries
    /// (cleric.md, paladin.md, warlock.md, wizard_part1of2.md).
    /// </summary>
    public class HigherLevelZoneTests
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
            k.HasActed = true;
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

        private static GridRect BurstAt(BattleGrid g, Combatant user, PowerDefinition p, GridPos centre) =>
            PowerResolver.AreaChoices(g, user, p).First(a => a.X == centre.X - p.Range.Size && a.Y == centre.Y - p.Range.Size);

        /// <summary>Uses a power on the area (every creature in it, as the game picks them).</summary>
        private static PowerOutcome UseOn(BattleGrid g, Combatant user, string power, GridRect area, IRandomProvider random)
        {
            var p = Learn(user, power);
            var o = PowerResolver.Resolve(g, user, p, PowerResolver.AreaTargets(g, user, p, area), random, new TestChoices(), user.Id,
                new ResolveOptions { Area = area });
            Assert.IsTrue(o.Used, o.Reason);
            return o;
        }

        private static ZoneDefinition Zone(string id) => Lib.Power(id).Effect.Single(s => s.Kind == StepKind.Zone).Zone;

        [Test]
        public void TheZonePowersAreAllSupported()
        {
            var ids = new[]
            {
                "cleric-consecrated-ground", "cleric-blade-barrier", "paladin-sacred-circle", "paladin-hallowed-circle", "warlock-hunger-of-hadar",
                "wizard-stinking-cloud", "wizard-web", "wizard-wall-of-fog", "wizard-winters-wrath", "wizard-ice-storm", "wizard-wall-of-fire",
            };
            Assert.IsEmpty(ids.Select(i => Lib.Power(i)).Where(p => p.Unsupported != null).Select(p => $"{p.Id}: {p.Unsupported}"));
        }

        [Test]
        public void TheZonesAreReadFromTheirText()
        {
            var cg = Zone("cleric-consecrated-ground");
            Assert.AreEqual(ZoneLasts.Sustained, cg.Lasts);
            Assert.IsTrue(cg.DamageAtStartOnly && cg.DamageEnemiesOnly && cg.StartHealsBloodied);
            Assert.AreEqual("1d6", cg.EnterOrStartDamage.Dice);
            Assert.AreEqual(1, cg.StartHealFlat);
            var cloud = Zone("wizard-stinking-cloud");
            Assert.AreEqual(Obscurement.Heavy, cloud.Obscured);
            Assert.AreEqual(5, cloud.EnterOrStartDamage.Flat);
            Assert.AreEqual(Ability.Intelligence, cloud.EnterOrStartDamage.Ability);
            Assert.AreEqual(6, cloud.MoveDistance);
            Assert.IsTrue(cloud.OncePerTurn);
            Assert.IsTrue(Zone("wizard-web").EndMoveImmobilizes && Zone("wizard-web").DifficultTerrain);
            Assert.AreEqual(ZoneLasts.Encounter, Zone("wizard-web").Lasts);
            Assert.IsTrue(Zone("wizard-ice-storm").DifficultTerrain);
            var wrath = Zone("wizard-winters-wrath");
            Assert.AreEqual(Obscurement.Light, wrath.Obscured);
            Assert.IsTrue(wrath.DamageAtStartOnly && wrath.DismissAsMinor);
            var hadar = Zone("warlock-hunger-of-hadar");
            Assert.IsTrue(hadar.BlocksSight && hadar.SustainSecondaryAttack);
            Assert.AreEqual("2d10", hadar.EnterOrStartDamage.Dice);
            Assert.IsTrue(Lib.Power("warlock-hunger-of-hadar").Secondary.InZone, "secondary in zone");
            Assert.AreEqual((1, DefenseKind.AC), (Zone("paladin-sacred-circle").DefenseBonus, Zone("paladin-sacred-circle").DefenseBonusKind.Value));
            Assert.IsNull(Zone("paladin-hallowed-circle").DefenseBonusKind);
            var fire = Zone("wizard-wall-of-fire");
            Assert.IsTrue(fire.Wall && fire.BlocksSight);
            Assert.AreEqual(3, fire.ExtraMoveCost);
            Assert.AreEqual("3d6", fire.EnterOrStartDamage.Dice);
            Assert.AreEqual("1d6", fire.StartAdjacentDamage.Dice);
            Assert.AreEqual((Obscurement.Heavy, true), (Zone("wizard-wall-of-fog").Obscured, Zone("wizard-wall-of-fog").BlocksSight));
            var barrier = Zone("cleric-blade-barrier");
            Assert.IsTrue(barrier.Wall && barrier.DifficultTerrain);
            Assert.AreEqual(5, barrier.EnterOrStartOngoing);
        }

        [Test]
        public void ConsecratedGround_HurtsEnemiesAndHealsBloodiedAlliesWhoStartTheirTurnsInIt()
        {
            var g = new BattleGrid(12, 12);
            var c = Hero(g, "example-cleric", "C", 5, 5);
            var ally = Hero(g, "example-fighter", "F", 4, 5);
            var far = Hero(g, "example-paladin", "P", 9, 9);
            var k = Kobold(g, "K", 6, 5);
            var p = Learn(c, "cleric-consecrated-ground");
            var area = PowerResolver.AreaChoices(g, c, p).Single();
            var o = PowerResolver.Resolve(g, c, p, new Combatant[0], new Rolls(10), new TestChoices(), c.Id, new ResolveOptions { Area = area });
            Assert.IsTrue(o.Used, o.Reason);
            Assert.IsNotNull(o.Zone);
            // The burst is 3 x 3 around the cleric.
            Assert.AreEqual(3, o.Zone.Area.Width);
            ally.TakeDamage(new DamageInstance(ally.HitPoints.Maximum / 2 + 2, DamageTypes.None, DamageSource.Other));
            far.TakeDamage(new DamageInstance(far.HitPoints.Maximum / 2 + 2, DamageTypes.None, DamageSource.Other));
            Assert.IsTrue(ally.HitPoints.IsBloodied);
            int allyHp = ally.HitPoints.Current, farHp = far.HitPoints.Current, kHp = k.HitPoints.Current;
            Zones.TurnStarts(g, ally, new Rolls(3));
            Assert.AreEqual(allyHp + 1 + Mod(c, Ability.Charisma), ally.HitPoints.Current, "a bloodied ally in the zone regains 1 + Charisma modifier");
            Zones.TurnStarts(g, far, new Rolls(3));
            Assert.AreEqual(farHp, far.HitPoints.Current, "an ally outside the zone isn't healed");
            Zones.TurnStarts(g, k, new Rolls(3));
            Assert.AreEqual(kHp - (3 + Mod(c, Ability.Charisma)), k.HitPoints.Current, "an enemy starting its turn there takes 1d6 + Charisma modifier");
            // Allies aren't hurt, and entering the zone is harmless: the damage is only at the start of the turn.
            int hp = ally.HitPoints.Current;
            Zones.CheckEntered(g, new Rolls(3));
            Assert.AreEqual(hp, ally.HitPoints.Current);
        }

        [Test]
        public void StinkingCloud_IsHeavilyObscuredPoisonsAndMoves()
        {
            var g = new BattleGrid(20, 20);
            var w = Hero(g, "example-wizard", "W", 1, 1);
            var k = Kobold(g, "K", 8, 8);
            var area = BurstAt(g, w, Learn(w, "wizard-stinking-cloud"), new GridPos(8, 8));
            var o = UseOn(g, w, "wizard-stinking-cloud", area, new Rolls(19));
            Assert.IsNotNull(o.Zone);
            Assert.AreEqual(Obscurement.Heavy, g[new GridPos(8, 8)].Obscured);
            Assert.AreEqual(Obscurement.Heavy, g[new GridPos(10, 10)].Obscured);
            Assert.AreEqual(Obscurement.None, g[new GridPos(11, 11)].Obscured);
            int hp = k.HitPoints.Current;
            Zones.TurnStarts(g, k, new Rolls(1));
            Assert.AreEqual(hp - (5 + Mod(w, Ability.Intelligence)), k.HitPoints.Current);
            // "As a move action, you can move the zone up to 6 squares": it can't go further.
            var origins = Zones.AreaMoveOrigins(g, o.Zone);
            Assert.IsTrue(o.Zone.CanMove, "can move");
            Assert.IsTrue(origins.Contains(new GridPos(area.X + 6, area.Y)), "6 squares");
            Assert.IsFalse(origins.Contains(new GridPos(area.X + 7, area.Y)));
            var k2 = Kobold(g, "K2", 11, 4);
            Zones.MoveArea(g, o.Zone, new GridPos(area.X + 3, area.Y - 3));
            var lines = Zones.CheckEntered(g, new Rolls(1));
            Assert.IsTrue(lines.Any(l => l.StartsWith("K2")), "a creature the cloud moves onto takes its damage");
        }

        [Test]
        public void Web_HoldsCreaturesThatEndTheirMoveInIt()
        {
            var g = new BattleGrid(14, 14);
            var w = Hero(g, "example-wizard", "W", 1, 1);
            var k = Kobold(g, "K", 8, 8);
            var area = BurstAt(g, w, Learn(w, "wizard-web"), new GridPos(8, 8));
            var o = UseOn(g, w, "wizard-web", area, new Rolls(19));
            Assert.IsTrue(k.Conditions.Has(Condition.Immobilized), "a hit immobilizes (save ends)");
            Assert.IsTrue(g[new GridPos(9, 9)].Difficult);
            var runner = Kobold(g, "R", 12, 9);
            Assert.IsFalse(runner.Conditions.Has(Condition.Immobilized));
            g.Place(runner, new GridPos(10, 9));
            var lines = Zones.EndedMove(g, runner);
            Assert.IsTrue(runner.Conditions.Has(Condition.Immobilized));
            Assert.AreEqual(1, lines.Count);
            // Not again while it is already stuck, and not outside the web.
            Assert.AreEqual(0, Zones.EndedMove(g, runner).Count);
            var out1 = Kobold(g, "O", 3, 12);
            Assert.AreEqual(0, Zones.EndedMove(g, out1).Count);
        }

        [Test]
        public void IceStorm_ImmobilizesOnAHitAndSlowsOnAMiss()
        {
            var g = new BattleGrid(16, 16);
            var w = Hero(g, "example-wizard", "W", 1, 1);
            var hit = Kobold(g, "H", 9, 9);
            var area = BurstAt(g, w, Learn(w, "wizard-ice-storm"), new GridPos(9, 9));
            UseOn(g, w, "wizard-ice-storm", area, new Rolls(19));
            Assert.IsTrue(hit.Conditions.Has(Condition.Immobilized));
            Assert.IsTrue(g[new GridPos(8, 8)].Difficult && g[new GridPos(11, 11)].Difficult);

            var g2 = new BattleGrid(16, 16);
            var w2 = Hero(g2, "example-wizard", "W", 1, 1);
            var miss = Kobold(g2, "M", 9, 9);
            var area2 = BurstAt(g2, w2, Learn(w2, "wizard-ice-storm"), new GridPos(9, 9));
            int hp = miss.HitPoints.Current;
            UseOn(g2, w2, "wizard-ice-storm", area2, new Rolls(1, 1));
            Assert.IsTrue(miss.Conditions.Has(Condition.Slowed), "a miss slows the target");
            Assert.IsFalse(miss.Conditions.Has(Condition.Immobilized));
            Assert.Less(miss.HitPoints.Current, hp, "and still deals half damage");
        }

        [Test]
        public void WintersWrath_IsLightlyObscuredAndChillsAtTheStartOfTurns()
        {
            var g = new BattleGrid(14, 14);
            var w = Hero(g, "example-wizard", "W", 1, 1);
            var k = Kobold(g, "K", 7, 7);
            var area = BurstAt(g, w, Learn(w, "wizard-winters-wrath"), new GridPos(7, 7));
            var o = UseOn(g, w, "wizard-winters-wrath", area, new Rolls(19));
            Assert.AreEqual(Obscurement.Light, g[new GridPos(7, 7)].Obscured);
            int hp = k.HitPoints.Current;
            Zones.CheckEntered(g, new Rolls(1));
            Assert.AreEqual(hp, k.HitPoints.Current, "entering costs nothing");
            Zones.TurnStarts(g, k, new Rolls(1));
            Assert.AreEqual(hp - Math.Max(0, Mod(w, Ability.Intelligence)), k.HitPoints.Current);
            Assert.IsTrue(o.Zone.Def.DismissAsMinor);
        }

        [Test]
        public void HungerOfHadar_BlocksSightHurtsAndAttacksEveryoneInItWhenSustained()
        {
            var g = new BattleGrid(14, 14);
            var lock1 = Hero(g, "example-warlock", "L", 1, 6);
            var far = Kobold(g, "Far", 12, 6);
            var inner = Kobold(g, "In", 7, 6);
            var p = Learn(lock1, "warlock-hunger-of-hadar");
            Assert.IsTrue(GridGeometry.LineOfSight(g, g.SpaceOf(lock1), g.SpaceOf(far)), "clear before");
            var area = BurstAt(g, lock1, p, new GridPos(7, 6));
            var o = PowerResolver.Resolve(g, lock1, p, new Combatant[0], new Rolls(10), new TestChoices(), lock1.Id, new ResolveOptions { Area = area });
            Assert.IsTrue(o.Used, o.Reason);
            Assert.IsNotNull(o.Zone);
            Assert.IsFalse(GridGeometry.LineOfSight(g, g.SpaceOf(lock1), g.SpaceOf(far)), "the zone blocks line of sight");
            Assert.IsTrue(GridGeometry.LineOfEffect(g, g.SpaceOf(lock1), g.SpaceOf(far)), "but not line of effect");
            // A creature inside still sees out of the squares next to it.
            Assert.IsTrue(GridGeometry.LineOfSight(g, g.SpaceOf(inner), GridRect.Square(new GridPos(8, 6))), "sees the next square");
            int hp = inner.HitPoints.Current;
            Zones.TurnStarts(g, inner, new Rolls(4));
            Assert.AreEqual(hp - 8, inner.HitPoints.Current, "2d10 necrotic at the start of its turn");
            // Sustaining makes the secondary attack against each creature within the zone.
            var secondary = Zones.SecondaryPower(o.Zone);
            Assert.AreEqual(AttackKindOrArea(secondary), true);
            hp = inner.HitPoints.Current;
            var s = PowerResolver.Resolve(g, lock1, secondary, Zones.InsideZone(g, o.Zone), new Rolls(19), new TestChoices(), lock1.Id,
                new ResolveOptions { Zone = o.Zone, ZoneWide = true });
            Assert.IsTrue(s.Used, s.Reason);
            Assert.Less(inner.HitPoints.Current, hp, "1d6 + Constitution necrotic on a hit");
            Assert.AreEqual(1, s.Targets.Count);
        }

        private static bool AttackKindOrArea(PowerDefinition p) => p.Attack != null && p.Attack.Defense == DefenseKind.Fortitude;

        [Test]
        public void SacredCircle_AndHallowedCircle_GiveAlliesInTheZoneAPowerBonus()
        {
            var g = new BattleGrid(12, 12);
            var pal = Hero(g, "example-paladin", "P", 5, 5);
            var ally = Hero(g, "example-fighter", "F", 6, 5);
            var out1 = Hero(g, "example-cleric", "C", 10, 10);
            var k = Kobold(g, "K", 3, 5);
            var sacred = Learn(pal, "paladin-sacred-circle");
            var area = PowerResolver.AreaChoices(g, pal, sacred).Single();
            Assert.AreEqual(7, area.Width);
            var o = PowerResolver.Resolve(g, pal, sacred, new Combatant[0], new Rolls(10), new TestChoices(), pal.Id, new ResolveOptions { Area = area });
            Assert.IsTrue(o.Used, o.Reason);
            Assert.AreEqual(1, Zones.DefenseBonus(g, ally, DefenseKind.AC).Bonus);
            Assert.AreEqual(1, Zones.DefenseBonus(g, pal, DefenseKind.AC).Bonus, "and the paladin");
            Assert.AreEqual(0, Zones.DefenseBonus(g, ally, DefenseKind.Reflex).Bonus, "sacred circle is AC only");
            Assert.AreEqual(0, Zones.DefenseBonus(g, k, DefenseKind.AC).Bonus, "enemies get nothing");
            Assert.AreEqual(0, Zones.DefenseBonus(g, out1, DefenseKind.AC).Bonus, "allies outside the zone neither");
            // The bonus counts when the ally is attacked.
            var hp = ally.Defense(DefenseKind.AC);
            var attack = new PowerDefinition
            {
                Id = "probe", Name = "Probe", Kind = PowerKind.Attack, Owner = "x", Usage = PowerUsage.AtWill, Action = PowerAction.Standard,
                Range = new RangeDefinition { Kind = RangeKind.Ranged, Distance = 10 }, Target = new TargetDefinition(),
                Attack = new AttackDefinition { Bonus = 0, Defense = DefenseKind.AC },
            };
            var res = PowerResolver.Resolve(g, k, attack, new[] { ally }, new Rolls(10), new TestChoices(), k.Id);
            Assert.IsTrue(res.Used, res.Reason);
            Assert.AreEqual(hp + 1, res.Targets[0].Defense);

            var g2 = new BattleGrid(12, 12);
            var pal2 = Hero(g2, "example-paladin", "P", 5, 5);
            var ally2 = Hero(g2, "example-fighter", "F", 6, 5);
            var k2 = Kobold(g2, "K", 7, 5);
            var hallowed = Learn(pal2, "paladin-hallowed-circle");
            var area2 = PowerResolver.AreaChoices(g2, pal2, hallowed).Single();
            var o2 = PowerResolver.Resolve(g2, pal2, hallowed, PowerResolver.AreaTargets(g2, pal2, hallowed, area2), new Rolls(10), new TestChoices(), pal2.Id,
                new ResolveOptions { Area = area2 });
            Assert.IsTrue(o2.Used, o2.Reason);
            Assert.AreEqual(1, o2.Targets.Count, "the attack is made on each enemy in the burst");
            foreach (var kind in new[] { DefenseKind.AC, DefenseKind.Fortitude, DefenseKind.Reflex, DefenseKind.Will })
                Assert.AreEqual(1, Zones.DefenseBonus(g2, ally2, kind).Bonus, kind.ToString());
        }

        [Test]
        public void WallOfFire_IsAStraightWallThatBlocksSightBurnsAndCostsMovement()
        {
            var g = new BattleGrid(16, 16);
            var w = Hero(g, "example-wizard", "W", 2, 8);
            var near = Kobold(g, "Near", 6, 7);
            var far = Kobold(g, "Far", 11, 8);
            var p = Learn(w, "wizard-wall-of-fire");
            var walls = PowerResolver.AreaChoices(g, w, p);
            Assert.IsNotEmpty(walls);
            Assert.IsTrue(walls.All(r => (r.Width == 8 && r.Height == 1) || (r.Width == 1 && r.Height == 8)), "straight walls of 8 squares");
            var area = walls.First(r => r.Width == 1 && r.X == 6 && r.Y == 4);
            Assert.IsFalse(walls.Any(r => r.Right > 12 + 0 && r.Width == 8 && r.Y == 8), "no square is more than 10 squares away");
            var o = PowerResolver.Resolve(g, w, p, new Combatant[0], new Rolls(10), new TestChoices(), w.Id, new ResolveOptions { Area = area });
            Assert.IsTrue(o.Used, o.Reason);
            Assert.IsNotNull(o.Zone);
            Assert.IsFalse(GridGeometry.LineOfSight(g, g.SpaceOf(w), g.SpaceOf(far)), "the wall blocks line of sight");
            Assert.IsTrue(GridGeometry.LineOfEffect(g, g.SpaceOf(w), g.SpaceOf(far)), "line of effect stays");
            Assert.AreEqual(3, g.ExtraMoveCost(new[] { new GridPos(6, 6) }));
            Assert.AreEqual(0, g.ExtraMoveCost(new[] { new GridPos(5, 6) }));
            // A creature starting its turn in the wall takes 3d6 + Int fire; next to it only 1d6 + Int.
            var burning = Kobold(g, "B", 6, 5);
            var beside = Kobold(g, "S", 8, 11);
            int hp = near.HitPoints.Current, bHp = burning.HitPoints.Current, sHp = beside.HitPoints.Current;
            Zones.TurnStarts(g, near, new Rolls(2));
            Assert.AreEqual(hp - (6 + Mod(w, Ability.Intelligence)), near.HitPoints.Current, "near is in the wall (6,7)");
            Zones.TurnStarts(g, burning, new Rolls(2));
            Assert.AreEqual(bHp - (6 + Mod(w, Ability.Intelligence)), burning.HitPoints.Current);
            Zones.TurnStarts(g, beside, new Rolls(2));
            Assert.AreEqual(sHp, beside.HitPoints.Current, "not adjacent to the wall");
            var adjacent = Kobold(g, "A", 5, 6);
            int aHp = adjacent.HitPoints.Current;
            Zones.TurnStarts(g, adjacent, new Rolls(2));
            Assert.AreEqual(aHp - (2 + Mod(w, Ability.Intelligence)), adjacent.HitPoints.Current, "next to the wall: 1d6 + Int");
        }

        [Test]
        public void WallOfFog_IsHeavilyObscuredAndBlocksSightButNotMovement()
        {
            var g = new BattleGrid(16, 16);
            var w = Hero(g, "example-wizard", "W", 2, 8);
            var far = Kobold(g, "Far", 11, 8);
            var p = Learn(w, "wizard-wall-of-fog");
            var area = PowerResolver.AreaChoices(g, w, p).First(r => r.Width == 1 && r.X == 6 && r.Y == 5);
            var o = PowerResolver.Resolve(g, w, p, new Combatant[0], new Rolls(10), new TestChoices(), w.Id, new ResolveOptions { Area = area });
            Assert.IsTrue(o.Used, o.Reason);
            Assert.AreEqual(Obscurement.Heavy, g[new GridPos(6, 8)].Obscured);
            Assert.IsFalse(GridGeometry.LineOfSight(g, g.SpaceOf(w), g.SpaceOf(far)));
            Assert.IsFalse(g[new GridPos(6, 8)].Blocking);
            Assert.AreEqual(0, g.ExtraMoveCost(new[] { new GridPos(6, 8) }));
            Assert.AreEqual(ZoneLasts.Sustained, o.Zone.Def.Lasts, "sustain minor: the wall persists");
        }

        [Test]
        public void BladeBarrier_IsDifficultTerrainAndCutsWithOngoingDamage()
        {
            var g = new BattleGrid(16, 16);
            var c = Hero(g, "example-cleric", "C", 2, 8);
            var k = Kobold(g, "K", 6, 8);
            var p = Learn(c, "cleric-blade-barrier");
            var area = PowerResolver.AreaChoices(g, c, p).First(r => r.Width == 1 && r.X == 6 && r.Y == 5);
            var o = PowerResolver.Resolve(g, c, p, new Combatant[0], new Rolls(10), new TestChoices(), c.Id, new ResolveOptions { Area = area });
            Assert.IsTrue(o.Used, o.Reason);
            Assert.IsTrue(g[new GridPos(6, 6)].Difficult);
            int hp = k.HitPoints.Current;
            Zones.TurnStarts(g, k, new Rolls(2));
            Assert.AreEqual(hp - (6 + Mod(c, Ability.Wisdom)), k.HitPoints.Current);
            Assert.IsTrue(k.Effects.Any(e => e.Duration == DurationKind.SaveEnds && e.Name.Contains("ongoing 5")), "plus ongoing 5 damage (save ends)");
            // Only once per turn.
            int again = k.HitPoints.Current;
            Zones.CheckEntered(g, new Rolls(2));
            Assert.AreEqual(again, k.HitPoints.Current);
        }

        [Test]
        public void MordenkainensSword_AttacksWhenConjuredAndAgainWhenSustained()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-wizard", "W", 1, 1);
            var k = Kobold(g, "K", 5, 1);
            var p = Learn(w, "wizard-mordenkainens-sword");
            var z = Zone("wizard-mordenkainens-sword");
            Assert.IsTrue(z.Conjuration && z.AttacksWhenCreated && z.SustainRepeatsAttack);
            Assert.AreEqual(ZoneLasts.Sustained, z.Lasts);
            int hp = k.HitPoints.Current;
            var o = PowerResolver.Resolve(g, w, p, new[] { k }, new Rolls(19), new TestChoices(), "someone else");
            Assert.IsTrue(o.Used, o.Reason);
            Assert.IsNotNull(o.Zone);
            Assert.Less(k.HitPoints.Current, hp, "it attacks when it appears");
            hp = k.HitPoints.Current;
            var s = new DnD4e.Core.Play.CombatSession(g, new[] { w, k }, new Rolls(10, 20, 1), new Dictionary<string, DnD4e.Core.Play.ICombatDecisions>
            {
                [Scenario.PartySide] = new DnD4e.Core.Play.TacticalAI(),
                [Scenario.MonsterSide] = new ScriptedDecisions(),
            });
            s.Start();
            s.RunTurn();
            var log = string.Join("\n", s.Log);
            StringAssert.Contains("W sustains the sword of force", log);
            StringAssert.Contains("W's sword of force attacks K", log);
        }

        [Test]
        public void SpiritualWeapon_MarksTheTargetForAlliesMovesToAnotherEnemyAndAttacksWhenSustained()
        {
            var g = new BattleGrid(14, 14);
            var c = Hero(g, "example-cleric", "C", 1, 1);
            var ally = Hero(g, "example-fighter", "F", 4, 3);
            var k = Kobold(g, "K", 5, 3);
            var k2 = Kobold(g, "K2", 9, 6);
            var p = Learn(c, "cleric-spiritual-weapon");
            var z = Zone("cleric-spiritual-weapon");
            Assert.IsTrue(z.Conjuration && z.OccupiesTarget && z.AlliesCombatAdvantage && z.MoveToEnemySquare && z.SustainRepeatsAttack);
            Assert.AreEqual(10, z.MoveDistance);
            Assert.IsFalse(AttackContext.HasCombatAdvantage(g, ally, k, AttackKind.Melee), "not before the weapon appears");
            int hp = k.HitPoints.Current;
            var o = PowerResolver.Resolve(g, c, p, new[] { k }, new Rolls(19), new TestChoices(), "someone else");
            Assert.IsTrue(o.Used, o.Reason);
            Assert.IsNotNull(o.Zone);
            Assert.Less(k.HitPoints.Current, hp);
            Assert.AreEqual(g.SpaceOf(k).Origin, o.Zone.Area.Origin, "it appears in the target's square");
            Assert.IsTrue(AttackContext.HasCombatAdvantage(g, ally, k, AttackKind.Melee), "allies have combat advantage against the target");
            Assert.IsFalse(AttackContext.HasCombatAdvantage(g, c, k, AttackKind.Ranged), "the cleric doesn't");
            Assert.IsFalse(AttackContext.HasCombatAdvantage(g, ally, k2, AttackKind.Melee));
            // Move: only into another enemy's square.
            Assert.AreEqual(new[] { g.SpaceOf(k2).Origin }, Zones.MoveDestinations(g, o.Zone).ToArray());
            Assert.IsNull(Zones.Move(g, o.Zone, g.SpaceOf(k2).Origin));
            Assert.IsTrue(AttackContext.HasCombatAdvantage(g, ally, k2, AttackKind.Melee));
            Assert.IsFalse(AttackContext.HasCombatAdvantage(g, ally, k, AttackKind.Melee));
        }

        [Test]
        public void SpiritualWeapon_RepeatsItsAttackWhenSustained()
        {
            var g = new BattleGrid(12, 12);
            var c = Hero(g, "example-cleric", "C", 1, 1);
            var k = Kobold(g, "K", 5, 1);
            var p = Learn(c, "cleric-spiritual-weapon");
            var o = PowerResolver.Resolve(g, c, p, new[] { k }, new Rolls(19), new TestChoices(), "someone else");
            Assert.IsNotNull(o.Zone);
            var s = new DnD4e.Core.Play.CombatSession(g, new[] { c, k }, new Rolls(10, 20, 1), new Dictionary<string, DnD4e.Core.Play.ICombatDecisions>
            {
                [Scenario.PartySide] = new DnD4e.Core.Play.TacticalAI(),
                [Scenario.MonsterSide] = new ScriptedDecisions(),
            });
            s.Start();
            s.RunTurn();
            var log = string.Join("\n", s.Log);
            StringAssert.Contains("C sustains the spiritual weapon", log);
            StringAssert.Contains("C's spiritual weapon attacks K", log);
        }

        [Test]
        public void TheComputerCanUseAZonePowerOnAGroupWithoutTrouble()
        {
            var g = new BattleGrid(14, 14);
            var w = Hero(g, "example-wizard", "W", 1, 6);
            Learn(w, "wizard-stinking-cloud");
            Learn(w, "wizard-web");
            var ks = new[] { Kobold(g, "K1", 8, 6), Kobold(g, "K2", 9, 6), Kobold(g, "K3", 8, 7), Kobold(g, "K4", 9, 7) };
            var s = new DnD4e.Core.Play.CombatSession(g, new[] { w }.Concat(ks), new Rolls(15), new Dictionary<string, DnD4e.Core.Play.ICombatDecisions>
            {
                [Scenario.PartySide] = new DnD4e.Core.Play.TacticalAI(),
                [Scenario.MonsterSide] = new ScriptedDecisions(),
            });
            s.Start();
            s.RunTurn();
            var log = string.Join("\n", s.Log);
            Assert.IsTrue(log.Contains("W uses Stinking Cloud") || log.Contains("W uses Web"), log);
            Assert.IsNotEmpty(g.Zones, "the power left its zone behind");
        }

        [Test]
        public void ADamagingZoneDoesNotChangeTheLevelOneZones()
        {
            // Cloud of daggers still damages on entering as well as at the start of the turn, allies included.
            var daggers = Zone("wizard-cloud-of-daggers");
            Assert.IsFalse(daggers.DamageAtStartOnly || daggers.DamageEnemiesOnly);
            Assert.AreEqual(Obscurement.None, daggers.Obscured);
        }

        private static int Mod(Combatant c, Ability a) => c.AbilityModifier(a);
    }
}
