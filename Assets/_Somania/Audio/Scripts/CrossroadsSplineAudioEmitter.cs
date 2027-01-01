using UnityEngine;

namespace Somania.Audio
{
    /// <summary>
    /// Moves a 3D AudioSource smoothly to the closest point on a world-space polyline
    /// (e.g., mountain stream centerline) relative to the active AudioListener. Zero GC per frame.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(AudioSource))]
    public sealed class CrossroadsSplineAudioEmitter : MonoBehaviour
    {
        public Vector3[] splinePoints;
        [Min(0f)] public float followSmoothing = 14f;
        public Transform listenerOverride;

        public Vector3 LastClosestPoint { get; private set; }
        public float LastDistanceToListener { get; private set; }

        Transform cachedListener;
        bool hasSnapped;

        void OnEnable()
        {
            hasSnapped = false;
            ResolveListener();
            SnapToClosestPoint();
        }

        void Start()
        {
            ResolveListener();
            SnapToClosestPoint();
        }

        void LateUpdate()
        {
            if (splinePoints == null || splinePoints.Length == 0) return;
            if (!ResolveListener()) return;

            Vector3 listenerPos = cachedListener.position;
            Vector3 closest = FindClosestPoint(listenerPos);
            LastClosestPoint = closest;

            if (!hasSnapped || followSmoothing <= 0f)
            {
                transform.position = closest;
                hasSnapped = true;
            }
            else
            {
                float alpha = 1f - Mathf.Exp(-followSmoothing * Time.deltaTime);
                transform.position = Vector3.Lerp(transform.position, closest, alpha);
            }

            LastDistanceToListener = Vector3.Distance(transform.position, listenerPos);
        }

        public void SnapToClosestPoint()
        {
            if (splinePoints == null || splinePoints.Length == 0) return;
            if (!ResolveListener()) return;
            Vector3 listenerPos = cachedListener.position;
            Vector3 closest = FindClosestPoint(listenerPos);
            LastClosestPoint = closest;
            transform.position = closest;
            LastDistanceToListener = Vector3.Distance(closest, listenerPos);
            hasSnapped = true;
        }

        bool ResolveListener()
        {
            if (listenerOverride != null && listenerOverride.gameObject.activeInHierarchy)
            {
                cachedListener = listenerOverride;
                return true;
            }
            if (cachedListener != null && cachedListener.gameObject.activeInHierarchy)
            {
                var al = cachedListener.GetComponent<AudioListener>();
                if (al != null && al.enabled) return true;
            }
            var found = FindFirstObjectByType<AudioListener>();
            if (found != null && found.enabled && found.gameObject.activeInHierarchy)
            {
                cachedListener = found.transform;
                return true;
            }
            cachedListener = null;
            return false;
        }

        Vector3 FindClosestPoint(Vector3 query)
        {
            if (splinePoints.Length == 1) return splinePoints[0];
            Vector3 best = splinePoints[0];
            float bestSqr = float.PositiveInfinity;
            int count = splinePoints.Length;
            for (int i = 0; i < count - 1; i++)
            {
                Vector3 a = splinePoints[i];
                Vector3 b = splinePoints[i + 1];
                Vector3 ab = b - a;
                float abSqr = ab.sqrMagnitude;
                float t = abSqr > 1e-6f ? Mathf.Clamp01(Vector3.Dot(query - a, ab) / abSqr) : 0f;
                Vector3 cand = a + ab * t;
                float sqr = (cand - query).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = cand;
                }
            }
            return best;
        }
    }
}
