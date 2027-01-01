#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Somania.Dev.UT04
{
    // Added in Play Mode by the editor probe only. No test driver serialized in the scene.
    public sealed class UT04Proof : MonoBehaviour
    {
        [Serializable] public class Case { public string key,kind; public float[] points; public float yaw; }
        [Serializable] public class Result {
            public string key,kind,contact;
            public bool pass,arrived;
            public int ticks,air,cameraOverlap,obstructed,recovered,maxAir;
            public float travelled,missing,grade,maxStep,low=99,high=-99;
            public Vector3 end;
        }
        [Serializable] public class Frame {
            public string key;
            public Vector3 foot,eye,heading;
            public bool grounded,obstructed;
            public float distance;
        }
        public string folder,images;
        public string filter="all";
        TraversalMotor motor;
        OrbitRig rig;
        List<string> samples=new List<string>();
        List<string> results=new List<string>();
        List<string> frames=new List<string>();
        List<GameObject> overlays=new List<GameObject>();
        Keyboard keyboard;
        Mouse mouse;
        int frameId;
        static Vector3 P(float[] a,int i){return new Vector3(a[i*2],0,a[i*2+1]);}
        static float Planar(Vector3 a,Vector3 b){a.y=0;b.y=0;return(a-b).magnitude;}
        string Json(object o){return JsonUtility.ToJson(o);}
        void Status(string s){File.WriteAllText(folder+"Status.txt",s+" "+Time.frameCount);}
        Vector3 SpawnPoint(Vector3 point){
            if(Physics.Raycast(point+Vector3.up*2.35f,Vector3.down,out var hit,4.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                point.y=hit.point.y+.075f;
            return point;
        }
        void Place(Vector3 p,float angle){
            motor.Warp(SpawnPoint(p),true);rig.yaw=angle;rig.pitch=11;motor.visual.rotation=Quaternion.Euler(0,angle,0);
            for(int j=0;j<32;j++) motor.Step(Vector3.zero,1f/60);
            rig.Follow(1f/60,true);
        }
        string Sample(string key,float s){
            return Json(new Frame{key=key,foot=motor.transform.position,eye=rig.eye.transform.position,
                heading=rig.eye.transform.forward,grounded=motor.Grounded,obstructed=rig.Obstructed,distance=s});
        }
        bool Overlap(){
            return Physics.CheckSphere(rig.eye.transform.position,.095f,rig.Mask,QueryTriggerInteraction.Ignore);
        }
        void LogMotion(Result r,Vector3 old){
            r.ticks++;
            if(!motor.Grounded){r.air++;r.maxAir=Math.Max(r.maxAir,++frameId);}else frameId=0;
            if(rig.Obstructed)r.obstructed++;
            if(Overlap())r.cameraOverlap++;
            if(!string.IsNullOrEmpty(motor.Contact))r.contact=motor.Contact;
            r.grade=Mathf.Max(motor.Grade,r.grade);
            float fy=motor.transform.position.y;
            r.low=Mathf.Min(fy,r.low);r.high=Mathf.Max(fy,r.high);
            r.maxStep=Mathf.Max(Mathf.Abs(fy-old.y),r.maxStep);
            r.travelled+=Planar(old,motor.transform.position);
            if(r.ticks%5==1)samples.Add(Sample(r.key,r.travelled));
        }
        IEnumerator Test(Case c){
            var r=new Result{key=c.key,kind=c.kind};frameId=0;
            var pts=c.points;
            float angle=c.kind=="Shot"?c.yaw:Quaternion.LookRotation(P(pts,1)-P(pts,0)).eulerAngles.y;
            Place(P(pts,0),angle);
            int recovered=motor.Recoveries;
            float dt=1f/60;
            if(c.kind=="Shot"){
                if(c.key=="View_Scale"){rig.pitch=9;rig.distance=3.2f;motor.visual.rotation=Quaternion.Euler(0,0,0);}
                else if(c.key=="View_Front"){rig.pitch=9;rig.distance=3.2f;motor.visual.rotation=Quaternion.Euler(0,0,0);}
                else rig.distance=3.65f;
                rig.Follow(dt,true);
                yield return null;
                Snapshot(c.key);
                if(c.key=="View_Bridge"||c.key=="View_Hall"||c.key=="View_Stairs"||c.key=="View_Grove"){
                    Overlay();Snapshot(c.key+"_Collision");ClearLines();
                }
                rig.distance=3.65f;
                for(int i=0;i<48;i++){
                    rig.yaw=c.yaw+7.5f*i;rig.pitch=8+(i%3)*6;rig.Follow(dt,true);
                    LogMotion(r,motor.transform.position);
                }
                r.arrived=motor.Grounded;r.pass=r.arrived&&r.cameraOverlap==0;
            }else{
                bool stuck=false;float dist=0;
                for(int j=1;j<pts.Length/2&&!stuck;j++){
                    Vector3 start=P(pts,j-1),target=P(pts,j);float length=(target-start).magnitude;
                    int n=c.kind=="Reveal"?Mathf.CeilToInt(length):1;
                    for(int part=1;part<=n&&!stuck;part++){
                        Vector3 dest=Vector3.Lerp(start,target,(float)part/n);
                        float best=999;int idle=0;
                        for(int f=0;f<1500;f++){
                            var old=motor.transform.position;var delta=dest-old;delta.y=0;
                            if(delta.magnitude<.014f)break;
                            if(delta.magnitude<best-.009f){best=delta.magnitude;idle=0;}else if(++idle>23){stuck=true;break;}
                            float look=Quaternion.LookRotation(delta).eulerAngles.y;
                            rig.yaw=Mathf.MoveTowardsAngle(rig.yaw,look,4.7f);
                            motor.Step(Vector3.ClampMagnitude(delta/(motor.speed*dt),1),dt);
                            rig.Follow(dt);
                            LogMotion(r,old);
                            if(motor.Recoveries!=recovered){stuck=true;break;}
                            if(r.ticks%32==0)yield return null;
                            if(f==1499)stuck=true;
                        }
                        if(c.kind=="Reveal"&&!stuck){
                            float at=dist+length*part/n;
                            samples.Add(Sample("Station",at));
                            if(Mathf.Abs(at-49.77f)<.04f||Mathf.Abs(at-73.07f)<.04f){
                                yield return null;Snapshot("Follow_"+Mathf.RoundToInt(at*100));
                                float previousYaw=rig.yaw;
                                rig.yaw=Quaternion.LookRotation(new Vector3(0,0,17)-dest).eulerAngles.y+12;
                                rig.pitch=-4;rig.Follow(dt,true);yield return null;
                                Snapshot("Look_"+Mathf.RoundToInt(at*100));
                                rig.yaw=previousYaw;rig.pitch=11;rig.Follow(dt,true);
                            }
                            if(Mathf.Abs(at-45.26f)<.04f||Mathf.Abs(at-46.16f)<.04f||Mathf.Abs(at-69.27f)<.04f){
                                rig.yaw=Quaternion.LookRotation(new Vector3(0,0,17)-dest).eulerAngles.y;
                                rig.pitch=-4;rig.Follow(dt,true);yield return null;
                                Snapshot("Reveal_"+Mathf.RoundToInt(at*100));rig.pitch=11;
                            }
                        }
                    }
                    dist+=length;
                }
                r.missing=Planar(P(pts,pts.Length/2-1),motor.transform.position);
                r.arrived=r.missing<.05f&&!stuck;
                r.recovered=motor.Recoveries-recovered;
                r.pass=(c.kind=="Stop"?!r.arrived&&r.missing>.2f:r.arrived)&&r.maxAir<5&&r.recovered==0&&r.cameraOverlap==0&&motor.Grounded;
            }
            r.end=motor.transform.position;
            results.Add(Json(r));File.AppendAllText(folder+"Run_"+filter+".jsonl",Json(r)+"\n");
        }
        IEnumerator InputTest(){
            motor.driven=false;
            motor.Spawn(0);rig.pitch=11;rig.yaw=0;
            for(int i=0;i<12;i++)yield return null;
            Vector3 a=motor.transform.position;
            keyboard=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();
            List<float> moved=new List<float>();
            foreach(var k in new[]{Key.W,Key.S,Key.A,Key.D}){
                Vector3 from=motor.transform.position;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(k));
                for(int i=0;i<5;i++)yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                Vector3 delta=motor.transform.position-from;
                moved.Add(k==Key.W?delta.z:k==Key.S?-delta.z:k==Key.A?-delta.x:delta.x);
            }
            var state=new MouseState{delta=new Vector2(72,-24)}.WithButton(MouseButton.Right,true);
            InputSystem.QueueStateEvent(mouse,state);yield return null;yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState());yield return null;
            float yaw=rig.yaw;
            motor.Warp(new Vector3(0,-6,0),false);int prev=motor.Recoveries;
            for(int i=0;i<20;i++)yield return null;
            bool ok=motor.Recoveries==prev+1&&motor.Grounded&&Planar(a,motor.transform.position)<.1f;
            motor.Warp(new Vector3(0,.07f,0),false);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.R));yield return null;yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            for(int i=0;i<12;i++)yield return null;
            bool reset=Planar(a,motor.transform.position)<.1f&&motor.Grounded;
            File.WriteAllText(folder+"InputTest.txt","W S A D (signed m) "+string.Join(" ",moved)+" | yaw "+yaw+" | pitch "+rig.pitch+" | recovery "+ok+" | R "+reset+" | grounded "+motor.Grounded);
            RemoveDevices();motor.driven=true;
        }
        void RemoveDevices(){
            if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);
            if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);
        }
        void Snapshot(string key){
            Camera c=rig.eye;var target=RenderTexture.GetTemporary(1600,960,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            RenderTexture prev=RenderTexture.active;var saved=c.targetTexture;float aspect=c.aspect;
            var tex=new Texture2D(1600,960,TextureFormat.RGB24,false,false);
            try{
                c.targetTexture=target;c.aspect=1600f/960;c.Render();
                RenderTexture.active=target;tex.ReadPixels(new Rect(0,0,1600,960),0,0);tex.Apply();
                File.WriteAllBytes(images+key+".png",tex.EncodeToPNG());
                frames.Add(Sample(key,0));
                File.AppendAllText(folder+"Shots_"+filter+".jsonl",Sample(key,0)+"\n");
            }finally{c.targetTexture=saved;c.aspect=aspect;RenderTexture.active=prev;RenderTexture.ReleaseTemporary(target);Destroy(tex);}
        }
        void ClearLines(){
            foreach(var go in overlays){
                if(!go)continue;go.SetActive(false);Destroy(go.GetComponent<MeshFilter>().sharedMesh);
                Destroy(go.GetComponent<MeshRenderer>().sharedMaterial);Destroy(go);
            }
            overlays.Clear();
        }
        void Overlay(){
            var shader=Shader.Find("Universal Render Pipeline/Unlit");
            var batches=new Dictionary<int,List<Vector3>>();
            var eye=rig.eye.transform.position;
            foreach(var coll in FindObjectsByType<Collider>()){
                if(coll.bounds.SqrDistance(eye)>380)continue;
                bool ground=coll.transform.parent && coll.transform.parent.name=="Ground";
                int k=coll==motor.capsule?0:ground?1:coll.gameObject.layer==2?2:3;
                if(!batches.ContainsKey(k))batches.Add(k,new List<Vector3>());
                var pts=batches[k];var mat=coll.transform.localToWorldMatrix;
                Action<Vector3,Vector3> edge=(a,b)=>{
                    a=mat.MultiplyPoint3x4(a);b=mat.MultiplyPoint3x4(b);
                    if((a-eye).sqrMagnitude>560&&(b-eye).sqrMagnitude>560)return;
                    Vector3 shift=ground?Vector3.up*.055f:Vector3.zero;
                    pts.Add(Vector3.MoveTowards(a+shift,eye,.033f));pts.Add(Vector3.MoveTowards(b+shift,eye,.033f));
                };
                if(coll is MeshCollider mc){
                    Vector3[] v=mc.sharedMesh.vertices;int[] ix=mc.sharedMesh.triangles;
                    for(int i=0;i<ix.Length;i+=3){
                        edge(v[ix[i]],v[ix[i+1]]);edge(v[ix[i+1]],v[ix[i+2]]);edge(v[ix[i+2]],v[ix[i]]);
                    }
                }else if(coll is BoxCollider box){
                    var v=new Vector3[8];
                    for(int i=0;i<8;i++)v[i]=box.center+Vector3.Scale(box.size,new Vector3((i&1)-.5f,((i>>1)&1)-.5f,((i>>2)&1)-.5f));
                    for(int i=0;i<8;i++)foreach(int b in new[]{1,2,4})if((i&b)==0)edge(v[i],v[i|b]);
                }else{
                    float rad,ht;Vector3 center;
                    if(coll is CharacterController cc){rad=cc.radius;ht=cc.height;center=cc.center;}
                    else if(coll is CapsuleCollider cp){rad=cp.radius;ht=cp.height;center=cp.center;}
                    else continue;
                    float q=ht/2-rad;
                    for(int j=0;j<16;j++){
                        var unit=Quaternion.Euler(0,22.5f*j,0)*Vector3.right;
                        var a=center+unit*rad;
                        edge(a+Vector3.up*q,a-Vector3.up*q);
                        for(int sign=-1;sign<=1;sign+=2){
                            var z=center+Vector3.up*(sign*q);var prev=z+unit*rad;
                            edge(prev,z+Quaternion.Euler(0,22.5f,0)*unit*rad);
                            for(int i=1;i<=5;i++){
                                float t=i*Mathf.PI/10;var x=z+unit*(rad*Mathf.Cos(t))+Vector3.up*(sign*rad*Mathf.Sin(t));
                                edge(prev,x);prev=x;
                            }
                        }
                    }
                }
            }
            foreach(var pair in batches){
                if(pair.Value.Count==0)continue;
                var g=new GameObject("Transient UT04 wire");overlays.Add(g);
                var wire=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                wire.SetVertices(pair.Value);wire.SetIndices(Enumerable.Range(0,pair.Value.Count).ToArray(),MeshTopology.Lines,0);
                g.AddComponent<MeshFilter>().sharedMesh=wire;
                var m=new Material(shader);m.SetColor("_BaseColor",new[]{Color.yellow,new Color(0,.96f,.93f),new Color(1,.1f,.4f),new Color(1,.32f,.03f)}[pair.Key]);
                g.AddComponent<MeshRenderer>().sharedMaterial=m;
            }
        }
        public IEnumerator Run(){
            motor=GetComponent<TraversalMotor>();rig=motor.orbit;motor.driven=true;
            File.WriteAllText(folder+"Run_"+filter+".jsonl","");File.WriteAllText(folder+"Shots_"+filter+".jsonl","");
            string[] keys=filter.Split(',');
            Status("START");
            if(filter=="all"||keys.Contains("Input")){
                yield return InputTest();
                List<float> times=new List<float>();
                Place(new Vector3(0,0,0),0);motor.driven=false;
                for(int i=0;i<75;i++){yield return null;if(i>=15)times.Add(1000*Time.unscaledDeltaTime);}
                motor.driven=true;
                File.WriteAllText(folder+"FrameTimes.txt",SystemInfo.graphicsDeviceName+" | "+Screen.width+" x "+Screen.height+" | "+UnityEngine.Rendering.RenderPipelineManager.currentPipeline.GetType().Name+" | "+string.Join(" ",times));
            }
            foreach(var line in File.ReadAllLines(folder+"Routes.jsonl")){
                if(line.Length==0)continue;
                var c=JsonUtility.FromJson<Case>(line);
                if(filter!="all"&&!keys.Contains(c.key))continue;
                Status("RUN "+c.key);yield return Test(c);
            }
            File.WriteAllLines(folder+"Track_"+filter+".jsonl",samples);
            Status("DONE "+results.Count);motor.Spawn(0);rig.yaw=0;rig.pitch=11;rig.distance=3.65f;motor.driven=false;
            Destroy(this);
        }
        void OnDestroy(){RemoveDevices();ClearLines();if(motor)motor.driven=false;}
    }
}
#endif