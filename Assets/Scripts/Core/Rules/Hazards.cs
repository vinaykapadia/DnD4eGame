using System;
using DnD4e.Core.Combat;

namespace DnD4e.Core.Rules
{
    /// <summary>Ref: Docs/RulesCorpus/02_combat_and_conditions.md "Falling (RC p. 209)".</summary>
    public static class Falling
    {
        /// <summary>"1d10 damage per 10 feet fallen (max 50d10)".</summary>
        public static int Dice10(int feet) => Math.Min(50, Math.Max(0, feet) / 10);

        public static int Damage(IRandomProvider random, int feet)
        {
            int total = 0;
            for (int i = 0; i < Dice10(feet); i++) total += random.NextInclusive(1, 10);
            return total;
        }

        /// <summary>Trained Acrobatics: "reduce damage by one-half the check result (round down)"
        /// (01_core_mechanics_and_skills.md "Acrobatics").</summary>
        public static int Reduced(int damage, int acrobaticsCheck) => Math.Max(0, damage - Math.Max(0, acrobaticsCheck) / 2);
    }

    public enum WaterState
    {
        Calm,
        Rough,
        Stormy,
    }

    public enum SwimOutcome
    {
        Swim,
        TreadWater,
        Sink,
    }

    /// <summary>Ref: Docs/RulesCorpus/01_core_mechanics_and_skills.md "Athletics" (Swim); 02 "Aquatic Combat (RC pp. 255–256)".</summary>
    public static class Swimming
    {
        public static int Dc(WaterState water) => water == WaterState.Calm ? 10 : water == WaterState.Rough ? 15 : 20;

        /// <summary>Success swims; failing by 4 or less treads water; failing by 5 or more sinks 1 square.</summary>
        public static SwimOutcome Check(WaterState water, int athleticsCheck)
        {
            int dc = Dc(water);
            return athleticsCheck >= dc ? SwimOutcome.Swim : athleticsCheck > dc - 5 ? SwimOutcome.TreadWater : SwimOutcome.Sink;
        }

        /// <summary>Underwater: -2 with fire powers, and -2 with any weapon outside the spear and crossbow groups.</summary>
        public static int AttackPenalty(bool firePower, bool weaponAttack, bool spearOrCrossbow) =>
            (firePower ? -2 : 0) + (weaponAttack && !spearOrCrossbow ? -2 : 0);
    }

    /// <summary>
    /// Running out of air. Ref: Docs/RulesCorpus/01_core_mechanics_and_skills.md "Starvation, Thirst, and Suffocation (RC p. 180)":
    /// after 3 minutes, a DC 20 Endurance check each round, +5 each time; a failure costs a healing surge, or with none left
    /// damage equal to the creature's level.
    /// </summary>
    public sealed class Suffocation
    {
        public const int BreathSeconds = 180;

        public int Checks { get; private set; }
        private bool _failed;

        /// <summary>DC 20, then 25, 30 and so on. After the first failure the next check is at least DC 25.</summary>
        public int NextDc => 20 + 5 * Math.Max(Checks, _failed ? 1 : 0);

        /// <summary>Resolves one check. Returns the damage taken (0 when the check succeeds or a surge is lost instead).</summary>
        public int Check(int enduranceCheck, HitPoints hp, int level)
        {
            bool success = enduranceCheck >= NextDc;
            Checks++;
            if (success) return 0;
            _failed = true;
            if (hp.SurgesRemaining > 0)
            {
                hp.LoseSurges(1);
                return 0;
            }
            return level;
        }

        /// <summary>The creature breathes again.</summary>
        public void Reset()
        {
            Checks = 0;
            _failed = false;
        }
    }
}
