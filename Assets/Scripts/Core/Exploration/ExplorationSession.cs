using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Play;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Exploration
{
    public enum ExplorationState
    {
        Exploring,
        /// <summary>A fight is waiting to start or under way (<see cref="ExplorationSession.PendingFight"/>, <see cref="ExplorationSession.BeginFight"/>).</summary>
        Combat,
        /// <summary>The party lost (Brief 11 E10).</summary>
        Defeated,
    }

    /// <summary>A hero in the party, with its sheet for skill checks.</summary>
    public sealed class PartyMember
    {
        public CharacterBuild Build { get; internal set; }
        public CharacterSheet Sheet { get; internal set; }
        public Combatant Creature { get; internal set; }
        public int Level => Build.Level;
        internal ExplorationSession Session { get; set; }
        /// <summary>A skill modifier, with the +1 racial bonus to Perception an elf ally nearby grants (Group Awareness).</summary>
        public int Skill(string id) => SkillChecks.HeroSkill(Sheet, id) - Creature.DeathPenalty
            + (string.Equals(id, "perception", StringComparison.OrdinalIgnoreCase) ? Session?.GroupAwarenessBonus(this) ?? 0 : 0)
            + (string.Equals(id, "insight", StringComparison.OrdinalIgnoreCase) ? Session?.GroupInsightBonus(this) ?? 0 : 0)
            + (string.Equals(id, "diplomacy", StringComparison.OrdinalIgnoreCase) ? Session?.GroupDiplomacyBonus(this) ?? 0 : 0);
        /// <summary>The modifier for one use of a skill, with the bonus carried gear gives it (thieves' tools: +2 to open a lock).</summary>
        public int SkillFor(string id, string use) => Skill(id) + Sheet.SkillUseBonus(id, use);
        public int PassivePerception => SkillChecks.Passive(Skill("perception"));
        public bool IsDead => Creature.HitPoints.IsDead;
        public bool IsUp => Creature.HitPoints.State == LifeState.Conscious;
        /// <summary>The game time (seconds) the hero died, if dead.</summary>
        public long? DiedAt { get; internal set; }
        /// <summary>Gentle Repose was performed on the body.</summary>
        public bool Reposed { get; internal set; }
        /// <summary>Languages understood through Comprehend Language, with the game time it ends.</summary>
        public Dictionary<string, long> Understands { get; } = new Dictionary<string, long>(StringComparer.Ordinal);
    }

    /// <summary>A monster group in the level and what it knows (Brief 11 §3.3). Its name is plural ("The lookouts").</summary>
    public sealed class MonsterGroup
    {
        public MonsterGroupDefinition Definition { get; internal set; }
        public List<Combatant> Members { get; } = new List<Combatant>();
        /// <summary>Knows the party is here: it can't be surprised (02 §1 Surprise).</summary>
        public bool Aware { get; set; }
        /// <summary>Still hidden in ambush and not spotted.</summary>
        public bool Hidden { get; internal set; }
        /// <summary>The party's approach has been checked once (Brief 11 E4: one check per approach).</summary>
        public bool ApproachChecked { get; internal set; }
        /// <summary>The sneaking party beat this group's Perception.</summary>
        public bool PartyUnheard { get; internal set; }
        /// <summary>The group's ambush Stealth result, once rolled.</summary>
        public int? AmbushResult { get; internal set; }
        /// <summary>Heroes that spotted the ambush.</summary>
        public HashSet<Combatant> SpottedBy { get; } = new HashSet<Combatant>();
        public bool Defeated => Members.Count == 0;
        public string Name => Definition.Name ?? Definition.Id;
    }

    /// <summary>A door's state (Brief 11 §3.7).</summary>
    public sealed class Door
    {
        public DoorDefinition Definition { get; internal set; }
        public GridPos Position => new GridPos(Definition.X, Definition.Y);
        public bool Open { get; internal set; }
        public bool Locked { get; internal set; }
        /// <summary>A secret door counts as wall until found.</summary>
        public bool Found { get; internal set; }
        public int ForceAttempts { get; internal set; }
        public bool Secret => Definition.Secret;
        public bool Visible => !Secret || Found;
    }

    /// <summary>A fight about to start: who is in it and who is surprised (Brief 11 §3.4).</summary>
    public sealed class FightStart
    {
        public List<MonsterGroup> Groups { get; } = new List<MonsterGroup>();
        public HashSet<Combatant> Surprised { get; } = new HashSet<Combatant>();
        public string Reason { get; internal set; }
    }

    /// <summary>A fight that has begun: the combat grid, everyone in it, and the hooks to attach to its session.</summary>
    public sealed class Fight
    {
        public BattleGrid Grid { get; internal set; }
        public List<Combatant> Combatants { get; } = new List<Combatant>();
        public List<Combatant> Surprised { get; } = new List<Combatant>();
        public List<MonsterGroup> Groups { get; } = new List<MonsterGroup>();
        public Morale Morale { get; internal set; }
        /// <summary>Heroes who started this fight: its XP is divided among them (Brief 12 §7 L1).</summary>
        public int Heroes { get; internal set; }
        internal readonly HashSet<Combatant> Fled = new HashSet<Combatant>();
        internal readonly HashSet<MonsterGroup> HeardChecked = new HashSet<MonsterGroup>();
    }

    /// <summary>The result of a door check.</summary>
    public sealed class CheckResult
    {
        public bool Success { get; internal set; }
        public string Text { get; internal set; }
    }

    /// <summary>
    /// Exploration (Brief 11): the party walks a level square by square, monster groups notice it (or don't), fights start
    /// and end on the same squares, and time passes between them. Pure rules; the screen only draws it and sends clicks.
    /// Refs: 10_runtime/01_gm_procedure.md §4 Exploration, Passing Time and Rest; §5 Starting the Encounter, Ending the
    /// Encounter; 02_combat_and_conditions.md §1; 01_core_mechanics_and_skills.md §3 Perception, Stealth, §5, §6.
    /// </summary>
    public sealed partial class ExplorationSession
    {
        private readonly ContentLibrary _library;
        private readonly IRandomProvider _random;
        private readonly List<string> _log = new List<string>();
        private readonly Dictionary<Combatant, MonsterDefinition> _defs = new Dictionary<Combatant, MonsterDefinition>();
        private readonly Dictionary<Combatant, MonsterGroup> _groupOf = new Dictionary<Combatant, MonsterGroup>();
        /// <summary>Squares each moving hero still has to walk.</summary>
        private readonly Dictionary<Combatant, Queue<GridPos>> _plans = new Dictionary<Combatant, Queue<GridPos>>();
        private List<Combatant> _movers = new List<Combatant>();
        private Combatant _alone;
        private long? _encounterOpenUntil;
        private long? _lastExtendedRestStart;
        private readonly HashSet<string> _knowledgeChecked = new HashSet<string>();

        public LevelDefinition Level { get; }
        public MapDefinition Map { get; }
        /// <summary>The world: every creature still in the level on its square, with doors as terrain.</summary>
        public BattleGrid Grid { get; }
        public List<PartyMember> Party { get; } = new List<PartyMember>();
        public List<MonsterGroup> Groups { get; } = new List<MonsterGroup>();
        public List<Door> Doors { get; } = new List<Door>();
        public GameClock Clock { get; }
        public ExplorationState State { get; private set; } = ExplorationState.Exploring;
        /// <summary>The party's one XP bank and level (Brief 12).</summary>
        public PartyProgress Progress { get; private set; }
        public int Xp => Progress.Xp;
        /// <summary>Encounters since the last extended rest: every second one is a milestone (RC pp. 21–22).</summary>
        public int EncountersSinceExtendedRest { get; private set; }
        public bool Sneaking { get; set; }
        /// <summary>Which reactions the player answers themselves (kept in saves); the screen hands it to the party's decisions.</summary>
        public DnD4e.Core.Play.ReactionSettings Reactions { get; set; } = new DnD4e.Core.Play.ReactionSettings();
        /// <summary>Stops the clock (Brief 11 §6 E1). Movement is stopped by the screen while paused.</summary>
        public bool Paused { get; set; }
        public FightStart PendingFight { get; private set; }
        public Fight CurrentFight { get; private set; }
        /// <summary>What the heroes learned from monster knowledge checks: 1 moderate DC, 2 hard DC (RC pp. 129–130).</summary>
        public Dictionary<string, int> Knowledge { get; } = new Dictionary<string, int>();
        public IReadOnlyList<string> Log => _log;
        public event Action<string> Logged;
        public bool IsMoving => _plans.Count > 0;

        public ExplorationSession(ContentLibrary library, string levelId, IReadOnlyList<CharacterBuild> party, IRandomProvider random, GameClock clock = null,
            PartyProgress progress = null, PartyInventory inventory = null)
        {
            _library = library ?? throw new ArgumentNullException(nameof(library));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            if (party == null || party.Count == 0) throw new ArgumentException("a party needs at least one hero", nameof(party));
            Level = library.Level(levelId);
            Map = library.Map(Level.Map);
            Grid = Map.Build();
            Clock = clock ?? new GameClock();
            if (party.Count > Level.Start.Count) throw new ArgumentException($"level {Level.Id} has room for {Level.Start.Count} heroes");

            foreach (var d in Level.Doors)
            {
                var door = new Door { Definition = d, Open = d.Open && !d.Secret, Locked = d.Locked };
                Doors.Add(door);
                SetDoorTerrain(door);
            }
            var names = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < party.Count; i++)
            {
                var b = party[i];
                string name = string.IsNullOrWhiteSpace(b.Name) ? b.Id : b.Name;
                if (!names.Add(name))
                {
                    int n = 2;
                    while (!names.Add($"{name} {n}")) n++;
                    name = $"{name} {n}";
                }
                var c = HeroFactory.Create(b, library, Scenario.PartySide, name);
                Grid.Place(c, new GridPos(Level.Start[i].X, Level.Start[i].Y));
                Party.Add(new PartyMember { Build = b, Sheet = CharacterSheet.Compute(b, library), Creature = c, Session = this });
            }
            Progress = progress ?? new PartyProgress(library.Advancement, party.Max(b => b.Level));
            Inventory = inventory ?? PartyInventory.ForNewParty(party, library);
            var counts = new Dictionary<string, int>();
            foreach (var gd in Level.Groups)
            {
                var g = new MonsterGroup { Definition = gd, Hidden = gd.Hidden, Aware = gd.Readiness == Readiness.Alert };
                foreach (var p in gd.Monsters)
                {
                    var m = library.Monster(p.Id);
                    counts.TryGetValue(p.Id, out var n);
                    counts[p.Id] = ++n;
                    var c = MonsterFactory.Create(m, p.Instance ?? $"{m.Name} {n}", Scenario.MonsterSide);
                    Grid.Place(c, new GridPos(p.X, p.Y));
                    g.Members.Add(c);
                    _defs[c] = m;
                    _groupOf[c] = g;
                }
                Groups.Add(g);
            }
            Say($"{Clock}: the party enters {Level.Name}.");
        }

        public MonsterDefinition DefinitionOf(Combatant c) => _defs.TryGetValue(c, out var d) ? d : null;
        public MonsterGroup GroupOf(Combatant c) => _groupOf.TryGetValue(c, out var g) ? g : null;
        public PartyMember MemberOf(Combatant c) => Party.FirstOrDefault(p => p.Creature == c);
        private IEnumerable<PartyMember> Living => Party.Where(p => !p.IsDead);
        private IEnumerable<PartyMember> Awake => Party.Where(p => p.IsUp);
        public int PartyLevel => Party.Count == 0 ? 1 : Party.Max(p => p.Level);

        private static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        private void Say(string line)
        {
            _log.Add(line);
            Logged?.Invoke(line);
        }

        // ---- Time ----

        /// <summary>
        /// Real time passing on the screen: one game minute per real second while exploring and not paused (Brief 11 §6 E1).
        /// </summary>
        public void Tick(double realSeconds)
        {
            if (State != ExplorationState.Exploring || Paused || realSeconds <= 0) return;
            _carry += realSeconds * GameClock.Minute;
            long whole = (long)_carry;
            _carry -= whole;
            if (whole > 0) PassTime(whole);
        }
        private double _carry;

        private void PassTime(long seconds)
        {
            Clock.Advance(seconds);
            if (_encounterOpenUntil != null && Clock.Seconds >= _encounterOpenUntil) _encounterOpenUntil = null;
        }

        // ---- Walking ----

        /// <summary>Whether a hero can stand in the square out of combat: floor, no closed door, no monster.</summary>
        private bool Walkable(GridPos p, Combatant mover) =>
            Grid.InBounds(p) && !Grid[p].Blocking
            && !Grid.OccupantsOf(GridRect.Square(p), mover).Any(o => o.Side != Scenario.PartySide);

        /// <summary>
        /// A shortest walk on squares (diagonals allowed, no cutting a blocking corner, 02 §3 "Basic Movement Rules"),
        /// through allies but not monsters. Difficult terrain costs 2. Returns the squares after the start, or null.
        /// </summary>
        public List<GridPos> PathFor(Combatant mover, GridPos to, bool stopAdjacent = false)
        {
            var from = Grid.PositionOf(mover);
            if (from == to) return new List<GridPos>();
            var cost = new Dictionary<GridPos, int> { [from] = 0 };
            var prev = new Dictionary<GridPos, GridPos>();
            var open = new SortedSet<(int c, int x, int y)> { (0, from.X, from.Y) };
            GridPos? goal = null;
            while (open.Count > 0)
            {
                var cur = open.Min;
                open.Remove(cur);
                var p = new GridPos(cur.x, cur.y);
                if (cur.c > cost[p]) continue;
                if (p == to || (stopAdjacent && Math.Max(Math.Abs(p.X - to.X), Math.Abs(p.Y - to.Y)) <= 1 && p != from))
                {
                    goal = p;
                    break;
                }
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    var n = p.Offset(dx, dy);
                    if (!Walkable(n, mover)) continue;
                    if (dx != 0 && dy != 0 && (!Grid.InBounds(p.Offset(dx, 0)) || Grid[p.Offset(dx, 0)].Blocking
                                               || !Grid.InBounds(p.Offset(0, dy)) || Grid[p.Offset(0, dy)].Blocking))
                        continue;
                    int c2 = cur.c + (Grid[n].Difficult ? 2 : 1);
                    if (cost.TryGetValue(n, out var old) && old <= c2) continue;
                    cost[n] = c2;
                    prev[n] = p;
                    open.Add((c2, n.X, n.Y));
                }
            }
            if (goal == null) return null;
            var path = new List<GridPos>();
            for (var p = goal.Value; p != from; p = prev[p]) path.Add(p);
            path.Reverse();
            return path;
        }

        /// <summary>The heroes who walk with the party: everyone not dead (an unconscious hero is carried; Brief 11 §7).</summary>
        public IReadOnlyList<Combatant> MarchingOrder => Living.Select(p => p.Creature).ToList();

        /// <summary>
        /// Sends the party (or one hero alone, Brief 11 E2) toward a square. The first hero in marching order leads; the
        /// others follow in its steps. Returns false if there is no way there.
        /// </summary>
        public bool MoveTo(GridPos destination, Combatant alone = null)
        {
            if (State != ExplorationState.Exploring) return false;
            StopMoving();
            _alone = alone;
            _movers = alone != null ? new List<Combatant> { alone } : MarchingOrder.ToList();
            if (_movers.Count == 0) return false;
            var leader = _movers[0];
            var path = PathFor(leader, destination);
            if (path == null && Grid.InBounds(destination)) path = PathFor(leader, destination, stopAdjacent: true);
            if (path == null) return false;
            _plans[leader] = new Queue<GridPos>(path);
            foreach (var f in _movers.Skip(1)) _plans[f] = new Queue<GridPos>();
            return true;
        }

        public void StopMoving()
        {
            _plans.Clear();
            _movers = new List<Combatant>();
        }

        /// <summary>One step for every moving hero, then the monsters' awareness. Returns who moved where.</summary>
        public List<(Combatant who, GridPos from, GridPos to)> Step()
        {
            var moved = new List<(Combatant, GridPos, GridPos)>();
            if (State != ExplorationState.Exploring || _plans.Count == 0) return moved;
            var before = _movers.ToDictionary(m => m, m => Grid.PositionOf(m));
            for (int i = 0; i < _movers.Count; i++)
            {
                var m = _movers[i];
                if (!_plans.TryGetValue(m, out var plan)) continue;
                GridPos? next = null;
                if (i == 0)
                {
                    if (plan.Count > 0)
                    {
                        var n = plan.Peek();
                        if (Walkable(n, m)) next = plan.Dequeue();
                        else plan.Clear();
                    }
                }
                else
                {
                    // Follow the hero ahead: into the square it just left, or a step toward it.
                    var ahead = _movers[i - 1];
                    var aheadNow = Grid.PositionOf(ahead);
                    var me = Grid.PositionOf(m);
                    bool aheadMoved = before[ahead] != aheadNow;
                    if (Chebyshev(me, aheadNow) > 1 || (aheadMoved && Chebyshev(me, aheadNow) > 0))
                    {
                        var target = aheadMoved && Chebyshev(me, before[ahead]) <= 1 && before[ahead] != me ? before[ahead] : aheadNow;
                        if (target == aheadNow)
                        {
                            var p = PathFor(m, aheadNow, stopAdjacent: true);
                            if (p != null && p.Count > 0) next = p[0];
                        }
                        else if (Walkable(target, m)) next = target;
                    }
                }
                if (next != null)
                {
                    Grid.Place(m, next.Value);
                    moved.Add((m, before[m], next.Value));
                }
            }
            if (moved.Count == 0)
            {
                SettleParty();
                StopMoving();
            }
            PickUpItems();
            CheckAwareness(doorOpened: false);
            if (State != ExplorationState.Exploring) StopMoving();
            return moved;
        }

        /// <summary>
        /// Elf Group Awareness: non-elf allies within 5 squares of an elf get a +1 racial bonus to Perception checks. The
        /// bonus is racial, so several elves don't add. A hero who is down grants nothing.
        /// Ref: 04_character_creation_and_classes/01a_races.md "Elf (HOFL p. 260)" Group Awareness.
        /// </summary>
        internal int GroupAwarenessBonus(PartyMember who)
        {
            if (who.Sheet.Race == null || who.Sheet.Race.Has(RaceTrait.GroupAwareness) || !Grid.IsPlaced(who.Creature)) return 0;
            var here = Grid.PositionOf(who.Creature);
            return Party.Any(p => p != who && p.IsUp && p.Sheet.Race != null && p.Sheet.Race.Has(RaceTrait.GroupAwareness)
                                  && Grid.IsPlaced(p.Creature) && Chebyshev(here, Grid.PositionOf(p.Creature)) <= 5) ? 1 : 0;
        }

        /// <summary>
        /// Group Diplomacy: allies within 10 squares of a half-elf get +1 (racial) to Diplomacy checks. Ref: 01a_races.md "Half-Elf".
        /// </summary>
        internal int GroupDiplomacyBonus(PartyMember who)
        {
            if (!Grid.IsPlaced(who.Creature)) return 0;
            var here = Grid.PositionOf(who.Creature);
            return Party.Any(p => p != who && p.IsUp && p.Sheet.Race != null && p.Sheet.Race.Has(RaceTrait.GroupDiplomacy)
                                  && Grid.IsPlaced(p.Creature) && Chebyshev(here, Grid.PositionOf(p.Creature)) <= 10) ? 1 : 0;
        }

        /// <summary>
        /// Half-elf Group Insight feat: allies within 10 squares of a half-elf who has it get +1 (racial) to Insight checks.
        /// Ref: 05_feats_and_rituals/02_feats_heroic_part2of3.md "Group Insight".
        /// </summary>
        internal int GroupInsightBonus(PartyMember who)
        {
            if (!Grid.IsPlaced(who.Creature)) return 0;
            var here = Grid.PositionOf(who.Creature);
            return Party.Any(p => p != who && p.IsUp && p.Creature.HasFeat("group-insight")
                                  && Grid.IsPlaced(p.Creature) && Chebyshev(here, Grid.PositionOf(p.Creature)) <= 10) ? 1 : 0;
        }

        private static int Chebyshev(GridPos a, GridPos b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

        /// <summary>No two heroes end in one square: a hero sharing a square steps to the nearest free one.</summary>
        private void SettleParty()
        {
            var taken = new HashSet<GridPos>();
            foreach (var h in MarchingOrder)
            {
                var p = Grid.PositionOf(h);
                if (taken.Add(p)) continue;
                var free = NearestFree(p, taken, h);
                if (free != null)
                {
                    Grid.Place(h, free.Value);
                    taken.Add(free.Value);
                }
            }
        }

        private GridPos? NearestFree(GridPos from, HashSet<GridPos> taken, Combatant mover)
        {
            var seen = new HashSet<GridPos> { from };
            var q = new Queue<GridPos>();
            q.Enqueue(from);
            while (q.Count > 0)
            {
                var p = q.Dequeue();
                if (!taken.Contains(p) && Walkable(p, mover) && !Grid.OccupantsOf(GridRect.Square(p), mover).Any()) return p;
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    var n = p.Offset(dx, dy);
                    if (Grid.InBounds(n) && !Grid[n].Blocking && seen.Add(n)) q.Enqueue(n);
                }
            }
            return null;
        }

        /// <summary>A weapon left on the floor after a fight goes back into the pack of the hero who walks over it.</summary>
        private void PickUpItems()
        {
            foreach (var item in Grid.Items.ToList())
            {
                var hero = Awake.Select(p => p.Creature).FirstOrDefault(h => Grid.PositionOf(h) == item.Position);
                if (hero == null) continue;
                Grid.Items.Remove(item);
                hero.Stowed.Add(item.Weapon);
                Say($"{hero.Id} picks up the {item.Weapon.Name}.");
            }
        }

        // ---- Noticing ----

        private bool SeesAny(Combatant looker, IEnumerable<Combatant> others, int range = 20) =>
            others.Any(o => Grid.IsPlaced(o) && GridGeometry.PlainDistance(Grid.SpaceOf(looker), Grid.SpaceOf(o)) <= range
                            && GridGeometry.LineOfSight(Grid, Grid.SpaceOf(looker), Grid.SpaceOf(o)));

        /// <summary>
        /// What separates two squares for sound (01 §3 Perception, Listen table): an open way (0), only a closed door (+5)
        /// or a wall (+10).
        /// </summary>
        public int ListenPenalty(GridPos a, GridPos b)
        {
            if (Connected(a, b, throughDoors: false)) return 0;
            return Connected(a, b, throughDoors: true) ? 5 : 10;
        }

        private bool Connected(GridPos a, GridPos b, bool throughDoors)
        {
            var seen = new HashSet<GridPos> { a };
            var q = new Queue<GridPos>();
            q.Enqueue(a);
            while (q.Count > 0)
            {
                var p = q.Dequeue();
                if (p == b) return true;
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    var n = p.Offset(dx, dy);
                    if (!Grid.InBounds(n) || seen.Contains(n)) continue;
                    bool door = Doors.Any(d => d.Position == n && !d.Open && d.Visible);
                    if (Grid[n].Blocking && !(throughDoors && door) && n != b) continue;
                    seen.Add(n);
                    q.Enqueue(n);
                }
            }
            return false;
        }

        private int GroupPassivePerception(MonsterGroup g) =>
            g.Members.Max(m => SkillChecks.Passive(_defs[m].Perception)) + SkillChecks.ReadinessModifier(g.Definition.Readiness);

        private int GroupPerceptionModifier(MonsterGroup g) => g.Members.Max(m => _defs[m].Perception);

        private List<MonsterGroup> ActiveGroups => Groups.Where(g => !g.Defeated && (CurrentFight == null || !CurrentFight.Groups.Contains(g))).ToList();

        /// <summary>
        /// Brief 11 §3.3: after every step (and when a door opens) each group may notice the party, and the party may spot an
        /// ambush. Starts a fight by setting <see cref="PendingFight"/>.
        /// </summary>
        private void CheckAwareness(bool doorOpened)
        {
            if (State != ExplorationState.Exploring) return;
            var heroes = Awake.Select(p => p.Creature).ToList();
            if (heroes.Count == 0) return;
            var fight = new FightStart();
            foreach (var g in ActiveGroups)
            {
                var inArea = heroes.Where(h => g.Definition.InArea(Grid.PositionOf(h))).ToList();
                var seen = heroes.Where(h => g.Members.Any(m => SeesAny(m, new[] { h }))).ToList();

                if (g.Hidden)
                {
                    if (inArea.Count == 0 && seen.Count == 0) continue;
                    if (g.AmbushResult == null) RollAmbush(g, heroes);
                    foreach (var h in heroes.Where(h => !g.SpottedBy.Contains(h) && SpotsAmbush(g, h))) g.SpottedBy.Add(h);
                    bool close = heroes.Any(h => g.Members.Any(m => Chebyshev(Grid.PositionOf(h), Grid.PositionOf(m)) <= 3));
                    if (g.SpottedBy.Count > 0 || close)
                    {
                        g.Hidden = false;
                        g.Aware = true;
                        if (g.SpottedBy.Count > 0) Say($"{string.Join(" and ", g.SpottedBy.Select(h => h.Id))} spot{(g.SpottedBy.Count == 1 ? "s" : "")} {g.Name} lying in ambush!");
                        else Say($"{Cap(g.Name)} spring an ambush!");
                        fight.Groups.Add(g);
                        foreach (var h in heroes.Where(h => !g.SpottedBy.Contains(h))) fight.Surprised.Add(h);
                    }
                    continue;
                }

                var r = g.Definition.Readiness;
                if (g.Aware)
                {
                    if (seen.Count > 0) fight.Groups.Add(g);
                    continue;
                }
                if (doorOpened && seen.Count > 0 && !g.PartyUnheard && r == Readiness.Ready)
                {
                    // The party opens the door ready for a fight on monsters that didn't hear it (DMG p. 37).
                    g.Aware = true;
                    fight.Groups.Add(g);
                    foreach (var m in g.Members) fight.Surprised.Add(m);
                    Say($"The door opens on {g.Name}, caught unawares!");
                    continue;
                }
                if (doorOpened && seen.Count > 0 && g.PartyUnheard && r == Readiness.Ready)
                {
                    g.Aware = true;
                    fight.Groups.Add(g);
                    foreach (var m in g.Members) fight.Surprised.Add(m);
                    Say($"The party slips through the door and catches {g.Name} unawares!");
                    continue;
                }
                if (!g.ApproachChecked && (inArea.Count > 0 || seen.Count > 0))
                {
                    g.ApproachChecked = true;
                    CheckApproach(g, heroes);
                    if (g.Aware && seen.Count > 0)
                    {
                        fight.Groups.Add(g);
                        continue;
                    }
                }
                if (g.Aware) continue;
                // Unaware: a ready group sees heroes in its line of sight; a distracted one misses sneaking heroes who
                // beat its Perception; an asleep one sees nothing (RC Stealth, "outside combat the DM may allow it against a
                // distracted target"; DMG p. 36).
                bool noticed = r == Readiness.Ready ? seen.Count > 0
                    : r == Readiness.Distracted ? seen.Count > 0 && !(Sneaking && g.PartyUnheard)
                    : false;
                if (noticed)
                {
                    g.Aware = true;
                    Say($"{Cap(g.Name)} see the party!");
                    fight.Groups.Add(g);
                }
            }
            if (fight.Groups.Count > 0)
            {
                fight.Reason = string.Join(" ", fight.Groups.Select(g => g.Name));
                PendingFight = fight;
                State = ExplorationState.Combat;
                StopMoving();
            }
        }

        /// <summary>
        /// The party's approach to a group it can't see yet, or that can't see it: a group Stealth check when sneaking (each
        /// hero rolls against the group's best passive Perception; at least half must succeed; –5 for moving more than 2
        /// squares, +5 through a door), otherwise the group's passive Perception against the noise of an ordinary walk
        /// (DC 20 in the open, 25 through a door). Refs: 02 §1 "Surprise (RC p. 191)", "Doors and Surprise (DMG p. 37)";
        /// 01 §3 "Group Checks (RC p. 128)", Stealth, Perception (Listen table). Readings: Brief 11 §7.
        /// </summary>
        private void CheckApproach(MonsterGroup g, List<Combatant> heroes)
        {
            int passive = GroupPassivePerception(g);
            int perceptionMod = GroupPerceptionModifier(g);
            var nearest = g.Members.First();
            int door(Combatant h) => ListenPenalty(Grid.PositionOf(h), Grid.PositionOf(nearest)) >= 5 ? 5 : 0;
            if (Sneaking)
            {
                int ok = 0;
                var parts = new List<string>();
                foreach (var h in heroes)
                {
                    var pm = MemberOf(h);
                    int mod = pm.Skill("stealth");
                    int d20 = SkillChecks.D20(_random);
                    int total = d20 + mod - 5 + door(h);
                    bool hidden = SkillChecks.StaysHidden(total, mod, passive, perceptionMod);
                    if (hidden) ok++;
                    parts.Add($"{h.Id} {total}");
                }
                bool success = ok * 2 >= heroes.Count;
                g.PartyUnheard = success;
                if (!success) g.Aware = true;
                Say($"Sneaking past {g.Name}: Stealth {string.Join(", ", parts)} against passive Perception {passive}: "
                    + (success ? "unheard." : "they hear you!"));
            }
            else
            {
                int dc = 20 + door(heroes.First());
                bool hears = passive >= dc;
                if (hears) g.Aware = true;
                if (hears) Say($"{Cap(g.Name)} hear the party coming (passive Perception {passive} against DC {dc}).");
            }
        }

        private void RollAmbush(MonsterGroup g, List<Combatant> heroes)
        {
            // The member with the lowest Stealth modifier checks for all (RC p. 191).
            int mod = g.Members.Min(m => SkillChecks.MonsterStealth(_defs[m]));
            g.AmbushResult = SkillChecks.D20(_random) + mod;
        }

        private bool SpotsAmbush(MonsterGroup g, Combatant hero)
        {
            var pm = MemberOf(hero);
            int mod = g.Members.Min(m => SkillChecks.MonsterStealth(_defs[m]));
            return !SkillChecks.StaysHidden(g.AmbushResult.Value, mod, pm.PassivePerception, pm.Skill("perception"));
        }

        /// <summary>Groups the party can see that don't know it is there: it may attack them first (Brief 11 E6).</summary>
        public IReadOnlyList<MonsterGroup> UnawareInSight() =>
            ActiveGroups.Where(g => !g.Aware && !g.Hidden && Awake.Any(p => SeesAny(p.Creature, g.Members))).ToList();

        /// <summary>The party attacks a group that hasn't noticed it: that group is surprised (Brief 11 E6; 02 §1 Surprise).</summary>
        public bool AttackFirst(MonsterGroup g)
        {
            if (State != ExplorationState.Exploring || !UnawareInSight().Contains(g)) return false;
            StopMoving();
            g.Aware = true;
            var fight = new FightStart { Reason = $"The party attacks {g.Name} first." };
            fight.Groups.Add(g);
            foreach (var m in g.Members) fight.Surprised.Add(m);
            Say(fight.Reason);
            PendingFight = fight;
            State = ExplorationState.Combat;
            return true;
        }

        // ---- Fights ----

        /// <summary>
        /// Starts the pending fight (Brief 11 §3.4): a combat grid with the world's terrain, every hero still alive and the
        /// groups that noticed or were attacked on their squares; monster knowledge checks for monsters new to the party.
        /// Other monsters stay out of it (off the combat grid) unless they join (E7).
        /// </summary>
        public Fight BeginFight()
        {
            if (PendingFight == null) throw new InvalidOperationException("No fight is waiting to start.");
            var start = PendingFight;
            PendingFight = null;
            var grid = new BattleGrid(Grid.Width, Grid.Height);
            for (int y = 0; y < Grid.Height; y++)
            for (int x = 0; x < Grid.Width; x++)
            {
                var cell = Grid[new GridPos(x, y)];
                grid.SetTerrain(new GridRect(x, y, 1, 1), _ => cell);
            }
            var fight = new Fight { Grid = grid };
            foreach (var h in Living.Select(p => p.Creature))
            {
                grid.Place(h, Grid.PositionOf(h));
                fight.Combatants.Add(h);
            }
            fight.Heroes = fight.Combatants.Count;
            foreach (var g in start.Groups)
            {
                fight.Groups.Add(g);
                foreach (var m in g.Members)
                {
                    grid.Place(m, Grid.PositionOf(m));
                    fight.Combatants.Add(m);
                }
            }
            fight.Surprised.AddRange(start.Surprised.Where(fight.Combatants.Contains));
            fight.Morale = new Morale(c => DefinitionOf(c), c => GroupOf(c)?.Definition.FightsToTheEnd == true);
            fight.Morale.TookPart(start.Groups.SelectMany(g => g.Members));
            CurrentFight = fight;
            _fightStartedAt = Clock.Seconds;
            _mergedEncounter = _encounterOpenUntil != null;
            Say($"{Clock}: a fight begins.");
            MonsterKnowledge(fight.Combatants.Where(c => c.Side != Scenario.PartySide));
            return fight;
        }
        private long _fightStartedAt;
        private bool _mergedEncounter;

        /// <summary>
        /// Monster knowledge checks (RC pp. 129–130; GM procedure §5 step 4): each hero, trained or not, once for each kind
        /// of monster new to the party; the moderate DC of the monster's level gives name, origin, type and keywords, the
        /// hard DC also resistances, vulnerabilities and powers (Brief 11 E13). Where origin and keyword name different
        /// skills, the hero uses the better one.
        /// </summary>
        private void MonsterKnowledge(IEnumerable<Combatant> monsters)
        {
            foreach (var d in monsters.Select(DefinitionOf).Where(d => d != null).GroupBy(d => d.Id).Select(g => g.First()))
            {
                if (!_knowledgeChecked.Add(d.Id)) continue;
                var skills = KnowledgeSkills(d);
                if (skills.Count == 0) continue;
                int best = 0;
                var parts = new List<string>();
                foreach (var p in Awake)
                {
                    var skill = skills.OrderByDescending(p.Skill).First();
                    int total = SkillChecks.D20(_random) + p.Skill(skill);
                    parts.Add($"{p.Creature.Id} {total}");
                    best = Math.Max(best, total);
                }
                int level = best >= SkillChecks.HardDc(d.Level) ? 2 : best >= SkillChecks.ModerateDc(d.Level) ? 1 : 0;
                Knowledge[d.Id] = Math.Max(level, Knowledge.TryGetValue(d.Id, out var k) ? k : 0);
                Say($"Monster knowledge, {d.Name} ({string.Join("/", skills)}): {string.Join(", ", parts)} against DC {SkillChecks.ModerateDc(d.Level)}/{SkillChecks.HardDc(d.Level)}: "
                    + (level == 2 ? "the party knows its powers." : level == 1 ? "the party knows what it is." : "nothing known."));
            }
        }

        /// <summary>The knowledge skills for a monster's origin and keywords (RC p. 130 table).</summary>
        public static List<string> KnowledgeSkills(MonsterDefinition d)
        {
            var list = new List<string>();
            string origin = (d.Origin ?? "").ToLowerInvariant();
            switch (origin)
            {
                case "aberrant": list.Add("dungeoneering"); break;
                case "elemental":
                case "fey":
                case "shadow": list.Add("arcana"); break;
                case "immortal": list.Add("religion"); break;
                case "natural": list.Add("nature"); break;
            }
            bool Has(string w) => d.Keywords.Any(k => string.Equals(k, w, StringComparison.OrdinalIgnoreCase))
                                  || (d.Type ?? "").IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0;
            if (Has("construct")) list.Add("arcana");
            if (Has("undead")) list.Add("religion");
            return list.Distinct().ToList();
        }

        /// <summary>A short description of what the party knows about a monster (Brief 11 E13).</summary>
        public string KnowledgeText(Combatant monster)
        {
            var d = DefinitionOf(monster);
            if (d == null) return "";
            Knowledge.TryGetValue(d.Id, out var k);
            if (k == 0) return "Monster knowledge: nothing yet.";
            var sb = new System.Text.StringBuilder();
            sb.Append($"Known: {d.Origin} {d.Type}".TrimEnd());
            if (d.Keywords.Count > 0) sb.Append($" ({string.Join(", ", d.Keywords)})");
            if (!string.IsNullOrEmpty(d.Alignment)) sb.Append($", {d.Alignment}");
            if (k >= 2)
            {
                if (d.Resist.Count > 0) sb.Append($"\nResist {string.Join(", ", d.Resist.Select(kv => $"{kv.Value} {kv.Key}"))}");
                if (d.Vulnerable.Count > 0) sb.Append($"\nVulnerable {string.Join(", ", d.Vulnerable.Select(kv => $"{kv.Value} {kv.Key}"))}");
                if (d.Immune.Count > 0) sb.Append($"\nImmune {string.Join(", ", d.Immune)}");
                if (d.Powers.Count > 0) sb.Append($"\nPowers: {string.Join(", ", d.Powers.Select(p => p.Name))}");
                if (d.Traits.Count > 0) sb.Append($"\nTraits: {string.Join(", ", d.Traits.Select(t => t.Name))}");
            }
            return sb.ToString();
        }

        /// <summary>Hooks the fight's session up to exploration: joining groups, morale, the heroes-only aftermath (E7–E9).</summary>
        public void Attach(CombatSession session)
        {
            var fight = CurrentFight ?? throw new InvalidOperationException("No fight under way.");
            session.Surprised = fight.Surprised;
            session.RoundStarted = s => GroupsHearTheFight(s, fight);
            session.TurnEnded = s => AfterTurn(s, fight);
            session.ContinueAfterVictory = () => NeedsAftermath(fight);
        }

        /// <summary>
        /// Each round, groups not in the fight may hear it: passive Perception against the Listen DC for a battle (0), +5
        /// through a door, +10 through a wall, +2 beyond 10 squares (01 §3 Perception). A group that hears becomes aware;
        /// one that joins enters the fight with its own initiative (Brief 11 E7).
        /// </summary>
        private void GroupsHearTheFight(CombatSession s, Fight fight)
        {
            var fighters = s.Combatants.Where(c => s.Grid.IsPlaced(c) && c.HitPoints.State != LifeState.Dead).ToList();
            if (fighters.Count == 0) return;
            foreach (var g in ActiveGroups.Where(g => !fight.HeardChecked.Contains(g)))
            {
                var m0 = g.Members[0];
                var at = Grid.PositionOf(m0);
                int best = int.MaxValue;
                foreach (var f in fighters)
                {
                    var fp = s.Grid.PositionOf(f);
                    int dc = ListenPenalty(fp, at) + (Chebyshev(fp, at) > 10 ? 2 : 0);
                    best = Math.Min(best, dc);
                }
                fight.HeardChecked.Add(g);
                if (GroupPassivePerception(g) < best) continue;
                g.Aware = true;
                g.Hidden = false;
                if (!g.Definition.Joins)
                {
                    Say($"{Cap(g.Name)} hear the fight and keep to their post.");
                    continue;
                }
                var joining = g.Members.Where(m => !s.Grid.OccupantsOf(BattleGrid.SpaceAt(m, Grid.PositionOf(m))).Any()).ToList();
                foreach (var m in joining) s.Grid.Place(m, Grid.PositionOf(m));
                fight.Groups.Add(g);
                foreach (var m in joining) fight.Combatants.Add(m);
                fight.Morale.TookPart(joining);
                s.Join(joining, $"{Cap(g.Name)} hear the fight and join it!");
                MonsterKnowledge(joining);
            }
        }

        private void AfterTurn(CombatSession s, Fight fight)
        {
            foreach (var line in fight.Morale.Check()) Log2(s, line);
            var heroes = s.Combatants.Where(h => h.Side == Scenario.PartySide && CombatSession.IsUp(h) && s.Grid.IsPlaced(h)).ToList();
            foreach (var m in fight.Morale.Fleeing.ToList())
            {
                if (fight.Fled.Contains(m) || !s.Combatants.Contains(m) || m.HitPoints.State != LifeState.Conscious) continue;
                bool surrender = fight.Morale.Surrendering.Contains(m);
                bool unseen = !heroes.Any(h => GridGeometry.LineOfSight(s.Grid, s.Grid.SpaceOf(h), s.Grid.SpaceOf(m)));
                if (!surrender && !unseen) continue;
                if (s.Encounter.Active == m) continue;
                var where = s.Grid.PositionOf(m);
                fight.Fled.Add(m);
                fight.Morale.Left(m);
                Grid.Place(m, where);
                s.Withdraw(m, surrender ? $"{m.Id} throws down its weapons and surrenders." : $"{m.Id} gets away.");
            }
        }

        private static void Log2(CombatSession s, string line) => s.Narrate(line);

        /// <summary>Brief 11 E9: the turns go on while a hero is dying, or has a save-ends or ongoing effect.</summary>
        private bool NeedsAftermath(Fight fight)
        {
            var heroes = Living.Select(p => p.Creature).ToList();
            if (heroes.Any(h => h.HitPoints.NeedsDeathSave)) return true;
            if (!heroes.Any(h => h.HitPoints.State == LifeState.Conscious)) return false;
            return heroes.Any(h => h.Effects.Any(e => e.Duration == DurationKind.SaveEnds || e.Ongoing.Count > 0));
        }

        /// <summary>
        /// Ends the fight (Brief 11 §3.5): defeated, knocked-out, fled and surrendered monsters leave the level and their XP
        /// goes into the party's bank; the heroes stay where they stood; every second encounter since the last extended rest
        /// is a milestone (+1 action point each). Effects measured in turns end, since turns stop. A fight that starts
        /// within 5 minutes of the last one, with no short rest between, is part of the same encounter (DMG p. 41).
        /// </summary>
        public void EndFight(CombatSession session)
        {
            var fight = CurrentFight ?? throw new InvalidOperationException("No fight under way.");
            CurrentFight = null;
            int rounds = Math.Max(1, session.Encounter.Round + (session.Encounter.InSurpriseRound ? 1 : 0));
            PassTime(rounds * 6);
            var grid = fight.Grid;
            bool won = session.Result == CombatResult.PartyWins;
            foreach (var h in Party.Select(p => p.Creature))
            {
                if (h.HitPoints.IsDead) { if (Grid.IsPlaced(h)) Grid.Remove(h); continue; }
                if (grid.IsPlaced(h)) Grid.Place(h, grid.PositionOf(h));
                h.EffectList.RemoveAll(e => e.Duration == DurationKind.StartOfNextTurn || e.Duration == DurationKind.EndOfNextTurn
                                            || e.Duration == DurationKind.EndOfTurn || e.Duration == DurationKind.Sustain
                                            || e.Duration == DurationKind.EndOfEncounter);
            }
            int xp = 0;
            var overcome = new List<string>();
            foreach (var g in fight.Groups)
            {
                foreach (var m in g.Members.ToList())
                {
                    bool beaten = fight.Fled.Contains(m) || m.HitPoints.State != LifeState.Conscious;
                    if (!beaten)
                    {
                        if (grid.IsPlaced(m)) Grid.Place(m, grid.PositionOf(m));
                        continue;
                    }
                    xp += _defs[m].Xp;
                    overcome.Add(m.Id);
                    g.Members.Remove(m);
                    if (Grid.IsPlaced(m)) Grid.Remove(m);
                }
            }
            foreach (var item in grid.Items) Grid.Items.Add(item);
            NoteDeaths();
            SettleItems(fight, won && !_mergedEncounter);
            if (!won)
            {
                State = ExplorationState.Defeated;
                Say($"{Clock}: the party has fallen.");
                return;
            }
            // Divided by the heroes who were in this fight, including one who died in it (Brief 12 §7 L1).
            bool ready = Progress.LevelUpReady;
            int share = Progress.Award(xp, fight.Heroes);
            Say($"{Clock}: the fight is over. {xp} XP among {fight.Heroes}: the party banks {share} XP ({Progress.Describe()}).");
            if (!ready && Progress.LevelUpReady) Say($"Level {Progress.Level + 1} ready: the party takes it at the next rest.");
            if (!_mergedEncounter)
            {
                EncountersSinceExtendedRest++;
                if (EncountersSinceExtendedRest % 2 == 0)
                {
                    foreach (var h in Living.Select(p => p.Creature)) h.ActionPoints.Count++;
                    PassMilestone();
                    Say("Milestone: each hero gains an action point.");
                }
            }
            _encounterOpenUntil = Clock.Seconds + 5 * GameClock.Minute;
            SettleParty();
            State = ExplorationState.Exploring;
            if (!Awake.Any()) State = ExplorationState.Defeated;
            CheckAwareness(doorOpened: false);
        }

        // ---- Levels and spells (Brief 12) ----

        /// <summary>
        /// Takes the next level for the whole party, in party order, or for no one. It happens out of combat, before a rest
        /// (Brief 12 §6 L2). Returns the problems; empty when the party levelled up.
        /// </summary>
        public List<string> LevelUp(IReadOnlyList<LevelChoices> choices)
        {
            if (State != ExplorationState.Exploring) return new List<string> { "Not while fighting." };
            var problems = Progress.LevelParty(Party.Select(p => p.Build).ToList(), choices, _library, out var levelled);
            if (problems.Count > 0) return problems;
            for (int i = 0; i < Party.Count; i++)
            {
                var m = Party[i];
                m.Build = levelled[i];
                m.Sheet = CharacterSheet.Compute(m.Build, _library);
                HeroFactory.Refresh(m.Creature, m.Build, _library);
            }
            Say($"{Clock}: the party reaches level {Progress.Level}.");
            return problems;
        }

        /// <summary>A wizard prepares its daily and utility spells after an extended rest (PHB p. 158; Brief 12 §6 L10).</summary>
        public void Prepare(PartyMember member, IEnumerable<string> spells)
        {
            member.Build.PreparedSpells = spells.ToList();
            member.Sheet = CharacterSheet.Compute(member.Build, _library);
            HeroFactory.Refresh(member.Creature, member.Build, _library);
        }

        // ---- Rests ----

        private IEnumerable<MonsterGroup> AwareGroups => ActiveGroups.Where(g => g.Aware);

        /// <summary>Why the party can't rest now, or null (Brief 11 E11, E12).</summary>
        public string WhyCannotRest()
        {
            if (State != ExplorationState.Exploring) return "not while fighting";
            var aware = AwareGroups.ToList();
            if (aware.Count > 0) return $"{string.Join(" and ", aware.Select(g => g.Name))} know the party is here";
            return null;
        }

        /// <summary>
        /// The fewest healing surges that bring each hero to full hit points, or as close as its surges allow ("Heal up",
        /// Brief 11 §3.6). An unconscious hero counts from 0.
        /// </summary>
        public Dictionary<Combatant, int> HealUpPlan()
        {
            var plan = new Dictionary<Combatant, int>();
            foreach (var p in Living)
            {
                var hp = p.Creature.HitPoints;
                int missing = hp.Maximum - Math.Max(0, hp.Current);
                int need = missing <= 0 ? 0 : (missing + hp.SurgeValue - 1) / hp.SurgeValue;
                plan[p.Creature] = Math.Min(need, hp.SurgesRemaining);
            }
            return plan;
        }

        /// <summary>
        /// Short rest, 5 minutes (RC pp. 172–173): encounter powers and second wind return, temporary hit points and death
        /// save failures end, and each hero spends the healing surges planned for it. Reading (Brief 11 §7): an unconscious,
        /// stabilized hero may spend surges too, since the rule doesn't exclude it.
        /// </summary>
        public string ShortRest(IReadOnlyDictionary<Combatant, int> surges = null)
        {
            var why = WhyCannotRest();
            if (why != null) return why;
            surges = surges ?? HealUpPlan();
            var parts = new List<string>();
            foreach (var p in Living)
            {
                var c = p.Creature;
                c.ShortRest();
                surges.TryGetValue(c, out var n);
                int spent = 0, before = Math.Max(0, c.HitPoints.Current);
                for (int i = 0; i < n && c.HitPoints.SurgesRemaining > 0; i++)
                    if (c.HitPoints.HealWithSurge()) spent++;
                if (spent > 0) parts.Add($"{c.Id} spends {spent} surge{(spent == 1 ? "" : "s")} (+{c.HitPoints.Current - before} hp)");
            }
            _encounterOpenUntil = null;
            PassTime(5 * GameClock.Minute);
            Say($"{Clock}: a short rest." + (parts.Count > 0 ? " " + string.Join("; ", parts) + "." : ""));
            return null;
        }

        /// <summary>When the next extended rest may start, or null if now.</summary>
        public long? NextExtendedRest =>
            _lastExtendedRestStart != null && Clock.Seconds < _lastExtendedRestStart.Value + 12 * GameClock.Hour
                ? _lastExtendedRestStart.Value + 12 * GameClock.Hour : (long?)null;

        public string WhyCannotRestLong()
        {
            var why = WhyCannotRest();
            if (why != null) return why;
            var next = NextExtendedRest;
            return next != null ? $"the party rested recently; the next extended rest can start at {GameClock.Format(next.Value)}" : null;
        }

        /// <summary>
        /// Extended rest, 6 hours, once a day with 12 hours between starts (RC pp. 172–173): all hit points, surges and
        /// powers return, action points reset to exactly 1, and the encounter count for milestones starts again.
        /// </summary>
        public string ExtendedRest()
        {
            var why = WhyCannotRestLong();
            if (why != null) return why;
            _lastExtendedRestStart = Clock.Seconds;
            foreach (var p in Living)
            {
                var c = p.Creature;
                c.ShortRest();
                c.Powers.ExtendedRest();
                c.HitPoints.ExtendedRest();
                c.EffectList.Clear();
                c.ActionPoints.Count = 1;
            }
            // Diseases progress at the end of each extended rest (01 §7 "Disease (RC pp. 184–185)").
            var disease = new List<string>();
            foreach (var p in Living) disease.AddRange(Diseases.AfterExtendedRest(p.Creature, _random));
            NoteDeaths();
            EncountersSinceExtendedRest = 0;
            _encounterOpenUntil = null;
            PassTime(6 * GameClock.Hour);
            Say($"{Clock}: the party wakes from an extended rest" + (Living.Any(p => p.Creature.Diseases.Count > 0) ? "." : ", fully recovered."));
            foreach (var line in disease) Say(line);
            return null;
        }

        // ---- Searching and doors ----

        /// <summary>The room a hero stands in, if any.</summary>
        public RoomDefinition RoomOf(Combatant c) => Level.Rooms.FirstOrDefault(r => r.Contains(Grid.PositionOf(c)));

        /// <summary>
        /// Searching the room the party is in (02 §1 "Searching the Room (DMG p. 41)"): with no time pressure, the best
        /// passive Perception + 10, against the hard DC for a secret door; 2 minutes.
        /// </summary>
        public string Search()
        {
            if (State != ExplorationState.Exploring) return "Not while fighting.";
            var searchers = Awake.ToList();
            var room = searchers.Select(p => RoomOf(p.Creature)).FirstOrDefault(r => r != null);
            if (room == null) return "There is no room here to search.";
            var best = searchers.OrderByDescending(p => p.Skill("perception")).First();
            int result = best.PassivePerception + 10;
            PassTime(2 * GameClock.Minute);
            var found = Doors.Where(d => d.Secret && !d.Found && room.ContainsOrBorders(d.Position) && result >= SkillChecks.HardDc(best.Level)).ToList();
            foreach (var d in found) Reveal(d);
            string text = found.Count > 0
                ? $"{Clock}: {best.Creature.Id} searches {room.Name} (Perception {result}) and finds a secret door!"
                : $"{Clock}: {best.Creature.Id} searches {room.Name} (Perception {result}) and finds nothing.";
            Say(text);
            return text;
        }

        private void Reveal(Door d)
        {
            d.Found = true;
            SetDoorTerrain(d);
        }

        private void SetDoorTerrain(Door d) =>
            Grid.SetTerrain(GridRect.Square(d.Position), c => { c.Blocking = !d.Open; c.Transparent = false; return c; });

        public Door DoorAt(GridPos p) => Doors.FirstOrDefault(d => d.Position == p && d.Visible);

        /// <summary>Heroes next to the door who can act.</summary>
        public IReadOnlyList<PartyMember> HeroesAt(Door d) =>
            Awake.Where(p => Chebyshev(Grid.PositionOf(p.Creature), d.Position) <= 1).ToList();

        public string Open(Door d)
        {
            if (State != ExplorationState.Exploring) return "Not now.";
            if (d.Open) return "It is open.";
            if (HeroesAt(d).Count == 0) return "No hero is next to the door.";
            if (d.Locked) return "The door is locked.";
            d.Open = true;
            SetDoorTerrain(d);
            Say($"The door opens.");
            CheckAwareness(doorOpened: true);
            return null;
        }

        /// <summary>
        /// Forcing a stuck or locked door: a Strength check (d20 + Strength modifier + one-half level) against the DC for the
        /// door (RC p. 174). Needing more than one attempt gives the party away to the monsters beyond (DMG p. 37).
        /// </summary>
        public CheckResult Force(Door d, PartyMember hero)
        {
            if (!HeroesAt(d).Contains(hero)) return new CheckResult { Text = $"{hero.Creature.Id} isn't next to the door." };
            int dc = DoorDefinition.ForceDc(d.Definition.Material) ?? 13;
            int mod = SkillChecks.HeroAbilityCheck(hero.Sheet, hero.Level, Ability.Strength) - hero.Creature.DeathPenalty;
            int total = SkillChecks.D20(_random) + mod;
            d.ForceAttempts++;
            bool ok = total >= dc;
            string text = $"{hero.Creature.Id} tries to force the door: Strength {total} against DC {dc}: " + (ok ? "it bursts open!" : "it holds.");
            Say(text);
            if (!ok)
            {
                foreach (var g in ActiveGroups.Where(g => NearDoor(g, d)))
                    if (!g.Aware)
                    {
                        g.Aware = true;
                        Say($"{Cap(g.Name)} hear the noise.");
                    }
                return new CheckResult { Text = text };
            }
            d.Locked = false;
            d.Open = true;
            SetDoorTerrain(d);
            if (d.ForceAttempts > 1)
                foreach (var g in ActiveGroups.Where(g => NearDoor(g, d))) g.Aware = true;
            CheckAwareness(doorOpened: true);
            return new CheckResult { Success = true, Text = text };
        }

        /// <summary>Open a lock: Thievery against the lock's DC, or the hard DC of the hero's level (RC p. 155).</summary>
        public CheckResult PickLock(Door d, PartyMember hero)
        {
            if (!d.Locked) return new CheckResult { Success = true, Text = "It isn't locked." };
            if (!HeroesAt(d).Contains(hero)) return new CheckResult { Text = $"{hero.Creature.Id} isn't next to the door." };
            int dc = d.Definition.LockDc ?? SkillChecks.HardDc(hero.Level);
            // Thieves' tools: +2 to Thievery to open a lock (01_mundane_equipment.md Thieves' Tools; 01_core Thievery).
            int total = SkillChecks.D20(_random) + hero.SkillFor("thievery", "open-lock");
            bool ok = total >= dc;
            if (ok) d.Locked = false;
            string text = $"{hero.Creature.Id} works at the lock: Thievery {total} against DC {dc}: " + (ok ? "it clicks open." : "no luck.");
            Say(text);
            return new CheckResult { Success = ok, Text = text };
        }

        private static bool NearDoor(MonsterGroup g, Door d) =>
            g.Definition.Area.Any(a => new GridRect(a.X - 1, a.Y - 1, a.Width + 2, a.Height + 2).Contains(d.Position));
    }
}
