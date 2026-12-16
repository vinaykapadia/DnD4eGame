using System;
using System.Collections.Generic;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;

namespace DnD4e.Core.Play
{
    public enum CommandKind
    {
        Move,
        Charge,
        UsePower,
        StandUp,
        SecondWind,
        TotalDefense,
        SpendActionPoint,
        /// <summary>Ranger Hunter's Quarry (minor action): the target is the nearest enemy you can see.</summary>
        HuntersQuarry,
        /// <summary>Curse of the dark dream: slide its target as a minor action.</summary>
        DreamSlide,
        /// <summary>
        /// The minor action follow-up of a warlock curse (bloody fangs, crown of madness, black frost, summons of khirad) on its
        /// target: <see cref="CombatCommand.Curse"/> names the cursed creature.
        /// </summary>
        CurseFollowUp,
        /// <summary>Warlock's Curse (minor action): the target is the nearest uncursed enemy you can see.</summary>
        WarlocksCurse,
        EndTurn,
        /// <summary>Minor action: draw a stowed weapon.</summary>
        DrawWeapon,
        /// <summary>Minor action: sheathe or sling a held weapon.</summary>
        SheatheWeapon,
        /// <summary>Free action: drop a held weapon in your space.</summary>
        DropWeapon,
        /// <summary>Minor action: pick up a weapon from the ground.</summary>
        PickUp,
        /// <summary>Minor action: load a crossbow.</summary>
        LoadWeapon,
        /// <summary>An order to one of your zones or conjurations: sustain, dismiss, move or attack with it.</summary>
        Zone,
        /// <summary>Delay (free action, before any other action): step out of the initiative order for now (02 §9).</summary>
        Delay,
        /// <summary>First aid on an adjacent ally (standard action, Heal check; Brief 09 P6).</summary>
        FirstAid,
        /// <summary>
        /// Stop partway through this turn and act with an ally next in line instead; this turn is picked up again later
        /// (Brief 09 §6).
        /// </summary>
        SwitchTo,
        /// <summary>Escape a grab (move action; 02 §9 "Escape (RC p. 243)"): Acrobatics or Athletics; on a success, shift 1 square.</summary>
        Escape,
        /// <summary>
        /// Hide (move action; 01 §3 "Stealth (RC pp. 152–154)"): walk the path (it may be empty), then a Stealth check against
        /// each enemy's passive Perception, from which the creature has superior cover or total concealment or is out of sight.
        /// </summary>
        Hide,
        /// <summary>Look for hidden enemies (minor action; 01 §3 "Perception"): Perception against each one's Stealth result.</summary>
        FindHidden,
        /// <summary>Sustain the effects of one of your powers on creatures (invisibility): <see cref="CombatCommand.PowerId"/>.</summary>
        SustainEffect,
    }

    /// <summary>What a <see cref="CommandKind.Zone"/> command does with the zone or conjuration.</summary>
    public enum ZoneOrder
    {
        Sustain,
        Dismiss,
        Move,
        Attack,
        /// <summary>Free action: a conjuration lets go of the creature it holds (Bigby's icy grasp).</summary>
        Release,
    }

    /// <summary>One thing the active creature does on its turn, chosen by the player or by the monster turn logic.</summary>
    public sealed class CombatCommand
    {
        public CommandKind Kind { get; private set; }
        public IReadOnlyList<GridPos> Path { get; private set; } = Array.Empty<GridPos>();
        public MoveMode Mode { get; private set; }
        public bool DoubleMove { get; private set; }
        public string PowerId { get; private set; }
        public IReadOnlyList<Combatant> Targets { get; private set; } = Array.Empty<Combatant>();
        public ActionType ExtraAction { get; private set; }
        /// <summary>The blast or burst chosen for a close or area power.</summary>
        public GridRect? Area { get; private set; }
        /// <summary>The weapon to draw.</summary>
        public WeaponDefinition Weapon { get; private set; }
        /// <summary>The hand whose weapon is sheathed or dropped.</summary>
        public Combat.HandSlot Hand { get; private set; }
        /// <summary>The weapon on the ground to pick up.</summary>
        public Combat.GroundItem Item { get; private set; }
        /// <summary>For <see cref="CommandKind.Zone"/>: which zone, what to do, and where it moves.</summary>
        public Combat.PowerZone Zone { get; private set; }
        public ZoneOrder Order { get; private set; }
        public GridPos Destination { get; private set; }
        /// <summary>For <see cref="CommandKind.FirstAid"/>: the task, or null to be asked when more than one would help.</summary>
        public Combat.FirstAidTask? Task { get; private set; }

        public static CombatCommand Delay() => new CombatCommand { Kind = CommandKind.Delay };
        public static CombatCommand SwitchTo(Combatant ally) => new CombatCommand { Kind = CommandKind.SwitchTo, Targets = new[] { ally } };
        public static CombatCommand FirstAid(Combatant subject, Combat.FirstAidTask? task = null) =>
            new CombatCommand { Kind = CommandKind.FirstAid, Targets = new[] { subject }, Task = task };

        public static CombatCommand Sustain(Combat.PowerZone z) => new CombatCommand { Kind = CommandKind.Zone, Zone = z, Order = ZoneOrder.Sustain };
        /// <summary>Sustains a zone that moves when sustained, moving it so its corner is at <paramref name="origin"/>.</summary>
        public static CombatCommand SustainAndMove(Combat.PowerZone z, GridPos origin) =>
            new CombatCommand { Kind = CommandKind.Zone, Zone = z, Order = ZoneOrder.Sustain, Destination = origin, MovesZone = true };
        /// <summary>For a sustain order: the zone moves to <see cref="Destination"/> too.</summary>
        public bool MovesZone { get; private set; }
        public static CombatCommand Release(Combat.PowerZone z) => new CombatCommand { Kind = CommandKind.Zone, Zone = z, Order = ZoneOrder.Release };
        public static CombatCommand Dismiss(Combat.PowerZone z) => new CombatCommand { Kind = CommandKind.Zone, Zone = z, Order = ZoneOrder.Dismiss };
        public static CombatCommand MoveZone(Combat.PowerZone z, GridPos to) => new CombatCommand { Kind = CommandKind.Zone, Zone = z, Order = ZoneOrder.Move, Destination = to };
        public static CombatCommand ZoneAttack(Combat.PowerZone z, Combatant target) =>
            new CombatCommand { Kind = CommandKind.Zone, Zone = z, Order = ZoneOrder.Attack, Targets = new[] { target } };

        public static CombatCommand Draw(WeaponDefinition w) => new CombatCommand { Kind = CommandKind.DrawWeapon, Weapon = w };
        public static CombatCommand Sheathe(Combat.HandSlot hand) => new CombatCommand { Kind = CommandKind.SheatheWeapon, Hand = hand };
        public static CombatCommand Drop(Combat.HandSlot hand) => new CombatCommand { Kind = CommandKind.DropWeapon, Hand = hand };
        public static CombatCommand PickUp(Combat.GroundItem item) => new CombatCommand { Kind = CommandKind.PickUp, Item = item };
        public static CombatCommand Load() => new CombatCommand { Kind = CommandKind.LoadWeapon };
        public static CombatCommand Dream(Combatant target) => new CombatCommand { Kind = CommandKind.DreamSlide, Targets = new[] { target } };
        public static CombatCommand FollowUp(Combatant cursed) => new CombatCommand { Kind = CommandKind.CurseFollowUp, Targets = new[] { cursed } };
        public static CombatCommand Quarry(Combatant target) => new CombatCommand { Kind = CommandKind.HuntersQuarry, Targets = new[] { target } };
        public static CombatCommand Curse(Combatant target) => new CombatCommand { Kind = CommandKind.WarlocksCurse, Targets = new[] { target } };

        public static CombatCommand Move(IReadOnlyList<GridPos> path, MoveMode mode = MoveMode.Walk, bool doubleMove = false) =>
            new CombatCommand { Kind = CommandKind.Move, Path = path, Mode = mode, DoubleMove = doubleMove };

        public static CombatCommand Charge(IReadOnlyList<GridPos> path, Combatant target) =>
            new CombatCommand { Kind = CommandKind.Charge, Path = path, Mode = MoveMode.Charge, Targets = new[] { target } };

        /// <summary>A charge that ends with the named attack (bull rush) instead of the melee basic attack (02 "Charge (RC pp. 240–241)").</summary>
        public static CombatCommand ChargeWith(string powerId, IReadOnlyList<GridPos> path, Combatant target) =>
            new CombatCommand { Kind = CommandKind.Charge, Path = path, Mode = MoveMode.Charge, Targets = new[] { target }, PowerId = powerId };

        public static CombatCommand Power(string powerId, params Combatant[] targets) =>
            new CombatCommand { Kind = CommandKind.UsePower, PowerId = powerId, Targets = targets ?? Array.Empty<Combatant>() };

        /// <summary>A power that targets one conjuration or zone (dispel magic).</summary>
        public static CombatCommand PowerOnZone(string powerId, Combat.PowerZone zone) =>
            new CombatCommand { Kind = CommandKind.UsePower, PowerId = powerId, TargetZone = zone };

        /// <summary>For <see cref="CommandKind.UsePower"/>: the conjuration or zone a power that targets one is used on.</summary>
        public Combat.PowerZone TargetZone { get; private set; }

        /// <summary>A close or area power aimed at an area; for "each creature" powers the targets follow from the area.</summary>
        public static CombatCommand PowerInArea(string powerId, GridRect area, params Combatant[] targets) =>
            new CombatCommand { Kind = CommandKind.UsePower, PowerId = powerId, Area = area, Targets = targets ?? Array.Empty<Combatant>() };

        public static CombatCommand StandUp() => new CombatCommand { Kind = CommandKind.StandUp };
        public static CombatCommand Escape() => new CombatCommand { Kind = CommandKind.Escape };
        public static CombatCommand Hide(IReadOnlyList<GridPos> path = null) => new CombatCommand { Kind = CommandKind.Hide, Path = path ?? Array.Empty<GridPos>(), Mode = MoveMode.Walk };
        public static CombatCommand FindHidden() => new CombatCommand { Kind = CommandKind.FindHidden };
        public static CombatCommand SustainEffect(string powerId) => new CombatCommand { Kind = CommandKind.SustainEffect, PowerId = powerId };
        public static CombatCommand SecondWind() => new CombatCommand { Kind = CommandKind.SecondWind };
        public static CombatCommand TotalDefense() => new CombatCommand { Kind = CommandKind.TotalDefense };
        public static CombatCommand ActionPoint(ActionType extra) => new CombatCommand { Kind = CommandKind.SpendActionPoint, ExtraAction = extra };
        public static CombatCommand EndTurn() => new CombatCommand { Kind = CommandKind.EndTurn };

        public override string ToString() => Kind switch
        {
            CommandKind.Move => $"{Mode} {Path.Count} squares",
            CommandKind.Charge => $"charge {Targets[0].Id}",
            CommandKind.UsePower => $"{PowerId} on {string.Join(", ", System.Linq.Enumerable.Select(Targets, t => t.Id))}",
            CommandKind.DrawWeapon => $"draw {Weapon?.Name}",
            CommandKind.SheatheWeapon => $"sheathe ({Hand} hand)",
            CommandKind.DropWeapon => $"drop ({Hand} hand)",
            CommandKind.PickUp => $"pick up {Item?.Weapon.Name}",
            CommandKind.SwitchTo => $"switch to {Targets[0].Id}",
            CommandKind.FirstAid => $"first aid on {Targets[0].Id}" + (Task != null ? $" ({Task})" : ""),
            CommandKind.Zone => Order == ZoneOrder.Move ? $"move {Zone?.Name} to {Destination}" : $"{Order} {Zone?.Name}" + (Targets.Count > 0 ? $" on {Targets[0].Id}" : ""),
            _ => Kind.ToString(),
        };
    }

    /// <summary>
    /// Who decides for one side: the player (through the screen) or the computer. The rules ask through this interface
    /// whenever a choice is the creature's to make (Brief 06 §3.3).
    /// </summary>
    public interface ICombatDecisions : IPowerChoices
    {
        /// <summary>The next thing the active creature does this turn; <see cref="CombatCommand.EndTurn"/> to stop.</summary>
        CombatCommand ChooseCommand(CombatSession session, Combatant active);

        /// <summary>Whether to use an offered triggered power (Brief 06 D9: the player is always asked).</summary>
        bool UseTrigger(CombatSession session, TriggerOffer offer);

        /// <summary>Whether <paramref name="attacker"/> makes an opportunity attack against <paramref name="target"/>.</summary>
        bool TakeOpportunityAttack(CombatSession session, Combatant attacker, Combatant target);

        /// <summary>Called when a command was refused, so the decider can try something else.</summary>
        void CommandRefused(CombatSession session, Combatant active, CombatCommand command, string reason);

        /// <summary>Asked after each turn while <paramref name="delayer"/> delays: whether it steps back in and acts now.</summary>
        bool ReturnFromDelay(CombatSession session, Combatant delayer);
    }

    public enum CombatEventKind
    {
        TurnStarted,
        Moved,
        Attack,
        Damage,
        Status,
        Log,
        Ended,
    }

    /// <summary>Something that happened, for the screen to show (animations, floating numbers, the log).</summary>
    public sealed class CombatEvent
    {
        public CombatEventKind Kind { get; internal set; }
        public Combatant Actor { get; internal set; }
        public Combatant Target { get; internal set; }
        public IReadOnlyList<GridPos> Path { get; internal set; }
        public bool Hit { get; internal set; }
        public bool Critical { get; internal set; }
        public int Amount { get; internal set; }
        public string Text { get; internal set; }
        public override string ToString() => Text ?? Kind.ToString();
    }

    public enum CombatResult
    {
        Ongoing,
        PartyWins,
        MonstersWin,
    }
}
