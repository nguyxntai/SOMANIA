// Editor only. Lookup by identity, never by renderer name. No AssetPostprocessor, runtime registry or automatic writes.
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using System;
using System.Linq;
using System.IO;
using System.Security.Cryptography;
using System.Collections.Generic;

namespace Somania.SPVS.EditorTools
{
 [Serializable] public class SPVSFamily {
  public string key, bark, canopyPath, atlas, atlasSha256, referenceAtlas, referenceCanopy;
  public int windIndex;
 }
 [Serializable] public class SPVSResources {
  public const string Catalog = "Assets/Editor/SPVSResources/Catalog.json";
  public string revision, shader, windInclude;
  public int resolution, grid, padding, aniso;
  public float cutoff;
  public SPVSFamily[] families;
  public static T Require<T>(string guid) where T:UnityEngine.Object {
    var a=AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
    if (!a) throw new InvalidDataException("SPVS resource missing "+guid);
    return a;
  }
  public static void Check(bool truth,string message){
    if(!truth)throw new InvalidDataException("SPVS "+message);
  }
  static string Digest(string path){
    using(var sha=SHA256.Create())using(var stream=File.OpenRead(path))
      return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
  }
  public static SPVSResources Load(){
    var c=JsonUtility.FromJson<SPVSResources>(File.ReadAllText(Catalog));
    Check(c.resolution==1024&&c.grid==2&&c.padding==16&&Mathf.Approximately(c.cutoff,.39f)&&c.aniso==4,"unknown atlas contract");
    Check(c.families.Length>0 && c.families.Select(p=>p.key).Distinct(StringComparer.OrdinalIgnoreCase).Count()==c.families.Length,"ambiguous family");
    Check(c.families.All(p=>p.windIndex>=0&&p.windIndex<=1&&!string.IsNullOrEmpty(p.key)),"no approved response");
    Check(File.Exists(AssetDatabase.GUIDToAssetPath(c.windInclude)),"wind include missing");
    return c;
  }
  public SPVSFamily Find(string id) {
    var f=families.SingleOrDefault(p=>String.Equals(p.key,id,StringComparison.Ordinal));
    if(f==null)throw new KeyNotFoundException("Unregistered SPVS family: "+id);
    return f;
  }
  public Material[] Pair(string id) {
    var f=Find(id);
    var wood=Require<Material>(f.bark);
    var leaf=AssetDatabase.LoadAssetAtPath<Material>(f.canopyPath);
    Check(leaf && wood!=leaf,"missing material pair "+id);
    return new[]{wood,leaf};
  }
  public void Bind(MeshRenderer r,string id) {
    var filter=r.GetComponent<MeshFilter>();
    Check(filter && filter.sharedMesh && filter.sharedMesh.subMeshCount==2,"expected bark + canopy");
    var pair=Pair(id);
    if(!r.sharedMaterials.SequenceEqual(pair))r.sharedMaterials=pair;
  }
  string AtlasPath(SPVSFamily f) {
    var path=AssetDatabase.GUIDToAssetPath(f.atlas);
    Check(!string.IsNullOrEmpty(path)&&f.atlas!=f.referenceAtlas&&path.StartsWith("Assets/_Somania/Art/Crossroads/UT08V02_v001/")&&path.EndsWith("_Atlas.png"),"unsafe target");
    Check(Digest(path)==f.atlasSha256,"unexpected PNG bytes "+f.key);
    return path;
  }
  // Explicit authoring step for catalogued derivatives only. Nothing runs when the package is imported.
  public void ConfigureAtlas(SPVSFamily f) {
    var ti=(TextureImporter)AssetImporter.GetAtPath(AtlasPath(f));
    ti.textureType=TextureImporterType.Default;ti.textureShape=TextureImporterShape.Texture2D;
    ti.alphaSource=TextureImporterAlphaSource.FromInput;ti.sRGBTexture=true;
    ti.alphaIsTransparency=false; // pre-dilated per tile, do not re-spread pigment over adjacent cells
    ti.isReadable=false;ti.mipmapEnabled=true;ti.streamingMipmaps=false;ti.mipMapsPreserveCoverage=true;
    ti.mipmapFilter=TextureImporterMipFilter.BoxFilter;ti.alphaTestReferenceValue=cutoff;ti.borderMipmap=false;
    ti.mipmapFadeDistanceStart=1;ti.mipmapFadeDistanceEnd=3;ti.fadeout=false;
    ti.filterMode=FilterMode.Trilinear;ti.wrapMode=TextureWrapMode.Clamp;ti.anisoLevel=aniso;
    ti.maxTextureSize=resolution;ti.npotScale=TextureImporterNPOTScale.None;
    ti.textureCompression=TextureImporterCompression.CompressedHQ;ti.crunchedCompression=false;
    var pc=ti.GetPlatformTextureSettings("Standalone");pc.name="Standalone";pc.overridden=true;
    pc.format=TextureImporterFormat.BC7;pc.maxTextureSize=resolution;
    pc.textureCompression=TextureImporterCompression.CompressedHQ;pc.crunchedCompression=false;
    ti.SetPlatformTextureSettings(pc);ti.SaveAndReimport();
  }
  public void Verify() {
    var sh=Require<Shader>(shader);
    Check(sh.isSupported && !ShaderUtil.ShaderHasError(sh),"shader unavailable");
    var mapping=new Dictionary<string,string>();
    foreach(var f in families) {
      var tex=Require<Texture2D>(f.atlas);
      var ti=(TextureImporter)AssetImporter.GetAtPath(AtlasPath(f));
      var pc=ti.GetPlatformTextureSettings("Standalone");
      Check(ti.sRGBTexture && !ti.alphaIsTransparency && ti.alphaSource==TextureImporterAlphaSource.FromInput &&
       ti.mipMapsPreserveCoverage&& Mathf.Approximately(ti.alphaTestReferenceValue,cutoff)&&ti.mipmapEnabled&&
       !ti.isReadable&&!ti.streamingMipmaps&&ti.filterMode==FilterMode.Trilinear&&ti.anisoLevel==aniso&&
       ti.wrapModeU==TextureWrapMode.Clamp && ti.wrapModeV==TextureWrapMode.Clamp&&pc.overridden&&
       pc.format==TextureImporterFormat.BC7 && !pc.crunchedCompression && pc.maxTextureSize==resolution &&
       ti.mipmapFilter==TextureImporterMipFilter.BoxFilter&&!ti.fadeout&&!ti.borderMipmap&&
       tex.width==resolution && tex.height==resolution && tex.mipmapCount==11 && tex.format==TextureFormat.BC7,"texture "+f.key);
      var slots=Pair(f.key);
      string signature=f.bark+"/"+f.atlas+"/"+f.windIndex;
      if(mapping.TryGetValue(signature,out var same))Check(same==f.canopyPath,"duplicate material for identical resources");
      mapping[signature]=f.canopyPath;
      for(int i=0;i<2;++i){
       var m=slots[i];
       Check(m.shader==sh && m.enableInstancing && m.passCount==4 && m.GetFloat("_Kind")==i &&
        m.GetFloat("_Masked")==i && m.IsKeywordEnabled("_SPRAY")== (i==1) &&
        m.GetColor("_Tint")==Color.white && Mathf.Approximately(m.GetFloat("_Cutoff"),cutoff) &&
        m.GetVector("_WindProfile")==new Vector4(f.windIndex,0,.69f,1),"profile "+f.key);
       if(i==1)Check(m.GetTexture("_Sprays")==tex&&m.GetTextureScale("_Sprays")==Vector2.one&&m.GetTextureOffset("_Sprays")==Vector2.zero,"atlas reference");
       foreach(string p in new[]{"Foliage","Cast","Depth","Normal"})Check(m.FindPass(p)>=0,"pass "+p);
      }
    }
  }
  [MenuItem("Tools/SOMANIA/SPVS/Validate resource catalog")]
  public static void ValidateCatalog(){
    Load().Verify();Debug.Log("SPVS catalog validated");
  }
 }
}