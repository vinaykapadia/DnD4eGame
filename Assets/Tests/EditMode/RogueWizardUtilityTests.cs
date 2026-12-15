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
    /// The PHB level 2-10 rogue and wizard powers that hide, disguise and ward (knockout, walking wounded, clever riposte, deadly
    /// positioning, fleeting ghost, chameleon, certain freedom, shadow stride, invisibility, blur, mirror image, resistance) and
    /// fighter get over here. Ref: rogue.md PHB pp. 119-122; wizard_part1of2.md PHB pp. 162-164; fighter.md PHB p. 78.
    /// </summary>
    public class RogueWizardUtilityTests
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

        private static Combatant Rogue(BattleGrid g, int x, int y)
        {
            var r = Hero(g, "example-rogue", "R", x, y);
            return r;
        }

        // ---------------------------------------------------------------- Knockout

        [Test]
        public void Knockout_HitKnocksTheTargetUnconscious_AndDamageWakesIt()
        {
            var g = new BattleGrid(12, 12);
            var r = Rogue(g, 3, 3);
            var k = Kobold(g, "K", 4, 3);
            Use(g, r, "rogue-knockout", new Dial(20), null, k);
            Assert.IsTrue(k.Conditions.Has(Condition.Unconscious), "knocked unconscious (save ends)");
            Assert.IsTrue(k.Conditions.Has(Condition.Helpless));
            Assert.IsTrue(k.Conditions.Has(Condition.Prone), "an unconscious creature falls prone");
            var effect = k.Effects.Single(e => e.Conditions.Contains(Condition.Unconscious));
            Assert.AreEqual(DurationKind.SaveEnds, effect.Duration);
            k.TakeDamage(new DamageInstance(1, DamageTypes.None));
            Assert.IsFalse(k.Conditions.Has(Condition.Unconscious), "any damage wakes it");
        }

        [Test]
        public void Knockout_MissDazesTheTarget()
        {
            var g = new BattleGrid(12, 12);
            var r = Rogue(g, 3, 3);
            var k = Kobold(g, "K", 4, 3);
            Use(g, r, "rogue-knockout", new Dial(1), null, k);
            Assert.IsFalse(k.Conditions.Has(Condition.Unconscious));
            Assert.IsTrue(k.Conditions.Has(Condition.Dazed), "half damage and dazed until the end of the rogue's next turn");
        }

        // ---------------------------------------------------------------- Walking wounded

        [Test]
        public void WalkingWounded_TheTargetFallsProneAfterMovingFarInOneAction()
        {
            var g = new BattleGrid(14, 14);
            var r = Rogue(g, 1, 1);
            var k = Kobold(g, "K", 2, 1);
            Use(g, r, "rogue-walking-wounded", new Dial(20), null, k);
            Assert.IsTrue(k.Conditions.Has(Condition.Prone), "knocked prone");
            Assert.IsTrue(k.Effects.Any(e => e.FallsProneIfMovesFar));
            k.SetProne(false);
            var (s, party, monsters) = Session(g, new Dial(5, 1, 20), r, k);
            s.Start();
            Assert.AreEqual(k, s.Encounter.Initiative.Order[0]);
                        Assert.AreEqual(5, k.Speed);
            monsters.Commands.Enqueue(CombatCommand.Move(new[] { new GridPos(3, 1), new GridPos(4, 1) }, MoveMode.Walk));
            s.RunTurn();
            Assert.IsFalse(k.Conditions.Has(Condition.Prone), "2 squares isn't more than half of 5");
            party.Commands.Enqueue(CombatCommand.EndTurn());
            s.RunTurn();
            monsters.Commands.Enqueue(CombatCommand.Move(new[] { new GridPos(5, 1), new GridPos(6, 1), new GridPos(7, 1) }, MoveMode.Walk));
            s.RunTurn();
            Assert.IsTrue(k.Conditions.Has(Condition.Prone), "3 squares is more than half of 5\n" + string.Join("\n", s.Log));
        }

        // ---------------------------------------------------------------- Clever riposte

        [Test]
        public void CleverRiposte_AttackingTheRogueCostsDamage_AndTheRogueShifts()
        {
            var g = new BattleGrid(12, 12);
            var r = Rogue(g, 3, 3);
            var k = Kobold(g, "K", 4, 3);
            Use(g, r, "rogue-clever-riposte", new Dial(20), null, k);
            var hook = k.Effects.Single(e => e.Hook == EffectHook.DamagedWhenAttacksHookCreature);
            int dex = r.AbilityModifier(Ability.Dexterity);
            Assert.AreEqual(dex, hook.HookFlat);
            Assert.AreEqual(DurationKind.EndOfEncounter, hook.Duration);
            k.HitPoints.Heal(100);
            int before = k.HitPoints.Current;
            var (s, party, monsters) = Session(g, new Dial(1, 1, 20), r, k);
            s.Start();
            party.Shift = (m, d) => new[] { new GridPos(2, 3) };
            Assert.AreEqual(k, s.Encounter.Initiative.Order[0]);
            monsters.Commands.Enqueue(CombatCommand.Power(k.MeleeBasicAttack.Id, r));
            s.RunTurn();
            Assert.AreEqual(before - dex, k.HitPoints.Current, "the attacker takes the rogue's Dexterity modifier\n" + string.Join("\n", s.Log) + "\nrefused: " + string.Join("; ", monsters.Refusals));
            Assert.AreEqual(new GridPos(2, 3), g.PositionOf(r), "the rogue shifts 1 square as an immediate reaction");
            Assert.IsFalse(r.ImmediateActionAvailable);
        }

        // ---------------------------------------------------------------- Deadly positioning

        [Test]
        public void DeadlyPositioning_SlidesTheTargetThenAttacks_AndSlidesItBeforeLaterMeleeAttacks()
        {
            var g = new BattleGrid(12, 12);
            var r = Rogue(g, 5, 5);
            var k = Kobold(g, "K", 6, 5);
            var party = new ScriptedDecisions();
            // Slide 3 squares around the rogue to another square next to it.
            party.Forced = (t, kind, d) => new[] { new GridPos(7, 6), new GridPos(6, 7), new GridPos(5, 6) };
            var p = Learn(r, "rogue-deadly-positioning");
            var outcome = PowerResolver.Resolve(g, r, p, new[] { k }, new Dial(20), party, r.Id);
            Assert.IsTrue(outcome.Used, outcome.Reason);
            Assert.AreEqual(new GridPos(5, 6), g.PositionOf(k), "slid 3 squares to a square adjacent to the rogue, then attacked");
            Assert.IsTrue(outcome.Targets.Single().Roll != null, "and the attack was made");
            var hook = r.Effects.Single(e => e.Hook == EffectHook.SlidesTargetBeforeMeleeAttack);
            Assert.AreEqual(k.Id, hook.HookCreatureId);
            // A later melee attack: the target is slid 1 square first (it has to stay next to the rogue).
            k.HitPoints.Heal(100);
            var (s, partyS, _) = Session(g, new Dial(5, 20, 1), r, k);
            s.Start();
            partyS.Forced = (t, kind, d) => new[] { new GridPos(4, 6) };
            partyS.Commands.Enqueue(CombatCommand.Power(r.MeleeBasicAttack.Id, k));
            s.RunTurn();
            Assert.AreEqual(new GridPos(4, 6), g.PositionOf(k), "slid 1 square before the attack\n" + string.Join("\n", s.Log));
        }

        // ---------------------------------------------------------------- Fleeting ghost, shadow stride, chameleon

        private static void Darken(BattleGrid g, GridRect area) => g.SetTerrain(area, t => { t.Obscured = Obscurement.Total; return t; });

        [Test]
        public void FleetingGhost_MovesThenHidesWithoutThePenalty()
        {
            var g = new BattleGrid(14, 8);
            var r = Rogue(g, 1, 3);
            var k = Kobold(g, "K", 12, 3);
            Darken(g, new GridRect(6, 3, 1, 1));
            Learn(r, "rogue-fleeting-ghost");
            var (s, party, _) = Session(g, new Dial(18, 20, 1), r, k);
            s.Start();
            Assert.AreEqual(r, s.Encounter.Initiative.Order[0]);
            party.Maneuver = (m, d, before) => Enumerable.Range(2, 5).Select(x => new GridPos(x, 3)).ToList(); // 5 squares: more than 2
            party.Commands.Enqueue(CombatCommand.Power("rogue-fleeting-ghost"));
            s.RunTurn();
            Assert.AreEqual(new GridPos(6, 3), g.PositionOf(r));
            Assert.IsTrue(Stealth.IsHiddenFrom(r, k), "no -5 for the move: the check beat the kobold's passive Perception\n" + string.Join("\n", s.Log));
            Assert.IsTrue(s.Log.Any(l => l.Contains("tries to hide") && !l.Contains("for moving")), "no penalty for moving");
        }

        [Test]
        public void ShadowStride_NeedsHiding_ThenMovesToCoverStayingHidden()
        {
            var g = new BattleGrid(14, 8);
            var r = Rogue(g, 1, 3);
            var k = Kobold(g, "K", 12, 3);
            Darken(g, new GridRect(1, 3, 1, 1));
            Darken(g, new GridRect(6, 3, 1, 1));
            Learn(r, "rogue-shadow-stride");
            var (s, party, _) = Session(g, new Dial(18, 20, 1), r, k);
            s.Start();
            party.Maneuver = (m, d, before) => Enumerable.Range(2, 5).Select(x => new GridPos(x, 3)).ToList();
            party.Commands.Enqueue(CombatCommand.Power("rogue-shadow-stride"));
            s.RunTurn();
            Assert.IsTrue(party.Refusals.Any(x => x.Contains("must be hidden")), "not hidden yet: " + string.Join("; ", party.Refusals));
            Assert.AreEqual(new GridPos(1, 3), g.PositionOf(r));
            // Hiding first, then striding to the other dark square.
            party.Refusals.Clear();
            var (s2, party2, _) = Session(g, new Dial(18, 20, 1), r, k);
            s2.Start();
            party2.Maneuver = party.Maneuver;
            party2.Commands.Enqueue(CombatCommand.Hide(new List<GridPos>()));
            s2.RunTurn();
            Assert.IsTrue(Stealth.IsHiddenFrom(r, k), "hidden\n" + string.Join("\n", s2.Log));
            s2.RunTurn(); // the kobold
            party2.Commands.Enqueue(CombatCommand.Power("rogue-shadow-stride"));
            s2.RunTurn();
            Assert.AreEqual(new GridPos(6, 3), g.PositionOf(r), string.Join("\n", s2.Log));
            Assert.IsTrue(Stealth.IsHiddenFrom(r, k), "still hidden after the stride");
        }

        [Test]
        public void ShadowStride_RefusesASquareWithNoCoverOrConcealment()
        {
            var g = new BattleGrid(14, 8);
            var r = Rogue(g, 1, 3);
            var k = Kobold(g, "K", 12, 3);
            Darken(g, new GridRect(1, 3, 1, 1));
            k.AddEffect(new Effect(Stealth.EffectName, r.Id, DurationKind.UntilRemoved) { CannotSeeId = r.Id, HiddenStealth = 15 }, null);
            Learn(r, "rogue-shadow-stride");
            var (s, party, _) = Session(g, new Dial(18, 20, 1), r, k);
            s.Start();
            party.Maneuver = (m, d, before) => new[] { new GridPos(2, 3), new GridPos(3, 3) };
            party.Commands.Enqueue(CombatCommand.Power("rogue-shadow-stride"));
            s.RunTurn();
            Assert.AreEqual(new GridPos(1, 3), g.PositionOf(r), "it needs a square with cover or concealment");
            Assert.IsTrue(s.Log.Any(l => l.Contains("needs a square with cover or concealment")));
        }

        [Test]
        public void Chameleon_AHiderThatLosesCoverCanStayHiddenUntilTheEndOfItsNextTurn()
        {
            var g = new BattleGrid(14, 8);
            var r = Rogue(g, 1, 3);
            var k = Kobold(g, "K", 12, 3);
            Learn(r, "rogue-chameleon");
            k.AddEffect(new Effect(Stealth.EffectName, r.Id, DurationKind.UntilRemoved) { CannotSeeId = r.Id, HiddenStealth = 10 }, null);
            var (s, party, monsters) = Session(g, new Dial(18, 1, 20), r, k);
            s.Start();
            Assert.AreEqual(k, s.Encounter.Initiative.Order[0]);
            // The kobold acts; the rogue has no cover or concealment against it, so the rogue is offered chameleon.
            monsters.Commands.Enqueue(CombatCommand.Move(new[] { new GridPos(11, 3) }));
            s.RunTurn();
            Assert.IsTrue(party.Offers.Any(o => o.Power.Id == "rogue-chameleon"), "offered");
            var e = k.Effects.SingleOrDefault(x => x.HiddenStealth != null);
            Assert.IsNotNull(e, "still hidden\n" + string.Join("\n", s.Log));
            Assert.AreEqual(1, e.ChameleonTurns);
            Assert.IsFalse(r.ImmediateActionAvailable);
            // The end of the rogue's turn with no cover: noticed.
            party.Commands.Enqueue(CombatCommand.EndTurn());
            s.RunTurn();
            Assert.IsFalse(Stealth.IsHiddenFrom(r, k), "it automatically notices the rogue\n" + string.Join("\n", s.Log));
        }

        [Test]
        public void WithoutChameleon_LosingCoverEndsHiding()
        {
            var g = new BattleGrid(14, 8);
            var r = Rogue(g, 1, 3);
            var k = Kobold(g, "K", 12, 3);
            k.AddEffect(new Effect(Stealth.EffectName, r.Id, DurationKind.UntilRemoved) { CannotSeeId = r.Id, HiddenStealth = 10 }, null);
            var log = Stealth.Check(g, new[] { r, k });
            Assert.IsFalse(Stealth.IsHiddenFrom(r, k));
            Assert.IsTrue(log.Any(l => l.Contains("no cover or concealment")));
        }

        // ---------------------------------------------------------------- Certain freedom

        [Test]
        public void CertainFreedom_EndsEveryGrabOnTheRogue()
        {
            var g = new BattleGrid(12, 12);
            var r = Rogue(g, 3, 3);
            var k = Kobold(g, "K", 4, 3);
            Grabs.Grab(k, r, 0, k.Id);
            Assert.IsTrue(r.Conditions.Has(Condition.Grabbed));
            Use(g, r, "rogue-certain-freedom", new Dial(10), null);
            Assert.IsFalse(r.Conditions.Has(Condition.Grabbed));
        }

        // ---------------------------------------------------------------- Invisibility

        [Test]
        public void Invisibility_EnemiesCantSeeTheTarget_UntilItAttacks()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-wizard", "W", 2, 2);
            var r = Rogue(g, 3, 3);
            var k = Kobold(g, "K", 4, 3);
            Learn(w, "wizard-invisibility");
            var (s, party, monsters) = Session(g, new Dial(10, 20, 15, 1), w, r, k);
            s.Start();
            Assert.AreEqual(w, s.Encounter.Initiative.Order[0]);
            party.Commands.Enqueue(CombatCommand.Power("wizard-invisibility", r));
            s.RunTurn();
            Assert.IsFalse(k.CanSeeCreature(r), "invisible\n" + string.Join("\n", s.Log));
            Assert.IsTrue(k.CanSeeCreature(w), "only the target");
            Assert.AreEqual(ConcealmentLevel.Total, Targeting.Concealment(g, k, r, AttackKind.Melee));
            // The rogue attacks: it becomes visible.
            Assert.AreEqual(r, s.Encounter.Initiative.Order[1]);
            party.Commands.Enqueue(CombatCommand.Power(r.MeleeBasicAttack.Id, k));
            s.RunTurn();
            Assert.IsTrue(k.CanSeeCreature(r), "visible again\n" + string.Join("\n", s.Log));
        }

        [Test]
        public void Invisibility_LastsUntilTheEndOfTheWizardsNextTurn_UnlessSustained()
        {
            foreach (bool sustain in new[] { false, true })
            {
                var g = new BattleGrid(12, 12);
                var w = Hero(g, "example-wizard", "W", 2, 2);
                var r = Rogue(g, 3, 3);
                var k = Kobold(g, "K", 9, 9);
                Learn(w, "wizard-invisibility");
                var (s, party, _) = Session(g, new Dial(10, 20, 15, 1), w, r, k);
                s.Start();
                party.Commands.Enqueue(CombatCommand.Power("wizard-invisibility", r));
                s.RunTurn(); // W
                s.RunTurn(); // R
                s.RunTurn(); // K
                Assert.IsFalse(k.CanSeeCreature(r), "still invisible in the next round, before the wizard's turn");
                if (sustain) party.Commands.Enqueue(CombatCommand.SustainEffect("wizard-invisibility"));
                s.RunTurn(); // W's next turn
                Assert.AreEqual(sustain, !k.CanSeeCreature(r), sustain ? "sustained: still invisible\n" + string.Join("\n", s.Log) : "lapsed at the end of the wizard's next turn");
            }
        }

        // ---------------------------------------------------------------- Blur

        [Test]
        public void Blur_PlusTwoToAllDefenses_AndFarEnemiesCantSeeTheWizard()
        {
            var g = new BattleGrid(14, 8);
            var w = Hero(g, "example-wizard", "W", 2, 3);
            var near = Kobold(g, "Near", 6, 3);
            var far = Kobold(g, "Far", 7, 3);
            int ac = w.Defense(DefenseKind.AC), will = w.Defense(DefenseKind.Will);
            Use(g, w, "wizard-blur", new Dial(10), null);
            Assert.AreEqual(ac + 2, w.Defense(DefenseKind.AC));
            Assert.AreEqual(will + 2, w.Defense(DefenseKind.Will));
            Assert.AreNotEqual(ConcealmentLevel.Total, Targeting.Concealment(g, near, w, AttackKind.Ranged), "4 squares away: seen");
            Assert.AreEqual(ConcealmentLevel.Total, Targeting.Concealment(g, far, w, AttackKind.Ranged), "5 squares away: can't see the wizard");
            Assert.AreEqual(ConcealmentLevel.None, Targeting.Concealment(g, w, far, AttackKind.Ranged), "allies and the wizard itself still see");
        }

        // ---------------------------------------------------------------- Mirror image

        [Test]
        public void MirrorImage_PlusSixToAC_LessTwoWithEachMiss_AndEndsAtZero()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-wizard", "W", 3, 3);
            var k = Kobold(g, "K", 4, 3);
            int ac = w.Defense(DefenseKind.AC);
            Use(g, w, "wizard-mirror-image", new Dial(10), null);
            Assert.AreEqual(ac + 6, w.Defense(DefenseKind.AC));
            var mba = k.MeleeBasicAttack;
            for (int i = 1; i <= 3; i++)
            {
                PowerResolver.Resolve(g, k, mba, new[] { w }, new Dial(1), null, k.Id); // a natural 1 misses
                Assert.AreEqual(ac + 6 - 2 * i, w.Defense(DefenseKind.AC), $"after {i} misses");
            }
            Assert.IsFalse(w.Effects.Any(e => e.ImagesLeft > 0), "the images are gone");
            Assert.AreEqual(ac, w.Defense(DefenseKind.AC));
        }

        [Test]
        public void MirrorImage_AHitLeavesTheImagesAlone()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-wizard", "W", 3, 3);
            var k = Kobold(g, "K", 4, 3);
            Use(g, w, "wizard-mirror-image", new Dial(10), null);
            PowerResolver.Resolve(g, k, k.MeleeBasicAttack, new[] { w }, new Dial(20), null, k.Id);
            Assert.AreEqual(3, w.Effects.Single(e => e.ImagesLeft > 0).ImagesLeft);
        }

        // ---------------------------------------------------------------- Resistance

        [Test]
        public void Resistance_TheChosenTypeIsResisted_ByLevelPlusIntelligence()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-wizard", "W", 3, 3);
            var f = Hero(g, "example-fighter", "F", 4, 3);
            var party = new ScriptedDecisions();
            party.Option = options => options.ToList().IndexOf("fire");
            Use(g, w, "wizard-resistance", new Dial(10), party, f);
            int resist = w.Level + w.AbilityModifier(Ability.Intelligence);
            var effect = f.Effects.Single(e => e.ResistAmount > 0);
            Assert.AreEqual(resist, effect.ResistAmount);
            Assert.AreEqual(DamageTypes.Fire, effect.ResistTypes);
            Assert.AreEqual(DurationKind.EndOfEncounter, effect.Duration);
            var fire = f.TakeDamage(new DamageInstance(10, DamageTypes.Fire));
            Assert.AreEqual(10 - resist, fire.Final);
            var cold = f.TakeDamage(new DamageInstance(10, DamageTypes.Cold));
            Assert.AreEqual(10, cold.Final, "another type isn't resisted");
            var plain = f.TakeDamage(new DamageInstance(10, DamageTypes.None));
            Assert.AreEqual(10, plain.Final);
        }

        // ---------------------------------------------------------------- Levitate, get over here

        [Test]
        public void Levitate_IsUsableAndDoesNothingOnAFlatGrid()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-wizard", "W", 3, 3);
            var outcome = Use(g, w, "wizard-levitate", new Dial(10), null);
            Assert.IsTrue(outcome.Log.Lines.Any(l => l.Contains("no effect in a fight")));
        }

        [Test]
        public void GetOverHere_SlidesAnAllyUpTo2SquaresToASquareNextToTheFighter()
        {
            var g = new BattleGrid(12, 12);
            var f = Hero(g, "example-fighter", "F", 5, 5);
            var ally = Hero(g, "example-wizard", "W", 6, 5);
            var party = new ScriptedDecisions();
            party.Forced = (t, kind, d) => new[] { new GridPos(6, 4), new GridPos(5, 4) };
            var p = Learn(f, "fighter-get-over-here");
            var outcome = PowerResolver.Resolve(g, f, p, new[] { ally }, new Dial(10), party, f.Id);
            Assert.IsTrue(outcome.Used, outcome.Reason);
            Assert.AreEqual(new GridPos(5, 4), g.PositionOf(ally), string.Join("\n", outcome.Log.Lines));
        }
    }
}
