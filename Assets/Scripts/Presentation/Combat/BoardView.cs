using System.Collections.Generic;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using UnityEngine;

namespace DnD4e.Presentation.Combat
{
    /// <summary>
    /// Draws the battle map as a 3D floor with walls and a square grid laid over it (Brief 06 §3.1, D1). One grid square is
    /// one world unit. Map row 0 is the far edge, so the map reads the same way as its JSON rows.
    /// </summary>
    public sealed class BoardView : MonoBehaviour
    {
        private readonly List<GameObject> _gridLines = new List<GameObject>();
        private readonly List<Renderer> _highlights = new List<Renderer>();
        private int _used;
        private BoardStyle _style;
        private MaterialPropertyBlock _block;
        private Transform _highlightRoot;

        public int Width { get; private set; }
        public int Height { get; private set; }

        public bool GridVisible
        {
            get => _gridLines.Count > 0 && _gridLines[0].activeSelf;
            set
            {
                foreach (var g in _gridLines) g.SetActive(value);
            }
        }

        public Vector3 ToWorld(GridPos p, float y = 0f) => new Vector3(p.X + 0.5f, y, Height - 1 - p.Y + 0.5f);

        /// <summary>The centre of a creature's space.</summary>
        public Vector3 ToWorld(GridRect r, float y = 0f) =>
            new Vector3(r.X + r.Width * 0.5f, y, Height - r.Y - r.Height * 0.5f);

        public GridPos FromWorld(Vector3 w) => new GridPos(Mathf.FloorToInt(w.x), Height - 1 - Mathf.FloorToInt(w.z));

        public bool InBounds(GridPos p) => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height;

        public void Build(MapDefinition map, BoardStyle style)
        {
            _style = style;
            _block = new MaterialPropertyBlock();
            Width = map.Width;
            Height = map.Height;
            var floorRoot = new GameObject("Floor").transform;
            floorRoot.SetParent(transform, false);
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < map.Rows[y].Length; x++)
            {
                char c = map.Rows[y][x];
                var p = new GridPos(x, y);
                var cell = MapDefinition.Cell(c);
                if (c == '#')
                {
                    Block(floorRoot, $"Wall {p}", ToWorld(p, 0.6f), new Vector3(1f, 1.2f, 1f), style.Wall);
                    continue;
                }
                Block(floorRoot, $"Floor {p}", ToWorld(p, -0.05f), new Vector3(1f, 0.1f, 1f), cell.Difficult ? style.Difficult : style.Floor);
                if (c == 'o')
                {
                    var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    pillar.name = $"Pillar {p}";
                    pillar.transform.SetParent(floorRoot, false);
                    pillar.transform.position = ToWorld(p, 0.75f);
                    pillar.transform.localScale = new Vector3(0.8f, 0.75f, 0.8f);
                    pillar.GetComponent<Renderer>().sharedMaterial = style.Wall;
                    Destroy(pillar.GetComponent<Collider>());
                }
                else if (c == 'r')
                {
                    for (int i = 0; i < 3; i++)
                    {
                        var o = new Vector3((i - 1) * 0.28f, 0.12f, ((i * 7) % 3 - 1) * 0.22f);
                        Block(floorRoot, $"Rubble {p}", ToWorld(p) + o, new Vector3(0.25f, 0.24f, 0.3f), style.Wall);
                    }
                }
            }

            var gridRoot = new GameObject("Grid").transform;
            gridRoot.SetParent(transform, false);
            for (int x = 0; x <= Width; x++)
                _gridLines.Add(Block(gridRoot, "Grid line", new Vector3(x, 0.006f, Height * 0.5f), new Vector3(0.03f, 0.002f, Height), style.GridLine));
            for (int y = 0; y <= Height; y++)
                _gridLines.Add(Block(gridRoot, "Grid line", new Vector3(Width * 0.5f, 0.006f, y), new Vector3(Width, 0.002f, 0.03f), style.GridLine));

            _highlightRoot = new GameObject("Highlights").transform;
            _highlightRoot.SetParent(transform, false);
        }

        private static GameObject Block(Transform parent, string name, Vector3 at, Vector3 size, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.position = at;
            g.transform.localScale = size;
            g.GetComponent<Renderer>().sharedMaterial = m;
            Destroy(g.GetComponent<Collider>());
            return g;
        }

        // ---- Weapons lying on the floor (Brief 08 G11) ----

        private readonly List<Renderer> _items = new List<Renderer>();
        private Transform _itemRoot;
        private static readonly Color ItemColor = new Color(0.78f, 0.8f, 0.86f);

        /// <summary>Shows a small blade-like marker for each weapon on the ground; several in one square fan out.</summary>
        public void ShowItems(IReadOnlyList<GridPos> squares)
        {
            if (_itemRoot == null)
            {
                _itemRoot = new GameObject("Items").transform;
                _itemRoot.SetParent(transform, false);
            }
            var perSquare = new Dictionary<GridPos, int>();
            for (int i = 0; i < squares.Count; i++)
            {
                if (i == _items.Count)
                {
                    var g = Block(_itemRoot, "Weapon on the floor", Vector3.zero, new Vector3(0.12f, 0.05f, 0.62f), _style.Creature);
                    var rend = g.GetComponent<Renderer>();
                    rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    _items.Add(rend);
                }
                var p = squares[i];
                perSquare.TryGetValue(p, out int n);
                perSquare[p] = n + 1;
                var r = _items[i];
                r.gameObject.SetActive(true);
                r.transform.position = ToWorld(p, 0.03f) + new Vector3(-0.25f + 0.17f * n, 0f, 0f);
                r.transform.rotation = Quaternion.Euler(0f, 35f + 25f * n, 0f);
                _block.SetColor("_BaseColor", ItemColor);
                r.SetPropertyBlock(_block);
            }
            for (int i = squares.Count; i < _items.Count; i++) _items[i].gameObject.SetActive(false);
        }

        // ---- Zones and conjurations (Brief 08 step 5) ----

        private readonly List<Renderer> _zoneTiles = new List<Renderer>();
        private readonly List<Renderer> _conjured = new List<Renderer>();
        private Transform _zoneRoot;

        /// <summary>Tints each zone's squares and shows each conjuration as a glowing ball over its square.</summary>
        public void ShowZones(IReadOnlyList<(GridRect Area, bool Conjuration, Color Color)> zones)
        {
            if (_zoneRoot == null)
            {
                _zoneRoot = new GameObject("Zones").transform;
                _zoneRoot.SetParent(transform, false);
            }
            int tiles = 0, balls = 0;
            foreach (var z in zones)
            {
                if (z.Conjuration)
                {
                    if (balls == _conjured.Count)
                    {
                        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        g.name = "Conjuration";
                        g.transform.SetParent(_zoneRoot, false);
                        g.transform.localScale = Vector3.one * 0.55f;
                        Destroy(g.GetComponent<Collider>());
                        var rend = g.GetComponent<Renderer>();
                        rend.sharedMaterial = _style.Creature;
                        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        _conjured.Add(rend);
                    }
                    var r = _conjured[balls++];
                    r.gameObject.SetActive(true);
                    r.transform.position = ToWorld(z.Area.Origin, 0.5f);
                    _block.SetColor("_BaseColor", z.Color);
                    r.SetPropertyBlock(_block);
                }
                foreach (var p in z.Area.Squares())
                {
                    if (!InBounds(p)) continue;
                    if (tiles == _zoneTiles.Count)
                    {
                        var g = GameObject.CreatePrimitive(PrimitiveType.Quad);
                        g.name = "Zone";
                        g.transform.SetParent(_zoneRoot, false);
                        g.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                        Destroy(g.GetComponent<Collider>());
                        var rend = g.GetComponent<Renderer>();
                        rend.sharedMaterial = _style.Highlight;
                        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        _zoneTiles.Add(rend);
                    }
                    var t = _zoneTiles[tiles++];
                    t.gameObject.SetActive(true);
                    t.transform.position = ToWorld(p, 0.004f);
                    t.transform.localScale = new Vector3(0.98f, 0.98f, 1f);
                    _block.SetColor("_BaseColor", new Color(z.Color.r, z.Color.g, z.Color.b, z.Conjuration ? 0.25f : 0.4f));
                    t.SetPropertyBlock(_block);
                }
            }
            for (int i = tiles; i < _zoneTiles.Count; i++) _zoneTiles[i].gameObject.SetActive(false);
            for (int i = balls; i < _conjured.Count; i++) _conjured[i].gameObject.SetActive(false);
        }

        // ---- Highlights: rebuilt every frame from what the HUD wants shown ----

        public void ClearHighlights()
        {
            for (int i = 0; i < _used; i++) _highlights[i].gameObject.SetActive(false);
            _used = 0;
        }

        public void Highlight(GridPos p, Color color, float inset = 0.08f, float lift = 0.01f)
        {
            if (!InBounds(p)) return;
            if (_used == _highlights.Count)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Quad);
                g.name = "Highlight";
                g.transform.SetParent(_highlightRoot, false);
                g.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                Destroy(g.GetComponent<Collider>());
                var r = g.GetComponent<Renderer>();
                r.sharedMaterial = _style.Highlight;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _highlights.Add(r);
            }
            var h = _highlights[_used++];
            h.gameObject.SetActive(true);
            h.transform.position = ToWorld(p, lift);
            h.transform.localScale = new Vector3(1f - inset, 1f - inset, 1f);
            _block.SetColor("_BaseColor", color);
            h.SetPropertyBlock(_block);
        }
    }
}
