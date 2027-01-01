using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
public static class VoidQA {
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



 public static string Main(){
 Check(Application.isPlaying&&SceneManager.GetActiveScene().path==dst,"Play");
 int rays=0,hits=0;
 Vector3 n=new Vector3(.2923717f,0,.9563048f),right=new Vector3(n.z,0,-n.x);
 for(int s=0;s<21;s++)for(int i=0;i<17;i++){
  Vector3 p=new Vector3(22.371042f,-.30f,37.335758f)+(1f+s*.5f)*n+right*(i-8)*.25f;
  if(Physics.Raycast(p,Vector3.down,12,~0,QueryTriggerInteraction.Ignore))hits++;rays++;
 }
 string result="PlayMode under IF13 at -0.30m, 12m below bridge, 4m central bandwidth: "+hits+" hits / "+rays+" vertical rays";
 File.WriteAllText(Q+"Underpass.txt",result);return result;
 }
}
