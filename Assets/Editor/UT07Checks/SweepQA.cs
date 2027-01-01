using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Somania.Dev.UT04;
public static class SweepQA {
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



 [Serializable] public class Grid {public float[] pts;}
 public static string Main(){
 Check(Application.isPlaying&&SceneManager.GetActiveScene().path==dst,"Play Mode");
 var motor=UnityEngine.Object.FindAnyObjectByType<TraversalMotor>();
 Check(!motor.driven&&!motor.GetComponent<UT04Proof>(),"busy");
 var ground=GameObject.Find("UT04 Collision/Ground").GetComponentsInChildren<MeshCollider>();
 var gaps=new List<string>();int count=0,blocked=0;
 var log=new List<string>();float maxSlope=0;int nearWall=0;
 foreach(var row in Read<Grid>("Grid")){
  for(int i=0;i<row.pts.Length;i+=2){
   Vector3 p=new Vector3(row.pts[i],5,row.pts[i+1]);
   var ray=new Ray(p,Vector3.down);
   bool seen=false;
   foreach(var c in ground){
    if(!c.Raycast(ray,out RaycastHit hit,7))continue;
    seen=true;maxSlope=Mathf.Max(maxSlope,Vector3.Angle(hit.normal,Vector3.up));
    if(Physics.CheckCapsule(hit.point+Vector3.up*.41f,hit.point+Vector3.up*1.48f,.297f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))nearWall++;
    break;
   }
   if(!seen)gaps.Add(p.x+" "+p.z);count++;
  }
 }
 string results="support "+(count-gaps.Count)+"/"+count+" | near obstacles or steep "+nearWall+" | max slope incl unreachable parts "+maxSlope;
 File.WriteAllLines(Q+"GroundGaps.txt",gaps);
 log.Add(results);
 for(int j=0;j<motor.spawnPoints.Length;j++){
   motor.Spawn(j);var from=motor.transform.position;
   for(int k=0;k<45;k++)motor.Step(Vector3.zero,1f/60);
   var pos=motor.transform.position;var off=pos-from;off.y=0;
   if(!motor.Grounded||off.magnitude>.04)blocked++;
   log.Add(motor.spawnLabels[j]+" "+pos.ToString("F3")+" grounded="+motor.Grounded+" drift="+off.magnitude);
 }
 log.Add("bad spawn "+blocked);
 motor.Spawn(0);
 File.WriteAllLines(Q+"GroundSweep.txt",log);
 return string.Join("\n",log);
 }
}
