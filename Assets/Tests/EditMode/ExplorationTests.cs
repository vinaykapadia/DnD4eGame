using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Exploration;
using DnD4e.Core.Grid;
using DnD4e.Core.Play;
using DnD4e.Core.Rules;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    /// <summary>
    /// Exploration mode (Brief 11). Refs: Docs/RulesCorpus/10_runtime/01_gm_procedure.md §4–§5;
    /// 02_combat_and_conditions.md §1 "Surprise (RC p. 191)", "Monster Readiness (DMG p. 36)", "Doors and Surprise (DMG p. 37)",
    /// "Searching the Room (DMG p. 41)"; 01_core_mechanics_and_skills.md §3 Perception, Stealth, "Difficulty Class by Level
    /// (RC p. 126)"; §6 "Rest and Recovery (RC pp. 172–173)"; 02 §11 Dying and Death.
    /// </summary>
    public class ExplorationTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;
        private const string Level = "kobold-warren";

        /// <summary>Queued numbers first, then the same number for every roll.</summary>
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

        private static List<CharacterBuild> Party(params string[] ids) =>
            (ids.Length == 0 ? new[] { "example-fighter", "example-cleric", "example-rogue", "example-wizard" } : ids)
            .Select(id => Lib.Hero(id)).ToList();

        private static ExplorationSession New(IRandomProvider random = null, params string[] heroes) =>
            new ExplorationSession(Lib, Level, Party(heroes), random ?? new Rolls(10));

        private static void Walk(ExplorationSession s, GridPos to, Combatant alone = null)
        {
            Assert.That(s.MoveTo(to, alone), Is.True, $"no way to {to}");
            for (int i = 0; i < 200 && s.IsMoving && s.State == ExplorationState.Exploring; i++) s.Step();
        }

        private static MonsterGroup Group(ExplorationSession s, string id) => s.Groups.Single(g => g.Definition.Id == id);

        private static CombatSession Fight(ExplorationSession s, IRandomProvider random)
        {
            var fight = s.BeginFight();
            var ai = new TacticalAI();
            var session = new CombatSession(fight.Grid, fight.Combatants, random, new Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = ai,
                [Scenario.MonsterSide] = new MoraleDecisions(new TacticalAI(), fight.Morale),
            });
            s.Attach(session);
            return session;
        }

        // ---- Level and clock ----

        [Test]
        public void Level_LoadsWithThePartyOnItsStartSquares()
        {
            Assert.That(Lib.Errors, Is.Empty);
            var s = New();
            Assert.That(s.Party.Count, Is.EqualTo(4));
            Assert.That(s.Grid.PositionOf(s.Party[0].Creature), Is.EqualTo(new GridPos(3, 20)));
            Assert.That(s.Groups.Count, Is.EqualTo(4));
            Assert.That(Group(s, "den-sleepers").Definition.Readiness, Is.EqualTo(Readiness.Asleep));
            Assert.That(Group(s, "store-ambush").Hidden, Is.True);
            // Doors: a closed door and an unfound secret door are walls for now.
            Assert.That(s.Grid[new GridPos(5, 15)].Blocking, Is.True);
            Assert.That(s.DoorAt(new GridPos(19, 5)), Is.Null);
        }

        [Test]
        public void Clock_StartsAtEightOnDayOne_AndRunsAMinuteASecondUnlessPaused()
        {
            var s = New();
            Assert.That(s.Clock.ToString(), Is.EqualTo("Day 1, 8:00 AM"));
            s.Tick(14);
            Assert.That(s.Clock.ToString(), Is.EqualTo("Day 1, 8:14 AM"));
            s.Paused = true;
            s.Tick(30);
            Assert.That(s.Clock.ToString(), Is.EqualTo("Day 1, 8:14 AM"));
            s.Paused = false;
            s.Tick(0.5);
            s.Tick(0.5);
            Assert.That(s.Clock.ToString(), Is.EqualTo("Day 1, 8:15 AM"));
            Assert.That(GameClock.Format(GameClock.Day + 13 * GameClock.Hour + 5 * GameClock.Minute), Is.EqualTo("Day 2, 1:05 PM"));
            Assert.That(GameClock.Format(0), Is.EqualTo("Day 1, 12:00 AM"));
        }

        [Test]
        public void DcTable_FollowsTheCorpus()
        {
            Assert.That((SkillChecks.EasyDc(1), SkillChecks.ModerateDc(1), SkillChecks.HardDc(1)), Is.EqualTo((8, 12, 19)));
            Assert.That((SkillChecks.EasyDc(5), SkillChecks.ModerateDc(5), SkillChecks.HardDc(5)), Is.EqualTo((10, 15, 22)));
            Assert.That(SkillChecks.HardDc(30), Is.EqualTo(42));
        }

        [Test]
        public void Ties_GoToTheHigherModifier()
        {
            Assert.That(SkillChecks.StaysHidden(15, 5, 14, 9), Is.True);
            Assert.That(SkillChecks.StaysHidden(14, 5, 14, 4), Is.True, "tie: perception modifier not higher");
            Assert.That(SkillChecks.StaysHidden(14, 5, 14, 6), Is.False, "tie: perception modifier higher");
            Assert.That(SkillChecks.StaysHidden(13, 9, 14, 0), Is.False);
        }

        // ---- Walking ----

        [Test]
        public void Walking_ThePartyFollowsInMarchingOrder_AndEndsOnSeparateSquares()
        {
            var s = New();
            Walk(s, new GridPos(4, 18));
            Assert.That(s.State, Is.EqualTo(ExplorationState.Exploring));
            var squares = s.Party.Select(p => s.Grid.PositionOf(p.Creature)).ToList();
            Assert.That(squares.Distinct().Count(), Is.EqualTo(4));
            Assert.That(squares[0], Is.EqualTo(new GridPos(4, 18)));
            for (int i = 1; i < 4; i++)
                Assert.That(squares.Take(i).Min(q => Math.Max(Math.Abs(q.X - squares[i].X), Math.Abs(q.Y - squares[i].Y))), Is.LessThanOrEqualTo(2));
        }

        [Test]
        public void Walking_OneHeroAlone_LeavesTheOthers()
        {
            var s = New();
            var rogue = s.Party[2].Creature;
            var before = s.Grid.PositionOf(s.Party[0].Creature);
            Walk(s, new GridPos(4, 17), rogue);
            Assert.That(s.Grid.PositionOf(rogue), Is.EqualTo(new GridPos(4, 17)));
            Assert.That(s.Grid.PositionOf(s.Party[0].Creature), Is.EqualTo(before));
        }

        // ---- Noticing ----

        [Test]
        public void HallGuards_SeeThePartyComingRoundTheCorner_NoSurprise()
        {
            var s = New();
            Walk(s, new GridPos(8, 10));
            Assert.That(s.State, Is.EqualTo(ExplorationState.Combat));
            Assert.That(s.PendingFight.Groups.Select(g => g.Definition.Id), Is.EquivalentTo(new[] { "hall-guards" }));
            Assert.That(s.PendingFight.Surprised, Is.Empty);
            Assert.That(s.IsMoving, Is.False, "the world freezes");
        }

        [Test]
        public void Sneaking_AGroupStealthCheck_AtLeastHalfMustBeatThePassivePerception()
        {
            // The den is the first group the corridor passes: asleep (−5), behind its door (+5 to Stealth), and the party
            // moved more than 2 squares (−5).
            foreach (int roll in new[] { 1, 8, 20 })
            {
                var s = New(new Rolls(roll));
                s.Sneaking = true;
                Walk(s, new GridPos(4, 13));
                var den = Group(s, "den-sleepers");
                Assert.That(den.ApproachChecked, Is.True);
                int passive = den.Members.Max(m => s.DefinitionOf(m).Perception) + 10 - 5;
                int pmod = den.Members.Max(m => s.DefinitionOf(m).Perception);
                int ok = s.Party.Count(p => SkillChecks.StaysHidden(roll + p.Skill("stealth") - 5 + 5, p.Skill("stealth"), passive, pmod));
                Assert.That(den.PartyUnheard, Is.EqualTo(ok * 2 >= 4), $"roll {roll}: {ok} of 4 beat {passive}");
                Assert.That(den.Aware, Is.EqualTo(ok * 2 < 4));
            }
        }

        [Test]
        public void NotSneaking_ReadyMonstersDontHearAnOrdinaryWalkOutOfSight()
        {
            // Passive Perception 12 against DC 20 for an ordinary walk in the open (Brief 11 §7 reading).
            var s = New();
            Walk(s, new GridPos(4, 14));
            Assert.That(Group(s, "hall-guards").ApproachChecked, Is.True);
            Assert.That(Group(s, "hall-guards").Aware, Is.False);
            Assert.That(s.State, Is.EqualTo(ExplorationState.Exploring));
        }

        [Test]
        public void SleepingKobolds_DontSeeThePartyThroughTheOpenDoor_AndAttackingFirstSurprisesThem()
        {
            var s = New();
            Walk(s, new GridPos(4, 16));
            var door = s.DoorAt(new GridPos(5, 15));
            Assert.That(door, Is.Not.Null);
            Assert.That(s.Open(door), Is.Null);
            Assert.That(s.Grid[new GridPos(5, 15)].Blocking, Is.False);
            var den = Group(s, "den-sleepers");
            Assert.That(s.State, Is.EqualTo(ExplorationState.Exploring), "asleep: they see nothing");
            Assert.That(s.UnawareInSight(), Does.Contain(den));
            Assert.That(s.AttackFirst(den), Is.True);
            Assert.That(s.PendingFight.Surprised, Is.EquivalentTo(den.Members));
            var fight = s.BeginFight();
            Assert.That(fight.Surprised, Is.EquivalentTo(den.Members));
            Assert.That(fight.Combatants.Count, Is.EqualTo(4 + den.Members.Count));
            Assert.That(fight.Grid.IsPlaced(Group(s, "hall-guards").Members[0]), Is.False, "other groups stay out of the fight");
        }

        [Test]
        public void SurpriseRound_SurprisedMonstersSitOut()
        {
            var s = New(new SeededRandomProvider(5));
            Walk(s, new GridPos(4, 16));
            s.Open(s.DoorAt(new GridPos(5, 15)));
            var den = Group(s, "den-sleepers");
            s.AttackFirst(den);
            var session = Fight(s, new SeededRandomProvider(5));
            session.Start();
            Assert.That(session.Encounter.InSurpriseRound, Is.True);
            Assert.That(den.Members.All(m => m.Conditions.Has(Condition.Surprised)), Is.True);
        }

        [Test]
        public void Ambush_HeroesWhoMissItAreSurprised()
        {
            var s = New(new Rolls(15));
            // Open the way into the store: find and unlock the secret door.
            var hall = Group(s, "hall-guards");
            foreach (var m in hall.Members.ToList()) { s.Grid.Remove(m); hall.Members.Remove(m); }
            Walk(s, new GridPos(19, 7));
            Assert.That(s.Search(), Does.Contain("secret door"));
            var door = s.DoorAt(new GridPos(19, 5));
            Assert.That(door, Is.Not.Null);
            Assert.That(door.Locked, Is.True);
            var picker = s.HeroesAt(door).OrderByDescending(p => p.Skill("thievery")).First();
            var r = s.PickLock(door, picker);
            Assert.That(r.Success, Is.EqualTo(15 + picker.SkillFor("thievery", "open-lock") >= SkillChecks.HardDc(1)), r.Text);
            if (door.Locked)
            {
                var strong = s.HeroesAt(door).OrderByDescending(p => p.Sheet.Modifier(Ability.Strength)).First();
                Assert.That(s.Force(door, strong).Success, Is.True, "15 + Strength against DC 13 for a wooden door");
            }
            else s.Open(door);
            Assert.That(door.Open, Is.True);
            if (s.State == ExplorationState.Exploring) Walk(s, new GridPos(19, 4));
            Assert.That(s.State, Is.EqualTo(ExplorationState.Combat));
            var store = Group(s, "store-ambush");
            Assert.That(s.PendingFight.Groups, Does.Contain(store));
            // The group's Stealth: d20 (15) + the lowest Stealth modifier among its members, against each passive Perception.
            int mod = store.Members.Min(m => SkillChecks.MonsterStealth(s.DefinitionOf(m)));
            Assert.That(store.AmbushResult, Is.EqualTo(15 + mod));
            foreach (var p in s.Party.Where(p => p.IsUp))
            {
                bool spots = !SkillChecks.StaysHidden(15 + mod, mod, p.PassivePerception, p.Skill("perception"));
                Assert.That(s.PendingFight.Surprised.Contains(p.Creature), Is.EqualTo(!spots), p.Creature.Id);
            }
        }

        // ---- Fights ----

        [Test]
        public void HallFight_EndsBackInExploration_WithXpInTheBank_AndTheLookoutsJoin()
        {
            var random = new SeededRandomProvider(11);
            var s = New(random);
            Walk(s, new GridPos(8, 10));
            var session = Fight(s, random);
            var result = session.RunToEnd(600);
            Assert.That(session.Log.Any(l => l.Contains("The lookouts hear the fight and join it!")), Is.True,
                string.Join("\n", session.Log.Take(40)));
            s.EndFight(session);
            if (result == CombatResult.PartyWins)
            {
                Assert.That(s.State, Is.Not.EqualTo(ExplorationState.Defeated));
                Assert.That(s.Xp, Is.GreaterThan(0));
                Assert.That(Group(s, "hall-guards").Members.Count(m => s.Grid.IsPlaced(m)), Is.EqualTo(Group(s, "hall-guards").Members.Count));
                Assert.That(s.EncountersSinceExtendedRest, Is.EqualTo(1));
                Assert.That(s.Party.Where(p => !p.IsDead).All(p => s.Grid.IsPlaced(p.Creature)), Is.True);
                Assert.That(s.Party.Where(p => !p.IsDead).All(p => !p.Creature.HitPoints.NeedsDeathSave), Is.True, "E9: nobody is left dying");
            }
            else Assert.That(s.State, Is.EqualTo(ExplorationState.Defeated));
        }

        [Test]
        public void WinningFights_AutoplayThroughTheWarren()
        {
            // Five seeds: the heroes (run by the computer) clear the warren or fall; exploration never breaks.
            for (int seed = 1; seed <= 5; seed++)
            {
                var random = new SeededRandomProvider(seed);
                var s = New(random, "example-fighter", "example-cleric", "example-rogue", "example-wizard", "example-warlord");
                foreach (var target in new[] { new GridPos(8, 10), new GridPos(20, 10), new GridPos(4, 16) })
                {
                    if (s.State == ExplorationState.Defeated) break;
                    if (s.State == ExplorationState.Exploring) s.MoveTo(target);
                    for (int i = 0; i < 300 && s.State == ExplorationState.Exploring && s.IsMoving; i++) s.Step();
                    while (s.State == ExplorationState.Combat)
                    {
                        var session = Fight(s, random);
                        session.RunToEnd(800);
                        Assert.That(session.Result, Is.Not.EqualTo(CombatResult.Ongoing), $"seed {seed}: the fight ended");
                        s.EndFight(session);
                    }
                    if (s.State == ExplorationState.Exploring && s.WhyCannotRest() == null) Assert.That(s.ShortRest(), Is.Null);
                }
            }
        }

        // ---- Morale ----

        [Test]
        public void Morale_BloodiedAndHalfTheSideDown_Flees_MinionsWhenTheLastNonMinionFalls()
        {
            var lead = MonsterFactory.Create(Lib.Monster("kobold-dragonshield"), "Dragonshield", Scenario.MonsterSide);
            var blade = MonsterFactory.Create(Lib.Monster("kobold-quickblade"), "Quickblade", Scenario.MonsterSide);
            var m1 = MonsterFactory.Create(Lib.Monster("kobold-tunneler"), "Tunneler 1", Scenario.MonsterSide);
            var m2 = MonsterFactory.Create(Lib.Monster("kobold-tunneler"), "Tunneler 2", Scenario.MonsterSide);
            var defs = new Dictionary<Combatant, MonsterDefinition>
            {
                [lead] = Lib.Monster("kobold-dragonshield"), [blade] = Lib.Monster("kobold-quickblade"),
                [m1] = Lib.Monster("kobold-tunneler"), [m2] = Lib.Monster("kobold-tunneler"),
            };
            var morale = new Morale(c => defs[c], c => false);
            morale.TookPart(new[] { lead, blade, m1, m2 });
            blade.HitPoints.TakeDamage(blade.HitPoints.Maximum / 2 + 1);
            Assert.That(morale.Check(), Is.Empty, "bloodied, but the side hasn't lost half");
            m1.HitPoints.TakeDamage(1);
            m2.HitPoints.TakeDamage(1);
            Assert.That(morale.Check().Count, Is.EqualTo(1));
            Assert.That(morale.Fleeing, Does.Contain(blade));
            Assert.That(morale.Fleeing, Has.No.Member(lead), "not bloodied");

            var n1 = MonsterFactory.Create(Lib.Monster("kobold-tunneler"), "T3", Scenario.MonsterSide);
            var boss = MonsterFactory.Create(Lib.Monster("kobold-slinger"), "Slinger", Scenario.MonsterSide);
            var d2 = new Dictionary<Combatant, MonsterDefinition> { [n1] = Lib.Monster("kobold-tunneler"), [boss] = Lib.Monster("kobold-slinger") };
            var morale2 = new Morale(c => d2[c], c => false);
            morale2.TookPart(new[] { n1, boss });
            boss.HitPoints.TakeDamage(1000);
            morale2.Check();
            Assert.That(morale2.Fleeing, Does.Contain(n1));
            var lair = new Morale(c => d2[c], c => true);
            lair.TookPart(new[] { n1, boss });
            Assert.That(lair.Check(), Is.Empty, "lair defenders fight to the end");
        }

        // ---- After the fight ----

        [Test]
        public void Aftermath_ADyingHeroKeepsTheTurnsGoing()
        {
            var s = New(new SeededRandomProvider(3));
            Walk(s, new GridPos(8, 10));
            var fight = s.BeginFight();
            var session = new CombatSession(fight.Grid, fight.Combatants, new SeededRandomProvider(3), new Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = new TacticalAI(),
                [Scenario.MonsterSide] = new TacticalAI(),
            });
            s.Attach(session);
            var hero = s.Party[1].Creature;
            hero.HitPoints.TakeDamage(hero.HitPoints.Current + 1);
            Assert.That(hero.HitPoints.NeedsDeathSave, Is.True);
            foreach (var m in fight.Combatants.Where(c => c.Side == Scenario.MonsterSide)) m.HitPoints.TakeDamage(1000);
            Assert.That(session.ContinueAfterVictory(), Is.True);
            session.RunToEnd(200);
            Assert.That(session.Result, Is.EqualTo(CombatResult.PartyWins));
            Assert.That(hero.HitPoints.NeedsDeathSave, Is.False, "first aid, a death save or death settled it");
            s.EndFight(session);
            Assert.That(s.Xp, Is.EqualTo(375 / 4).Or.EqualTo(425 / 4), "the lookouts may hear the aftermath and join");
        }

        [Test]
        public void Milestone_EverySecondEncounter_AndBackToBackFightsCountOnce()
        {
            var s = New(new SeededRandomProvider(2));
            int ap = s.Party[0].Creature.ActionPoints.Count;
            void Win(string group)
            {
                var g = Group(s, group);
                g.Aware = true;
                typeof(ExplorationSession).GetProperty("PendingFight").SetValue(s, null);
                var f = new FightStart();
                f.Groups.Add(g);
                typeof(ExplorationSession).GetProperty("PendingFight").SetValue(s, f);
                var fight = s.BeginFight();
                var session = new CombatSession(fight.Grid, fight.Combatants, new SeededRandomProvider(2), new Dictionary<string, ICombatDecisions>
                {
                    [Scenario.PartySide] = new TacticalAI(), [Scenario.MonsterSide] = new TacticalAI(),
                });
                foreach (var m in g.Members) m.HitPoints.TakeDamage(1000);
                session.RunToEnd(10);
                s.EndFight(session);
            }
            Win("lookouts");
            Assert.That(s.EncountersSinceExtendedRest, Is.EqualTo(1));
            Win("den-sleepers"); // within 5 minutes, no rest: the same encounter
            Assert.That(s.EncountersSinceExtendedRest, Is.EqualTo(1));
            s.ShortRest();
            Win("hall-guards");
            Assert.That(s.EncountersSinceExtendedRest, Is.EqualTo(2));
            Assert.That(s.Party[0].Creature.ActionPoints.Count, Is.EqualTo(ap + 1));
            Assert.That(s.Xp, Is.EqualTo(50 / 4 + 275 / 4 + 375 / 4), "each fight's XP is divided among the heroes");
        }

        // ---- Rests ----

        [Test]
        public void ShortRest_HealUpSpendsTheFewestSurges_AndPowersReturn()
        {
            var s = New();
            var fighter = s.Party[0].Creature;
            var hp = fighter.HitPoints;
            hp.TakeDamage(hp.SurgeValue + 1);
            int surges = hp.SurgesRemaining;
            Assert.That(s.HealUpPlan()[fighter], Is.EqualTo(2));
            var t0 = s.Clock.Seconds;
            Assert.That(s.ShortRest(), Is.Null);
            Assert.That(hp.Current, Is.EqualTo(hp.Maximum));
            Assert.That(hp.SurgesRemaining, Is.EqualTo(surges - 2));
            Assert.That(s.Clock.Seconds - t0, Is.EqualTo(5 * GameClock.Minute));

            var plan = new Dictionary<Combatant, int> { [fighter] = 0 };
            hp.TakeDamage(5);
            s.ShortRest(plan);
            Assert.That(hp.Current, Is.EqualTo(hp.Maximum - 5), "a hero may spend fewer");
        }

        [Test]
        public void Rest_NotWhileAMonsterGroupKnowsThePartyIsHere()
        {
            var s = New();
            Group(s, "lookouts").Aware = true;
            Assert.That(s.WhyCannotRest(), Does.Contain("the lookouts"));
            Assert.That(s.ShortRest(), Is.Not.Null);
        }

        [Test]
        public void ExtendedRest_RestoresEverything_OncePerTwelveHours()
        {
            var s = New();
            var c = s.Party[0].Creature;
            c.HitPoints.TakeDamage(c.HitPoints.Current + 2);
            c.HitPoints.Stabilize();
            c.HitPoints.HealWithSurge();
            c.ActionPoints.Count = 3;
            Assert.That(s.ExtendedRest(), Is.Null);
            Assert.That(c.HitPoints.Current, Is.EqualTo(c.HitPoints.Maximum));
            Assert.That(c.HitPoints.SurgesRemaining, Is.EqualTo(c.HitPoints.SurgesPerDay));
            Assert.That(c.ActionPoints.Count, Is.EqualTo(1));
            Assert.That(s.Clock.ToString(), Is.EqualTo("Day 1, 2:00 PM"));
            Assert.That(s.WhyCannotRestLong(), Does.Contain("8:00 PM"));
            s.Tick(6 * 60);
            Assert.That(s.WhyCannotRestLong(), Is.Null);
        }

        [Test]
        public void HitPoints_ExtendedRest_WakesTheStabilized_ButNotTheDead()
        {
            var hp = new HitPoints(20, isAdventurer: true, healingSurges: 6);
            hp.TakeDamage(25);
            hp.Stabilize();
            hp.ExtendedRest();
            Assert.That(hp.State, Is.EqualTo(LifeState.Conscious));
            Assert.That(hp.Current, Is.EqualTo(20));
            var dead = new HitPoints(20, isAdventurer: true, healingSurges: 6);
            dead.TakeDamage(40);
            dead.ExtendedRest();
            Assert.That(dead.IsDead, Is.True);
        }

        // ---- Doors and searching ----

        [Test]
        public void Doors_ForceIsAStrengthCheck_AndAFailureIsHeard()
        {
            var s = New(new Rolls(1));
            Walk(s, new GridPos(4, 16));
            var door = s.DoorAt(new GridPos(5, 15));
            var fighter = s.HeroesAt(door).First();
            var r = s.Force(door, fighter);
            Assert.That(r.Success, Is.False);
            Assert.That(Group(s, "den-sleepers").Aware, Is.True, "the noise wakes the den");
            Assert.That(door.ForceAttempts, Is.EqualTo(1));
        }

        [Test]
        public void Search_FindsTheSecretDoor_AndTakesTwoMinutes()
        {
            var s = New();
            var hall = Group(s, "hall-guards");
            foreach (var m in hall.Members.ToList()) { s.Grid.Remove(m); hall.Members.Remove(m); }
            Walk(s, new GridPos(19, 8));
            var t0 = s.Clock.Seconds;
            Assert.That(s.Search(), Does.Contain("finds a secret door"));
            Assert.That(s.Clock.Seconds - t0, Is.EqualTo(2 * GameClock.Minute));
            Assert.That(s.DoorAt(new GridPos(19, 5)), Is.Not.Null);
            Assert.That(s.Grid[new GridPos(19, 5)].Blocking, Is.True, "found but still shut");
        }

        // ---- Monster knowledge ----

        [Test]
        public void MonsterKnowledge_SkillFromOriginAndKeyword()
        {
            Assert.That(ExplorationSession.KnowledgeSkills(Lib.Monster("kobold-quickblade")), Is.EquivalentTo(new[] { "nature" }));
            var skeleton = Lib.Monsters.FirstOrDefault(m => m.Keywords.Any(k => k.Equals("undead", StringComparison.OrdinalIgnoreCase)));
            if (skeleton != null) Assert.That(ExplorationSession.KnowledgeSkills(skeleton), Does.Contain("religion"));
        }

        [Test]
        public void MonsterKnowledge_RolledOncePerKindWhenAFightStarts()
        {
            var s = New(new Rolls(20));
            Walk(s, new GridPos(8, 10));
            s.BeginFight();
            Assert.That(s.Knowledge["kobold-dragonshield"], Is.EqualTo(2));
            Assert.That(s.Log.Count(l => l.StartsWith("Monster knowledge, Kobold Dragonshield")), Is.EqualTo(1));
            Assert.That(s.KnowledgeText(Group(s, "hall-guards").Members[0]), Does.Contain("Powers:"));
        }

        // ---- Joining and leaving the initiative order ----

        [Test]
        public void Initiative_JoinPlacesNewcomersByTheirTotals_RemoveKeepsTheOrder()
        {
            var a = MonsterFactory.Create(Lib.Monster("kobold-slinger"), "A", Scenario.MonsterSide);
            var b = MonsterFactory.Create(Lib.Monster("kobold-quickblade"), "B", Scenario.MonsterSide);
            var c = MonsterFactory.Create(Lib.Monster("kobold-dragonshield"), "C", Scenario.MonsterSide);
            var t = new InitiativeTracker();
            t.Roll(new[] { a, b }, new Rolls(10, 18, 5));
            Assert.That(t.Order, Is.EqualTo(new[] { a, b }));
            t.Join(new[] { c }, new Rolls(10));
            Assert.That(t.Order[1], Is.EqualTo(c), $"C {t.InitiativeOf(c)} goes between A {t.InitiativeOf(a)} and B {t.InitiativeOf(b)}");
            t.Remove(a);
            Assert.That(t.Order, Is.EqualTo(new[] { c, b }));
            Assert.That(t.CandidatesForNextTurn()[0], Is.EqualTo(c));
        }
    }
}
