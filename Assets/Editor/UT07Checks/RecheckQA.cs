using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
public static class RecheckQA {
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



 [Serializable] public class Live {
 public string name,node,mesh,meshUID,path; public string[] materials; public float[] matrix,aabb; public int tri; public bool enabled;
 }

 static string Id(UnityEngine.Object m){
  string g;long n;Check(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(m,out g,out n),"persistent id "+m.name);
  return g+":"+n;
 }
 public static string Main(){
 var scene=EditorSceneManager.OpenScene(dst,OpenSceneMode.Single);
 var root=scene.GetRootGameObjects().Single(g=>g.name=="The Crossroads");var records=new List<string>();
 Check(root.GetComponentsInChildren<Collider>(true).Length==0,"source collider");
 foreach(var t in root.GetComponentsInChildren<Transform>(true)){
  if(t.childCount!=0)continue;
  var r=t.GetComponent<MeshRenderer>();
  var a=new Live(){name=t.name,node=Node(t),enabled=t.gameObject.activeInHierarchy,matrix=new float[16]};
  var mat=t.localToWorldMatrix;
  for(int j=0;j<16;j++)a.matrix[j]=mat[j/4,j%4];
  if(r){
    Check(r.enabled&&!r.HasPropertyBlock(),"renderer");var m=t.GetComponent<MeshFilter>().sharedMesh;
    a.mesh=m.name;a.path=AssetDatabase.GetAssetPath(m);a.meshUID=Id(m);
    a.materials=r.sharedMaterials.Select(v=>Id(v)).ToArray();
    for(int j=0;j<m.subMeshCount;j++)a.tri+=(int)m.GetIndexCount(j)/3;
    var b=r.bounds;var lo=b.min;var hi=b.max;
    a.aabb=new float[]{lo.x,lo.y,lo.z,hi.x,hi.y,hi.z};
  }
  records.Add(JsonUtility.ToJson(a));
 }
 File.WriteAllLines(Q+"Reopened.jsonl",records);
 var missing=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true)).Count(c=>!c);
 Check(missing==0,"missing scripts");Check(records.Count==5809,"missing records");
 var col=scene.GetRootGameObjects().Single(g=>g.name=="UT04 Collision");
 var cs=col.GetComponentsInChildren<Collider>(true);
 Check(cs.All(c=>c.enabled&&!c.isTrigger&&c.gameObject.activeInHierarchy),"inactive");
 Check(cs.OfType<MeshCollider>().All(c=>c.sharedMesh&&AssetDatabase.GetAssetPath(c.sharedMesh).StartsWith("Assets/_Somania/Tests/UT04_Crossroads_v001/Collision/")),"asset");
 var hero=scene.GetRootGameObjects().Single(g=>g.name=="TraversalProxy");
 var cap=hero.GetComponent<CharacterController>();
 Check(hero.GetComponentsInChildren<Collider>(true).Length==1&&PrefabUtility.IsPartOfPrefabInstance(hero)&&!hero.GetComponentsInChildren<Component>(true).Any(c=>!c),"proxy");
 string result=records.Count+" records | "+cs.Length+" static, "+cs.OfType<MeshCollider>().Count()+" mesh | "+cap.height+" x "+cap.radius+" | "+PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(hero)+" | "+scene.isDirty;
 File.WriteAllText(Q+"Scene.txt",result);return result;
 }
}
