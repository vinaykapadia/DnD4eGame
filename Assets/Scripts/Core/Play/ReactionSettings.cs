using DnD4e.Core.Content;

namespace DnD4e.Core.Play
{
    /// <summary>
    /// Which of the party's reactions the player answers at the screen. Anything switched off is decided by the computer
    /// (the hero AI), so the player is only asked about the kinds they chose. Applies to the party's heroes; monsters follow
    /// their own setting. The flags say what the computer takes over, so a new game (all false) asks the player about everything,
    /// as before, and a save (which leaves out false flags) loads the same way.
    /// Ref: Docs/RulesCorpus/02_combat_and_conditions.md Action Types (immediate interrupt, immediate reaction, opportunity action).
    /// </summary>
    public sealed class ReactionSettings
    {
        /// <summary>The computer decides the party's opportunity attacks (also the ones a power's effect provokes).</summary>
        public bool AutoOpportunityAttacks { get; set; }

        /// <summary>The computer decides immediate interrupts, such as Combat Challenge.</summary>
        public bool AutoInterrupts { get; set; }

        /// <summary>The computer decides immediate reactions.</summary>
        public bool AutoReactions { get; set; }

        /// <summary>Whether the player is asked about a triggered power. Free and other actions are always the player's.</summary>
        public bool PlayerHandles(PowerDefinition power)
        {
            if (power == null) return true;
            switch (power.Action)
            {
                case PowerAction.ImmediateInterrupt: return !AutoInterrupts;
                case PowerAction.ImmediateReaction: return !AutoReactions;
                case PowerAction.Opportunity: return !AutoOpportunityAttacks;
                default: return true;
            }
        }

        public ReactionSettings Clone() => new ReactionSettings
        {
            AutoOpportunityAttacks = AutoOpportunityAttacks,
            AutoInterrupts = AutoInterrupts,
            AutoReactions = AutoReactions,
        };
    }
}
