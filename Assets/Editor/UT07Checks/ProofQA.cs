using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Somania.Dev.UT05;
using Somania.Dev.UT04;
public static class ProofQA {
 const string F="Assets/_Somania/Art/Crossroads/UT07_v001";
 const string src="Assets/_Somania/Scenes/Crossroads_UT06_LightingAtmosphere_v001.unity";
 const string dst="Assets/_Somania/Scenes/Crossroads_UT07_TechnicalDebtResolution_v002.unity";
 static string Q => UT07Paths.Results;
 static string B => UT07Paths.Images;
 static Vector3 V(float[] x){return new Vector3(x[0],x[1],x[2]);}
 static void Check(bool value,string msg) {if(!value)throw new Exception("UT07 "+msg);}
 static void Guard(){
 Check(UT07Paths.ValidProject,"Wrong project");
 Check(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating,"Editor busy");
 var s=SceneManager.GetActiveScene();Check(SceneManager.sceneCount==1&&!s.isDirty&&(s.path==src||s.path==dst),"Preserve user scene");
 }
 static T[] Read<T>(string file){return File.ReadAllLines(Q+file+".jsonl").Where(s=>s.Length>0).Select(s=>JsonUtility.FromJson<T>(s)).ToArray();}
 static string Node(Transform t){return (t.parent?Node(t.parent)+"/":"")+t.name;}




 [Serializable]public class Frame { public string key;public Vector3 foot,eye,heading; }
 static void Shot(Camera cam,string file){
  var target=RenderTexture.GetTemporary(1920,1080,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
  var old=RenderTexture.active;var saved=cam.targetTexture;
  var tex=new Texture2D(1920,1080,TextureFormat.RGB24,false);
  try{cam.targetTexture=target;cam.Render();RenderTexture.active=target;
   tex.ReadPixels(new Rect(0,0,1920,1080),0,0);tex.Apply();File.WriteAllBytes(file,tex.EncodeToPNG());
  }finally{cam.targetTexture=saved;RenderTexture.active=old;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.Destroy(tex);}
 }
 public static string Main(){
 Check(Application.isPlaying&&!EditorApplication.isPaused&&SceneManager.GetActiveScene().path==dst,"play");
 var p=UnityEngine.Object.FindAnyObjectByType<MeadowPolicy>();
 Check(p&&p.cells.Length==872&&p.pairs.Length==3&&p.key&&p.eye&&p.environment&&p.windows.All(w=>w.ridge),"policy");
 var all=p.cells.SelectMany(g=>g.members).ToArray();Check(all.All(r=>r&&r.enabled)&&all.Distinct().Count()==5033,"cohorts");
 var eye=p.eye;var tr=eye.transform;var pos=tr.position;var rot=tr.rotation;
 var log=new List<string>();var counts=new List<string>();int checks=0;
 var rig=p.GetComponent<RouteBenchmark>().proxy;
 string dest=B+"Transitions/";Directory.CreateDirectory(dest);
 var groups=p.pairs;float nearest=10000;
 try{
  p.enabled=false;Check(all.All(r=>!r.forceRenderingOff&&r.shadowCastingMode==ShadowCastingMode.On),"restore");
  foreach(var pair in groups) Check(pair.patches.All(q=>q.target.sharedMesh==pair.original),"reference");
  p.enabled=true;
  var trace=Read<Frame>("Track_all");int seen=0;
  var stations=Read<Frame>("Shots_all");
  foreach(var f in trace.Where((x,n)=>n%7==0||x.key=="Station").Concat(stations)){
    tr.SetPositionAndRotation(f.eye,Quaternion.LookRotation(f.heading));p.Evaluate();seen++;
    if(seen%10==0||f.key.StartsWith("View_")){
       foreach(var pair in groups)foreach(var q in pair.patches){
         checks++;
         Check(q.target.sharedMesh==(q.reduced?pair.lite:pair.original),"wrong LOD");
         if(q.reduced){float dist=Vector3.Distance(f.eye,q.centre); Check(dist+.001f>=(p.minimumRange+q.radius)*(1-p.hysteresis),"near bound"); nearest=Mathf.Min(nearest,dist-q.radius);}
       }
    }
    counts.Add(f.key+","+p.LiteCount+","+p.HiddenCount+","+p.ShadowOnlyCount);
  }
  File.WriteAllLines(Q+"PolicySamples.csv",new[]{"key,lite,hidden,shadowsOnly"}.Concat(counts));
  Check(nearest<10000,"LOD exercised");
  log.Add("views="+seen+" meshChecks="+checks+" nearestReducedEdge="+nearest);
  // Deliberately compare full vs Lite at the same camera at a real threshold, in both directions.
  rig.driven=true;
  int k=0;
  foreach(var pair in groups){
    var test=pair.patches.Where(t=>t.centre.z < -82 && t.centre.z > -102).OrderBy(t=>Mathf.Abs(t.centre.x+16)).First();
    float r=test.radius+Mathf.Max(p.minimumRange,test.height*.5f/Mathf.Tan(eye.fieldOfView*Mathf.Deg2Rad*.5f)/p.maxHeightFraction);
    Vector3 dir=new Vector3(.01f,-.047f,1).normalized;
    tr.rotation=Quaternion.LookRotation(dir);tr.position=test.centre-dir*r*.80f;p.Evaluate();
    int switches=0;bool before=false;
    for(int i=-24;i<=24;i++){
        tr.position=test.centre-dir*(r+i*.02f);p.Evaluate();
        bool now=test.target.sharedMesh==pair.lite;
        if(i!=-24&&now!=before)switches++;
        before=now;
    }
    Check(switches==1&&before,"outbound");
    tr.position=test.centre-dir*(r-.02f);
    p.Evaluate();Check(test.target.sharedMesh==pair.lite,"hysteresis");
    Shot(eye,dest+"Pair"+k+"_Lite.png");
    tr.position=test.centre-dir*r*.80f;p.Evaluate();Check(test.target.sharedMesh==pair.original,"near");
    tr.position=test.centre-dir*(r-.02f);p.Evaluate();
    Check(test.target.sharedMesh==pair.original,"full");
    Shot(eye,dest+"Pair"+k+"_Full.png");
    log.Add(pair.original.name+" "+test.target.name+" threshold="+r+" changes="+switches+" reverse=pass");
    k++;
  }
  p.enabled=false;
  Check(all.All(r=>!r.forceRenderingOff&&r.shadowCastingMode==ShadowCastingMode.On),"restore all");
  Check(groups.All(a=>a.patches.All(q=>q.target.sharedMesh==a.original)),"restore mesh");
  log.Add("restore=true");
 }finally{
  tr.SetPositionAndRotation(pos,rot);rig.driven=false;p.enabled=true;p.Evaluate();
 }
 File.WriteAllLines(Q+"PolicyTest.txt",log);return string.Join(" | ",log);
 }
}