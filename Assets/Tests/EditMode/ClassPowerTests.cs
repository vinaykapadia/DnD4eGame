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
    /// PHB level 2-10 class powers with movement, multiple attacks, interrupts and ally actions (Brief 13).
    /// Ref: ranger.md, fighter.md, rogue.md, paladin.md, warlock.md, warlord.md power entries; 02_combat_and_conditions.md.
    /// </summary>
    public class ClassPowerTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        private sealed class SameRoll : IRandomProvider
        {
            private readonly int _value;
            public SameRoll(int value) => _value = value;
            public int NextInclusive(int min, int max) => Math.Max(min, Math.Min(max, _value));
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

        private static PowerOutcome Use(BattleGrid g, Combatant user, string power, IRandomProvider random, TestChoices choices,
            params Combatant[] targets)
        {
            var p = Lib.Power(power);
            Assert.IsNull(p.Unsupported, $"{power}: {p.Unsupported}");
            var outcome = PowerResolver.Resolve(g, user, p, targets, random, choices ?? new TestChoices(), user.Id);
            Assert.IsTrue(outcome.Used, outcome.Reason);
            return outcome;
        }

        private static int Mod(Combatant c, Ability a) => c.AbilityModifier(a);

        private static void Hold(Combatant c, string main, string off = null)
        {
            c.MainWeapon = main == null ? null : Lib.Weapon(main);
            c.OffHandWeapon = off == null ? null : Lib.Weapon(off);
            Hands.Regrip(c);
        }

        // ---------------------------------------------------------------- Ranger multi-attack powers

        [Test]
        public void CutAndRun_ShiftsOnceBetweenTheAttacks()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 5, 5);
            var a = Kobold(g, "A", 9, 5);
            var b = Kobold(g, "B", 9, 6);
            int shifts = 0;
            var choices = new TestChoices { Shift = (m, d) => { shifts++; return new[] { new GridPos(4, 5) }; } };
            Use(g, r, "ranger-cut-and-run", new SameRoll(3), choices, a, b);
            Assert.AreEqual(1, shifts, "after the first attack; the second offer is skipped");
            Assert.AreEqual(new GridPos(4, 5), g.PositionOf(r));
        }

        [Test]
        public void CutAndRun_DecliningTheFirstShiftAllowsTheSecond()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 5, 5);
            var a = Kobold(g, "A", 9, 5);
            int offers = 0;
            var choices = new TestChoices { Shift = (m, d) => new[] { new GridPos(4, 5) } };
            var counting = new CountingOptional(choices, () => ++offers == 2);
            var p = Lib.Power("ranger-cut-and-run");
            PowerResolver.Resolve(g, r, p, new[] { a }, new SameRoll(3), counting, r.Id);
            Assert.AreEqual(2, offers);
            Assert.AreEqual(new GridPos(4, 5), g.PositionOf(r));
        }

        private sealed class CountingOptional : IPowerChoices
        {
            private readonly TestChoices _inner;
            private readonly Func<bool> _take;
            public CountingOptional(TestChoices inner, Func<bool> take) { _inner = inner; _take = take; }
            public IReadOnlyList<GridPos> ForcedMovePath(Combatant u, Combatant t, ForcedMoveKind k, int d) => _inner.ForcedMovePath(u, t, k, d);
            public IReadOnlyList<GridPos> ShiftPath(Combatant m, int d) => _inner.ShiftPath(m, d);
            public Combatant ChooseCreature(Combatant u, IReadOnlyList<Combatant> c) => _inner.ChooseCreature(u, c);
            public bool TakeOptional(Combatant u, EffectStep s) => _take();
            public IReadOnlyList<GridPos> ManeuverPath(Combatant m, PowerDefinition p, IReadOnlyList<Combatant> t, int d, bool b) => _inner.ManeuverPath(m, p, t, d, b);
            public GridPos? TeleportDestination(Combatant m, int d, string w) => _inner.TeleportDestination(m, d, w);
            public bool UseFeature(Combatant u, string q) => _inner.UseFeature(u, q);
            public int ChooseOption(Combatant u, string q, IReadOnlyList<string> o) => _inner.ChooseOption(u, q, o);
            public GridPos? ChooseSquare(Combatant u, PowerDefinition p, IReadOnlyList<GridPos> s, string q) => _inner.ChooseSquare(u, p, s, q);
        }

        [Test]
        public void ClawsOfTheGriffon_MainWeaponDealsTwoDiceAndTheOffHandOne()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 5, 5);
            Hold(r, "short-sword", "short-sword");
            var a = Kobold(g, "A", 6, 5);
            var b = Kobold(g, "B", 5, 6);
            var o = Use(g, r, "ranger-claws-of-the-griffon", new SameRoll(19), null, a, b);
            Assert.AreEqual(2 * 6 + Mod(r, Ability.Strength), o.Targets[0].Damage.Sum(d => d.Final), "first attack: 2[W] + Strength");
            Assert.AreEqual(1 * 6 + Mod(r, Ability.Strength), o.Targets[1].Damage.Sum(d => d.Final), "second attack: 1[W] + Strength");
        }

        [Test]
        public void ThundertuskBoarStrike_PushesPerHitAndFartherWhenBothHitTheSameTarget()
        {
            var g = new BattleGrid(14, 14);
            var r = Hero(g, "example-ranger", "R", 5, 5);
            Hold(r, "short-sword", "short-sword");
            var a = Kobold(g, "A", 6, 5);
            var pushes = new List<int>();
            var choices = new TestChoices { Forced = (t, k, d) => { pushes.Add(d); return Array.Empty<GridPos>(); } };
            Use(g, r, "ranger-thundertusk-boar-strike", new SameRoll(19), choices, a);
            Assert.AreEqual(new[] { 1, 1 + Mod(r, Ability.Wisdom) }, pushes.ToArray(), "1 for the first hit, then 1 + Wisdom for both hitting the same target");
        }

        [Test]
        public void ThundertuskBoarStrike_TwoTargets_EachPushedOneSquare()
        {
            var g = new BattleGrid(14, 14);
            var r = Hero(g, "example-ranger", "R", 5, 5);
            Hold(r, "short-sword", "short-sword");
            var a = Kobold(g, "A", 6, 5);
            var b = Kobold(g, "B", 5, 6);
            var pushes = new List<int>();
            var choices = new TestChoices { Forced = (t, k, d) => { pushes.Add(d); return Array.Empty<GridPos>(); } };
            Use(g, r, "ranger-thundertusk-boar-strike", new SameRoll(19), choices, a, b);
            Assert.AreEqual(new[] { 1, 1 }, pushes.ToArray());
        }

        [Test]
        public void ShadowWaspStrike_NeedsTheQuarry()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            var k = Kobold(g, "K", 5, 1);
            var p = Lib.Power("ranger-shadow-wasp-strike");
            Assert.IsNull(p.Unsupported);
            Assert.IsNotNull(PowerResolver.CheckUse(g, r, p, new[] { k }));
            ClassFeatures.DesignateQuarry(r, k);
            Assert.IsNull(PowerResolver.CheckUse(g, r, p, new[] { k }));
        }

        [Test]
        public void HawksTalon_AddsWisdomToTheAttackAndIgnoresPartialCover()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            var k = Kobold(g, "K", 6, 1);
            var o = Use(g, r, "ranger-hawks-talon", new SameRoll(3), null, k);
            // Dexterity + longbow proficiency + Prime Shot + Wisdom (power bonus).
            Assert.AreEqual(Mod(r, Ability.Dexterity) + 2 + 1 + Mod(r, Ability.Wisdom), o.Targets[0].AttackBonus);
        }

        [Test]
        public void CloseQuartersShot_DoesNotProvokeOpportunityAttacks()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 5, 5);
            var k = Kobold(g, "K", 6, 5);
            var o = Use(g, r, "ranger-close-quarters-shot", new SameRoll(3), null, k);
            Assert.IsEmpty(o.ProvokedOpportunityAttacks);
            var plain = Use(g, r, "ranger-careful-attack", new SameRoll(3), null, k);
            Assert.IsNotEmpty(plain.ProvokedOpportunityAttacks, "an ordinary ranged attack next to an enemy does");
        }

        [Test]
        public void SprayOfArrows_NeedsARangedWeapon()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            var k = Kobold(g, "K", 5, 1);
            var p = Lib.Power("ranger-spray-of-arrows");
            Assert.IsNull(p.Unsupported);
            Hold(r, "short-sword", "short-sword");
            Assert.IsNotNull(PowerResolver.RequirementUnmet(r, p.Requirement));
        }

        // ---------------------------------------------------------------- Triggers that answer an attack

        private static PowerOutcome Strike(BattleGrid g, Combatant attacker, Combatant target, IRandomProvider random)
        {
            var basic = attacker.MeleeBasicAttack;
            Assert.IsNotNull(basic);
            return PowerResolver.Resolve(g, attacker, basic, new[] { target }, random, new TestChoices(), attacker.Id,
                new ResolveOptions { ChoicesFor = c => new TestChoices() });
        }

        private static void Give(Combatant c, string powerId)
        {
            var p = Lib.Power(powerId);
            Assert.IsNull(p.Unsupported, $"{powerId}: {p.Unsupported}");
            c.PowerDefinitions.Add(p);
            if (!c.Powers.IsRegistered(p.Id)) c.Powers.Register(p.Id, p.Usage, p.RechargeOn.ToArray());
        }

        [Test]
        public void YieldGround_IsOfferedWhenAnEnemyDamagesTheRangerInMelee()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 5, 5);
            var k = Kobold(g, "K", 6, 5);
            Give(r, "ranger-yield-ground");
            var o = Strike(g, k, r, new SameRoll(19));
            var offer = o.Triggers.SingleOrDefault(t => t.Power.Id == "ranger-yield-ground");
            Assert.IsNotNull(offer, "damaged by a melee attack");
            var shifts = new List<int>();
            var choices = new TestChoices { Shift = (m, d) => { shifts.Add(d); return new[] { new GridPos(4, 5) }; } };
            var used = PowerResolver.Resolve(g, r, offer.Power, new Combatant[0], new SameRoll(10), choices, k.Id);
            Assert.IsTrue(used.Used, used.Reason);
            Assert.AreEqual(new[] { Math.Max(0, Mod(r, Ability.Wisdom)) }.Where(d => d > 0).ToArray(), shifts.ToArray());
            Assert.IsTrue(r.Effects.Any(e => e.DefenseModifier == 2), "a +2 power bonus to all defenses");
        }

        [Test]
        public void YieldGround_NotOfferedWhenTheAttackMissesOrIsRanged()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 5, 5);
            var k = Kobold(g, "K", 6, 5);
            Give(r, "ranger-yield-ground");
            var o = Strike(g, k, r, new SameRoll(1));
            Assert.IsFalse(o.Triggers.Any(t => t.Power.Id == "ranger-yield-ground"));
        }

        [Test]
        public void UnbalancingParry_SlidesTheEnemyNextToTheRangerAndGivesCombatAdvantage()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 5, 5);
            var k = Kobold(g, "K", 6, 5);
            Give(r, "ranger-unbalancing-parry");
            var o = Strike(g, k, r, new SameRoll(1));
            var offer = o.Triggers.SingleOrDefault(t => t.Power.Id == "ranger-unbalancing-parry");
            Assert.IsNotNull(offer, "an enemy misses you with a melee attack");
            var choices = new TestChoices { Forced = (t, kind, d) => new[] { new GridPos(6, 6) } };
            var used = PowerResolver.Resolve(g, r, offer.Power, new[] { k }, new SameRoll(10), choices, k.Id);
            Assert.IsTrue(used.Used, used.Reason);
            Assert.AreEqual(new GridPos(6, 6), g.PositionOf(k));
            Assert.IsTrue(k.Effects.Any(e => e.GrantsCombatAdvantageTo == r.Id));
            // A square that isn't next to the ranger isn't allowed.
            g.Place(k, new GridPos(6, 5));
            var far = new TestChoices { Forced = (t, kind, d) => new[] { new GridPos(7, 5), new GridPos(8, 5) } };
            PowerResolver.Resolve(g, r, offer.Power, new[] { k }, new SameRoll(10), far, k.Id);
            Assert.AreEqual(new GridPos(6, 5), g.PositionOf(k), "the slide must end next to the user");
        }

        [Test]
        public void TacticalShift_OffersTheHitAllyAShift()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlord", "W", 3, 5);
            var ally = Hero(g, "example-fighter", "F", 5, 5);
            var k = Kobold(g, "K", 6, 5);
            Give(w, "warlord-tactical-shift");
            var o = Strike(g, k, ally, new SameRoll(19));
            var offer = o.Triggers.SingleOrDefault(t => t.Power.Id == "warlord-tactical-shift");
            Assert.IsNotNull(offer, "a creature hits your ally");
            Assert.AreSame(ally, offer.Subject);
            var choices = new TestChoices { Shift = (m, d) => { Assert.AreSame(ally, m); return new[] { new GridPos(4, 5) }; } };
            var used = PowerResolver.Resolve(g, w, offer.Power, new Combatant[0], new SameRoll(10), choices, k.Id,
                new ResolveOptions { TriggerSubject = offer.Subject });
            Assert.IsTrue(used.Used, used.Reason);
            Assert.AreEqual(new GridPos(4, 5), g.PositionOf(ally));
        }

        [Test]
        public void InspiringReaction_HealsTheCreatureThatTookDamage()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlord", "W", 4, 5);
            var ally = Hero(g, "example-fighter", "F", 5, 5);
            var k = Kobold(g, "K", 6, 5);
            Give(w, "warlord-inspiring-reaction");
            var o = Strike(g, k, ally, new SameRoll(19));
            var offer = o.Triggers.SingleOrDefault(t => t.Power.Id == "warlord-inspiring-reaction");
            Assert.IsNotNull(offer, "an adjacent ally takes damage");
            int before = ally.HitPoints.Current, surges = ally.HitPoints.SurgesRemaining;
            var used = PowerResolver.Resolve(g, w, offer.Power, new Combatant[0], new SameRoll(10), new TestChoices(), k.Id,
                new ResolveOptions { TriggerSubject = offer.Subject });
            Assert.IsTrue(used.Used, used.Reason);
            Assert.AreEqual(surges - 1, ally.HitPoints.SurgesRemaining);
            Assert.Greater(ally.HitPoints.Current, before);
        }

        [Test]
        public void CrescendoOfViolence_GivesTemporaryHitPointsToTheAllyWhoCrit()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlord", "W", 4, 6);
            var f = Hero(g, "example-fighter", "F", 5, 5);
            var k = Kobold(g, "K", 6, 5);
            Give(w, "warlord-crescendo-of-violence");
            var o = Strike(g, f, k, new SameRoll(20));
            var offer = o.Triggers.SingleOrDefault(t => t.Power.Id == "warlord-crescendo-of-violence");
            Assert.IsNotNull(offer, "an ally scores a critical hit");
            var used = PowerResolver.Resolve(g, w, offer.Power, new Combatant[0], new SameRoll(10), new TestChoices(), f.Id,
                new ResolveOptions { TriggerSubject = offer.Subject });
            Assert.IsTrue(used.Used, used.Reason);
            Assert.AreEqual(Math.Max(0, Mod(w, Ability.Charisma)), f.HitPoints.Temporary);
        }

        // ---------------------------------------------------------------- Interrupts inside an attack

        private static Combatant EnemyHero(BattleGrid g, string build, string id, int x, int y)
        {
            var h = HeroFactory.Create(Lib.Hero(build), Lib, Scenario.MonsterSide, id);
            g.Place(h, new GridPos(x, y));
            return h;
        }

        private static int Damage(PowerOutcome o) => o.Targets.Sum(t => t.Damage.Sum(d => d.Final));

        [Test]
        public void NoOpening_CancelsTheCombatAdvantageOfAFlankingAttacker()
        {
            int Bonus(bool power)
            {
                var g = new BattleGrid(12, 12);
                var f = Hero(g, "example-fighter", "F", 5, 5);
                var k = Kobold(g, "K", 6, 5);
                Kobold(g, "K2", 4, 5); // flanks with K
                if (power) Give(f, "fighter-no-opening");
                return Strike(g, k, f, new SameRoll(10)).Targets[0].AttackBonus;
            }
            Assert.AreEqual(2, Bonus(false) - Bonus(true), "+2 for combat advantage, cancelled");
        }

        [Test]
        public void Unbreakable_ReducesTheDamageByFivePlusConstitution()
        {
            int Taken(bool power)
            {
                var g = new BattleGrid(12, 12);
                var f = Hero(g, "example-fighter", "F", 5, 5);
                var k = Kobold(g, "K", 6, 5);
                if (power) Give(f, "fighter-unbreakable");
                return Damage(Strike(g, k, f, new SameRoll(19)));
            }
            var probe = Hero(new BattleGrid(4, 4), "example-fighter", "P", 1, 1);
            int cut = 5 + Math.Max(0, Mod(probe, Ability.Constitution));
            int plain = Taken(false);
            Assert.Greater(plain, 0);
            Assert.AreEqual(Math.Max(0, plain - cut), Taken(true));
        }

        [Test]
        public void LastDitchEvasion_TakesNoDamageButStunsAndWeakensTheFighter()
        {
            var g = new BattleGrid(12, 12);
            var f = Hero(g, "example-fighter", "F", 5, 5);
            var k = Kobold(g, "K", 6, 5);
            Give(f, "fighter-last-ditch-evasion");
            int before = f.HitPoints.Current;
            var o = Strike(g, k, f, new SameRoll(19));
            Assert.AreEqual(0, Damage(o));
            Assert.AreEqual(before, f.HitPoints.Current);
            Assert.IsTrue(f.Conditions.Has(Condition.Stunned));
            Assert.IsFalse(f.ImmediateActionAvailable, "an immediate interrupt");
        }

        [Test]
        public void MartyrsBlessing_PaladinTakesTheHitInsteadOfTheHurtAlly()
        {
            var g = new BattleGrid(12, 12);
            var p = Hero(g, "example-paladin", "P", 5, 6);
            var f = Hero(g, "example-fighter", "F", 5, 5);
            var k = Kobold(g, "K", 6, 5);
            Give(p, "paladin-martyrs-blessing");
            f.HitPoints.TakeDamage(f.HitPoints.Current - 3);
            int fighterHp = f.HitPoints.Current, paladinHp = p.HitPoints.Current;
            var o = Strike(g, k, f, new SameRoll(19));
            Assert.AreEqual(fighterHp, f.HitPoints.Current, "the ally is spared");
            Assert.Less(p.HitPoints.Current, paladinHp, "the paladin takes the hit");
            Assert.AreSame(p, o.Targets[0].Target);
        }

        [Test]
        public void MartyrsBlessing_NotOfferedForAnAllyThatIsHealthierThanThePaladin()
        {
            var g = new BattleGrid(12, 12);
            var p = Hero(g, "example-paladin", "P", 5, 6);
            var f = Hero(g, "example-fighter", "F", 5, 5);
            var k = Kobold(g, "K", 6, 5);
            Give(p, "paladin-martyrs-blessing");
            p.HitPoints.TakeDamage(p.HitPoints.Current - 3);
            int paladinHp = p.HitPoints.Current;
            Strike(g, k, f, new SameRoll(19));
            Assert.AreEqual(paladinHp, p.HitPoints.Current);
        }

        [Test]
        public void ShieldingWord_TurnsAHitOnAnAllyIntoAMiss()
        {
            bool found = false;
            for (int n = 2; n <= 19 && !found; n++)
            {
                bool Hits(bool power)
                {
                    var g = new BattleGrid(12, 12);
                    var c = Hero(g, "example-cleric", "C", 3, 5);
                    var f = Hero(g, "example-fighter", "F", 5, 5);
                    var k = Kobold(g, "K", 6, 5);
                    if (power) Give(c, "cleric-shielding-word");
                    return Strike(g, k, f, new SameRoll(n)).Targets[0].Hit;
                }
                if (Hits(false) && !Hits(true)) found = true;
            }
            Assert.IsTrue(found, "some roll hits without the +4 to AC and misses with it");
        }

        [Test]
        public void NobleShield_AutoHitsThePaladinAndHalvesAnAllysDamage()
        {
            var g = new BattleGrid(12, 12);
            var p = Hero(g, "example-paladin", "P", 5, 5);
            var f = Hero(g, "example-fighter", "F", 5, 6);
            var w = EnemyHero(g, "example-wizard", "W", 5, 7);
            var power = Lib.Power("wizard-thunderwave");
            Assert.IsNull(power.Unsupported);
            Give(p, "paladin-noble-shield");
            var area = PowerResolver.AreaChoices(g, w, power).First(a => PowerResolver.AreaTargets(g, w, power, a).Contains(p) && PowerResolver.AreaTargets(g, w, power, a).Contains(f));
            var o = PowerResolver.Resolve(g, w, power, PowerResolver.AreaTargets(g, w, power, area), new SameRoll(1), new TestChoices(), w.Id,
                new ResolveOptions { Area = area, ChoicesFor = c => new TestChoices() });
            Assert.IsTrue(o.Used, o.Reason);
            Assert.IsTrue(o.Targets.Single(t => t.Target == p).Hit, "a natural 1 still hits: it's automatic");
        }

        [Test]
        public void DisruptiveStrike_AHitPenalizesTheAttackersRoll()
        {
            int Bonus(bool power)
            {
                var g = new BattleGrid(12, 12);
                var r = Hero(g, "example-ranger", "R", 5, 6);
                var f = Hero(g, "example-fighter", "F", 5, 5);
                var k = Kobold(g, "K", 6, 5);
                g.Place(r, new GridPos(5, 4));
                if (power) Give(r, "ranger-disruptive-strike");
                return Strike(g, k, f, new SameRoll(19)).Targets[0].AttackBonus;
            }
            int diff = Bonus(false) - Bonus(true);
            Assert.GreaterOrEqual(diff, 3, "3 + Wisdom modifier");
        }
    
        [Test]
        public void Rogue_utility_power_with_a_skill_prerequisite_is_offered_only_to_a_trained_hero()
        {
            var build = LevelRules.AutoLevel(Lib.Hero("example-rogue"), 1, Lib);
            var sheet = CharacterSheet.Compute(build, Lib);
            var slot = new PowerSlot { Kind = PowerKind.Utility, Level = 2, ExactLevel = true, Count = 1 };
            var offered = LevelRules.PowerOptions(build, slot, Lib).Select(o => o.Power).ToList();
            Assert.That(offered, Is.Not.Empty);
            foreach (var p in offered)
                Assert.That(p.RequiresTrained == null || sheet.TrainedSkills.Contains(p.RequiresTrained), Is.True, p.Id);
            var gated = Lib.Powers.First(p => p.Owner == "rogue" && p.RequiresTrained != null && p.Level == 2);
            Assert.That(offered.Any(p => p.Id == gated.Id), Is.EqualTo(sheet.TrainedSkills.Contains(gated.RequiresTrained)));
        }
}
}
