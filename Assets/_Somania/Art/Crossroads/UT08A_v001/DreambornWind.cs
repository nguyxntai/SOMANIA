using System;
using System.Collections.Generic;
using UnityEngine;
using Somania.Dev.UT05;

namespace Somania.WorldWind
{
    /// <summary>One wind field per world. The registered renderers are stationary landscape assets.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(-600)]
    public sealed class DreambornWind : MonoBehaviour
    {
        [Serializable]
        public struct Response
        {
            [Tooltip("Main tip excursion in metres at unit scale."), Range(0f, .25f)] public float sway;
            [Tooltip("Local branch or blade ripple, in metres."), Range(0f, .06f)] public float flutter;
            [Range(.1f, 3f)] public float rate;
            [Tooltip("Fraction of authored WindMask kept fixed."), Range(.02f, .65f)] public float anchor;
            public Response(float sway, float flutter, float rate, float anchor)
            {
                this.sway = sway; this.flutter = flutter; this.rate = rate; this.anchor = anchor;
            }
            public Vector4 Packed => new Vector4(sway, flutter, rate, anchor);
        }

        [Header("Breeze · world XZ")]
        public bool windEnabled = true;
        public Vector2 direction = new Vector2(.88f, .47f);
        [Range(0, 2)] public float strength = .88f;
        [Range(0, 1)] public float gustStrength = .55f;
        [Range(3, 45)] public float gustSeconds = 10.8f;
        [Range(3, 32)] public float wavelength = 12.5f;
        [Range(0, 10)] public float waveSpeed = 3.4f;
        [Range(0, 1)] public float turbulence = .74f;

        [Header("Plant response · independent of surface colour and LOD")]
        public Response woodland = new Response(.164f, .038f, .61f, .32f);
        public Response blossom = new Response(.146f, .043f, .72f, .31f);
        public Response shrub = new Response(.065f, .019f, 1.12f, .18f);
        public Response meadow = new Response(.079f, .016f, 1.54f, .06f);
        public Response flower = new Response(.049f, .010f, 1.31f, .08f);
        public Response fern = new Response(.041f, .012f, 1.16f, .10f);
        public Response vine = new Response(.116f, .020f, .79f, .07f);

        [Header("Static renderer envelopes · assigned once at authoring")]
        [SerializeField] MeadowPolicy visibility;
        [SerializeField, HideInInspector] MeshRenderer[] landscape = Array.Empty<MeshRenderer>();
        public int RendererCount => landscape.Length;
        public static readonly int FieldId = Shader.PropertyToID("_SomaniaWind");
        public static readonly int WaveId = Shader.PropertyToID("_SomaniaWindWave");
        public static readonly int ResponseId = Shader.PropertyToID("_SomaniaWindResponse");
        // Must cover the Euclidean clamp in WindDeformation.hlsl for every Inspector setting.
        const float Padding = .305f;
        readonly Vector4[] table = new Vector4[7];
        readonly Dictionary<MeadowPolicy.Cell, Bounds> originals = new Dictionary<MeadowPolicy.Cell, Bounds>();
        static DreambornWind owner;
        double epoch;

#if UNITY_EDITOR
        public void Bind(MeadowPolicy policy, MeshRenderer[] items) { visibility = policy; landscape = items; }
#endif
        void OnEnable()
        {
            if (owner && owner != this)
            {
                Debug.LogError("Only one active Dreamborn wind field is supported.", this);
                enabled = false;
                return;
            }
            owner = this;
            epoch = Time.timeAsDouble;
            PrepareBounds();
            Publish(0);
        }

        void PrepareBounds()
        {
            // Explicit world bounds stay in force across sharedMesh changes. No copy of a Mesh asset.
            var envelopes = new Dictionary<MeshRenderer, Bounds>(landscape.Length);
            foreach (var r in landscape) if (r) envelopes[r] = r.bounds;
            if (visibility)
            {
                foreach (var pair in visibility.pairs)
                {
                    var local = pair.original.bounds;
                    local.Encapsulate(pair.lite.bounds);
                    foreach (var patch in pair.patches)
                    {
                        var filter = patch.target;
                        if (!filter || !filter.TryGetComponent<MeshRenderer>(out var r) || !envelopes.ContainsKey(r)) continue;
                        var b = envelopes[r];
                        var m = filter.transform.localToWorldMatrix;
                        for (int i = 0; i < 8; i++)
                        {
                            var p = new Vector3((i&1)==0 ? local.min.x : local.max.x,
                                                (i&2)==0 ? local.min.y : local.max.y,
                                                (i&4)==0 ? local.min.z : local.max.z);
                            b.Encapsulate(m.MultiplyPoint3x4(p));
                        }
                        envelopes[r] = b;
                    }
                }
            }
            foreach (var entry in envelopes)
            {
                var b = entry.Value;
                b.Expand(2 * Padding);
                entry.Key.bounds = b;
            }
            if (!visibility) return;
            foreach (var cell in visibility.cells)
            {
                var b = cell.bounds;
                foreach (var r in cell.members) if (r && envelopes.ContainsKey(r)) b.Encapsulate(r.bounds);
                if (b == cell.bounds) continue;
                originals.Add(cell, cell.bounds);
                cell.bounds = b;
            }
        }

        void Update() => Publish((float)(Time.timeAsDouble - epoch));

        void Publish(float t)
        {
            Vector2 d = direction.normalized;
            float phase = 6.2831853f * t / Mathf.Max(3, gustSeconds);
            float pulse = .5f + .5f * Mathf.Sin(phase + .54f * Mathf.Sin(.71f * phase));
            pulse = pulse * pulse * (.78f + .22f * Mathf.Sin(.413f * phase + 1));
            float amplitude = windEnabled ? strength * (1 + gustStrength * pulse) : 0;
            Shader.SetGlobalVector(FieldId, new Vector4(d.x, d.y, amplitude, t));
            Shader.SetGlobalVector(WaveId, new Vector4(6.2831853f / Mathf.Max(3, wavelength), waveSpeed, turbulence, pulse));
            table[0] = woodland.Packed; table[1] = blossom.Packed; table[2] = shrub.Packed;
            table[3] = meadow.Packed; table[4] = flower.Packed; table[5] = fern.Packed; table[6] = vine.Packed;
            Shader.SetGlobalVectorArray(ResponseId, table);
        }

        void OnDisable()
        {
            if (owner != this) return;
            Shader.SetGlobalVector(FieldId, Vector4.zero);
            Shader.SetGlobalVector(WaveId, Vector4.zero);
            foreach (var r in landscape) if (r) r.ResetBounds();
            foreach (var entry in originals) entry.Key.bounds = entry.Value;
            originals.Clear();
            owner = null;
        }
    }
}