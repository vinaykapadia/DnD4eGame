using System.Linq;
using DnD4e.Core.Combat;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    // Ref: Docs/RulesCorpus/02_combat_and_conditions.md §8 "Conditions (RC pp. 229–235)".
    public class ConditionSetTests
    {
        [Test]
        public void NoDegrees_AddingTwiceAddsNothing()
        {
            var s = new ConditionSet(new[] { Condition.Prone, Condition.Prone });
            Assert.AreEqual(1, s.Count);
        }

        [Test]
        public void ImpliedConditions()
        {
            var dying = new ConditionSet(new[] { Condition.Dying });
            Assert.IsTrue(dying.Has(Condition.Unconscious));
            Assert.IsTrue(dying.Has(Condition.Helpless));
            Assert.IsTrue(new ConditionSet(new[] { Condition.Petrified }).Has(Condition.Helpless));
            Assert.IsTrue(new ConditionSet(new[] { Condition.Grabbed }).Has(Condition.Immobilized));
        }

        [Test]
        public void Prone_CombatAdvantageOnlyToMelee_DefenseVsRanged()
        {
            var s = new ConditionSet(new[] { Condition.Prone });
            Assert.IsTrue(s.GrantsCombatAdvantage(meleeAttack: true));
            Assert.IsFalse(s.GrantsCombatAdvantage(meleeAttack: false));
            Assert.AreEqual(2, s.DefenseModifier(rangedFromNonadjacent: true));
            Assert.AreEqual(0, s.DefenseModifier(rangedFromNonadjacent: false));
            Assert.AreEqual(-2, s.AttackRollModifier(attackIncludesMarker: true));
        }

        [Test]
        public void Unconscious_MinusFiveDefenses_GrantsCombatAdvantage()
        {
            var s = new ConditionSet(new[] { Condition.Unconscious });
            Assert.AreEqual(-5, s.DefenseModifier(false));
            Assert.IsTrue(s.GrantsCombatAdvantage(false));
            Assert.IsFalse(s.CanTakeActions);
        }

        [Test]
        public void Marked_PenaltyUnlessAttackIncludesMarker()
        {
            var s = new ConditionSet(new[] { Condition.Marked });
            Assert.AreEqual(-2, s.AttackRollModifier(false));
            Assert.AreEqual(0, s.AttackRollModifier(true));
        }

        [Test]
        public void ProneAndRestrained_PenaltiesAdd()
        {
            var s = new ConditionSet(new[] { Condition.Prone, Condition.Restrained, Condition.Marked });
            Assert.AreEqual(-6, s.AttackRollModifier(false));
        }

        [Test]
        public void Dazed_LimitsActions()
        {
            var s = new ConditionSet(new[] { Condition.Dazed });
            Assert.IsTrue(s.CanTakeActions);
            Assert.IsTrue(s.LimitedToOneAction);
            Assert.IsFalse(s.CanTakeImmediateOrOpportunityActions);
            Assert.IsFalse(s.CanFlank);
            Assert.IsTrue(s.GrantsCombatAdvantage(false));
        }

        [Test]
        public void Petrified_ResistTwenty()
        {
            Assert.AreEqual(20, new ConditionSet(new[] { Condition.Petrified }).ResistAll);
        }

        [Test]
        public void BlindedAndDeafened_Perception()
        {
            Assert.AreEqual(-20, new ConditionSet(new[] { Condition.Blinded, Condition.Deafened }).PerceptionModifier);
        }
    }

    // Ref: Docs/RulesCorpus/02_combat_and_conditions.md §7 "Durations", "Saving Throws"; 10_runtime/01 Each Turn; §9 R1.
    public class EffectAndTurnTests
    {
        private static Combatant Adventurer(string id, int hp = 30, int surges = 5) =>
            new Combatant(id, new HitPoints(hp, true, surges));

        private static Combatant Monster(string id, int hp = 30) => new Combatant(id, new HitPoints(hp, false));

        [Test]
        public void DroppingToZero_MakesDyingAndProne()
        {
            var a = Adventurer("A");
            a.TakeDamage(new DamageInstance(30));
            var c = a.Conditions;
            Assert.IsTrue(c.Has(Condition.Dying));
            Assert.IsTrue(c.Has(Condition.Unconscious));
            Assert.IsTrue(c.Has(Condition.Prone));
            a.Heal(5);
            Assert.IsFalse(a.Conditions.Has(Condition.Dying));
            Assert.IsTrue(a.Conditions.Has(Condition.Prone), "still prone after healing");
        }

        [Test]
        public void StartOfNextTurn_EndsOnNamedCreaturesTurn()
        {
            var a = Adventurer("A");
            var m = Monster("M");
            m.AddEffect(new Effect("Dazing strike", "A", DurationKind.StartOfNextTurn).With(Condition.Dazed), "A");
            TurnBoundaries.StartOfTurn(m, new[] { a, m });
            Assert.IsTrue(m.Conditions.Has(Condition.Dazed));
            TurnBoundaries.StartOfTurn(a, new[] { a, m });
            Assert.IsFalse(m.Conditions.Has(Condition.Dazed));
        }

        [Test]
        public void EndOfNextTurn_CreatedOnOwnTurn_SurvivesThatTurn()
        {
            var a = Adventurer("A");
            var m = Monster("M");
            var all = new[] { a, m };
            m.AddEffect(new Effect("Slow", "A", DurationKind.EndOfNextTurn).With(Condition.Slowed), "A");
            TurnBoundaries.EndOfTurn(a, all, new ScriptedRandomProvider());
            Assert.IsTrue(m.Conditions.Has(Condition.Slowed));
            TurnBoundaries.EndOfTurn(a, all, new ScriptedRandomProvider());
            Assert.IsFalse(m.Conditions.Has(Condition.Slowed));
        }

        [Test]
        public void EndOfTurn_EndsThisTurn()
        {
            var a = Adventurer("A");
            a.AddEffect(new Effect("Stance", "A", DurationKind.EndOfTurn).With(Condition.Immobilized), "A");
            TurnBoundaries.EndOfTurn(a, new[] { a }, new ScriptedRandomProvider());
            Assert.AreEqual(0, a.Effects.Count);
        }

        [Test]
        public void OngoingDamage_AtStartOfTurn_SameTypeHighestOnly_DifferentTypesAll()
        {
            var m = Monster("M", 50);
            m.AddEffect(new Effect("Burn A", "A", DurationKind.SaveEnds).WithOngoing(5, DamageTypes.Fire), "A");
            m.AddEffect(new Effect("Burn B", "B", DurationKind.SaveEnds).WithOngoing(10, DamageTypes.Fire), "B");
            m.AddEffect(new Effect("Bleed", "B", DurationKind.SaveEnds).WithOngoing(3), "B");
            TurnBoundaries.StartOfTurn(m, new[] { m });
            Assert.AreEqual(50 - 10 - 3, m.HitPoints.Current);
        }

        [Test]
        public void OngoingDamage_UsesResistanceAndInsubstantial_NotWeakened()
        {
            var m = Monster("M", 50);
            m.Traits.Resist(DamageTypes.Fire, 2);
            m.InsubstantialTrait = true;
            m.AddEffect(new Effect("Burn", "A", DurationKind.SaveEnds).WithOngoing(10, DamageTypes.Fire), "A");
            TurnBoundaries.StartOfTurn(m, new[] { m });
            Assert.AreEqual(46, m.HitPoints.Current); // (10 - 2) / 2
        }

        [Test]
        public void Regeneration_AfterOngoing_LargestOnly()
        {
            var m = Monster("M", 50);
            m.TakeDamage(new DamageInstance(20));
            m.RegenerationTrait = 5;
            m.AddEffect(new Effect("Troll blood", "M", DurationKind.EndOfEncounter) { Regeneration = 3 }, "M");
            TurnBoundaries.StartOfTurn(m, new[] { m });
            Assert.AreEqual(35, m.HitPoints.Current);
        }

        [Test]
        public void SaveEnds_TenOrHigherSaves()
        {
            var m = Monster("M");
            m.AddEffect(new Effect("Daze", "A", DurationKind.SaveEnds).With(Condition.Dazed), "A");
            TurnBoundaries.EndOfTurn(m, new[] { m }, new ScriptedRandomProvider(9));
            Assert.IsTrue(m.Conditions.Has(Condition.Dazed));
            TurnBoundaries.EndOfTurn(m, new[] { m }, new ScriptedRandomProvider(10));
            Assert.IsFalse(m.Conditions.Has(Condition.Dazed));
        }

        [Test]
        public void SaveBonusAndNextSaveModifier_Apply()
        {
            var m = Monster("M");
            m.SaveBonus = 2;
            var e = new Effect("Daze", "A", DurationKind.SaveEnds).With(Condition.Dazed);
            e.NextSaveModifier = -5;
            m.AddEffect(e, "A");
            TurnBoundaries.EndOfTurn(m, new[] { m }, new ScriptedRandomProvider(12)); // 12 + 2 - 5 = 9
            Assert.AreEqual(1, m.Effects.Count);
            TurnBoundaries.EndOfTurn(m, new[] { m }, new ScriptedRandomProvider(8)); // 8 + 2 = 10, modifier reset
            Assert.AreEqual(0, m.Effects.Count);
        }

        [Test]
        public void IdenticalSaveEnds_DontStack()
        {
            var m = Monster("M");
            Assert.IsTrue(m.AddEffect(new Effect("Daze", "A", DurationKind.SaveEnds).With(Condition.Dazed), "A"));
            Assert.IsFalse(m.AddEffect(new Effect("Daze", "A", DurationKind.SaveEnds).With(Condition.Dazed), "A"));
            Assert.IsTrue(m.AddEffect(new Effect("Other daze", "B", DurationKind.SaveEnds).With(Condition.Dazed), "B"));
        }

        [Test]
        public void Aftereffect_StartsOnSave()
        {
            var m = Monster("M");
            var e = new Effect("Stun", "A", DurationKind.SaveEnds).With(Condition.Stunned);
            e.Aftereffect = new Effect("Stun aftereffect", "A", DurationKind.SaveEnds).With(Condition.Dazed);
            m.AddEffect(e, "A");
            TurnBoundaries.EndOfTurn(m, new[] { m }, new ScriptedRandomProvider(15));
            Assert.IsFalse(m.Conditions.Has(Condition.Stunned));
            Assert.IsTrue(m.Conditions.Has(Condition.Dazed));
        }

        [Test]
        public void FailedSaveChain_ReplacesConditions_R1()
        {
            var m = Monster("M");
            var e = new Effect("Petrifying gaze", "A", DurationKind.SaveEnds).With(Condition.Slowed);
            var first = new FailedSaveStage();
            first.Conditions.Add(Condition.Immobilized);
            var second = new FailedSaveStage();
            second.Conditions.Add(Condition.Petrified);
            e.FailedSaveStages.Add(first);
            e.FailedSaveStages.Add(second);
            m.AddEffect(e, "A");

            TurnBoundaries.EndOfTurn(m, new[] { m }, new ScriptedRandomProvider(3));
            Assert.IsTrue(m.Conditions.Has(Condition.Immobilized));
            Assert.IsFalse(m.Conditions.Has(Condition.Slowed));
            TurnBoundaries.EndOfTurn(m, new[] { m }, new ScriptedRandomProvider(3));
            Assert.IsTrue(m.Conditions.Has(Condition.Petrified));
            Assert.IsFalse(m.Conditions.Has(Condition.Immobilized));
        }

        [Test]
        public void FailedSaveChain_AlsoKeepsConditions_AndOngoingReplacesSameType()
        {
            var m = Monster("M", 100);
            var e = new Effect("Venom", "A", DurationKind.SaveEnds).With(Condition.Weakened).WithOngoing(5, DamageTypes.Poison);
            var stage = new FailedSaveStage { AddsToExisting = true };
            stage.Conditions.Add(Condition.Dazed);
            stage.Ongoing.Add(new OngoingDamage(10, DamageTypes.Poison));
            e.FailedSaveStages.Add(stage);
            m.AddEffect(e, "A");
            TurnBoundaries.EndOfTurn(m, new[] { m }, new ScriptedRandomProvider(2));
            Assert.IsTrue(m.Conditions.Has(Condition.Weakened));
            Assert.IsTrue(m.Conditions.Has(Condition.Dazed));
            Assert.AreEqual(10, m.ActiveOngoingDamage().Single().Amount);
        }

        [Test]
        public void GrantedSave_OutsideEndOfTurn_FailureDoesntAdvanceChain()
        {
            var m = Monster("M");
            var e = new Effect("Gaze", "A", DurationKind.SaveEnds).With(Condition.Slowed);
            var stage = new FailedSaveStage();
            stage.Conditions.Add(Condition.Immobilized);
            e.FailedSaveStages.Add(stage);
            m.AddEffect(e, "A");
            Assert.IsFalse(TurnBoundaries.MakeSavingThrow(m, e, 4, endOfTurn: false));
            Assert.IsTrue(m.Conditions.Has(Condition.Slowed));
            Assert.IsFalse(m.Conditions.Has(Condition.Immobilized));
        }

        [Test]
        public void DeathSave_AtEndOfTurn_AfterOtherSaves()
        {
            var a = Adventurer("A", 20, 2);
            a.AddEffect(new Effect("Burn", "M", DurationKind.SaveEnds).WithOngoing(5, DamageTypes.Fire), "M");
            a.TakeDamage(new DamageInstance(20));
            var log = TurnBoundaries.EndOfTurn(a, new[] { a }, new ScriptedRandomProvider(15, 5));
            Assert.AreEqual(0, a.Effects.Count);
            Assert.AreEqual(1, a.HitPoints.DeathSaveFailures);
            StringAssert.Contains("death save", log.ToString());
        }

        [Test]
        public void Sustain_CantOnCreationTurn_MustSustainAfter()
        {
            var a = Adventurer("A");
            var zone = new Effect("Zone", "A", DurationKind.Sustain).With(Condition.Slowed);
            a.AddEffect(zone, "A");
            Assert.IsFalse(TurnBoundaries.Sustain(zone, "A"), "not on the turn it is created");
            TurnBoundaries.EndOfTurn(a, new[] { a }, new ScriptedRandomProvider());
            Assert.AreEqual(1, a.Effects.Count, "lasts to the end of the next turn");

            Assert.IsTrue(TurnBoundaries.Sustain(zone, "A"));
            Assert.IsFalse(TurnBoundaries.Sustain(zone, "A"), "once per turn");
            TurnBoundaries.EndOfTurn(a, new[] { a }, new ScriptedRandomProvider());
            Assert.AreEqual(1, a.Effects.Count);

            TurnBoundaries.EndOfTurn(a, new[] { a }, new ScriptedRandomProvider());
            Assert.AreEqual(0, a.Effects.Count, "ends when not sustained");
        }

        [Test]
        public void NewMark_ReplacesOld_AndEndsWithMarker()
        {
            var m = Monster("M");
            m.AddEffect(new Effect("Mark A", "A", DurationKind.EndOfNextTurn) { MarkerId = "A" }.With(Condition.Marked), "A");
            m.AddEffect(new Effect("Mark B", "B", DurationKind.EndOfNextTurn) { MarkerId = "B" }.With(Condition.Marked), "B");
            Assert.AreEqual("B", m.MarkedBy);
            Assert.AreEqual(1, m.Effects.Count);
            m.EndMarksBy("B");
            Assert.IsFalse(m.Conditions.Has(Condition.Marked));
        }

        [Test]
        public void EndEncounter_EndsEndOfEncounterEffectsOnly_D7()
        {
            var m = Monster("M");
            m.AddEffect(new Effect("Curse", "A", DurationKind.EndOfEncounter).With(Condition.Weakened), "A");
            m.AddEffect(new Effect("Daze", "A", DurationKind.SaveEnds).With(Condition.Dazed), "A");
            TurnBoundaries.EndEncounter(new[] { m });
            Assert.IsFalse(m.Conditions.Has(Condition.Weakened));
            Assert.IsTrue(m.Conditions.Has(Condition.Dazed));
        }

        [Test]
        public void Petrified_ResistAppliesThroughCombatant()
        {
            var m = Monster("M", 50);
            m.AddEffect(new Effect("Stone", "A", DurationKind.SaveEnds).With(Condition.Petrified), "A");
            var r = m.TakeDamage(new DamageInstance(25, DamageTypes.Force));
            Assert.AreEqual(5, r.Final);
        }

        [Test]
        public void KnockedOutMonster_IsUnconsciousAndProne()
        {
            var m = Monster("M", 10);
            m.TakeDamage(new DamageInstance(12) { KnockOutIfDropped = true });
            Assert.IsTrue(m.Conditions.Has(Condition.Unconscious));
            Assert.IsTrue(m.Conditions.Has(Condition.Prone));
            Assert.IsFalse(m.HitPoints.IsDead);
        }
    }
}
