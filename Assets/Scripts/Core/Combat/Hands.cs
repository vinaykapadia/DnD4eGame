using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;

namespace DnD4e.Core.Combat
{
    /// <summary>A weapon lying on the battle grid (dropped, or thrown and not picked up yet).</summary>
    public sealed class GroundItem
    {
        public WeaponDefinition Weapon { get; }
        public GridPos Position { get; }
        public GroundItem(WeaponDefinition weapon, GridPos position)
        {
            Weapon = weapon ?? throw new ArgumentNullException(nameof(weapon));
            Position = position;
        }
        public override string ToString() => $"{Weapon.Name} at {Position}";
    }

    public enum HandSlot
    {
        Main,
        Off,
    }

    /// <summary>
    /// What a creature holds and carries, and the actions that change it (Brief 08 G11: the rules are followed exactly).
    /// A creature has two hands: the main hand and the off hand. A two-handed weapon (or a versatile one held in both hands)
    /// fills both; a shield fills the off hand (the gear rules' "a shield needs a free hand").
    /// Ref: 02_combat_and_conditions.md "Manipulating Objects (RC pp. 244–246)": draw or sheathe a weapon is a minor action and
    /// drawing needs a free hand; dropping a held item is free and it lands in your space; picking up an item is a minor
    /// action, in reach or your space, not from an enemy's space unless it is helpless; loading a crossbow is a minor action.
    /// 06_equipment_and_magic_items/01_mundane_equipment.md "Weapon properties": any load weapon needs two hands to load
    /// (even a sling); "load free" weapons are drawn and loaded as part of the attack; ranged weapons can't be used with melee
    /// powers except as improvised melee weapons, and melee weapons can't be used with ranged powers unless thrown.
    /// </summary>
    public static class Hands
    {
        public static int HandsFor(WeaponDefinition w) => w == null ? 0 : w.TwoHanded ? 2 : 1;

        /// <summary>Hands not holding a weapon or a shield. A versatile weapon held in both hands counts as one, since its
        /// wielder can let go with one hand whenever it needs to.</summary>
        public static int FreeHands(Combatant c)
        {
            int used = HandsFor(c.MainWeapon) + HandsFor(c.OffHandWeapon) + (c.Shield != null ? 1 : 0);
            return Math.Max(0, 2 - used);
        }

        /// <summary>Hands free for loading a held load weapon: two-handed ones load with their own hands; one-handed ones
        /// need the other hand free.</summary>
        public static bool CanLoad(Combatant c, WeaponDefinition w) => w.TwoHanded || FreeHands(c) >= 1;

        public static bool IsLoadWeapon(WeaponDefinition w) => w != null && w.Properties.Any(p => p.StartsWith("Load", StringComparison.OrdinalIgnoreCase));
        public static bool LoadsAsMinor(WeaponDefinition w) => w != null && w.HasProperty("Load minor");
        public static bool IsThrown(WeaponDefinition w) => w != null && !w.Ranged && (w.HasProperty("Light thrown") || w.HasProperty("Heavy thrown"));

        /// <summary>The held weapon a ranged weapon attack uses: a ranged weapon in either hand, else a thrown weapon.</summary>
        public static WeaponDefinition HeldRangedWeapon(Combatant c) =>
            new[] { c.MainWeapon, c.OffHandWeapon }.FirstOrDefault(w => w != null && w.Ranged && w.LongRange != null)
            ?? new[] { c.MainWeapon, c.OffHandWeapon }.FirstOrDefault(IsThrown);

        /// <summary>Why the held ranged weapon can't shoot right now (no hand to load it, not loaded), or null.</summary>
        public static string CannotShoot(Combatant c, WeaponDefinition w)
        {
            if (w == null) return "no ranged weapon in hand";
            if (!IsLoadWeapon(w)) return null;
            if (!CanLoad(c, w)) return $"the {w.Name.ToLowerInvariant()} needs a free hand to load";
            if (LoadsAsMinor(w) && c.LoadedWeapon != w) return $"the {w.Name.ToLowerInvariant()} isn't loaded";
            return null;
        }

        /// <summary>Sets the grip after the hands change: two-handed weapons need both hands; a versatile weapon goes back to
        /// both hands when the creature prefers that and the other hand is empty.</summary>
        public static void Regrip(Combatant c)
        {
            if (c.MainWeapon == null && c.OffHandWeapon != null)
            {
                // With only one weapon in hand, that weapon is the creature's main weapon.
                c.MainWeapon = c.OffHandWeapon;
                c.OffHandWeapon = null;
            }
            var m = c.MainWeapon;
            c.WieldingTwoHanded = m != null && (m.TwoHanded
                || (c.PrefersTwoHanded && m.HasProperty("Versatile") && c.OffHandWeapon == null && c.Shield == null));
            if (c.LoadedWeapon != null && c.LoadedWeapon != c.MainWeapon && c.LoadedWeapon != c.OffHandWeapon) c.LoadedWeapon = null;
        }

        public static string WhyCannotDraw(Combatant c, WeaponDefinition w)
        {
            if (!c.Stowed.Contains(w)) return $"no {w.Name.ToLowerInvariant()} to draw";
            if (FreeHands(c) < HandsFor(w)) return $"drawing a {w.Name.ToLowerInvariant()} needs {(HandsFor(w) == 2 ? "both hands" : "a free hand")}";
            return null;
        }

        /// <summary>Draws a stowed weapon into the main hand (or the off hand when the main hand is full).</summary>
        public static void Draw(Combatant c, WeaponDefinition w)
        {
            var why = WhyCannotDraw(c, w);
            if (why != null) throw new InvalidOperationException(why);
            c.Stowed.Remove(w);
            if (c.MainWeapon == null) c.MainWeapon = w;
            else c.OffHandWeapon = w;
            Regrip(c);
        }

        public static WeaponDefinition Held(Combatant c, HandSlot hand) => hand == HandSlot.Main ? c.MainWeapon : c.OffHandWeapon;

        private static WeaponDefinition Release(Combatant c, HandSlot hand)
        {
            var w = Held(c, hand) ?? throw new InvalidOperationException("nothing in that hand");
            if (hand == HandSlot.Main) c.MainWeapon = null;
            else c.OffHandWeapon = null;
            if (c.LoadedWeapon == w) c.LoadedWeapon = null;
            Regrip(c);
            return w;
        }

        public static WeaponDefinition Sheathe(Combatant c, HandSlot hand)
        {
            var w = Release(c, hand);
            c.Stowed.Add(w);
            return w;
        }

        /// <summary>Drops a held weapon into the creature's space (its origin square).</summary>
        public static GroundItem Drop(Combatant c, HandSlot hand, BattleGrid grid)
        {
            var w = Release(c, hand);
            var item = new GroundItem(w, grid.PositionOf(c));
            grid.Items.Add(item);
            return item;
        }

        /// <summary>Why <paramref name="c"/> can't pick up <paramref name="item"/>: it must be in the creature's space or
        /// within its reach, not in another creature's space unless that creature is an ally (willing) or helpless, and the
        /// creature needs the hands to hold it.</summary>
        public static string WhyCannotPickUp(Combatant c, GroundItem item, BattleGrid grid)
        {
            if (!grid.Items.Contains(item)) return "that item isn't there";
            var space = grid.SpaceOf(c);
            var square = GridRect.Square(item.Position);
            if (!space.Overlaps(square) && Targeting.Range(grid, space, square) > Math.Max(1, c.Reach)) return $"the {item.Weapon.Name.ToLowerInvariant()} is out of reach";
            var other = grid.OccupantsOf(square, c).FirstOrDefault();
            if (other != null && !other.IsAllyOf(c) && !other.Conditions.Has(Condition.Helpless))
                return $"the {item.Weapon.Name.ToLowerInvariant()} is in {other.Id}'s space";
            if (FreeHands(c) < HandsFor(item.Weapon)) return $"picking up a {item.Weapon.Name.ToLowerInvariant()} needs {(HandsFor(item.Weapon) == 2 ? "both hands" : "a free hand")}";
            return null;
        }

        public static void PickUp(Combatant c, GroundItem item, BattleGrid grid)
        {
            var why = WhyCannotPickUp(c, item, grid);
            if (why != null) throw new InvalidOperationException(why);
            grid.Items.Remove(item);
            if (c.MainWeapon == null) c.MainWeapon = item.Weapon;
            else c.OffHandWeapon = item.Weapon;
            Regrip(c);
        }

        /// <summary>The held weapon that needs a minor action to load and isn't loaded, or null.</summary>
        public static WeaponDefinition Unloaded(Combatant c) =>
            new[] { c.MainWeapon, c.OffHandWeapon }.FirstOrDefault(w => LoadsAsMinor(w) && c.LoadedWeapon != w);

        public static string WhyCannotLoad(Combatant c)
        {
            var w = Unloaded(c);
            if (w == null) return "nothing to load";
            return CanLoad(c, w) ? null : $"the {w.Name.ToLowerInvariant()} needs a free hand to load";
        }

        public static void Load(Combatant c)
        {
            var why = WhyCannotLoad(c);
            if (why != null) throw new InvalidOperationException(why);
            c.LoadedWeapon = Unloaded(c);
        }

        /// <summary>
        /// After a power used <paramref name="weapon"/> for ranged attacks: a crossbow needs loading again, and a thrown weapon
        /// leaves the hand and lands in the first target's square (Brief 08 §4 G12).
        /// </summary>
        public static GroundItem AfterRangedAttack(Combatant c, WeaponDefinition weapon, Combatant firstTarget, BattleGrid grid)
        {
            if (weapon == null) return null;
            if (c.LoadedWeapon == weapon) c.LoadedWeapon = null;
            if (!IsThrown(weapon) || firstTarget == null) return null;
            if (weapon.Magic != null) return null; // magic thrown weapons return (RC pp. 281–284 "Magic thrown weapons")
            HandSlot? hand = c.MainWeapon == weapon ? HandSlot.Main : c.OffHandWeapon == weapon ? HandSlot.Off : (HandSlot?)null;
            if (hand == null) return null;
            Release(c, hand.Value);
            var item = new GroundItem(weapon, grid.PositionOf(firstTarget));
            grid.Items.Add(item);
            return item;
        }
    }
}
