using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using ByteDance.PICO.SpatialAdapter;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using Phase = UnityEngine.InputSystem.TouchPhase;

namespace Bloom
{
    // One owner for the entire plant. The corolla animation stays in local space.
    [RequireComponent(typeof(FlowerBloom))]
    public sealed class FlowerDrag : MonoBehaviour
    {
        const int Free = -1;
        int owner = Free;
        Vector3 offset, origin;
        Transform head;
        Vector3 normalScale;

        void Awake()
        {
            origin = transform.localPosition;
            head = GetComponent<FlowerBloom>().head;
            normalScale = head.localScale;
        }

        void OnEnable() => EnhancedTouchSupport.Enable();
        void OnDisable()
        {
            Release();
            EnhancedTouchSupport.Disable();
        }
        void OnApplicationFocus(bool focused) { if (!focused) Release(); }
        void OnApplicationPause(bool paused) { if (paused) Release(); }

        void Release()
        {
            if (owner == Free) return;
            owner = Free;
            if (head) head.localScale = normalScale;
            Debug.Log("[Flower] Released at " + transform.localPosition);
        }

        void Handle(int id, Phase phase, GameObject target, Vector3 point)
        {
            if (phase == Phase.Began && owner == Free && target &&
                target.transform.IsChildOf(transform))
            {
                owner = id;
                offset = transform.position - point;
                head.localScale = normalScale * 1.04f;
                Debug.Log("[Flower] Grabbed " + target.name);
                return;
            }
            if (owner != id || owner == Free) return;
            if (phase == Phase.Ended || phase == Phase.Canceled || phase == Phase.None)
            {
                Release();
                return;
            }
            if (phase != Phase.Moved) return;
            Vector3 next = point + offset;
            if (transform.parent) next = transform.parent.InverseTransformPoint(next);
            // Leave room for the swaying petals inside the 1 m volume.
            var d = next - origin;
            transform.localPosition = origin + new Vector3(
                Mathf.Clamp(d.x, -.19f, .19f), Mathf.Clamp(d.y, -.115f, .115f),
                Mathf.Clamp(d.z, -.23f, .23f));
        }

        void Update()
        {
            bool tracked = false;
            foreach (var touch in Touch.activeTouches)
            {
                var input = SpatialInputSupport.GetInputState(touch);
                if (input.type != InteractionType.Pinch && input.type != InteractionType.IndirectPinch) continue;
                Handle(input.interactionId, input.phase, input.phase == Phase.Began ? input.targetObject : null,
                    input.currentPosition);
                if (owner == input.interactionId) tracked = true;
            }
            if (owner >= 0 && !tracked) Release();
#if UNITY_EDITOR
            PreviewMouse();
#endif
        }

#if UNITY_EDITOR
        const int MouseId = -2;
        Plane plane;
        void PreviewMouse()
        {
            var mouse = Mouse.current;
            var cam = Camera.main;
            if (owner >= 0) return;
            if (mouse == null || !cam || !mouse.leftButton.isPressed) { Release(); return; }
            var ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            if (mouse.leftButton.wasPressedThisFrame && Physics.Raycast(ray, out var hit))
            {
                plane = new Plane(cam.transform.forward, hit.point);
                Handle(MouseId, Phase.Began, hit.collider.gameObject, hit.point);
            }
            if (owner == MouseId && plane.Raycast(ray, out float distance))
                Handle(MouseId, Phase.Moved, null, ray.GetPoint(distance));
        }
#endif
    }
}
