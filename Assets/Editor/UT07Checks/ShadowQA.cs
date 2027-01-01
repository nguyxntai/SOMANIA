using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine.Rendering.Universal;
using Somania.Dev.UT05;
public static class ShadowQA {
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




 static Color32[] Pixels(Camera c,RenderTexture r,Texture2D t){
   c.Render();RenderTexture.active=r;t.ReadPixels(new Rect(0,0,r.width,r.height),0,0);t.Apply();return t.GetPixels32();
 }
 static int[] Delta(Color32[] a,Color32[] b){
  long sad=0;int changed=0;int peak=0;int over=0;
  for(int i=0;i<a.Length;i++){
    int x=Math.Abs(a[i].r-b[i].r),y=Math.Abs(a[i].g-b[i].g),z=Math.Abs(a[i].b-b[i].b);
    int d=Math.Max(x,Math.Max(y,z));peak=Math.Max(peak,d);if(d>0)changed++;if(d>8)over++;sad+=x+y+z;
  }
  return new int[]{changed,peak,over,(int)sad};
 }
 public static string Main(){
   Check(Application.isPlaying&&!EditorApplication.isPaused&&SceneManager.GetActiveScene().path==dst,"play");
   var p=UnityEngine.Object.FindAnyObjectByType<MeadowPolicy>();
   var c=p.eye;var tr=c.transform;var old=tr.position;var rot=tr.rotation;
   var active=RenderTexture.active;var crt=c.targetTexture;
   Check(p.useRidges&&p.useLite&&p.enabled,"state");
   var r=RenderTexture.GetTemporary(960,540,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
   var t=new Texture2D(r.width,r.height,TextureFormat.RGB24,false);
   var report=new List<string>{"pose,hidden,shadowOnly,lite,pixels,peak,gt8,sum,controlPixels,controlPeak,controlGt8,controlSum"};
   try {
     c.targetTexture=r;
     foreach(string row in File.ReadAllLines(Q+"ReferencePoses.txt")){
       var s=row.Split(new[]{' ','(',')',','},StringSplitOptions.RemoveEmptyEntries);
       var nums=s.Skip(1).Take(6).Select(q=>float.Parse(q,System.Globalization.CultureInfo.InvariantCulture)).ToArray();
       tr.SetPositionAndRotation(V(nums),Quaternion.LookRotation(new Vector3(nums[3],nums[4],nums[5])));
       p.useRidges=true;p.Evaluate();
       var start=s[0]+","+p.HiddenCount+","+p.ShadowOnlyCount+","+p.LiteCount;
       int count=p.LiteCount;
       var a=Pixels(c,r,t);var b=Pixels(c,r,t);p.useRidges=false;p.Evaluate();
       Check(p.HiddenCount+p.ShadowOnlyCount==0&&count==p.LiteCount,"isolation");
       var full=Pixels(c,r,t);
       report.Add(start+","+string.Join(",",Delta(full,b))+","+string.Join(",",Delta(b,a)));
     }
   }finally{
     c.targetTexture=crt;RenderTexture.active=active;
     tr.SetPositionAndRotation(old,rot);p.useRidges=true;p.Evaluate();
     RenderTexture.ReleaseTemporary(r);UnityEngine.Object.Destroy(t);
   }
   File.WriteAllLines(Q+"Shadow.csv",report);
   return string.Join(" | ",report);
 }
}

