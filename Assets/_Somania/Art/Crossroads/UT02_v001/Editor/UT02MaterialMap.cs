// Editor-only. Reads exact glTFast subasset names. No automatic import hooks.
namespace Somania.Crossroads.UT02 {
 public sealed class MaterialMap {
  public const string Root="Assets/_Somania/Art/Crossroads/UT02_v001";
  readonly System.Collections.Generic.Dictionary<string,UnityEngine.Material> byName =
    new System.Collections.Generic.Dictionary<string,UnityEngine.Material>(System.StringComparer.Ordinal);
  public int Count { get { return byName.Count; } }
  public MaterialMap(){
   foreach (var row in System.IO.File.ReadAllLines(Root+"/MaterialAliases.txt")) {
    if (string.IsNullOrWhiteSpace(row)||row.StartsWith("#"))continue;
    var cells=row.Split('\t');
    if(cells.Length!=2 || !cells[1].StartsWith(Root+"/Materials/"))throw new System.FormatException(row);
    var shared=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(cells[1]);
    if (!shared) throw new System.IO.FileNotFoundException(cells[1]);
    byName.Add(cells[0],shared);
   }
  }
  public UnityEngine.Material Resolve(string exportedName) {
   if(!byName.TryGetValue(exportedName,out var m))throw new System.Collections.Generic.KeyNotFoundException(exportedName);
   return m;
  }
  public UnityEngine.Material[] ResolveSlots(UnityEngine.Material[] imported) {
   var slots=new UnityEngine.Material[imported.Length];
   for(int i=0;i<slots.Length;i++)slots[i]=Resolve(imported[i].name);
   return slots;
  }
 }
}