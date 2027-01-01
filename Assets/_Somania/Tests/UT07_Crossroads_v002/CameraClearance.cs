using UnityEngine;
using Somania.Dev.UT04;
namespace Somania.Dev.UT07
{
    // A camera-only keep-out sphere covering the exposed rock/root at the pass.
    // Placed in the scene, so the earlier scenes and the common player prefab are independent.
    [DefaultExecutionOrder(100)]
    public sealed class CameraClearance : MonoBehaviour
    {
        public OrbitRig rig;
        [Min(.01f)] public float radius = .49f;
        [Min(.01f)] public float shoulder = .2f;
        void LateUpdate()
        {
            if (rig && rig.enabled && rig.player && !rig.player.driven) ResolveView();
        }

        public void ResolveView()
        {
            var eye = rig.eye.transform;
            var origin = rig.Pivot;
            var toRock = transform.position - origin;
            float padding = radius + rig.radius;
            float outer = padding + shoulder;
            if (toRock.sqrMagnitude > (rig.distance + outer) * (rig.distance + outer)) return;
            var delta = eye.position - origin;
            float distance = delta.magnitude;
            if (distance <= .015f) return;
            var back = delta / distance;
            float along = Vector3.Dot(toRock, back);
            if (along <= 0f || along > distance + outer) return;
            float lateral = (toRock - back * along).magnitude;
            if (lateral >= outer) return;
            float entry = along - Mathf.Sqrt(Mathf.Max(0, padding * padding - lateral * lateral));
            // Fade the constraint outside the rock, never push through closer obstructions.
            float fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(padding, outer, lateral));
            float limit = Mathf.Lerp(Mathf.Max(.015f, entry - .035f), rig.distance, fade);
            if (limit >= distance) return;
            eye.position = origin + back * limit;
            if (limit <= .6f && rig.player.visual) rig.player.visual.gameObject.SetActive(false);
        }
    }
}