using UnityEngine;
using UnityEngine.InputSystem;

namespace DnD4e.Presentation.Combat
{
    /// <summary>
    /// The free camera shared by exploration and combat (Brief 06 D1): looks down at an angle at a focus point.
    /// Pan with WASD, the arrow keys or the right mouse button; zoom with the wheel; turn in 90° steps with Q and E.
    /// </summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public float Pitch = 55f;
        public float Distance = 14f;
        public float MinDistance = 5f;
        public float MaxDistance = 30f;
        public float PanSpeed = 10f;

        private Vector3 _focus;
        private Vector3 _focusGoal;
        private float _yaw;
        private float _yawGoal;
        private Camera _camera;

        public Camera Camera => _camera;

        public void Init(Camera cam, Vector3 focus)
        {
            _camera = cam;
            _focus = _focusGoal = focus;
            Apply();
        }

        /// <summary>Glide to a point (the active creature at the start of its turn).</summary>
        public void FocusOn(Vector3 p) => _focusGoal = new Vector3(p.x, 0f, p.z);

        private void Update()
        {
            if (_camera == null) return;
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            float dt = Time.unscaledDeltaTime;
            var flatRot = Quaternion.Euler(0f, _yaw, 0f);
            Vector3 move = Vector3.zero;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move += Vector3.forward;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move += Vector3.back;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move += Vector3.left;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move += Vector3.right;
                if (kb.qKey.wasPressedThisFrame) _yawGoal -= 90f;
                if (kb.eKey.wasPressedThisFrame) _yawGoal += 90f;
            }
            if (move != Vector3.zero) _focusGoal += flatRot * move.normalized * PanSpeed * dt * (Distance / 14f);
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed)
                {
                    var d = mouse.delta.ReadValue();
                    _focusGoal -= flatRot * new Vector3(d.x, 0f, d.y) * 0.02f * (Distance / 14f);
                }
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f) Distance = Mathf.Clamp(Distance - Mathf.Sign(scroll) * 1.5f, MinDistance, MaxDistance);
            }
            _focus = Vector3.Lerp(_focus, _focusGoal, 1f - Mathf.Exp(-8f * dt));
            _yaw = Mathf.LerpAngle(_yaw, _yawGoal, 1f - Mathf.Exp(-10f * dt));
            Apply();
        }

        private void Apply()
        {
            var rot = Quaternion.Euler(Pitch, _yaw, 0f);
            _camera.transform.rotation = rot;
            _camera.transform.position = _focus - rot * Vector3.forward * Distance;
        }

        /// <summary>The point on the floor under the mouse, if any.</summary>
        public bool PointerOnFloor(out Vector3 point)
        {
            point = default;
            var mouse = Mouse.current;
            if (_camera == null || mouse == null) return false;
            var ray = _camera.ScreenPointToRay(mouse.position.ReadValue());
            var plane = new Plane(Vector3.up, Vector3.zero);
            if (!plane.Raycast(ray, out float t)) return false;
            point = ray.GetPoint(t);
            return true;
        }
    }
}
