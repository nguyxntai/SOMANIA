using UnityEngine;
using UnityEngine.InputSystem;
using Somania.WorldWind;

namespace Somania.BotanyPilot {
 [DisallowMultipleComponent]
 public sealed class CanopyComparison : MonoBehaviour {
    public enum Model { Original, Blender, ThreeJS }
    public enum Angle { Pair, Forest, Flower, Root, Crown, Backlight, Grove, Trail, Sunset, ForestLite }
    public Model specimen=Model.Blender;
    public Angle angle;
    public bool windOn=true;
    public Camera eye;
    public DreambornWind wind;
    public GameObject[] sets;
    public MeshRenderer[] understory;
    public GameObject scale;
    Model prior;Angle last;bool gust;
    public void Apply(){
      for(int i=0;i<sets.Length;i++)sets[i].SetActive(i==(int)specimen);
      wind.windEnabled=windOn;
      var group=sets[(int)specimen];bool forest=angle==Angle.Grove||angle==Angle.Trail||angle==Angle.Sunset;
      for(int i=0;i<group.transform.childCount;i++){
        var t=group.transform.GetChild(i);t.gameObject.SetActive(forest||i<2);
        if(t.gameObject.activeInHierarchy&&t.TryGetComponent<LODGroup>(out var lod))lod.ForceLOD(angle==Angle.ForestLite?1:0);
      }
      foreach(var r in understory)r.enabled=!forest;
      scale.SetActive(angle==Angle.Pair);
      var a=new Vector3(0,2.18f,-17.57f);var b=new Vector3(0,4.47f,0);float f=37;
      switch(angle){
        case Angle.Forest:case Angle.ForestLite:a=new Vector3(-6.22f,1.79f,-12.35f);b=new Vector3(-4.19f,4.71f,0);f=45;break;
        case Angle.Flower:a=new Vector3(5.67f,1.83f,-9.18f);b=new Vector3(4.1f,3.04f,.58f);f=43;break;
        case Angle.Root:a=new Vector3(-6.26f,.94f,-4.76f);b=new Vector3(-4.15f,1.59f,0);f=54;break;
        case Angle.Crown:a=new Vector3(2.3f,3.43f,-6.34f);b=new Vector3(4.96f,4.47f,.46f);f=36;break;
        case Angle.Backlight:a=new Vector3(.33f,1.13f,-2.72f);b=new Vector3(-4.3f,6.62f,-.26f);f=68;break;
        case Angle.Grove:a=new Vector3(.8f,2.65f,-16.6f);b=new Vector3(-1.3f,4.5f,7.15f);f=54;break;
        case Angle.Trail:a=new Vector3(.94f,1.77f,-5.38f);b=new Vector3(-1.9f,3.65f,8);f=60;break;
        case Angle.Sunset:a=new Vector3(8.31f,1.86f,-8.8f);b=new Vector3(-3,5.89f,5.5f);f=55;break;
      }
      eye.fieldOfView=f;eye.transform.SetPositionAndRotation(a,Quaternion.LookRotation(b-a));
      prior=specimen;last=angle;gust=windOn;
    }
    void Start()=>Apply();
    void Update(){
      var k=Keyboard.current;
      if(k!=null){
       if(k.digit1Key.wasPressedThisFrame)specimen=Model.Original;
       if(k.digit2Key.wasPressedThisFrame)specimen=Model.Blender;
       if(k.digit3Key.wasPressedThisFrame)specimen=Model.ThreeJS;
       if(k.rightArrowKey.wasPressedThisFrame)angle=(Angle)(((int)angle+1)%10);
       if(k.leftArrowKey.wasPressedThisFrame)angle=(Angle)(((int)angle+9)%10);
       if(k.spaceKey.wasPressedThisFrame)windOn=!windOn;
      }
      if(prior!=specimen||last!=angle||gust!=windOn)Apply();
    }
 }
}