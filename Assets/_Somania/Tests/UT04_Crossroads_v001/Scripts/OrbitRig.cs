using UnityEngine;
namespace Somania.Dev.UT04
{
    public sealed class OrbitRig : MonoBehaviour
    {
        public Camera eye;
        public TraversalMotor player;
        public float height=1.52f,distance=3.65f,yaw,pitch=11f,sensitivity=.14f;
        public float radius=.21f;
        public bool Obstructed { get; private set; }
        public int Mask => Physics.DefaultRaycastLayers & ~(1<<player.gameObject.layer);
        public Vector3 Pivot => player.transform.position+Vector3.up*height;
        public void Look(Vector2 delta)
        { yaw+=delta.x*sensitivity;pitch=Mathf.Clamp(pitch-delta.y*sensitivity,-26f,58f); }
        public void Follow(float dt,bool instant=false)
        {
            Quaternion view=Quaternion.Euler(pitch,yaw,0);
            Vector3 back=view*Vector3.back;
            Vector3 anchor=Pivot;
            float gap=distance;
            Obstructed=Physics.SphereCast(anchor,radius,back,out var hit,distance+.06f,Mask,QueryTriggerInteraction.Ignore);
            if (Obstructed)gap=Mathf.Max(.015f,hit.distance-.07f);
            float here=Vector3.Distance(eye.transform.position,anchor);
            if (!instant && gap>here) gap=Mathf.MoveTowards(here,gap,dt*7f);
            eye.transform.SetPositionAndRotation(anchor+back*gap,view);
            if (player.visual && player.visual.gameObject.activeSelf!=(gap>.6f))
                player.visual.gameObject.SetActive(gap>.6f);
        }
        void LateUpdate() { if (!player.driven) Follow(Time.deltaTime); }
    }
}