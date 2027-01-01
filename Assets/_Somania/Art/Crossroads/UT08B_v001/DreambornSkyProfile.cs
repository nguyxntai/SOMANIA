using UnityEngine;

namespace Somania.Sky
{
    [CreateAssetMenu(menuName = "SOMANIA/Daylight atmosphere")]
    public sealed class DreambornSkyProfile : ScriptableObject
    {
        public enum Sampling { Low, Medium, High }
        [Header("Air and sunlight")]
        public Color zenith = new Color(.154f, .519f, .86f);
        public Color horizon = new Color(.802f, .876f, .992f);
        public Color sunTint = new Color(1,.87f,.668f);
        public Color cloudShade = new Color(.60f,.714f,.89f);
        public Color mistTint = new Color(.72f,.80f,.967f);
        [Range(.010f,.05f)] public float discRadius=.023f;
        [Range(0,.55f)] public float glow=.23f;
        [Range(0,.5f)] public float scattering=.18f;
        [Header("Cloud fields, metres and metres per second")]
        public Vector3 altitude=new Vector3(59,116,214);
        public Vector3 tileSize=new Vector3(312,478,715);
        public Vector3 speed=new Vector3(1.32f,1.83f,2.36f);
        [Range(-.15f,.15f)] public float coverage=.0f;
        [Range(0,.45f)] public float penumbra=.265f;
        [Range(0,3)] public float mistSpeed=.49f;
        [Range(0,1)] public float mistDensity=.74f;
        public Sampling sampling=Sampling.High;
        public enum ShadowSize { Small=128, Medium=256, Large=512 }
        public ShadowSize shadowSize=ShadowSize.Large;
        [Tooltip("XY is the centre in world XZ. Z is the sea level. W is the extent of the projected shadow field.")]
        public Vector4 domain = new Vector4(0,-35,-10,398);
        [Header("Mist basins in scene coordinates. W is horizontal falloff in metres.")]
        public Vector4 mountain = new Vector4(27,1.2f,-61,18);
        public Vector4 valley = new Vector4(-11,1.1f,-42,22);
        public Vector4 bridge = new Vector4(28,-4.6f,47,25);
        public Vector4 gate = new Vector4(48,-6.5f,73,30);
        public Vector4 cliffs = new Vector4(-63,-4,21,28);
    }
}