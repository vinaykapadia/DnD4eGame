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
    /// Zones and conjurations (Brief 08 step 5). Ref: Docs/RulesCorpus/02_combat_and_conditions.md §5 "Conjuration (RC
    /// p. 117)", "Zone (RC p. 121)", §8 "Durations" (Sustain); 04_character_creation_and_classes/03_classes_arcane/
    /// wizard_part1of2.md (Cloud of Daggers, Icy Terrain, Flaming Sphere, Freezing Cloud); 04_divine/cleric.md (Guardian of Faith).
    /// </summary>
    public class ZoneTests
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

        private static PowerOutcome UseArea(BattleGrid g, Combatant user, string power, GridPos centre, IRandomProvider random)
        {
            var p = Learn(user, power);
            var area = PowerResolver.AreaChoices(g, user, p).First(a => a.X == centre.X - p.Range.Size && a.Y == centre.Y - p.Range.Size);
            var o = PowerResolver.Resolve(g, user, p, PowerResolver.AreaTargets(g, user, p, area), random, new TestChoices(), user.Id,
                new ResolveOptions { Area = area });
            Assert.IsTrue(o.Used, o.Reason);
            return o;
        }

        private static int Mod(Combatant c, Ability a) => c.AbilityModifier(a);

        /// <summary>PHB2 bard and sorcerer first-level powers whose effects are not built (see memory note phb2-classes).</summary>
        private static readonly string[] Phb2HiddenLevelOne =
            { "bard-echoes-of-the-guardian", "bard-slayer-s-song", "sorcerer-explosive-pyre", "sorcerer-chromatic-orb" };

        [Test]
        public void EveryPhbPowerIsSupported() =>
            Assert.IsEmpty(Lib.Powers.Where(p => p.Unsupported != null && p.Level <= 1 && p.Id != "invoker-summon-angel-of-fire" /* a summoned angel that takes commands is not built */
                && !Phb2HiddenLevelOne.Contains(p.Id)).Select(p => $"{p.Id}: {p.Unsupported}"));

        [Test]
        public void TheZonesAreReadFromTheirText()
        {
            ZoneDefinition Zone(string id) => Lib.Power(id).Effect.Single(s => s.Kind == StepKind.Zone).Zone;
            var daggers = Zone("wizard-cloud-of-daggers");
            Assert.IsFalse(daggers.Conjuration);
            Assert.AreEqual(ZoneLasts.EndOfYourNextTurn, daggers.Lasts);
            Assert.IsTrue(daggers.DismissAsMinor && daggers.OncePerTurn);
            Assert.AreEqual(Ability.Wisdom, daggers.EnterOrStartDamage.Ability);
            Assert.AreEqual(1, daggers.DamageMinimum);
            Assert.IsTrue(Zone("wizard-icy-terrain").DifficultTerrain);
            Assert.AreEqual(5, Zone("wizard-freezing-cloud").EnterOrStartDamage.Flat);
            var sphere = Zone("wizard-flaming-sphere");
            Assert.IsTrue(sphere.Conjuration && sphere.AttacksWhenCreated);
            Assert.AreEqual(ZoneLasts.Sustained, sphere.Lasts);
            Assert.AreEqual(PowerAction.Minor, sphere.SustainAction);
            Assert.AreEqual(PowerAction.Standard, sphere.AttackAction);
            Assert.AreEqual(6, sphere.MoveDistance);
            Assert.AreEqual("1d4", sphere.StartAdjacentDamage.Dice);
            Assert.IsTrue(Lib.Power("wizard-flaming-sphere").Target.AdjacentToConjuration);
            var guardian = Zone("cleric-guardian-of-faith");
            Assert.AreEqual(ZoneLasts.Encounter, guardian.Lasts);
            Assert.IsTrue(guardian.MoveOncePerRound && guardian.PassThrough);
            Assert.AreEqual(3, guardian.MoveDistance);
            Assert.AreEqual(DefenseKind.Fortitude, guardian.EndAdjacentAttack.Defense);
            Assert.AreEqual(TargetKind.None, Lib.Power("cleric-guardian-of-faith").Target.Kind);
        }

        [Test]
        public void IcyTerrain_IsDifficultTerrainUntilTheEndOfYourNextTurn()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-wizard", "W", 1, 1);
            var k = Kobold(g, "K", 6, 6);
            var o = UseArea(g, w, "wizard-icy-terrain", new GridPos(6, 6), new Rolls(15));
            Assert.IsNotNull(o.Zone);
            Assert.IsTrue(g[new GridPos(5, 5)].Difficult && g[new GridPos(7, 7)].Difficult);
            Assert.IsFalse(g[new GridPos(4, 4)].Difficult);
            Assert.IsEmpty(Zones.OwnerTurnEnds(g, w), "lasts past the end of this turn");
            Zones.TurnStarts(g, w, new Rolls(1));
            Assert.IsNotEmpty(Zones.OwnerTurnEnds(g, w), "ends at the end of the next turn");
            Assert.IsFalse(g[new GridPos(5, 5)].Difficult);
        }

        [Test]
        public void CloudOfDaggers_DamagesOnEnteringOrStartingThere_OncePerTurn()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-wizard", "W", 1, 1);
            var k = Kobold(g, "K", 6, 6);
            UseArea(g, w, "wizard-cloud-of-daggers", new GridPos(6, 6), new Rolls(1));
            int damage = Math.Max(1, Mod(w, Ability.Wisdom));

            int hp = k.HitPoints.Current;
            Zones.TurnStarts(g, k, new Rolls(1));
            Assert.AreEqual(hp - damage, k.HitPoints.Current, "starts its turn there");
            // Steps out and back in during the same turn: no more damage.
            g.Place(k, new GridPos(7, 6));
            Zones.CheckEntered(g, new Rolls(1));
            g.Place(k, new GridPos(6, 6));
            Zones.CheckEntered(g, new Rolls(1));
            Assert.AreEqual(hp - damage, k.HitPoints.Current, "once per turn");

            // Another kobold walks through it on a later turn.
            g.Place(k, new GridPos(9, 9));
            var k2 = Kobold(g, "K2", 5, 6);
            Zones.CheckEntered(g, new Rolls(1));
            Zones.TurnStarts(g, k2, new Rolls(1));
            g.Place(k2, new GridPos(7, 6));
            int hp2 = k2.HitPoints.Current;
            Zones.CheckEntered(g, new Rolls(1), k2, new[] { new GridPos(6, 6), new GridPos(7, 6) });
            Assert.AreEqual(hp2 - damage, k2.HitPoints.Current, "passing through counts as entering");
        }

        [Test]
        public void FreezingCloud_FiveColdDamage()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-wizard", "W", 1, 1);
            var k = Kobold(g, "K", 6, 6);
            UseArea(g, w, "wizard-freezing-cloud", new GridPos(7, 7), new Rolls(1));
            int hp = k.HitPoints.Current;
            Zones.TurnStarts(g, k, new Rolls(1));
            Assert.AreEqual(hp - 5, k.HitPoints.Current);
        }

        [Test]
        public void FlamingSphere_AppearsNextToItsTargetAndAttacksFromThere()
        {
            var g = new BattleGrid(14, 12);
            var w = Hero(g, "example-wizard", "W", 1, 1);
            var k = Kobold(g, "K", 9, 1);
            var p = Learn(w, "wizard-flaming-sphere");
            Assert.IsNull(PowerResolver.CheckUse(g, w, p, new[] { k }), "the sphere can appear next to it, 10 squares away");
            Assert.IsNotNull(PowerResolver.CheckUse(g, w, p, new[] { Kobold(g, "Far", 13, 11) }), "no square in range next to it");
            var o = PowerResolver.Resolve(g, w, p, new[] { k }, new Rolls(18), new TestChoices(), w.Id);
            Assert.IsTrue(o.Used, o.Reason);
            Assert.IsNotNull(o.Zone);
            Assert.IsTrue(GridGeometry.Adjacent(o.Zone.Area, g.SpaceOf(k)));
            Assert.IsTrue(o.Targets[0].Hit, o.ToString());
            Assert.IsTrue(o.ProvokedOpportunityAttacks.Count == 0);

            int hp = k.HitPoints.Current;
            Zones.TurnStarts(g, k, new Rolls(3));
            Assert.AreEqual(hp - (3 + Mod(w, Ability.Intelligence)), k.HitPoints.Current, "starts its turn next to the sphere");
        }

        [Test]
        public void FlamingSphere_EndsWhenNotSustained()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-wizard", "W", 1, 1);
            var k = Kobold(g, "K", 4, 1);
            var o = PowerResolver.Resolve(g, w, Learn(w, "wizard-flaming-sphere"), new[] { k }, new Rolls(2), new TestChoices(), w.Id);
            Assert.IsEmpty(Zones.OwnerTurnEnds(g, w), "it lasts through the turn it appears");
            Zones.TurnStarts(g, w, new Rolls(1));
            Assert.IsTrue(o.Zone.CanSustain);
            o.Zone.Sustain();
            Assert.IsEmpty(Zones.OwnerTurnEnds(g, w));
            Zones.TurnStarts(g, w, new Rolls(1));
            Assert.IsNotEmpty(Zones.OwnerTurnEnds(g, w));
            Assert.IsEmpty(g.Zones);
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
        public void FlamingSphere_SustainMoveAndAttackAgain()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-wizard", "W", 1, 1);
            var k = Kobold(g, "K", 5, 1);
            Learn(w, "wizard-flaming-sphere");
            var spare = Kobold(g, "K9", 11, 11); // keeps the fight going
            var (s, party, monsters) = Session(g, new Rolls(15, 20, 1, 1), w, k, spare);
            s.Start();
            Assert.AreEqual(w, s.Encounter.Initiative.Order[0]);
            party.Commands.Enqueue(CombatCommand.Power("wizard-flaming-sphere", k));
            s.RunTurn();
            var z = g.Zones.Single();
            Assert.AreEqual(w, z.Owner);
            s.RunTurn(); // the kobolds do nothing
            s.RunTurn();
            g.Place(k, new GridPos(9, 1));
            var to = new GridPos(8, 1);
            party.Commands.Enqueue(CombatCommand.Sustain(z));
            party.Commands.Enqueue(CombatCommand.MoveZone(z, to));
            party.Commands.Enqueue(CombatCommand.ZoneAttack(z, k));
            int hp = k.HitPoints.Current;
            s.RunTurn();
            var log = string.Join("\n", s.Log);
            Assert.IsEmpty(party.Refusals, string.Join("; ", party.Refusals) + "\n" + log);
            Assert.AreEqual(to, z.Area.Origin);
            StringAssert.Contains("W's flaming sphere attacks K", log);
            Assert.Less(k.HitPoints.Current, hp, log);
            Assert.IsTrue(g.Zones.Contains(z), "sustained\n" + log);
        }

        [Test]
        public void GuardianOfFaith_AttacksAnEnemyEndingItsTurnNextToIt()
        {
            var g = new BattleGrid(12, 12);
            var c = Hero(g, "example-cleric", "C", 1, 1);
            var k = Kobold(g, "K", 5, 1);
            var p = Learn(c, "cleric-guardian-of-faith");
            Assert.IsNull(PowerResolver.CheckUse(g, c, p, Array.Empty<Combatant>()));
            var (s, party, monsters) = Session(g, new Rolls(15, 20, 1), c, k);
            party.Square = sq => sq.Contains(new GridPos(4, 1)) ? new GridPos(4, 1) : (GridPos?)null;
            s.Start();
            party.Commands.Enqueue(CombatCommand.Power("cleric-guardian-of-faith"));
            s.RunTurn();
            var z = g.Zones.Single();
            Assert.AreEqual(new GridPos(4, 1), z.Area.Origin);
            int hp = k.HitPoints.Current;
            s.RunTurn(); // the kobold ends its turn next to the guardian
            var log = string.Join("\n", s.Log);
            StringAssert.Contains("K ends its turn next to C's guardian", log);
            Assert.Less(k.HitPoints.Current, hp, log);
            // It moves once per round, 3 squares.
            Assert.IsFalse(Zones.MoveDestinations(g, z).Contains(new GridPos(8, 1)));
            Assert.IsNull(Zones.Move(g, z, new GridPos(4, 4)));
            Assert.IsNotNull(Zones.Move(g, z, new GridPos(4, 3)), "once per round");
        }

        [Test]
        public void ZonesEndWhenTheirOwnerDies()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-wizard", "W", 1, 1);
            Kobold(g, "K", 6, 6);
            UseArea(g, w, "wizard-icy-terrain", new GridPos(6, 6), new Rolls(15));
            w.HitPoints.TakeDamage(w.HitPoints.Maximum * 3);
            Assert.AreEqual(LifeState.Dead, w.HitPoints.State);
            Assert.IsNotEmpty(Zones.Prune(g));
            Assert.IsEmpty(g.Zones);
        }

        [Test]
        public void TheComputerSustainsAndAttacksWithItsSphere()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-wizard", "W", 1, 1);
            var k = Kobold(g, "K", 5, 1);
            var p = Learn(w, "wizard-flaming-sphere");
            var o = PowerResolver.Resolve(g, w, p, new[] { k }, new Rolls(2), new TestChoices(), "someone else");
            var z = o.Zone;
            var ai = new TacticalAI();
            var s = new CombatSession(g, new[] { w, k }, new Rolls(10, 20, 1), new Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = ai,
                [Scenario.MonsterSide] = new ScriptedDecisions(),
            });
            s.Start();
            s.RunTurn();
            var log = string.Join("\n", s.Log);
            StringAssert.Contains("W sustains the flaming sphere", log);
            StringAssert.Contains("W's flaming sphere attacks K", log);
        }
    }
}
