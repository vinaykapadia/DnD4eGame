using System;
using System.Linq;
using DnD4e.Core.Combat;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    // Ref: Docs/RulesCorpus/02_combat_and_conditions.md §1 Initiative, Surprise; Brief 03 §4 D1, D2, D6.
    public class InitiativeTests
    {
        internal static Combatant Hero(string id, int initMod = 0, int dex = 10) =>
            new Combatant(id, new HitPoints(30, true, 5)) { Side = "party", InitiativeModifier = initMod, DexterityScore = dex };

        internal static Combatant Foe(string id, string group = null, int initMod = 0, int dex = 10) =>
            new Combatant(id, new HitPoints(30, false)) { Side = "monsters", GroupKey = group, InitiativeModifier = initMod, DexterityScore = dex };

        [Test]
        public void HighestTotalFirst()
        {
            var a = Hero("A", 2);
            var b = Foe("B", initMod: 5);
            var t = new InitiativeTracker();
            t.Roll(new[] { a, b }, new ScriptedRandomProvider(15, 10)); // A 17, B 15
            CollectionAssert.AreEqual(new[] { a, b }, t.Order);
            Assert.AreEqual(1, t.Round);
            Assert.IsFalse(t.InSurpriseRound);
        }

        [Test]
        public void Tie_HigherDexterityFirst_D1()
        {
            var a = Hero("A", 2, dex: 12);
            var b = Foe("B", initMod: 2, dex: 16);
            var t = new InitiativeTracker();
            t.Roll(new[] { a, b }, new ScriptedRandomProvider(10, 10));
            CollectionAssert.AreEqual(new[] { b, a }, t.Order);
        }

        [Test]
        public void Tie_SameDexterity_RollOffUntilBroken_D1()
        {
            var a = Hero("A", 2, dex: 14);
            var b = Foe("B", initMod: 2, dex: 14);
            var t = new InitiativeTracker();
            var rng = new ScriptedRandomProvider(10, 10, /*roll-off*/ 7, 7, /*again*/ 3, 18);
            t.Roll(new[] { a, b }, rng);
            CollectionAssert.AreEqual(new[] { b, a }, t.Order);
            Assert.AreEqual(0, rng.Remaining);
        }

        [Test]
        public void MonsterGroup_SharesOneRoll_D2()
        {
            var a = Hero("A", 0);
            var g1 = Foe("G1", "goblin", 3);
            var g2 = Foe("G2", "goblin", 3);
            var t = new InitiativeTracker();
            var rng = new ScriptedRandomProvider(10, 12); // A 10; goblins 15 (one roll)
            t.Roll(new[] { a, g1, g2 }, rng);
            CollectionAssert.AreEqual(new[] { g1, g2, a }, t.Order);
            Assert.AreEqual(2, t.Rolls.Count);
            Assert.AreEqual(0, rng.Remaining);
        }

        [Test]
        public void ConsecutiveAllies_ChooseTheirOrder_D1()
        {
            var a = Hero("A", 5);
            var b = Hero("B", 4);
            var m = Foe("M", initMod: 3);
            var c = Hero("C", 0);
            var t = new InitiativeTracker();
            t.Roll(new[] { a, b, m, c }, new ScriptedRandomProvider(10, 10, 10, 10)); // A15 B14 M13 C10
            CollectionAssert.AreEqual(new[] { a, b }, t.CandidatesForNextTurn());
            t.BeginTurn(b);
            t.EndTurn();
            CollectionAssert.AreEqual(new[] { a }, t.CandidatesForNextTurn(), "M breaks the block");
            t.BeginTurn();
            Assert.AreEqual(a, t.Current);
            t.EndTurn();
            Assert.Throws<InvalidOperationException>(() => t.BeginTurn(c), "C isn't next to the allies who already acted");
        }

        [Test]
        public void RoundsAdvance_DeadAreSkipped()
        {
            var a = Hero("A", 5);
            var m = Foe("M", initMod: 0);
            var t = new InitiativeTracker();
            t.Roll(new[] { a, m }, new ScriptedRandomProvider(10, 10));
            t.BeginTurn(); t.EndTurn();
            m.HitPoints.TakeDamage(100);
            t.BeginTurn();
            Assert.AreEqual(a, t.Current);
            Assert.AreEqual(2, t.Round);
        }

        [Test]
        public void SurpriseRound_SurprisedSitOut()
        {
            var a = Hero("A", 0);
            var m = Foe("M", initMod: 5);
            var t = new InitiativeTracker();
            t.Roll(new[] { a, m }, new ScriptedRandomProvider(10, 10), surprised: new[] { m });
            Assert.IsTrue(t.InSurpriseRound);
            Assert.AreEqual(0, t.Round);
            t.BeginTurn();
            Assert.AreEqual(a, t.Current);
            Assert.IsTrue(t.EndTurn());
            Assert.IsFalse(t.InSurpriseRound);
            Assert.AreEqual(1, t.Round);
            t.BeginTurn();
            Assert.AreEqual(m, t.Current);
        }
    }

    // Ref: 02 §2 Action Types, The Structure of a Turn; §8 Dazed; Brief 03 §4 D3, D5.
    public class ActionBudgetTests
    {
        private static ActionBudget Budget(params Condition[] cs) => new ActionBudget(new ConditionSet(cs), false);

        [Test]
        public void StandardMoveMinor()
        {
            var b = Budget();
            Assert.IsTrue(b.TryTake(ActionType.Standard));
            Assert.IsTrue(b.TryTake(ActionType.Move));
            Assert.IsTrue(b.TryTake(ActionType.Minor));
            Assert.IsFalse(b.TryTake(ActionType.Minor));
            Assert.IsTrue(b.TryTake(ActionType.Free));
        }

        [Test]
        public void ThreeMinor()
        {
            var b = Budget();
            Assert.IsTrue(b.TryTake(ActionType.Minor));
            Assert.IsTrue(b.TryTake(ActionType.Minor));
            Assert.IsTrue(b.TryTake(ActionType.Minor));
            Assert.IsFalse(b.TryTake(ActionType.Move));
        }

        [Test]
        public void TwoMovePlusMinor_StandardPlusTwoMinor()
        {
            var b = Budget();
            Assert.IsTrue(b.TryTake(ActionType.Move));
            Assert.IsTrue(b.TryTake(ActionType.Move));
            Assert.IsTrue(b.TryTake(ActionType.Minor));
            Assert.IsFalse(b.TryTake(ActionType.Standard));

            var c = Budget();
            Assert.IsTrue(c.TryTake(ActionType.Standard));
            Assert.IsTrue(c.TryTake(ActionType.Minor));
            Assert.IsTrue(c.TryTake(ActionType.Minor));
            Assert.IsFalse(c.TryTake(ActionType.Move));
        }

        [Test]
        public void NoSecondStandard()
        {
            var b = Budget();
            Assert.IsTrue(b.TryTake(ActionType.Standard));
            Assert.IsFalse(b.TryTake(ActionType.Standard));
        }

        [Test]
        public void ImmediateAndOpportunity_NeverOnOwnTurn()
        {
            var b = Budget();
            Assert.IsFalse(b.TryTake(ActionType.Immediate));
            Assert.IsFalse(b.TryTake(ActionType.Opportunity));
        }

        [Test]
        public void Dazed_OneActionTotal()
        {
            var b = Budget(Condition.Dazed);
            Assert.IsTrue(b.TryTake(ActionType.Move));
            Assert.IsFalse(b.TryTake(ActionType.Minor));
            Assert.IsTrue(b.TryTake(ActionType.Free));
        }

        [Test]
        public void Stunned_NoActionsAtAll()
        {
            var b = Budget(Condition.Stunned);
            Assert.IsFalse(b.TryTake(ActionType.Free));
            Assert.IsFalse(b.TryTake(ActionType.Minor));
        }

        [Test]
        public void OneFreeActionAttackPerTurn_ForcedDoesntCount()
        {
            var b = Budget();
            Assert.IsTrue(b.TryFreeActionAttack());
            Assert.IsTrue(b.TryFreeActionAttack(forcedByEnemy: true));
            Assert.IsFalse(b.TryFreeActionAttack());
        }

        [Test]
        public void ExtraAction_AllowsSecondStandard()
        {
            var b = Budget();
            b.AddExtraAction(ActionType.Standard);
            Assert.IsTrue(b.TryTake(ActionType.Standard));
            Assert.IsTrue(b.TryTake(ActionType.Standard));
        }
    }

    // Ref: 02 §5 Usage Types; 03 §5 recharge.
    public class PowerUsageTests
    {
        [Test]
        public void AtWill_Encounter_Daily()
        {
            var p = new PowerUsageTracker();
            p.Register("basic", PowerUsage.AtWill);
            p.Register("enc", PowerUsage.Encounter);
            p.Register("day", PowerUsage.Daily);
            Assert.IsTrue(p.TryUse("basic"));
            Assert.IsTrue(p.TryUse("basic"));
            Assert.IsTrue(p.TryUse("enc"));
            Assert.IsFalse(p.TryUse("enc"));
            Assert.IsTrue(p.TryUse("day"));
            p.ShortRest();
            Assert.IsTrue(p.IsAvailable("enc"));
            Assert.IsFalse(p.IsAvailable("day"));
            p.ExtendedRest();
            Assert.IsTrue(p.IsAvailable("day"));
        }

        [Test]
        public void RechargeDice_RollsOnlyWhenExpended()
        {
            var p = new PowerUsageTracker();
            p.Register("breath", PowerUsage.RechargeDice, 5, 6);
            var none = new ScriptedRandomProvider();
            Assert.AreEqual(0, p.RollRecharges(none).Count, "available powers don't roll");
            p.TryUse("breath");
            Assert.AreEqual(0, p.RollRecharges(new ScriptedRandomProvider(4)).Count);
            Assert.IsFalse(p.IsAvailable("breath"));
            CollectionAssert.AreEqual(new[] { "breath" }, p.RollRecharges(new ScriptedRandomProvider(5)));
            Assert.IsTrue(p.IsAvailable("breath"));
        }

        [Test]
        public void RechargeCondition_AndShortRest()
        {
            var p = new PowerUsageTracker();
            p.Register("bloodied burst", PowerUsage.RechargeCondition);
            p.TryUse("bloodied burst");
            p.Recharge("bloodied burst");
            Assert.IsTrue(p.IsAvailable("bloodied burst"));
            p.TryUse("bloodied burst");
            p.ShortRest();
            Assert.IsTrue(p.IsAvailable("bloodied burst"));
        }
    }

    // Ref: 02 §1, §2, §9; 10_runtime/01 Each Turn; Brief 03.
    public class EncounterTurnTests
    {
        private static Combatant Hero(string id, int initMod) => InitiativeTests.Hero(id, initMod);
        private static Combatant Foe(string id, int initMod, string group = null) => InitiativeTests.Foe(id, group, initMod);

        private static Encounter Start(ScriptedRandomProvider rng, Combatant[] all, Combatant[] surprised = null)
        {
            var e = new Encounter(all, rng);
            e.Start(surprised);
            return e;
        }

        [Test]
        public void SurpriseRound_OneAction_NoActionPoint_SurprisedRemovedAfter_D6()
        {
            var a = Hero("A", 5);
            var m = Foe("M", 0);
            var e = Start(new ScriptedRandomProvider(10, 10), new[] { a, m }, new[] { m });
            Assert.IsTrue(m.Conditions.Has(Condition.Surprised));
            e.BeginTurn();
            Assert.AreEqual(a, e.Active);
            Assert.IsFalse(e.SpendActionPoint(ActionType.Standard));
            Assert.IsTrue(e.TakeAction(ActionType.Standard));
            Assert.IsFalse(e.TakeAction(ActionType.Move));
            Assert.IsFalse(e.UseImmediateAction(m), "surprised creatures take no actions");
            var log = e.EndTurn();
            Assert.IsFalse(m.Conditions.Has(Condition.Surprised));
            StringAssert.Contains("surprise round ends", log.ToString());
            Assert.AreEqual(1, e.Round);
        }

        [Test]
        public void ActionPoint_AdventurerOncePerEncounter()
        {
            var a = Hero("A", 5);
            var m = Foe("M", 0);
            var e = Start(new ScriptedRandomProvider(10, 10), new[] { a, m });
            a.ActionPoints.Count = 2;
            e.BeginTurn();
            Assert.IsTrue(e.SpendActionPoint(ActionType.Standard));
            Assert.IsTrue(e.TakeAction(ActionType.Standard));
            Assert.IsTrue(e.TakeAction(ActionType.Standard));
            Assert.IsFalse(e.SpendActionPoint(ActionType.Standard));
            e.EndTurn();
            e.BeginTurn(); e.EndTurn();
            e.BeginTurn();
            Assert.IsFalse(e.SpendActionPoint(ActionType.Standard), "once per encounter");
        }

        [Test]
        public void ActionPoint_MonsterOncePerRound()
        {
            var a = Hero("A", 5);
            var m = Foe("M", 0);
            m.ActionPoints.Count = 2;
            var e = Start(new ScriptedRandomProvider(10, 10), new[] { a, m });
            e.BeginTurn(); e.EndTurn();
            e.BeginTurn();
            Assert.AreEqual(m, e.Active);
            Assert.IsTrue(e.SpendActionPoint(ActionType.Minor));
            Assert.IsFalse(e.SpendActionPoint(ActionType.Minor));
            e.EndTurn();
            e.BeginTurn(); e.EndTurn();
            e.BeginTurn();
            Assert.IsTrue(e.SpendActionPoint(ActionType.Minor));
        }

        [Test]
        public void ActionPoint_RefusedWhileDazed_D3()
        {
            var a = Hero("A", 5);
            var m = Foe("M", 0);
            var e = Start(new ScriptedRandomProvider(10, 10), new[] { a, m });
            a.AddEffect(new Effect("Daze", "M", DurationKind.EndOfNextTurn).With(Condition.Dazed), "M");
            e.BeginTurn();
            Assert.IsFalse(e.SpendActionPoint(ActionType.Standard));
            Assert.AreEqual(1, a.ActionPoints.Count);
        }

        [Test]
        public void ImmediateAction_OncePerRound_ResetAtOwnTurn()
        {
            var a = Hero("A", 5);
            var m = Foe("M", 0);
            var e = Start(new ScriptedRandomProvider(10, 10), new[] { a, m });
            e.BeginTurn(); // A
            Assert.IsFalse(e.UseImmediateAction(a), "not on own turn");
            Assert.IsTrue(e.UseImmediateAction(m));
            Assert.IsFalse(e.UseImmediateAction(m), "once per round");
            e.EndTurn();
            e.BeginTurn(); // M's turn: M's immediate action comes back
            Assert.IsTrue(m.ImmediateActionAvailable);
            Assert.IsFalse(e.UseImmediateAction(m), "not on own turn");
            Assert.IsTrue(e.UseImmediateAction(a));
            e.EndTurn();
            e.BeginTurn(); // A again
            Assert.IsTrue(a.ImmediateActionAvailable);
            Assert.IsTrue(e.UseImmediateAction(m));
        }

        [Test]
        public void OpportunityAction_OncePerTurn_ResetEachTurn()
        {
            var a = Hero("A", 5);
            var b = Hero("B", 4);
            var m = Foe("M", 0);
            var e = Start(new ScriptedRandomProvider(10, 10, 10), new[] { a, b, m });
            e.BeginTurn(a);
            Assert.IsTrue(e.UseOpportunityAction(m));
            Assert.IsFalse(e.UseOpportunityAction(m));
            e.EndTurn();
            e.BeginTurn(b);
            Assert.IsTrue(e.UseOpportunityAction(m));
        }

        [Test]
        public void Dazed_NoTriggeredActions()
        {
            var a = Hero("A", 5);
            var m = Foe("M", 0);
            var e = Start(new ScriptedRandomProvider(10, 10), new[] { a, m });
            m.AddEffect(new Effect("Daze", "A", DurationKind.SaveEnds).With(Condition.Dazed), "A");
            e.BeginTurn();
            Assert.IsFalse(e.UseOpportunityAction(m));
            Assert.IsFalse(e.UseImmediateAction(m));
        }

        [Test]
        public void Delay_ReturnAfterAnotherTurn_BeneficialEndOfTurnEffectsEnd_D4()
        {
            var a = Hero("A", 5);
            var b = Hero("B", 0);
            var m = Foe("M", 2);
            var e = Start(new ScriptedRandomProvider(10, 10, 10), new[] { a, b, m }); // A15, M12, B10
            var buff = new Effect("Inspire", "A", DurationKind.EndOfTurn) { Beneficial = true, DefenseModifier = 1 };
            var hex = new Effect("Hex", "A", DurationKind.EndOfTurn).With(Condition.Slowed);
            b.AddEffect(buff, "A");
            m.AddEffect(hex, "A");

            e.BeginTurn();
            Assert.AreEqual(a, e.Active);
            e.Delay();
            Assert.AreEqual(0, b.Effects.Count, "beneficial end-of-turn effect on an ally ends");
            Assert.AreEqual(1, m.Effects.Count, "harmful one waits");
            Assert.IsTrue(e.Initiative.IsDelaying(a));

            e.BeginTurn();
            Assert.AreEqual(m, e.Active);
            e.EndTurn();
            e.ReturnFromDelay(a);
            var log = e.BeginTurn();
            Assert.AreEqual(a, e.Active);
            StringAssert.Contains("after delaying", log.ToString());
            e.EndTurn();
            Assert.AreEqual(0, m.Effects.Count, "harmful effect ends after A acts");
            CollectionAssert.AreEqual(new[] { m, a, b }, e.Initiative.Order);
        }

        [Test]
        public void Delay_NeverReturning_LosesTurnKeepsInitiative()
        {
            var a = Hero("A", 5);
            var m = Foe("M", 0);
            var e = Start(new ScriptedRandomProvider(10, 10), new[] { a, m });
            e.BeginTurn();
            e.Delay();
            e.BeginTurn();
            Assert.AreEqual(m, e.Active);
            e.EndTurn();
            e.BeginTurn();
            Assert.AreEqual(a, e.Active);
            Assert.AreEqual(2, e.Round);
            Assert.IsFalse(e.Initiative.IsDelaying(a));
        }

        [Test]
        public void ReadiedAction_MovesBeforeTrigger()
        {
            var a = Hero("A", 5);
            var m = Foe("M", 2);
            var b = Hero("B", 0);
            var e = Start(new ScriptedRandomProvider(10, 10, 10), new[] { a, m, b }); // A, M, B
            e.BeginTurn(); // A
            e.EndTurn();
            e.BeginTurn(); // M
            e.EndTurn();
            e.BeginTurn(); // B readies
            Assert.IsTrue(e.ReadyAction());
            e.EndTurn();
            e.BeginTurn(); // A, round 2
            e.EndTurn();
            e.BeginTurn(); // M triggers B's readied action
            Assert.AreEqual(m, e.Active);
            Assert.IsTrue(e.TakeReadiedAction(b, m));
            Assert.IsFalse(b.ImmediateActionAvailable);
            CollectionAssert.AreEqual(new[] { a, b, m }, e.Initiative.Order);
            e.EndTurn();
            e.BeginTurn();
            Assert.AreEqual(a, e.Active, "B already acted this round by readying");
        }

        [Test]
        public void SecondWind_HealsAndGivesDefense_OncePerEncounter()
        {
            var a = Hero("A", 5);
            var m = Foe("M", 0);
            var e = Start(new ScriptedRandomProvider(10, 10), new[] { a, m });
            a.TakeDamage(new DamageInstance(20));
            e.BeginTurn();
            Assert.IsTrue(e.SecondWind());
            Assert.AreEqual(17, a.HitPoints.Current); // 10 + surge 7
            Assert.AreEqual(4, a.HitPoints.SurgesRemaining);
            Assert.AreEqual(2, a.DefenseModifier());
            Assert.IsFalse(e.TotalDefense(), "standard action already used");
            e.EndTurn();
            e.BeginTurn(); e.EndTurn();
            e.BeginTurn();
            Assert.AreEqual(0, a.DefenseModifier(), "ends at the start of A's next turn");
            Assert.IsFalse(e.SecondWind(), "once per encounter");
            a.ShortRest();
            Assert.IsFalse(a.SecondWindUsed);
        }

        [Test]
        public void TotalDefense_PlusTwo_StacksWithOtherNamedEffects()
        {
            var a = Hero("A", 5);
            var m = Foe("M", 0);
            var e = Start(new ScriptedRandomProvider(10, 10), new[] { a, m });
            e.BeginTurn();
            Assert.IsTrue(e.TotalDefense());
            a.AddEffect(new Effect("Shield of faith", "X", DurationKind.EndOfEncounter) { DefenseModifier = 1 }, "A");
            Assert.AreEqual(3, a.DefenseModifier());
        }

        [Test]
        public void UsePower_NeedsActionAndUse()
        {
            var a = Hero("A", 5);
            var m = Foe("M", 0);
            a.Powers.Register("enc", PowerUsage.Encounter);
            a.Powers.Register("free attack", PowerUsage.AtWill);
            a.Powers.Register("minor", PowerUsage.AtWill);
            var e = Start(new ScriptedRandomProvider(10, 10), new[] { a, m });
            e.BeginTurn();
            Assert.IsTrue(e.UsePower("enc", ActionType.Standard));
            Assert.IsFalse(e.UsePower("enc", ActionType.Move), "expended");
            Assert.IsTrue(e.UsePower("free attack", ActionType.Free));
            Assert.IsFalse(e.UsePower("free attack", ActionType.Free), "one free-action attack power per turn");
            Assert.IsTrue(e.UsePower("minor", ActionType.Minor, isAttack: false));
        }

        [Test]
        public void MonsterRecharge_RolledAtStartOfItsTurn()
        {
            var a = Hero("A", 5);
            var m = Foe("M", 0);
            m.Powers.Register("breath", PowerUsage.RechargeDice, 6);
            m.Powers.TryUse("breath");
            var e = Start(new ScriptedRandomProvider(10, 10, 6), new[] { a, m });
            e.BeginTurn(); e.EndTurn();
            var log = e.BeginTurn();
            Assert.AreEqual(m, e.Active);
            Assert.IsTrue(m.Powers.IsAvailable("breath"));
            StringAssert.Contains("recharges breath", log.ToString());
        }

        [Test]
        public void DyingCreature_HasTurnButNoActions()
        {
            var a = Hero("A", 5);
            var m = Foe("M", 0);
            var e = Start(new ScriptedRandomProvider(10, 10, 12), new[] { a, m });
            a.TakeDamage(new DamageInstance(30));
            e.BeginTurn();
            Assert.AreEqual(a, e.Active);
            Assert.IsFalse(e.TakeAction(ActionType.Minor));
            Assert.IsFalse(e.TakeAction(ActionType.Free));
            var log = e.EndTurn();
            StringAssert.Contains("death save", log.ToString());
        }

        [Test]
        public void MonsterGroup_EachTakesOwnTurn_InChosenOrder_D2()
        {
            var a = Hero("A", 0);
            var g1 = Foe("G1", 3, "goblin");
            var g2 = Foe("G2", 3, "goblin");
            var e = Start(new ScriptedRandomProvider(10, 12), new[] { a, g1, g2 });
            CollectionAssert.AreEqual(new[] { g1, g2 }, e.CandidatesForNextTurn());
            e.BeginTurn(g2);
            e.EndTurn();
            e.BeginTurn();
            Assert.AreEqual(g1, e.Active);
            e.EndTurn();
            e.BeginTurn();
            Assert.AreEqual(a, e.Active);
        }

        [Test]
        public void End_EndsEncounterEffects()
        {
            var a = Hero("A", 5);
            var e = Start(new ScriptedRandomProvider(10), new[] { a });
            a.AddEffect(new Effect("Rage", "A", DurationKind.EndOfEncounter) { DefenseModifier = -2 }, "A");
            e.End();
            Assert.IsTrue(e.IsOver);
            Assert.AreEqual(0, a.Effects.Count);
            Assert.Throws<InvalidOperationException>(() => e.BeginTurn());
        }
    }
}
