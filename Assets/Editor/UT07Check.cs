using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Linq;
using System.IO;
using System;
using System.Collections.Generic;
public static class UT07Check {
 const string S="Assets/_Somania/Scenes/Crossroads_UT07_TechnicalDebtResolution_v001.unity";
 const string Q="D:/Dev/SOMANIA/SOMANIA_Map/Docs/Production/UT07_TechnicalDebtResolution_v001/";
 const string dest="D:/Dev/SOMANIA/SOMANIA_Map/Builds/UT07_v001/After/Crossroads.exe";
 static void Test(bool good,string msg){if(!good)throw new Exception(msg);}
 public static void Run(){
 Test(Application.dataPath.Replace('\\','/').EndsWith("/Builds/UT07_v001/Project/Assets"),"Isolated version only");
 var sc=EditorSceneManager.OpenScene(S);
 var p=AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/DefaultVolumeProfile.asset");
 Test(p&&p.components.All(m=>m),"DefaultVolumeProfile");
 var vol=GameObject.Find("UT06 • Daylight").GetComponent<Volume>().sharedProfile;
 Test(vol&&vol.components.Count==3&&vol.components.All(m=>m),"local");
 var comps=sc.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<Component>(true)).ToArray();
 Test(comps.All(x=>x),"missing scene scripts");
 var deps=AssetDatabase.GetDependencies(S,true);
 var info=new List<string>(){Application.unityVersion+" "+EditorUserBuildSettings.activeBuildTarget+" "+QualitySettings.names[QualitySettings.GetQualityLevel()],"Scene components "+comps.Length+" | dependencies "+deps.Length,"Local "+vol.name+" / "+vol.components.Count,"Default "+p.components.Count};
 info.AddRange(p.components.Select(c=>c.name+" | "+c.GetType().FullName));
 info.Add("Unresolved references");
 int missing=0;
 foreach(var c in comps.Cast<UnityEngine.Object>().Concat(p.components).Concat(vol.components).Concat(new UnityEngine.Object[]{p,vol,RenderSettings.skybox})){
  using(var so=new SerializedObject(c)){
   var prop=so.GetIterator();
   while(prop.Next(true)){
    if(prop.propertyType!=SerializedPropertyType.ObjectReference||prop.objectReferenceValue!=null||prop.objectReferenceEntityIdValue==EntityId.None)continue;
    info.Add(c.name+" "+prop.propertyPath);missing++;
   }
  }
 }
 info.Add("Missing "+missing);File.WriteAllLines(Q+"ScopedValidation.txt",info);
 Test(missing==0,"missing objects");
 File.WriteAllLines(Q+"ScopedDependencies.txt",deps.OrderBy(x=>x));
 Test(!sc.isDirty&&!EditorUtility.scriptCompilationFailed,"dirty or invalid");
 if(Environment.GetCommandLineArgs().Contains("-ut07inspect"))return;
 Test(!File.Exists(dest),"new player");
 Directory.CreateDirectory(Path.GetDirectoryName(dest));
 Directory.CreateDirectory(Q+"After");
 File.WriteAllText(Q+"After/build.txt","Building");
 var r=BuildPipeline.BuildPlayer(new BuildPlayerOptions{target=BuildTarget.StandaloneWindows64,scenes=new[]{S},locationPathName=dest,options=BuildOptions.Development|BuildOptions.StrictMode});
 var a=r.summary;
 string msg=a.result+" | "+a.outputPath+" | "+a.totalSize+" bytes | "+a.totalTime+" | "+a.totalErrors+" errors | "+a.totalWarnings+" warnings | "+a.options+" | "+a.guid;
 File.WriteAllLines(Q+"After/build.txt",new[]{msg}.Concat(r.steps.SelectMany(x=>x.messages).Where(x=>x.type!=LogType.Log).Select(x=>x.type+" "+x.content)));
 Test(a.result==UnityEditor.Build.Reporting.BuildResult.Succeeded,msg);
 }
}