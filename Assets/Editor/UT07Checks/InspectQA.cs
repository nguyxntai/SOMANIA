using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using Somania.Dev.UT04;
using Somania.Dev.UT05;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
public static class InspectQA {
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


 static void Draw(Camera c,string key){
 var rt=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var old=RenderTexture.active;var before=c.targetTexture;var t=new Texture2D(1280,720,TextureFormat.RGB24,false);
 try{c.targetTexture=rt;c.Render();RenderTexture.active=rt;t.ReadPixels(new Rect(0,0,t.width,t.height),0,0);t.Apply();File.WriteAllBytes(B+"Field/"+key+".png",t.EncodeToPNG());}
 finally{c.targetTexture=before;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(t);}
 }
 public static string Main(){
 Check(Application.isPlaying&&SceneManager.GetActiveScene().path==dst,"Play");
 var m=UnityEngine.Object.FindAnyObjectByType<TraversalMotor>();var o=m.orbit;var c=o.eye;
 var p=UnityEngine.Object.FindAnyObjectByType<MeadowPolicy>();var ori=m.transform.position;var saved=m.visual.rotation;float y0=o.yaw,d0=o.distance,t0=o.pitch;
 var list=new List<string>();
 try{
 m.driven=true;
 foreach(string line in File.ReadAllLines(Q+"FieldCheck.txt")){
 string[] a=line.Split(' ');var args=a.Skip(1).Select(float.Parse).ToArray();string k=a[0];
 var pt=new Vector3(args[0],args[1],args[2]);
 if(pt.y==99){
 var support=GameObject.Find("UT04 Collision/Ground").GetComponentsInChildren<MeshCollider>();
 float top=-999;
 foreach(var col in support)if(col.Raycast(new Ray(new Vector3(pt.x,6,pt.z),Vector3.down),out var f,9))top=Mathf.Max(top,f.point.y);
 Check(top>-3,"no floor");pt.y=top+.04f;
 }
 m.Warp(pt,false);float yaw=args[3];o.yaw=args[4];o.pitch=args[5];o.distance=args[6];
 var dir=Quaternion.Euler(0,yaw,0);
 m.visual.rotation=dir;
 int air=0;string hit="";
 for(int i=0;i<(int)args[7];i++){m.Step(dir*Vector3.forward,1f/60);if(!m.Grounded)air++;if(!string.IsNullOrEmpty(m.Contact))hit=m.Contact;}
 o.Follow(.01666f,true);
 var guard=UnityEngine.Object.FindAnyObjectByType<Somania.Dev.UT07.CameraClearance>();if(guard)guard.SendMessage("ResolveView");
 p.Evaluate();Draw(c,k);
 list.Add(k+" "+m.transform.position.ToString("F5")+" air "+air+" stop "+hit+" gap "+Vector3.Distance(o.Pivot,c.transform.position)+" visible "+m.visual.gameObject.activeSelf);
 }
 }finally{m.Warp(ori,false);m.visual.rotation=saved;o.yaw=y0;o.pitch=t0;o.distance=d0;o.Follow(.01666f,true);m.driven=false;p.Evaluate();}
 File.WriteAllLines(Q+"FieldCheck_field.txt",list);return string.Join("\n",list);
 }
}