using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;
using Somania.WorldWind;

namespace Somania.Sky
{
    // One publisher per active landscape. No renderer or material instances per object.
    [ExecuteAlways, DisallowMultipleComponent, DefaultExecutionOrder(-480)]
    public sealed class DreambornAtmosphere : MonoBehaviour
    {
        public DreambornSkyProfile low, medium, high;
        public DreambornSkyProfile.Sampling quality=DreambornSkyProfile.Sampling.High;
        public DreambornWind wind;
        public Light sunlight;
        public Material originalSky, sky, projector, air;
        public Texture2D vapour;
        public bool atmosphere=true, dynamicSky=true, clouds=true, cloudShadows=true, perspective=true, mist=true;
        public DreambornSkyProfile Current => quality==DreambornSkyProfile.Sampling.Low ? low :
            (quality==DreambornSkyProfile.Sampling.Medium ? medium : high);
        public string Status => $"sky={atmosphere}/{dynamicSky} {quality} layer={clouds} shadow={cloudShadows} depth={perspective} mist={mist} size={(map?map.width:0)} passes={pass?.renders} offset={offsets[0]:F4}";
        readonly Vector2[] offsets = new Vector2[4];
        float evolution;
        RenderTexture map;
        AtmospherePass pass;
        static DreambornAtmosphere current;
        bool Ready => wind && sunlight && originalSky && sky && projector && air && vapour && Current;
        void OnEnable()
        {
            if (!Ready || (current && current!=this)) return;
            current=this;
            pass=new AtmospherePass();
            RenderPipelineManager.beginCameraRendering+=Begin;
            Publish();
        }
        void OnDisable()
        {
            if(current!=this)return;
            RenderPipelineManager.beginCameraRendering-=Begin;
            if (Application.isPlaying && RenderSettings.skybox==sky)RenderSettings.skybox=originalSky;
            Free();
            current=null;
        }
        void Free()
        {
            if(!map)return;
            Shader.SetGlobalTexture("_DAProjection",Texture2D.blackTexture);
            map.Release();
            if(Application.isPlaying)Destroy(map);else DestroyImmediate(map);
            map=null;
        }
        void Update()
        {
            if(current!=this||!Ready)return;
            if(Application.isPlaying && wind.windEnabled){
                var field=Shader.GetGlobalVector(DreambornWind.FieldId);
                Vector2 d=new Vector2(field.x,field.y).normalized;
                var p=Current;
                float dt=Time.deltaTime*Mathf.Clamp(.81f+.19f*field.z,0,1.35f)*Mathf.Clamp01(field.z*6);
                for(int i=0;i<4;i++){
                    float s=i<3?p.speed[i]:p.mistSpeed;
                    offsets[i]+=d*(dt*s);
                }
                evolution=Mathf.Repeat(evolution+dt*.047f,Mathf.PI*2);
            }
            Publish();
        }
        public void Publish()
        {
            if(!Ready || current!=this)return;
            var p=Current;
            if(Application.isPlaying){
                var desired=atmosphere&&(dynamicSky||clouds)?sky:originalSky;
                if(RenderSettings.skybox!=desired)RenderSettings.skybox=desired;
            }
            if(!atmosphere)return;
            Shader.SetGlobalTexture("_DAVapour",vapour);
            if(!dynamicSky)Shader.SetGlobalTexture("_DALegacy",originalSky.mainTexture);
            Shader.SetGlobalColor("_DAZenith",p.zenith.linear);
            Shader.SetGlobalColor("_DAHorizon",p.horizon.linear);
            Shader.SetGlobalColor("_DASolar",p.sunTint.linear);
            Shader.SetGlobalColor("_DAShade",p.cloudShade.linear);
            Shader.SetGlobalColor("_DAAir",p.mistTint.linear);
            Shader.SetGlobalVector("_DASun",-sunlight.transform.forward);
            Shader.SetGlobalVector("_DAAltitude",p.altitude);
            Shader.SetGlobalVector("_DAScale",p.tileSize);
            Shader.SetGlobalVector("_DADomain",p.domain);
            Shader.SetGlobalVector("_DAForm",new Vector4(p.discRadius,p.glow,p.coverage,(int)p.sampling));
            Shader.SetGlobalVector("_DADriftA",new Vector4(offsets[0].x,offsets[0].y,offsets[1].x,offsets[1].y));
            Shader.SetGlobalVector("_DADriftB",new Vector4(offsets[2].x,offsets[2].y,offsets[3].x,offsets[3].y));
            Shader.SetGlobalVector("_DASky",new Vector4(dynamicSky?1:0,clouds?1:0,Mathf.Sin(evolution),Mathf.Cos(evolution)));
            Shader.SetGlobalVector("_DAControls",new Vector4(cloudShadows?p.penumbra:0,perspective?p.scattering:0,mist?p.mistDensity:0,(int)p.shadowSize));
            Shader.SetGlobalVector("_DAMountain",p.mountain);
            Shader.SetGlobalVector("_DAValley",p.valley);
            Shader.SetGlobalVector("_DABridge",p.bridge);
            Shader.SetGlobalVector("_DAGate",p.gate);
            Shader.SetGlobalVector("_DACliffs",p.cliffs);
            if(!cloudShadows)return;
            int size=(int)p.shadowSize;
            if(!map || map.width!=size){
                Free();
                map=new RenderTexture(size,size,0,RenderTextureFormat.R8,RenderTextureReadWrite.Linear){
                    name="Daylight transmittance", hideFlags=HideFlags.HideAndDontSave,
                    filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp
                };
                map.Create();
            }
            var previous=RenderTexture.active;
            Graphics.Blit(null,map,projector,0);
            RenderTexture.active=previous;
            Shader.SetGlobalTexture("_DAProjection",map);
        }
        void Begin(ScriptableRenderContext context,Camera camera)
        {
            if(!atmosphere || !Ready || !(cloudShadows||perspective||mist) || camera.orthographic ||
                (camera.cameraType!=CameraType.Game && camera.cameraType!=CameraType.SceneView))return;
            var renderer=UniversalRenderPipeline.asset.scriptableRenderer;
            if(camera.TryGetComponent(out UniversalAdditionalCameraData data)){
                if(data.renderType!=CameraRenderType.Base)return;
                renderer=data.scriptableRenderer;
            }
            pass.material=air;
            renderer?.EnqueuePass(pass);
        }
        sealed class AtmospherePass : ScriptableRenderPass
        {
            public Material material;
            public int renders;
            public AtmospherePass(){
                renderPassEvent=RenderPassEvent.BeforeRenderingTransparents;
                ConfigureInput(ScriptableRenderPassInput.Depth);
            }
            sealed class Data { public Material air; }
            public override void RecordRenderGraph(RenderGraph graph,ContextContainer context)
            {
                var res=context.Get<UniversalResourceData>();
                if(!res.cameraDepthTexture.IsValid())return;
                using(var b=graph.AddRasterRenderPass<Data>("Dreamborn | cloud light and valley air",out var args)){
                    args.air=material;
                    b.UseTexture(res.cameraDepthTexture,AccessFlags.Read);
                    if(res.mainShadowsTexture.IsValid())b.UseTexture(res.mainShadowsTexture,AccessFlags.Read);
                    b.SetRenderAttachment(res.activeColorTexture,0,AccessFlags.ReadWrite);
                    b.SetRenderFunc(static (Data d,RasterGraphContext c)=>c.cmd.DrawProcedural(Matrix4x4.identity,d.air,0,MeshTopology.Triangles,3,1));
                }
                renders++;
            }
        }
    }
}