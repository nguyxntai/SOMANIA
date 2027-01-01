using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Somania.Dev.UT05
{
    // Static landscape only. Reversible visibility overrides belong to the single gameplay camera.
    // Each window lies strictly inside an opaque, closed ridge. Full projected AABB containment
    // (not its centre or corners on different windows) is required to reject a cohort.
    [DefaultExecutionOrder(1500)]
    public sealed class MeadowPolicy : MonoBehaviour
    {
        [Serializable] public class Window
        {
            public MeshRenderer ridge;
            public float z,minX,maxX,low,high;
            public bool Covers(Vector3 e,Vector3 lo,Vector3 hi)
            {
                float dz=z-e.z;
                if (Mathf.Abs(dz)<1 || (dz>0?lo.z<=z+.25f:hi.z>=z-.25f))return false;
                return Fits(e,lo,hi,dz/(lo.z-e.z)) && Fits(e,lo,hi,dz/(hi.z-e.z));
            }
            bool Fits(Vector3 e,Vector3 lo,Vector3 hi,float t) =>
                e.x+(lo.x-e.x)*t>minX && e.x+(hi.x-e.x)*t<maxX &&
                e.y+(lo.y-e.y)*t>low && e.y+(hi.y-e.y)*t<high;
        }
        [Serializable] public class Cell
        {
            public Bounds bounds;
            public MeshRenderer[] members;
            [NonSerialized] public int state;
            [NonSerialized] bool[] noShadow;
            public void Change(int next)
            {
                if(state==next)return;
                if(noShadow==null||noShadow.Length!=members.Length){
                    noShadow=new bool[members.Length];
                    for(int i=0;i<members.Length;i++)
                        noShadow[i]=members[i]&&members[i].shadowCastingMode==ShadowCastingMode.Off;
                }
                // 0 ordinary visibility, 1 hidden but may cast into view, 2 fully rejected.
                // Preserve authored ShadowCastingMode.Off renderers (ground cover) across ridge occlusion toggles.
                for(int i=0;i<members.Length;i++){
                    var r=members[i];
                    if(!r)continue;
                    if(noShadow[i]){
                        r.forceRenderingOff=next!=0;
                        if(r.shadowCastingMode!=ShadowCastingMode.Off)r.shadowCastingMode=ShadowCastingMode.Off;
                        continue;
                    }
                    if((state==2)!=(next==2))r.forceRenderingOff=next==2;
                    if((state==1)!=(next==1))r.shadowCastingMode=next==1?ShadowCastingMode.ShadowsOnly:ShadowCastingMode.On;
                }
                state=next;
            }
        }
        [Serializable] public struct Patch
        {
            public MeshFilter target;
            public Vector3 centre;
            public float height,radius;
            [NonSerialized] public bool reduced;
        }
        [Serializable] public class Pair { public Mesh original,lite; public Patch[] patches; }
        public Camera eye;
        public Transform environment;
        public Light key;
        public Window[] windows;
        public Cell[] cells;
        public Pair[] pairs;
        public bool useRidges=true, useLite=true, releaseStaticCpuData=true;
        [Min(20)] public float minimumRange=38;
        [Range(.002f,.02f)] public float maxHeightFraction=.0075f;
        [Range(.04f,.4f)] public float hysteresis=.12f;
        public int LiteCount {get;private set;}
        public int HiddenCount {get;private set;}
        public int ShadowOnlyCount {get;private set;}
        public int Released {get;private set;}
        bool applied;
        void Awake()
        {
#if !UNITY_EDITOR
            if(!releaseStaticCpuData||!environment)return;
            // Only immutable environment render buffers. Never touch assets in the editor or physics data.
            var reserved=new HashSet<Mesh>();
            foreach(var c in FindObjectsByType<MeshCollider>(FindObjectsInactive.Include))
                if(c.sharedMesh)reserved.Add(c.sharedMesh);
            foreach(var f in environment.GetComponentsInChildren<MeshFilter>(true)){
                var m=f.sharedMesh;
                if(m && m.isReadable && reserved.Add(m)){
                    m.UploadMeshData(true);
                    Released++;
                }
            }
#endif
        }
        void OnDisable(){ResetState();}
        void ResetState()
        {
            if(!applied)return;
            foreach(var group in cells)group.Change(0);
            foreach(var pair in pairs)for(int i=0;i<pair.patches.Length;i++){
                ref Patch p=ref pair.patches[i];
                if(p.reduced&&p.target)p.target.sharedMesh=pair.original;
                p.reduced=false;
            }
            HiddenCount=ShadowOnlyCount=LiteCount=0;
            applied=false;
        }
        void LateUpdate(){Evaluate();}
        public void Evaluate()
        {
            if(!eye||!eye.isActiveAndEnabled||eye.orthographic||Camera.allCamerasCount!=1||!environment){
                ResetState(); return;
            }
            var e=eye.transform.position;
            applied=true;
            var urp=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            bool reject=useRidges&&eye.nearClipPlane<.9f;
            foreach(var w in windows)
                if(!w.ridge || !w.ridge.enabled || !w.ridge.gameObject.activeInHierarchy || w.ridge.forceRenderingOff ||
                   (eye.cullingMask & (1<<w.ridge.gameObject.layer))==0)reject=false;

            // Allow for a directional shadow reaching a receiver down to y=-24 plus guard band.
            float reach=urp?urp.shadowDistance:float.PositiveInfinity;
            float ratio=float.PositiveInfinity;
            if(key&&key.type==LightType.Directional && key.transform.forward.y<-.1f){
                var sun=key.transform.forward;
                ratio=1+Mathf.Sqrt(sun.x*sun.x+sun.z*sun.z)/-sun.y;
            }
            int hidden=0,shadows=0;
            foreach(var group in cells){
                var b=group.bounds;
                int next=0;
                if(reject && b.SqrDistance(e)>4){
                    var lo=b.min;var hi=b.max;
                    for(int i=0;i<windows.Length;i++){
                        if(!windows[i].Covers(e,lo,hi))continue;
                        float limit=reach+6+Mathf.Max(1,hi.y+24)*ratio;
                        next=b.SqrDistance(e)>limit*limit ? 2:1;
                        if(next==2)hidden+=group.members.Length;else shadows+=group.members.Length;
                        break;
                    }
                }
                group.Change(next);
            }
            ShadowOnlyCount=shadows;HiddenCount=hidden;
            float factor=.5f/(Mathf.Tan(Mathf.Deg2Rad*eye.fieldOfView*.5f)*maxHeightFraction);
            int lite=0;
            foreach(var pair in pairs){
                for(int i=0;i<pair.patches.Length;i++){
                    ref Patch p=ref pair.patches[i];
                    float threshold=p.radius+Mathf.Max(minimumRange,p.height*factor);
                    if(p.reduced)threshold*=1-hysteresis;
                    bool small=useLite&&(p.centre-e).sqrMagnitude>threshold*threshold;
                    if(small!=p.reduced){
                        p.target.sharedMesh=small?pair.lite:pair.original;
                        p.reduced=small;
                    }
                    if(small)lite++;
                }
            }
            LiteCount=lite;
        }
    }
}