using UnityEngine;

namespace Somania.Audio
{
    /// <summary>
    /// Smoothly ducks the 2D valley/forest ambience bed inside the Grand Sanctuary Hall,
    /// near the mountain river gorge, and near the Z09 Floating Space Portal. Zero GC per frame.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(AudioSource))]
    public sealed class CrossroadsZoneAmbienceController : MonoBehaviour
    {
        [Range(0f, 1f)] public float baseVolume = 0.34f;
        [Range(0.2f, 1f)] public float hallAttenuation = 0.62f;
        [Range(0.2f, 1f)] public float gorgeAttenuation = 0.72f;
        [Range(0.2f, 1f)] public float portalAttenuation = 0.65f;
        [Min(0.1f)] public float smoothSpeed = 2.5f;

        public CrossroadsSplineAudioEmitter streamEmitter;
        public Vector3 portalCenter = new Vector3(46.2f, 10.0f, 113.0f);
        public float portalInnerRadius = 14f;
        public float portalRadius = 28f;
        public float gorgeInnerRadius = 17f;
        public float gorgeRadius = 28f;
        public Bounds sanctuaryHallBounds = new Bounds(new Vector3(0f, 7f, 7f), new Vector3(44f, 16f, 42f));
        public float hallFadeDistance = 8f;

        public float CurrentTargetFactor { get; private set; } = 1f;
        public string ActiveZoneLabel { get; private set; } = "Forest/Valley";

        AudioSource source;
        Transform cachedListener;

        void Awake()
        {
            source = GetComponent<AudioSource>();
        }

        void Start()
        {
            if (source == null) source = GetComponent<AudioSource>();
            EvaluateZone(true);
        }

        void LateUpdate()
        {
            EvaluateZone(false);
        }

        public void EvaluateZone(bool snapVolume)
        {
            if (source == null) return;
            if (!ResolveListener()) return;

            Vector3 p = cachedListener.position;
            float factor = 1f;
            string zone = "Forest/Valley";

            // Sanctuary Hall bounds attenuation
            Vector3 hallClosest = sanctuaryHallBounds.ClosestPoint(p);
            float dHall = Vector3.Distance(p, hallClosest);
            float hallW = 1f - Smooth01(0f, Mathf.Max(0.1f, hallFadeDistance), dHall);
            float hallF = Mathf.Lerp(1f, hallAttenuation, hallW);
            if (hallW > 0.25f && hallF < factor)
            {
                factor = hallF;
                zone = "SanctuaryHall";
            }

            // River Gorge attenuation (uses spline emitter closest point)
            if (streamEmitter != null && streamEmitter.splinePoints != null && streamEmitter.splinePoints.Length > 0)
            {
                float dGorge = Vector3.Distance(p, streamEmitter.LastClosestPoint);
                float gorgeW = 1f - Smooth01(gorgeInnerRadius, Mathf.Max(gorgeInnerRadius + 0.1f, gorgeRadius), dGorge);
                float gorgeF = Mathf.Lerp(1f, gorgeAttenuation, gorgeW);
                if (gorgeW > 0.25f && gorgeF < factor)
                {
                    factor = gorgeF;
                    zone = "RiverGorge";
                }
            }

            // Z09 Space Portal attenuation
            float dPortal = Vector3.Distance(p, portalCenter);
            float portalW = 1f - Smooth01(portalInnerRadius, Mathf.Max(portalInnerRadius + 0.1f, portalRadius), dPortal);
            float portalF = Mathf.Lerp(1f, portalAttenuation, portalW);
            if (portalW > 0.25f && portalF < factor)
            {
                factor = portalF;
                zone = "Z09Portal";
            }

            CurrentTargetFactor = Mathf.Clamp(factor, 0.55f, 1f);
            ActiveZoneLabel = zone;

            float targetVol = baseVolume * CurrentTargetFactor;
            if (snapVolume)
            {
                source.volume = targetVol;
            }
            else
            {
                float alpha = 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime);
                source.volume = Mathf.Lerp(source.volume, targetVol, alpha);
            }
        }

        bool ResolveListener()
        {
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

        static float Smooth01(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }
    }
}
