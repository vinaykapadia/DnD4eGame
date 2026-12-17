using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Exploration
{
    /// <summary>One way to perform a ritual now: its target, its price, and why it can't be done (null: it can).</summary>
    public sealed class RitualOption
    {
        public PartyMember Performer { get; internal set; }
        public RitualDefinition Ritual { get; internal set; }
        public bool Scroll { get; internal set; }
        public string Label { get; internal set; }
        /// <summary>Component cost in gp, paid from residuum first, then gold.</summary>
        public int Cost { get; internal set; }
        public string Why { get; internal set; }
        public PartyMember Target { get; internal set; }
        public Door Door { get; internal set; }
        /// <summary>A disease id, a language, or an item key.</summary>
        public string Value { get; internal set; }
    }

    /// <summary>
    /// Rituals: learning them into a ritual book, buying scrolls and performing them.
    /// Ref: 05_feats_and_rituals/05_rituals_and_martial_practices.md "10. Rituals (PHB pp. 296–315)".
    /// </summary>
    public sealed partial class ExplorationSession
    {
        private const string RitualCasterFeat = "ritual-caster";

        public bool IsRitualCaster(PartyMember m) => m.Creature.HasFeat(RitualCasterFeat);

        /// <summary>
        /// The rituals in the hero's book: bought ones, the class feature's picks, and the cleric's Gentle Repose
        /// (04_character_creation_and_classes cleric.md "Ritual Casting").
        /// </summary>
        public IEnumerable<RitualDefinition> RitualBook(PartyMember m)
        {
            var ids = new HashSet<string>((m.Build.Rituals ?? new List<string>()).Concat(m.Build.FreeRituals ?? new List<string>()), StringComparer.Ordinal);
            if (m.Sheet.Class.Id == "cleric") ids.Add("gentle-repose");
            return _library.Rituals.Where(r => ids.Contains(r.Id));
        }

        /// <summary>
        /// Whether the class feature still gives this ritual free. Wizard: three 1st-level rituals, two more of 5th level or
        /// lower at 5th level (wizard "Arcanist's Spellbook"). Cleric: one 1st-level ritual besides Gentle Repose.
        /// </summary>
        public bool IsFreeRitual(PartyMember m, RitualDefinition r)
        {
            if (!IsRitualCaster(m) || r.Level > m.Level || RitualBook(m).Contains(r)) return false;
            var taken = (m.Build.FreeRituals ?? new List<string>()).Select(_library.Ritual).ToList();
            switch (m.Sheet.Class.Id)
            {
                case "cleric": return r.Level == 1 && taken.Count < 1;
                case "invoker": return r.Level == 1 && taken.Count < 1; // PHB2 p. 101: Hand of Fate (not built) and one 1st-level ritual
                case "wizard":
                    int first = taken.Count(t => t.Level == 1);
                    if (r.Level == 1 && first < 3) return true;
                    return m.Level >= 5 && taken.Count - first + Math.Max(0, first - 3) < 2;
                default: return false;
            }
        }

        public string WhyCannotLearn(PartyMember m, RitualDefinition r)
        {
            if (WhyCannotTrade() is string why) return why;
            if (!m.IsUp) return "the hero isn't up to it";
            if (!IsRitualCaster(m)) return "needs the Ritual Caster feat";
            if (RitualBook(m).Contains(r)) return "already in the book";
            if (r.Level > m.Level) return $"needs level {r.Level}";
            if (IsFreeRitual(m, r)) return null;
            if (WhyCannotRest() is string busy) return busy;
            if (Inventory.Gold < r.PriceGp) return $"it costs {r.PriceGp} gp; the party has {Inventory.Gold} gp";
            return null;
        }

        /// <summary>
        /// Puts a ritual in the hero's book, mastered. A class pick is free; otherwise it is copied for its market price in
        /// 8 hours ("Ritual Books (PHB p. 298)": copying a ritual you haven't mastered masters it).
        /// </summary>
        public string Learn(PartyMember m, string ritualId)
        {
            var r = _library.Ritual(ritualId);
            if (WhyCannotLearn(m, r) is string why) return why;
            bool free = IsFreeRitual(m, r);
            var build = m.Build.Copy();
            (free ? build.FreeRituals : build.Rituals).Add(r.Id);
            m.Build = build;
            if (!free)
            {
                Inventory.Gold -= r.PriceGp;
                PassTime(8 * GameClock.Hour);
            }
            Say(free ? $"{m.Creature.Id} writes {r.Name} into the ritual book (class feature)."
                : $"{Clock}: {m.Creature.Id} copies {r.Name} into the ritual book for {r.PriceGp} gp ({Inventory.Gold} gp left).");
            Inventory.NotifyChanged();
            return null;
        }

        /// <summary>A scroll holds one use and costs the market price ("Ritual Scrolls (PHB p. 298)").</summary>
        public string BuyScroll(string ritualId)
        {
            if (WhyCannotTrade() is string why) return why;
            var r = _library.Ritual(ritualId);
            if (Inventory.Gold < r.PriceGp) return $"it costs {r.PriceGp} gp; the party has {Inventory.Gold} gp";
            Inventory.Gold -= r.PriceGp;
            Inventory.Scrolls.Add(r.Id);
            Say($"The party buys a scroll of {r.Name} for {r.PriceGp} gp ({Inventory.Gold} gp left).");
            Inventory.NotifyChanged();
            return null;
        }

        /// <summary>The languages Comprehend Language can be aimed at: those the game's monsters speak, besides Common.</summary>
        public IEnumerable<string> Languages() => _library.Monsters.SelectMany(d => d.Languages).Where(l => l != "Common")
            .Distinct().OrderBy(l => l, StringComparer.Ordinal);

        /// <summary>Up to four allies within 5 squares help ("Performing a Ritual (PHB p. 298–299)": Assisting).</summary>
        public IReadOnlyList<PartyMember> RitualAssistants(PartyMember performer) =>
            Party.Where(p => p != performer && p.IsUp && Grid.IsPlaced(p.Creature) && Grid.IsPlaced(performer.Creature)
                             && Chebyshev(Grid.PositionOf(p.Creature), Grid.PositionOf(performer.Creature)) <= 5).Take(4).ToList();

        /// <summary>The targets a ritual could be performed on now, each with its cost and what stops it.</summary>
        public List<RitualOption> RitualOptions(PartyMember performer, RitualDefinition r, bool scroll)
        {
            var list = new List<RitualOption>();
            RitualOption Add(string label, int cost, string why = null)
            {
                var o = new RitualOption { Performer = performer, Ritual = r, Scroll = scroll, Label = label, Cost = cost, Why = why };
                list.Add(o);
                return o;
            }
            int level = performer.Level;
            switch (r.Effect)
            {
                case RitualEffect.ComprehendLanguage:
                    foreach (var l in Languages()) Add(l, r.ComponentGp).Value = l;
                    break;
                case RitualEffect.GentleRepose:
                    foreach (var t in Party.Where(p => p.IsDead))
                        Add(t.Creature.Id, r.ComponentGp, t.Reposed ? "already reposed" : null).Target = t;
                    break;
                case RitualEffect.RaiseDead:
                    // Heroic-tier component cost; paragon and epic characters cost more.
                    foreach (var t in Party.Where(p => p.IsDead))
                    {
                        long days = (Clock.Seconds - (t.DiedAt ?? Clock.Seconds)) / (24 * GameClock.Hour);
                        Add(t.Creature.Id, r.ComponentGp, days > (t.Reposed ? 150 : 30) ? "dead too long" : null).Target = t;
                    }
                    break;
                case RitualEffect.CureDisease:
                    foreach (var t in Party.Where(p => !p.IsDead))
                        foreach (var d in t.Creature.Diseases)
                        {
                            var o = Add($"{t.Creature.Id}: {d.Definition.Name} (level {d.Definition.Level})", r.ComponentGp);
                            o.Target = t;
                            o.Value = d.Definition.Id;
                        }
                    break;
                case RitualEffect.DetectSecretDoors:
                    Add("Search for secret doors", r.ComponentGp);
                    break;
                case RitualEffect.Knock:
                    foreach (var d in Doors.Where(d => d.Visible && d.Locked))
                        Add($"Door {d.Definition.Id}", r.ComponentGp, HeroesAt(d).Contains(performer) ? null : "not next to the door").Door = d;
                    break;
                case RitualEffect.BrewPotion:
                    foreach (var i in ShopStock().Where(i => i.Category == ItemCategory.Potion && i.Level <= level))
                        Add(i.Name, i.Price).Value = i.Key;
                    break;
                case RitualEffect.EnchantMagicItem:
                    // Only common items can be made (RC pp. 275–277 rarity); any item can be raised 5 levels.
                    foreach (var key in Inventory.Stash.Distinct())
                    {
                        var item = MagicItem.Parse(key, _library);
                        if (item == null || item.Category == ItemCategory.Potion) continue;
                        int up = item.Level + 5;
                        if (up > level || !MagicItem.LevelsOf(item.Definition).Contains(up)) continue;
                        var better = MagicItem.Versions(item.Definition, _library)
                            .FirstOrDefault(v => v.Level == up && v.BaseWeapon?.Id == item.BaseWeapon?.Id && v.BaseArmor?.Id == item.BaseArmor?.Id);
                        if (better != null) Add($"Raise {item.Name} to {better.Name}", better.Price - item.Price).Value = key + ">" + better.Key;
                    }
                    foreach (var i in ShopStock().Where(i => i.Category != ItemCategory.Potion && i.Level <= level))
                        Add($"Make {i.Name}", i.Price).Value = i.Key;
                    break;
                case RitualEffect.DisenchantMagicItem:
                    foreach (var key in Inventory.Stash.Distinct())
                    {
                        var item = MagicItem.Parse(key, _library);
                        if (item != null && item.Level <= level) Add($"{item.Name} ({ResiduumFrom(item)} gp of residuum)", r.ComponentGp).Value = key;
                    }
                    break;
            }
            foreach (var o in list)
                o.Why = WhyCannotPerform(performer, r, scroll) ?? o.Why ?? WhyCannotPay(performer, r, o.Cost);
            return list;
        }

        /// <summary>Why this hero can't perform the ritual at all now, or null.</summary>
        public string WhyCannotPerform(PartyMember performer, RitualDefinition r, bool scroll)
        {
            if (WhyCannotRest() is string busy) return busy;
            if (!performer.IsUp) return "the hero isn't up to it";
            // Anyone can use a scroll, whatever the level ("Using a ritual scroll (PHB p. 299)").
            if (scroll) return Inventory.Scrolls.Contains(r.Id) ? null : "the party has no such scroll";
            if (!IsRitualCaster(performer)) return "needs the Ritual Caster feat";
            if (!RitualBook(performer).Contains(r)) return "not in the hero's book";
            return r.Level > performer.Level ? $"needs level {r.Level}" : null;
        }

        private string WhyCannotPay(PartyMember performer, RitualDefinition r, int cost)
        {
            if (Inventory.Gold + Inventory.Residuum < cost) return $"the components cost {cost} gp";
            if (r.Surges > 0 && RitualAssistants(performer).Concat(new[] { performer }).Sum(p => p.Creature.HitPoints.SurgesRemaining) < r.Surges)
                return "no healing surge to give";
            return null;
        }

        /// <summary>"Disenchant Magic Item (PHB p. 304)": 20% of a common item's value, 50% uncommon, 100% rare.</summary>
        private static int ResiduumFrom(MagicItem item) =>
            item.Price * (item.Rarity == ItemRarity.Rare ? 100 : item.Rarity == ItemRarity.Uncommon ? 50 : 20) / 100;

        /// <summary>
        /// Performs the ritual: the time passes, the components are spent and the effect happens. Returns why not, or null.
        /// </summary>
        public string Perform(RitualOption option)
        {
            var r = option.Ritual;
            var performer = option.Performer;
            // The offer may be stale: look it up again.
            var o = RitualOptions(performer, r, option.Scroll)
                .FirstOrDefault(x => x.Value == option.Value && x.Target == option.Target && x.Door == option.Door);
            if (o == null) return "not possible any more";
            if (o.Why != null) return o.Why;
            var assistants = RitualAssistants(performer);

            PassTime(r.Minutes * GameClock.Minute / (o.Scroll ? 2 : 1));
            Say($"{Clock}: {performer.Creature.Id} performs {r.Name}" + (o.Scroll ? " from a scroll" : "")
                + (assistants.Count > 0 ? $" with help from {string.Join(", ", assistants.Select(a => a.Creature.Id))}" : "") + ".");

            // Components: residuum first (it serves any ritual and can't be sold here), then gold.
            int dust = Math.Min(Inventory.Residuum, o.Cost);
            Inventory.Residuum -= dust;
            Inventory.Gold -= o.Cost - dust;
            if (o.Cost > 0) Say($"Components: {o.Cost} gp" + (dust > 0 ? $" ({dust} gp of residuum)" : "") + $"; {Inventory.Gold} gp left.");
            for (int i = 0; i < r.Surges; i++)
            {
                var giver = new[] { performer }.Concat(assistants).OrderByDescending(p => p.Creature.HitPoints.SurgesRemaining).First();
                giver.Creature.HitPoints.SpendSurgeOnly();
                Say($"{giver.Creature.Id} gives a healing surge.");
            }
            if (o.Scroll) Inventory.Scrolls.Remove(r.Id);

            Complete(o, assistants);
            NoteDeaths();
            Inventory.NotifyChanged();
            return null;
        }

        /// <summary>
        /// The ritual's skill check, made at the end with no taking 10. Assistants use Aid Another: DC 10 + half their level,
        /// +2 on a success and -1 on a failure (01_core_mechanics_and_skills.md "Aid Another (RC p. 128)").
        /// </summary>
        private int RitualCheck(PartyMember performer, RitualDefinition r, IReadOnlyList<PartyMember> assistants, int bonus = 0)
        {
            var skill = r.KeySkills.OrderByDescending(performer.Skill).First();
            int aid = 0;
            foreach (var a in assistants)
                aid += SkillChecks.D20(_random) + a.Skill(skill) >= 10 + a.Level / 2 ? 2 : -1;
            int d20 = SkillChecks.D20(_random);
            int total = d20 + performer.Skill(skill) + aid + bonus;
            string name = char.ToUpperInvariant(skill[0]) + skill.Substring(1);
            Say($"{name} check: {total} (d20 {d20}" + (aid != 0 ? $", allies {aid:+0;-0}" : "") + ").");
            return total;
        }

        private void Complete(RitualOption o, IReadOnlyList<PartyMember> assistants)
        {
            var r = o.Ritual;
            var performer = o.Performer;
            var target = o.Target;
            switch (r.Effect)
            {
                case RitualEffect.ComprehendLanguage:
                {
                    int total = RitualCheck(performer, r, assistants);
                    performer.Understands[o.Value] = Clock.Seconds + 24 * GameClock.Hour;
                    Say($"{performer.Creature.Id} understands {o.Value}" + (total >= 35 ? " and can speak it" : "") + " for 24 hours.");
                    break;
                }
                case RitualEffect.GentleRepose:
                    target.Reposed = true;
                    Say($"{target.Creature.Id}'s body can be raised for 150 days.");
                    break;
                case RitualEffect.RaiseDead:
                    Raise(target, performer);
                    break;
                case RitualEffect.CureDisease:
                    Cure(target, o.Value, RitualCheck(performer, r, assistants));
                    break;
                case RitualEffect.DetectSecretDoors:
                {
                    int arcana = RitualCheck(performer, r, assistants);
                    // The result is a bonus to the Perception check made at once, which the helpers can't aid.
                    int total = SkillChecks.D20(_random) + performer.Skill("perception") + arcana;
                    var from = Grid.SpaceOf(performer.Creature);
                    var found = Doors.Where(d => d.Secret && !d.Found && total >= SkillChecks.HardDc(performer.Level)
                                                 && GridGeometry.LineOfSight(Grid, from, GridRect.Square(d.Position))).ToList();
                    foreach (var d in found) Reveal(d);
                    Say($"Perception {total}: " + (found.Count > 0 ? "a secret door appears!" : "there is no secret door in sight."));
                    break;
                }
                case RitualEffect.Knock:
                {
                    int total = RitualCheck(performer, r, assistants, 5);
                    int dc = o.Door.Definition.LockDc ?? SkillChecks.HardDc(performer.Level);
                    if (total >= dc) o.Door.Locked = false;
                    Say(total >= dc ? $"Against DC {dc}: the lock opens." : $"Against DC {dc}: the lock holds.");
                    break;
                }
                case RitualEffect.BrewPotion:
                case RitualEffect.EnchantMagicItem:
                {
                    var parts = o.Value.Split('>');
                    if (parts.Length == 2) Inventory.Stash.Remove(parts[0]);
                    var made = MagicItem.Parse(parts[parts.Length - 1], _library);
                    Inventory.Stash.Add(made.Key);
                    Say($"The party now has {made.Name}.");
                    break;
                }
                case RitualEffect.DisenchantMagicItem:
                {
                    var item = MagicItem.Parse(o.Value, _library);
                    Inventory.Stash.Remove(o.Value);
                    Inventory.Residuum += ResiduumFrom(item);
                    Say($"{item.Name} crumbles into {ResiduumFrom(item)} gp of residuum ({Inventory.Residuum} gp in all).");
                    break;
                }
            }
        }

        /// <summary>"Raise Dead (PHB p. 311)".</summary>
        private void Raise(PartyMember target, PartyMember performer)
        {
            var c = target.Creature;
            c.HitPoints.Raise();
            c.ShortRest();
            c.Powers.ExtendedRest();
            c.EffectList.Clear();
            c.ActionPoints.Count = 1;
            c.DeathPenaltyMilestones = 3;
            target.DiedAt = null;
            target.Reposed = false;
            var at = Grid.PositionOf(performer.Creature);
            var taken = new HashSet<GridPos>(Living.Where(p => p != target && Grid.IsPlaced(p.Creature)).Select(p => Grid.PositionOf(p.Creature)));
            Grid.Place(c, NearestFree(at, taken, c) ?? at);
            Say($"{c.Id} returns to life (-1 to attacks, checks and saves until three milestones).");
        }

        /// <summary>"Cure Disease (PHB p. 303)": the Heal check, less the disease's level, decides the damage.</summary>
        private void Cure(PartyMember target, string diseaseId, int heal)
        {
            var c = target.Creature;
            var state = c.Diseases.First(d => d.Definition.Id == diseaseId);
            int result = heal - state.Definition.Level;
            c.Diseases.Remove(state);
            var hp = c.HitPoints;
            hp.CannotRegainHitPoints = c.Diseases.Any(d => d.Current?.CannotRegainHitPoints == true);
            int damage = result >= 30 ? 0 : result >= 20 ? hp.Maximum / 4 : result >= 10 ? hp.Maximum / 2 : hp.Maximum;
            Say($"{c.Id} is cured of {state.Definition.Name} (result {result} after the disease's level).");
            if (result <= 0) hp.TakeDamage(hp.Temporary + Math.Max(1, hp.Current + hp.BloodiedValue)); // down to dead
            else if (damage > 0)
            {
                hp.TakeDamage(damage);
                Say($"The cure does {damage} damage.");
            }
            if (hp.IsDead)
            {
                Say($"The cure is too much: {c.Id} dies.");
                if (Grid.IsPlaced(c)) Grid.Remove(c);
            }
            else if (hp.IsDying)
            {
                // With no one attacking, an ally's first aid is sure to work in time.
                hp.Stabilize();
                Say($"{c.Id} is unconscious; the others stabilize them. A short rest will bring them round.");
            }
        }

        private void NoteDeaths()
        {
            foreach (var p in Party)
                if (p.IsDead) p.DiedAt = p.DiedAt ?? Clock.Seconds;
                else { p.DiedAt = null; p.Reposed = false; }
        }

        private void PassMilestone()
        {
            foreach (var p in Living.Where(p => p.Creature.DeathPenaltyMilestones > 0))
                if (--p.Creature.DeathPenaltyMilestones == 0) Say($"{p.Creature.Id}'s death penalty fades.");
        }
    }
}
