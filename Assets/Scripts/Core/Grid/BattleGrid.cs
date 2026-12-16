using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;

namespace DnD4e.Core.Grid
{
    /// <summary>A square on the battle grid. X grows to the right, Y grows downward.</summary>
    public readonly struct GridPos : IEquatable<GridPos>
    {
        public int X { get; }
        public int Y { get; }

        public GridPos(int x, int y)
        {
            X = x;
            Y = y;
        }

        public GridPos Offset(int dx, int dy) => new GridPos(X + dx, Y + dy);
        public bool Equals(GridPos other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is GridPos p && Equals(p);
        public override int GetHashCode() => unchecked(X * 73856093 ^ Y * 19349663);
        public static bool operator ==(GridPos a, GridPos b) => a.Equals(b);
        public static bool operator !=(GridPos a, GridPos b) => !a.Equals(b);
        public override string ToString() => $"({X},{Y})";
    }

    /// <summary>A rectangle of squares: a creature's space or an area.</summary>
    public readonly struct GridRect
    {
        public int X { get; }
        public int Y { get; }
        public int Width { get; }
        public int Height { get; }

        public GridRect(int x, int y, int width, int height)
        {
            if (width < 1 || height < 1) throw new ArgumentOutOfRangeException(nameof(width));
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public static GridRect Square(GridPos p) => new GridRect(p.X, p.Y, 1, 1);

        public int Right => X + Width - 1;
        public int Bottom => Y + Height - 1;
        public GridPos Origin => new GridPos(X, Y);

        public bool Contains(GridPos p) => p.X >= X && p.X <= Right && p.Y >= Y && p.Y <= Bottom;
        public bool Overlaps(GridRect o) => X <= o.Right && o.X <= Right && Y <= o.Bottom && o.Y <= Bottom;
        public bool ContainsRect(GridRect o) => o.X >= X && o.Right <= Right && o.Y >= Y && o.Bottom <= Bottom;

        public IEnumerable<GridPos> Squares()
        {
            for (int y = Y; y <= Bottom; y++)
            for (int x = X; x <= Right; x++)
                yield return new GridPos(x, y);
        }

        public override string ToString() => $"[{X},{Y} {Width}x{Height}]";
    }

    /// <summary>Ref: Docs/RulesCorpus/02_combat_and_conditions.md §3 "Size, Space, Reach, Distance (RC pp. 199–202)".
    /// Tiny creatures are out of scope (Brief 04).</summary>
    public enum CreatureSize
    {
        Small = 1,
        Medium = 2,
        Large = 3,
        Huge = 4,
        Gargantuan = 5,
    }

    public static class CreatureSizes
    {
        /// <summary>Squares per side of the creature's space. Gargantuan is 4 × 4 by default.</summary>
        public static int SpaceSide(this CreatureSize size)
        {
            switch (size)
            {
                case CreatureSize.Small:
                case CreatureSize.Medium: return 1;
                case CreatureSize.Large: return 2;
                case CreatureSize.Huge: return 3;
                default: return 4;
            }
        }

        public static int Category(this CreatureSize size) => (int)size;
    }

    /// <summary>Obscured squares. Ref: 02 §4 "Obscured Terrain (DMG pp. 61–62)".</summary>
    public enum Obscurement
    {
        None,
        /// <summary>Dim light, foliage, fog, smoke, heavy snow, rain.</summary>
        Light,
        /// <summary>Heavy foliage, heavy fog, heavy smoke.</summary>
        Heavy,
        /// <summary>Darkness.</summary>
        Total,
    }

    /// <summary>
    /// What a square holds. Ref: 02 §3 "Terrain (RC pp. 205–208)"; 02 §4 "Terrain Categories (DMG pp. 60–62)".
    /// </summary>
    public struct TerrainCell
    {
        /// <summary>Fills the square: can't be entered; blocks line of effect; gives cover.</summary>
        public bool Blocking;
        /// <summary>A blocking square that doesn't block line of sight (for example a transparent force wall).</summary>
        public bool Transparent;
        /// <summary>+1 square of movement to enter.</summary>
        public bool Difficult;
        /// <summary>Harmful (pit, lava, deep water): a saving throw avoids being forced in.</summary>
        public bool Hindering;
        /// <summary>Gives cover without blocking movement or sight (low wall, rubble pile).</summary>
        public bool CoverTerrain;
        public Obscurement Obscured;
        /// <summary>A drop (a pit's depth in feet): a creature forced in takes falling damage and nobody walks in.</summary>
        public int DropFeet;

        public bool BlocksLineOfEffect => Blocking;
        public bool BlocksLineOfSight => Blocking && !Transparent;
        public bool GivesCover => Blocking || CoverTerrain;
    }

    /// <summary>The battle grid: terrain per square and where each creature stands.</summary>
    public sealed partial class BattleGrid
    {
        private readonly TerrainCell[,] _cells;
        private readonly Dictionary<Combatant, GridPos> _positions = new Dictionary<Combatant, GridPos>();

        public int Width { get; }
        public int Height { get; }

        public BattleGrid(int width, int height)
        {
            if (width < 1 || height < 1) throw new ArgumentOutOfRangeException(nameof(width));
            Width = width;
            Height = height;
            _cells = new TerrainCell[width, height];
        }

        public bool InBounds(GridPos p) => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height;
        public bool InBounds(GridRect r) => r.X >= 0 && r.Y >= 0 && r.Right < Width && r.Bottom < Height;

        /// <summary>Terrain of a square. Off the grid counts as blocking. A zone of difficult terrain (icy terrain) makes its squares difficult.</summary>
        public TerrainCell this[GridPos p]
        {
            get
            {
                if (!InBounds(p)) return new TerrainCell { Blocking = true };
                var cell = _cells[p.X, p.Y];
                if (Zones.Count == 0) return cell;
                foreach (var z in Zones)
                {
                    if (!z.Area.Contains(p)) continue;
                    if (z.Def.DifficultTerrain) cell.Difficult = true;
                    if (z.Def.Obscured > cell.Obscured) cell.Obscured = z.Def.Obscured;
                }
                return cell;
            }
            set
            {
                if (!InBounds(p)) throw new ArgumentOutOfRangeException(nameof(p));
                _cells[p.X, p.Y] = value;
            }
        }

        public void SetTerrain(GridRect area, Func<TerrainCell, TerrainCell> change)
        {
            foreach (var p in area.Squares())
                if (InBounds(p)) _cells[p.X, p.Y] = change(_cells[p.X, p.Y]);
                else throw new ArgumentOutOfRangeException(nameof(area));
        }

        public IEnumerable<Combatant> Combatants => _positions.Keys;
        /// <summary>Weapons lying on the grid (dropped or thrown).</summary>
        public List<Combat.GroundItem> Items { get; } = new List<Combat.GroundItem>();
        /// <summary>Zones and conjurations in play (see <see cref="Combat.Zones"/>).</summary>
        /// <summary>The creatures that have scored a critical hit this encounter (rule of order).</summary>
        public HashSet<string> HasCritted { get; } = new HashSet<string>();
        /// <summary>The fight's current round and whether it is the surprise round, kept by the session.</summary>
        /// <summary>A creature's initiative result, once a fight has rolled it (Seize the Moment).</summary>
        public System.Func<DnD4e.Core.Combat.Combatant, int> InitiativeOf { get; set; }
        public int CombatRound { get; set; } = 1;
        public bool SurpriseRound { get; set; }
        public List<Combat.PowerZone> Zones { get; } = new List<Combat.PowerZone>();

        /// <summary>Whether a zone that blocks line of sight (hunger of hadar, wall of fire, wall of fog) covers the square.</summary>
        public bool ZoneBlocksSight(GridPos p) => Zones.Count > 0 && Zones.Any(z => z.Def.BlocksSight && z.Area.Contains(p));

        /// <summary>Extra squares of movement for entering any of these squares (a wall of fire: 3).</summary>
        public int ExtraMoveCost(IEnumerable<GridPos> entered)
        {
            if (Zones.Count == 0) return 0;
            int extra = 0;
            foreach (var p in entered)
                foreach (var z in Zones)
                    if (z.Def.ExtraMoveCost > extra && z.Area.Contains(p)) extra = z.Def.ExtraMoveCost;
            return extra;
        }
        /// <summary>What the heroes have learned about monster defenses in this fight (Brief 10 F8).</summary>
        public Combat.DefenseKnowledge Knowledge { get; } = new Combat.DefenseKnowledge();
        public bool IsPlaced(Combatant c) => _positions.ContainsKey(c);
        public GridPos PositionOf(Combatant c) => _positions.TryGetValue(c, out var p)
            ? p : throw new InvalidOperationException($"{c.Id} isn't on the grid.");

        /// <summary>The creature's space. A squeezing creature counts as one size smaller (02 §9 Squeeze).</summary>
        public GridRect SpaceOf(Combatant c) => SpaceAt(c, PositionOf(c));

        public static GridRect SpaceAt(Combatant c, GridPos origin)
        {
            int side = c.Size.SpaceSide();
            if (c.Squeezing && side > 1) side--;
            return new GridRect(origin.X, origin.Y, side, side);
        }

        /// <summary>Puts a creature on the grid (or moves it there) with no rules checks.</summary>
        public void Place(Combatant c, GridPos origin)
        {
            if (!InBounds(SpaceAt(c, origin))) throw new ArgumentOutOfRangeException(nameof(origin));
            _positions[c] = origin;
            if (_riding.Count == 0) return;
            // A rider that leaves its host's space stops riding; one that moves inside it keeps its place there.
            if (_riding.TryGetValue(c, out var ride))
            {
                if (!_positions.ContainsKey(ride.host) || !SpaceOf(ride.host).Contains(origin)) _riding.Remove(c);
                else _riding[c] = (ride.host, origin.X - PositionOf(ride.host).X, origin.Y - PositionOf(ride.host).Y);
            }
            // A host takes its riders along, each in the same portion of the host's space.
            foreach (var kv in _riding.Where(kv => kv.Value.host == c).ToList())
                _positions[kv.Key] = new GridPos(origin.X + kv.Value.dx, origin.Y + kv.Value.dy);
        }

        public void Remove(Combatant c)
        {
            _positions.Remove(c);
            if (_riding.Count == 0) return;
            _riding.Remove(c);
            foreach (var rider in _riding.Where(kv => kv.Value.host == c).Select(kv => kv.Key).ToList()) _riding.Remove(rider); // they stay where they are
        }

        // Close quarters: a creature sharing a host's space moves along with it.
        private readonly Dictionary<Combatant, (Combatant host, int dx, int dy)> _riding = new Dictionary<Combatant, (Combatant host, int dx, int dy)>();

        /// <summary>The creature whose space <paramref name="rider"/> shares and moves along with (close quarters), or null.</summary>
        public Combatant HostOf(Combatant rider) => _riding.TryGetValue(rider, out var r) ? r.host : null;

        /// <summary>Makes <paramref name="rider"/> (standing in the host's space) move along with it, staying in the same part of it.</summary>
        public void StartRide(Combatant rider, Combatant host)
        {
            var h = PositionOf(host);
            var p = PositionOf(rider);
            _riding[rider] = (host, p.X - h.X, p.Y - h.Y);
        }

        public void EndRide(Combatant rider) => _riding.Remove(rider);

        /// <summary>Creatures other than <paramref name="except"/> whose space overlaps the rectangle.</summary>
        public IEnumerable<Combatant> OccupantsOf(GridRect r, Combatant except = null) =>
            _positions.Keys.Where(c => c != except && (except == null || HostOf(c) != except) && SpaceOf(c).Overlaps(r)).ToList();

        public bool AnyBlocking(GridRect r) => r.Squares().Any(p => this[p].Blocking);
    }
}
