using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using Somania.Dev.UT04;
public static class TestsQA {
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


 static string Frame(TraversalMotor m,string key,int frame){
  var pt=m.transform.position;var cap=m.capsule;
  bool probe=Physics.SphereCast(pt+Vector3.up*(cap.radius+.1f),cap.radius*.85f,Vector3.down,out var hit,1.5f,m.orbit.Mask,QueryTriggerInteraction.Ignore);
  var floor=Physics.Raycast(pt+Vector3.up*.4f,Vector3.down,out var foot,2,m.orbit.Mask,QueryTriggerInteraction.Ignore);
  return string.Join(",",key,frame,pt.x,pt.y,pt.z,m.Grounded,cap.isGrounded,m.Grade,probe?hit.collider.name.Replace(',',' '):"-",probe?Vector3.Angle(hit.normal,Vector3.up):-1,probe?hit.distance:-1,floor?pt.y-foot.point.y:-1,m.Contact);
 }
 public static string Main(){
  Check(Application.isPlaying&&SceneManager.GetActiveScene().path==dst,"Play");
  var cc=UnityEngine.Object.FindAnyObjectByType<Somania.Dev.UT07.CameraClearance>();var m=UnityEngine.Object.FindAnyObjectByType<TraversalMotor>();var o=m.orbit;var cam=o.eye;
  var old=m.transform.position;var rot=m.visual.rotation;float yaw=o.yaw,pitch=o.pitch;
  var focus=new List<string>{"series,index,x,y,z,grounded,controller,grade,probe,angle,dist,rayGap,contact"};
  var samples=new List<string>{"offset,yaw,pitch,dist,pivotBlocked,soft,near,eye,nearest,collider,sweep,primary"};
  var result=new List<string>();var basept=new Vector3(-18.98189f,1.121961f,-72.01143f);
  try{
   m.driven=true;
   foreach(int hz in new[]{60,90,120,144}){
    foreach(float dy in new float[]{0,-10,10,180}){
     var p=Quaternion.Euler(0,556*137.5f+dy,0)*Vector3.forward;
     var s=hz+"_"+dy; m.Warp(basept,false);
     focus.Add(Frame(m,s,-1));
     for(int i=0;i<(int)(.40f*hz);i++){
      m.Step(p,1f/hz);var log=Frame(m,s,i);focus.Add(log);if(!m.Grounded||(hz==60&&dy==0&&i>=4&&i<=9))result.Add(log);
     }
    }
   }
   var h=cam.nearClipPlane*Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad);
   foreach(float dx in new float[]{0f,-.25f,.25f,-.5f,.5f}){
    m.Warp(new Vector3(38.5f+dx,.03395581f,-42.5f),false);
    foreach(int pitch0 in new[]{-26,-24,-20,-10,0,11,35})
    for(int a=235;a<=305;a++){
     o.yaw=a;o.pitch=pitch0;o.Follow(1f/60,true);cc.ResolveView();
     var t=cam.transform;var eye=t.position;var g=Vector3.Distance(o.Pivot,eye);
     bool block=Physics.CheckSphere(o.Pivot,o.radius,o.Mask,QueryTriggerInteraction.Ignore);
     var soft=Physics.OverlapSphere(eye,o.radius-.02f,o.Mask,QueryTriggerInteraction.Ignore);
     bool head=Physics.CheckSphere(eye,.03f,o.Mask,QueryTriggerInteraction.Ignore);
     bool near=Physics.CheckBox(eye+t.forward*cam.nearClipPlane,new Vector3(h*16/9f,h,.002f),t.rotation,o.Mask,QueryTriggerInteraction.Ignore);
     float r=0; if(soft.Length>0)for(r=.002f;r<.2f;r+=.002f)if(Physics.CheckSphere(eye,r,o.Mask,QueryTriggerInteraction.Ignore))break;
     bool hit=Physics.SphereCast(o.Pivot,o.radius,-t.forward,out var contact,o.distance+.06f,o.Mask,QueryTriggerInteraction.Ignore);
     samples.Add(string.Join(",",dx,a,pitch0,g,block,soft.Length,near,head,r,soft.Length>0?soft[0].name.Replace(',',' '):"-",hit?contact.distance:-1,hit?contact.collider.name.Replace(',',' '):"-"));
     if(a==270&&pitch0==-26&&dx==0)result.Insert(0,samples.Last());
    }
   }
  }finally{m.Warp(old,false);m.visual.rotation=rot;o.yaw=yaw;o.pitch=pitch;o.Follow(.016f,true);m.driven=false;}
  File.WriteAllLines(Q+"Z02_After.csv",focus);File.WriteAllLines(Q+"Pass_After.csv",samples);
  return string.Join("\n",result.Take(11));
 }
}