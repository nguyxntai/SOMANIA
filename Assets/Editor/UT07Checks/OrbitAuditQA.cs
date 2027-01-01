using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Somania.Dev.UT05;
using Somania.Dev.UT04;
public static class OrbitAuditQA {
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



 [Serializable] public class Site {public string key; public int index;public float x,y,z;}
 public static string Main(){
  Check(Application.isPlaying&&SceneManager.GetActiveScene().path==dst,"scene");
  var cc=UnityEngine.Object.FindAnyObjectByType<Somania.Dev.UT07.CameraClearance>();var m=UnityEngine.Object.FindAnyObjectByType<TraversalMotor>();var o=m.orbit;var cam=o.eye;var tr=cam.transform;
  var p=UnityEngine.Object.FindAnyObjectByType<MeadowPolicy>();
  var old=m.transform.position;var rot=m.visual.rotation;var yaw=o.yaw;var pitch=o.pitch;var ts=Read<Site>("Exterior");
  int runs=0,clip=0,head=0,ret=0,air=0,land=0,sphere=0,rec=m.Recoveries;
  float nh=Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f)*cam.nearClipPlane;
  var half=new Vector3(nh*(16/9f),nh,.002f);var watch=new List<string>{"type,index,x,y,z,yaw,pitch,range,note"};
  var samples=new List<string>();var grades=new List<string>();
  try{
    m.driven=true;
    foreach(var st in ts){
     var pt=new Vector3(st.x,st.y,st.z);m.Warp(pt,false);
     int lim=st.key=="grid"?30:15;
     foreach(int tilt in new int[]{-26,11,32,58})for(int i=0;i<360;i+=lim){
       o.yaw=i;o.pitch=tilt;o.Follow(1f/60,true);cc.ResolveView();runs++;
       var u=tr.position;var gap=(u-o.Pivot).magnitude;
       if(o.Obstructed)ret++;
       bool eye=Physics.CheckSphere(u,.03f,o.Mask,QueryTriggerInteraction.Ignore);
       bool plane=Physics.CheckBox(u+tr.forward*cam.nearClipPlane,half,tr.rotation,o.Mask,QueryTriggerInteraction.Ignore);
       bool ring=Physics.CheckSphere(u,o.radius-.02f,o.Mask,QueryTriggerInteraction.Ignore);
       if(eye)head++;if(plane)clip++;if(ring)sphere++;
       if(eye||plane||ring){
        float nearest=0;
        for(float v=.01f;v<.25f;v+=.005f)if(Physics.CheckSphere(u,v,o.Mask)){nearest=v;break;}
        watch.Add("camera,"+st.index+","+st.x+","+st.y+","+st.z+","+i+","+tilt+","+gap+","+eye+"/"+plane+"/"+nearest);
       }
       if((st.index%41==0||st.index==1979)&&i%90==0&&tilt==11)
          samples.Add(st.index+"_"+i+" "+u.ToString("F5")+" "+tr.forward.ToString("F5")+" True");
     }
     var direction=Quaternion.Euler(0,st.index*137.5f,0)*Vector3.forward;
     for(int i=0;i<7;i++)m.Step(direction,1f/60);
     if(!m.Grounded){
       air++;Vector3 at=m.transform.position;int miss=0;
       while(!m.Grounded&&miss<60){m.Step(Vector3.zero,1f/60);miss++;}
       if(m.Grounded)land++;watch.Add("settle,"+st.index+","+st.x+","+st.y+","+st.z+",0,0,"+miss+","+(m.transform.position.y-at.y));
     }
    }
  }finally{m.Warp(old,false);o.yaw=yaw;o.pitch=pitch;m.visual.rotation=rot;o.Follow(1f/60,true);cc.ResolveView();m.driven=false;p.Evaluate();}
  File.WriteAllLines(Q+"Safety.csv",watch);File.WriteAllLines(Q+"Spin.txt",samples);
  var result=ts.Length+" sites | "+runs+" views | "+ret+" retracted | "+sphere+" proximity | "+head+" eye, "+clip+" near plane intersections at "+cam.nearClipPlane+" m | "+air+" unsettled, "+land+" landed | "+(m.Recoveries-rec)+" recoveries";
  File.WriteAllText(Q+"Safety.txt",result);
  return result+" "+string.Join(" ",watch.Take(5));
 }
}