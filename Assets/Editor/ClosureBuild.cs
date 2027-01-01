using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Linq;
using System.IO;
using System;
using System.Collections.Generic;
public static class ClosureBuild {
 const string S="Assets/_Somania/Scenes/Crossroads_UT07_TechnicalDebtResolution_v002.unity";
 static string Q => UT07Paths.Results;
 static string dest => UT07Paths.Player;
 static void Test(bool good,string msg){if(!good)throw new Exception(msg);}
 public static void Prepare(){
 Test(UT07Paths.ValidProject,"UT07 project path mismatch");
 var sc=EditorSceneManager.OpenScene(S);
 Test(!sc.isDirty && !UnityEngine.Object.FindAnyObjectByType<Somania.Dev.UT07.CameraClearance>(),"already configured");
 var go=new GameObject("UT07 Camera clearance - Mountain Pass");
 go.transform.position=new Vector3(40.82f,.55f,-42.50f);
 var volume=go.AddComponent<Somania.Dev.UT07.CameraClearance>();
 volume.rig=UnityEngine.Object.FindAnyObjectByType<Somania.Dev.UT04.OrbitRig>();
 Test(volume.rig && volume.rig.eye,"camera");
 Test(EditorSceneManager.MarkSceneDirty(sc)&&EditorSceneManager.SaveScene(sc),"save");
 Run();
 }
 public static void Run(){
 Test(UT07Paths.ValidProject,"UT07 project path mismatch");
 var sc=EditorSceneManager.OpenScene(S);
 var guard=UnityEngine.Object.FindAnyObjectByType<Somania.Dev.UT07.CameraClearance>();
 Test(guard && guard.rig && guard.rig.eye && guard.enabled && guard.rig.radius==.21f,"local camera guard");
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
 Directory.CreateDirectory(Q+"Build");
 File.WriteAllText(Q+"Build/build.txt","Building");
 var r=BuildPipeline.BuildPlayer(new BuildPlayerOptions{target=BuildTarget.StandaloneWindows64,scenes=new[]{S},locationPathName=dest,options=BuildOptions.Development|BuildOptions.StrictMode});
 var a=r.summary;
 string msg=a.result+" | "+a.outputPath+" | "+a.totalSize+" bytes | "+a.totalTime+" | "+a.totalErrors+" errors | "+a.totalWarnings+" warnings | "+a.options+" | "+a.guid;
 File.WriteAllLines(Q+"Build/build.txt",new[]{msg}.Concat(r.steps.SelectMany(x=>x.messages).Where(x=>x.type!=LogType.Log).Select(x=>x.type+" "+x.content)));
 Test(a.result==UnityEditor.Build.Reporting.BuildResult.Succeeded,msg);
 }
}

// Explicit batch outputs keep historical UT07 evidence and the active workspace separate.
internal static class UT07Paths
{
    private static string Required(string key)
    {
        var path = Environment.GetEnvironmentVariable("SOMANIA_UT07_" + key);
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path))
            throw new InvalidOperationException("Set SOMANIA_UT07_" + key + " before invoking UT07 checks.");
        return Path.GetFullPath(path).Replace('\\', '/').TrimEnd('/');
    }
    public static bool ValidProject =>
        string.Equals(Application.dataPath.Replace('\\', '/'), Required("PROJECT") + "/Assets", StringComparison.OrdinalIgnoreCase)
        && Environment.GetCommandLineArgs().Contains("-executeMethod");
    public static string Results => Required("RESULTS") + "/";
    public static string Images => Required("IMAGES") + "/";
    public static string Player => Required("BUILD") + "/Crossroads.exe";
}
