using System;
using System.Linq;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using Somania.Dev.UT04;

namespace Somania.Dev.UT05
{
    // An explicitly armed diagnostic, dormant on normal Play. No changes to QualitySettings.
    [DefaultExecutionOrder(800)]
    public sealed class RouteBenchmark : MonoBehaviour
    {
        [Serializable] public class Pose { public string label; public float x,z,yaw,pitch; }
        [Serializable] public class Itinerary { public Pose[] poses; }
        public Itinerary stations;
        public TraversalMotor proxy;
        const int Warm=48, Count=180;
        static double loadStart;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void BeginLoad(){loadStart=Time.realtimeSinceStartupAsDouble;}
        [Serializable] class Config {
            public string unity,os,cpu,gpu,driver,api,pipeline,quality,backend;
            public int cpuThreads,ramMB,vramMB,width,height,vsync,cap,warm,frames;
            public bool editor,development,srpBatcher,frameTiming,gpuSamples,instancing;
            public double startupMs,sceneMs;
            public long meshBytes,materialBytes,sceneMeshBytes,sceneMaterialBytes,allocatedBytes,graphicsDriverBytes;
            public int meshCount,matCount,sceneMeshCount,sceneMaterialCount;
            public float fov,far;
        }
        readonly string[] names={"Main Thread","Render Thread","CPU Main Thread Frame Time","CPU Render Thread Frame Time","GPU Frame Time","Gfx.WaitForPresentOnGfxThread","WaitForTargetFPS","PlayerLoop","RenderPipelineManager.DoRenderLoop_Internal","Standard Draw Calls Count","Standard Indirect Draw Calls Count","Standard Instanced Draw Calls Count","SRP Batcher Draw Calls Count","BRG Draw Calls Count","BRG Indirect Draw Calls Count","Null Geometry Draw Calls Count","Null Geometry Indirect Draw Calls Count","Dynamic Batches Count","Instanced Batches Count","Static Batches Count","SRP Batcher Instances Count","SetPass Calls Count","Triangles Count","Vertices Count","Shadow Casters Count","GC Allocated In Frame","Total Used Memory","Gfx Used Memory","GC Used Memory","Physics.Simulate","Physics.Processing","Physics.FetchResults","Physics.UpdateBodies","Physics.SyncTransforms","FixedUpdate.PhysicsFixedUpdate","Physics.Interpolation","BehaviourUpdate","Camera.Render"};
        ProfilerRecorder[] counters;
        CustomSampler cameraSampler;
        Recorder cameraGPU;
        readonly FrameTiming[] timings=new FrameTiming[1];
        void Probe(ScriptableRenderContext sc,Camera c,bool begin){
            if (c!=proxy.orbit.eye)return;
            var cmd=CommandBufferPool.Get();
            if(begin)cmd.BeginSample(cameraSampler);else cmd.EndSample(cameraSampler);
            sc.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }
        void OnBegin(ScriptableRenderContext sc,Camera c)=>Probe(sc,c,true);
        void OnEnd(ScriptableRenderContext sc,Camera c)=>Probe(sc,c,false);
        void OnDisable(){
            RenderPipelineManager.beginCameraRendering-=OnBegin;
            RenderPipelineManager.endCameraRendering-=OnEnd;
            if(cameraGPU!=null)cameraGPU.enabled=false;
            if(counters!=null)for(int i=0;i<counters.Length;i++)if(counters[i].Valid)counters[i].Dispose();
        }
        void Connect(string dir){
            var handles=new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            var descriptions=handles.Select(h=>ProfilerRecorderHandle.GetDescription(h)).ToArray();
            File.WriteAllLines(dir+"/counters.tsv",descriptions.Where(d=>names.Contains(d.Name)||d.Name.StartsWith("Physics.")||d.Name.Contains("Frame Time")).Select(d=>d.Name+"\t"+d.Category.Name+"\t"+d.UnitType));
            counters=new ProfilerRecorder[names.Length];
            for(int i=0;i<names.Length;i++){
                var d=descriptions.FirstOrDefault(a=>a.Name==names[i]);
                if(d.Name==names[i])counters[i]=ProfilerRecorder.StartNew(d.Category,names[i],2);
            }
            cameraSampler=CustomSampler.Create("UT05.Camera",true);
            cameraGPU=cameraSampler.GetRecorder();
            if(cameraGPU.isValid){
                cameraGPU.enabled=true;
                RenderPipelineManager.beginCameraRendering+=OnBegin;
                RenderPipelineManager.endCameraRendering+=OnEnd;
            }
        }
        void Aim(Pose pose,float offset){
            var rig=proxy.orbit;
            rig.pitch=pose.pitch;rig.yaw=pose.yaw+offset;
            proxy.Step(Vector3.zero,1f/60);
            rig.Follow(1f/60,true);
        }
        void Place(Pose pose){
            Vector3 p=new Vector3(pose.x,0,pose.z);
            if(Physics.Raycast(p+Vector3.up*2.35f,Vector3.down,out var hit,4.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))p.y=hit.point.y+.075f;
            proxy.Warp(p,true);
            proxy.visual.rotation=Quaternion.Euler(0,pose.yaw,0);
            for(int j=0;j<32;j++)Aim(pose,0);
        }
        static void Capture(Camera eye,string file){
            var old=eye.targetTexture;var active=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(1920,1080,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            try{
                eye.targetTexture=rt;eye.Render();RenderTexture.active=rt;
                image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply();
                File.WriteAllBytes(file,image.EncodeToPNG());
            }finally{
                eye.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);Destroy(image);
            }
        }
        static long Sum(UnityEngine.Object[] a)=>a.Sum(x=>Profiler.GetRuntimeMemorySizeLong(x));
        void Memory(Config c){
            var env=GameObject.Find("The Crossroads");
            var meshes=env.GetComponentsInChildren<MeshFilter>(true).Select(m=>m.sharedMesh).Distinct().ToArray();
            var mats=env.GetComponentsInChildren<MeshRenderer>(true).SelectMany(m=>m.sharedMaterials).Distinct().ToArray();
            if(mats.Any(m=>!m||!m.shader||!m.shader.isSupported||m.shader.name.Contains("ErrorShader"))||meshes.Any(m=>!m))throw new Exception("Missing environment resource");
            c.sceneMeshBytes=Sum(meshes);c.sceneMaterialBytes=Sum(mats);c.sceneMeshCount=meshes.Length;c.sceneMaterialCount=mats.Length;
            var all=Resources.FindObjectsOfTypeAll<Mesh>();var shared=Resources.FindObjectsOfTypeAll<Material>();
            c.meshCount=all.Length;c.matCount=shared.Length;c.meshBytes=Sum(all);c.materialBytes=Sum(shared);
            c.graphicsDriverBytes=Profiler.GetAllocatedMemoryForGraphicsDriver();c.allocatedBytes=Profiler.GetTotalAllocatedMemoryLong();
        }
        static string Output(){
#if UNITY_EDITOR
            string dir=UnityEditor.SessionState.GetString("SOMANIA.UT05","");
            UnityEditor.SessionState.EraseString("SOMANIA.UT05");return dir;
#else
            var args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,"-ut05bench");
            return i>=0&&i+1<args.Length?args[i+1]:"";
#endif
        }
        IEnumerator Start(){
            var dir=Output();
            if(string.IsNullOrWhiteSpace(dir))yield break;
            double start=Time.realtimeSinceStartupAsDouble;
            Directory.CreateDirectory(dir);
            proxy.driven=true;
            bool prev=Application.runInBackground;Application.runInBackground=true;
            Camera eye=proxy.orbit.eye;
            for(int i=0;i<65;i++){FrameTimingManager.CaptureFrameTimings();yield return null;}
            var c=new Config{
                unity=Application.unityVersion,os=SystemInfo.operatingSystem,cpu=SystemInfo.processorType,cpuThreads=SystemInfo.processorCount,ramMB=SystemInfo.systemMemorySize,
                gpu=SystemInfo.graphicsDeviceName,driver=SystemInfo.graphicsDeviceVersion,api=SystemInfo.graphicsDeviceType.ToString(),vramMB=SystemInfo.graphicsMemorySize,
                width=Screen.width,height=Screen.height,quality=QualitySettings.names[QualitySettings.GetQualityLevel()],pipeline=GraphicsSettings.currentRenderPipeline.name,
                vsync=QualitySettings.vSyncCount,cap=Application.targetFrameRate,editor=Application.isEditor,development=Debug.isDebugBuild,
                sceneMs=1000*(start-loadStart),startupMs=1000*start,frames=Count,warm=Warm,srpBatcher=GraphicsSettings.useScriptableRenderPipelineBatching,
                instancing=SystemInfo.supportsInstancing,gpuSamples=SystemInfo.supportsGpuRecorder,frameTiming=FrameTimingManager.IsFeatureEnabled(),
                fov=eye.fieldOfView,far=eye.farClipPlane,
#if ENABLE_IL2CPP
                backend="IL2CPP"
#else
                backend="Mono"
#endif
            };
            Memory(c);
            File.WriteAllText(dir+"/machine.json",JsonUtility.ToJson(c,true));
            Connect(dir);
            var data=new double[Count,9+names.Length];
            using(var w=new StreamWriter(dir+"/frames.csv",false)){
                w.WriteLine("station,frame,ms,ftMain,ftRender,ftGPU,ftWait,gpuCameraNS,focus,footY,recovery,"+string.Join(",",names));
                foreach(var p in stations.poses){
                    Place(p);File.WriteAllText(dir+"/status.txt",p.label);
                    for(int i=0;i<Warm;i++){Aim(p,0);FrameTimingManager.CaptureFrameTimings();yield return null;}
                    for(int i=0;i<Count;i++){
                        Aim(p,12*Mathf.Sin(i*Mathf.PI*2/Count));
                        FrameTimingManager.CaptureFrameTimings();
                        yield return null;
                        data[i,0]=Time.unscaledDeltaTime*1000.0;
                        bool valid=FrameTimingManager.GetLatestTimings(1,timings)>0;
                        var f=timings[0];data[i,1]=valid?f.cpuMainThreadFrameTime:-1;data[i,2]=valid?f.cpuRenderThreadFrameTime:-1;
                        data[i,3]=valid?f.gpuFrameTime:-1;data[i,4]=valid?f.cpuMainThreadPresentWaitTime:-1;
                        data[i,5]=cameraGPU.isValid?cameraGPU.gpuElapsedNanoseconds:-1;data[i,6]=Application.isFocused?1:0;
                        data[i,7]=proxy.transform.position.y;data[i,8]=proxy.Recoveries;
                        for(int j=0;j<counters.Length;j++)data[i,j+9]=counters[j].Valid&&counters[j].Count>0?counters[j].LastValue:-1;
                    }
                    for(int i=0;i<Count;i++){
                        w.Write(p.label+","+i);
                        for(int j=0;j<data.GetLength(1);j++){w.Write(',');w.Write(data[i,j].ToString("R",CultureInfo.InvariantCulture));}
                        w.WriteLine();
                    }
                    w.Flush();Aim(p,0);yield return null;
                    if(!Application.isEditor)Capture(eye,dir+"/"+p.label+".png");
                    File.AppendAllText(dir+"/poses.txt",p.label+" "+eye.transform.position.ToString("F5")+" "+eye.transform.forward.ToString("F5")+" "+proxy.Grounded+"\n");
                }
            }
            proxy.driven=false;Application.runInBackground=prev;
            File.WriteAllText(dir+"/status.txt","DONE");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
        }
    }
}