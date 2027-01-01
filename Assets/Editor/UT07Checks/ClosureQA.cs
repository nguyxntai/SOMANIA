using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
public static class ClosureQA
{
 static string Q => UT07Paths.Results;
 const string S="UT07QA.212";
 static double readyAt;
 static int settled;
 static ClosureQA(){
  if (Environment.GetCommandLineArgs().Contains("ClosureQA.Launch")) EditorApplication.update+=Poll;
 }
 static void Say(string message){File.AppendAllText(Q+"QARelease.log",DateTime.Now.ToString("HH:mm:ss")+" "+message+"\n");}
 public static void Launch(){
  if(!Environment.GetCommandLineArgs().Contains("-executeMethod")||!UT07Paths.ValidProject)throw new Exception("UT07 project path mismatch");
  // Allow search index startup and initial domain refresh to finish before changing scenes.
  readyAt=EditorApplication.timeSinceStartup+6;
  SessionState.SetInt(S,-1);
 }
 static void Begin(){
  EditorSceneManager.OpenScene("Assets/_Somania/Scenes/Crossroads_UT07_TechnicalDebtResolution_v002.unity");
  Say(RecheckQA.Main());
  SessionState.SetInt(S,1);EditorApplication.EnterPlaymode();
 }
 static void Poll(){
  int stage=SessionState.GetInt(S,0);
  if(stage==0)return;
  try{
   if(stage==-1){
     if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.timeSinceStartup<readyAt)return;
     SessionState.SetInt(S,0);Say("Editor ready");Begin();return;
   }
   if(stage==-2){
     if(EditorApplication.timeSinceStartup<readyAt || ++settled<12) return;
     SessionState.SetInt(S,0);Say("QA exit");EditorApplication.Exit(0);return;
   }
   if(stage==3 && !EditorApplication.isPlayingOrWillChangePlaymode){
     SessionState.SetInt(S,-2);Say("Returned to Edit mode");readyAt=EditorApplication.timeSinceStartup+4;return;
   }
   if(!EditorApplication.isPlaying||!Application.isPlaying||Time.frameCount<20)return;
   if(stage==1){
    if(Time.frameCount<35){Application.runInBackground=true;
      foreach(var w in Resources.FindObjectsOfTypeAll<EditorWindow>())if(w.GetType().Name=="GameView"){w.Focus();w.Repaint();}
      return;
    }
    if(UnityEngine.Rendering.RenderPipelineManager.currentPipeline==null&&Time.frameCount<120)return;
    SessionState.SetInt(S,2);
    Say(SweepQA.Main());Say(VoidQA.Main());Say(StartQA.Main());return;
   }
   if(stage==2&&File.Exists(Q+"Status.txt")&&File.ReadAllText(Q+"Status.txt").StartsWith("DONE 98")&&
         UnityEngine.Object.FindAnyObjectByType<Somania.Dev.UT04.UT04Proof>()==null){
    SessionState.SetInt(S,3);Say("DONE 98");
    Say(TestsQA.Main());Say(InspectQA.Main());
    Say(OrbitAuditQA.Main());Say(ProofQA.Main());Say(ShadowQA.Main());Say(SpinQA.Main());
    var m=UnityEngine.Object.FindAnyObjectByType<Somania.Dev.UT04.TraversalMotor>();
    // Isolate the fixed-angle capture from any mouse delta after the input tests.
    // LateUpdate on both the orbit and the camera clearance component remains active.
    m.orbit.sensitivity=0f;
    m.Warp(new Vector3(38.5f,.03395581f,-42.5f),false);m.orbit.distance=3.65f;m.orbit.pitch=-26f;m.orbit.yaw=270;
    m.driven=false;m.orbit.Follow(.016f,true);
    SessionState.SetInt(S,4);SessionState.SetInt(S+".t",Time.frameCount);
    return;
   }
   if(stage==4 && Time.frameCount>SessionState.GetInt(S+".t",0)+24){
     var m=UnityEngine.Object.FindAnyObjectByType<Somania.Dev.UT04.TraversalMotor>();
     Say("Camera angle "+m.orbit.yaw+" / "+m.orbit.pitch+" | driven "+m.driven);
     if(m.driven || !Mathf.Approximately(m.orbit.yaw,270f) || !Mathf.Approximately(m.orbit.pitch,-26f))
         throw new Exception("Unexpected camera pose");
     var eye=m.orbit.eye.transform.position;
     var overlap=Physics.CheckSphere(eye,.19f,m.orbit.Mask,QueryTriggerInteraction.Ignore);
     File.WriteAllText(Q+"ActualCamera.txt","frame "+Time.frameCount+" player "+m.transform.position.ToString("F5")+" eye "+eye.ToString("F5")+" gap "+Vector3.Distance(eye,m.orbit.Pivot)+" buffer "+overlap);
     SessionState.SetInt(S,3);Say("DONE");EditorApplication.ExitPlaymode();
   }
   if(Time.frameCount>5200)throw new Exception("test timeout");
  }catch(Exception e){Say(e.ToString());SessionState.SetInt(S,0);EditorApplication.Exit(2);}
 }
}