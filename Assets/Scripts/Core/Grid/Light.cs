using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;

namespace DnD4e.Core.Grid
{
    /// <summary>How lit a square is. Ref: Docs/RulesCorpus/01_core_mechanics_and_skills.md "Vision and Light (RC pp. 166–168)".</summary>
    public enum LightLevel
    {
        Bright,
        Dim,
        Dark,
    }

    /// <summary>A light source standing on a square (campfire, sconce torch...). Carried light is on the creature.</summary>
    public sealed class LightSource
    {
        public int X { get; set; }
        public int Y { get; set; }
        /// <summary>"A source lights its own space and all squares within its radius."</summary>
        public int Radius { get; set; }
        public LightLevel Level { get; set; } = LightLevel.Bright;
    }

    public sealed partial class BattleGrid
    {
        /// <summary>The light where no source reaches. Bright unless the map says otherwise.</summary>
        public LightLevel Ambient { get; set; } = LightLevel.Bright;

        public List<LightSource> Lights { get; } = new List<LightSource>();

        /// <summary>The brightest light reaching the square, from the surroundings, fixed sources and carried ones.</summary>
        public LightLevel LightAt(GridPos p)
        {
            var best = Ambient;
            if (best == LightLevel.Bright) return best;
            var square = GridRect.Square(p);
            foreach (var light in Lights)
                if (light.Level < best && Reaches(GridRect.Square(new GridPos(light.X, light.Y)), square, light.Radius)) best = light.Level;
            foreach (var c in Combatants.Where(x => x.LightRadius > 0))
                if (best != LightLevel.Bright && Reaches(SpaceOf(c), square, c.LightRadius)) best = LightLevel.Bright;
            return best;
        }

        private bool Reaches(GridRect from, GridRect to, int radius) =>
            GridGeometry.PlainDistance(from, to) <= radius && GridGeometry.LineOfSight(this, from, to);

        /// <summary>
        /// How obscured the square is for the viewer: its terrain, or worse from poor light. Normal vision: dim is lightly
        /// and darkness totally obscured. Low-light vision ignores dim light. Darkvision ignores both.
        /// </summary>
        public Obscurement ObscurementFor(Combatant viewer, GridPos p)
        {
            var terrain = this[p].Obscured;
            if (viewer.Vision == Vision.Darkvision) return terrain;
            var light = LightAt(p);
            var fromLight = light == LightLevel.Dark ? Obscurement.Total
                : light == LightLevel.Dim && viewer.Vision == Vision.Normal ? Obscurement.Light : Obscurement.None;
            return fromLight > terrain ? fromLight : terrain;
        }
    }
}
