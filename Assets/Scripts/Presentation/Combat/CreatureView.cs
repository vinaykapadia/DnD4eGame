using System.Collections;
using System.Collections.Generic;
using DnD4e.Core.Combat;
using DnD4e.Core.Grid;
using UnityEngine;

namespace DnD4e.Presentation.Combat
{
    /// <summary>A placeholder figure for one creature: a capsule sized to its space, tinted by side (Brief 06 §3.1).</summary>
    public sealed class CreatureView : MonoBehaviour
    {
        private Renderer _body;
        private Renderer _ring;
        private MaterialPropertyBlock _block;
        private Color _color;
        private BoardView _board;

        public Combatant Creature { get; private set; }
        public bool Busy { get; private set; }
        /// <summary>Height of the figure's head, for labels.</summary>
        public float Height { get; private set; }

        public static CreatureView Create(Combatant c, BoardView board, BoardStyle style, Color color, Transform parent)
        {
            var root = new GameObject(c.Id);
            root.transform.SetParent(parent, false);
            var v = root.AddComponent<CreatureView>();
            v.Creature = c;
            v._board = board;
            v._color = color;
            v._block = new MaterialPropertyBlock();

            float side = c.Size.SpaceSide();
            float small = c.Size <= CreatureSize.Small ? 0.75f : 1f;
            v.Height = 1.6f * small * Mathf.Max(1f, side * 0.8f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(0.6f * small * side, v.Height * 0.5f, 0.6f * small * side);
            body.transform.localPosition = new Vector3(0f, v.Height * 0.5f, 0f);
            Destroy(body.GetComponent<Collider>());
            v._body = body.GetComponent<Renderer>();
            v._body.sharedMaterial = style.Creature;

            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "Active ring";
            ring.transform.SetParent(root.transform, false);
            ring.transform.localScale = new Vector3(0.9f * side, 0.01f, 0.9f * side);
            ring.transform.localPosition = new Vector3(0f, 0.015f, 0f);
            Destroy(ring.GetComponent<Collider>());
            v._ring = ring.GetComponent<Renderer>();
            v._ring.sharedMaterial = style.Highlight;
            v._ring.gameObject.SetActive(false);

            v.SnapTo(board);
            v.Refresh(false);
            return v;
        }

        public void SnapTo(BoardView board)
        {
            if (Busy) return;
            var grid = Grid;
            if (grid == null || !grid.IsPlaced(Creature)) return;
            transform.position = board.ToWorld(grid.SpaceOf(Creature));
        }

        public BattleGrid Grid { get; set; }

        /// <summary>Colour by state: darker when bloodied, grey and lying down when out of the fight.</summary>
        public void Refresh(bool active)
        {
            var hp = Creature.HitPoints;
            var c = _color;
            if (hp.IsBloodied) c = Color.Lerp(c, new Color(0.45f, 0.05f, 0.05f), 0.45f);
            bool down = hp.State != LifeState.Conscious;
            if (down) c = Color.Lerp(c, Color.gray, 0.7f);
            // Hidden from the other side (Stealth, RC pp. 152-154): drawn dimmed, so the player can still see where it is.
            if (!down && Grid != null && Stealth.IsHidden(Grid.Combatants, Creature)) c = Color.Lerp(c, new Color(0.12f, 0.12f, 0.14f), 0.65f);
            _block.SetColor("_BaseColor", c);
            _body.SetPropertyBlock(_block);
            _body.transform.localRotation = down || Creature.Conditions.Has(Condition.Prone)
                ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity;
            _body.transform.localPosition = new Vector3(0f, down || Creature.Conditions.Has(Condition.Prone) ? 0.3f : Height * 0.5f, 0f);

            _ring.gameObject.SetActive(active);
            if (active)
            {
                _block.SetColor("_BaseColor", new Color(1f, 0.85f, 0.2f));
                _ring.SetPropertyBlock(_block);
            }
        }

        public IEnumerator WalkAlong(IReadOnlyList<GridPos> path, float squaresPerSecond = 5f)
        {
            Busy = true;
            foreach (var p in path)
            {
                var from = transform.position;
                var to = _board.ToWorld(BattleGrid.SpaceAt(Creature, p));
                for (float t = 0; t < 1f; t += Time.deltaTime * squaresPerSecond)
                {
                    transform.position = Vector3.Lerp(from, to, t);
                    yield return null;
                }
                transform.position = to;
            }
            Busy = false;
        }

        public IEnumerator Lunge(Vector3 toward, bool hit)
        {
            Busy = true;
            var home = transform.position;
            var dir = (toward - home);
            dir.y = 0;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.forward;
            for (float t = 0; t < 1f; t += Time.deltaTime * 5f)
            {
                transform.position = home + dir * Mathf.Sin(t * Mathf.PI) * (hit ? 0.35f : 0.2f);
                yield return null;
            }
            transform.position = home;
            Busy = false;
        }
    }
}
