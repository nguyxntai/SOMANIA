using UnityEngine;
using UnityEngine.InputSystem;

namespace Somania.Dev.UT04
{
    [DisallowMultipleComponent, RequireComponent(typeof(CharacterController))]
    public sealed class TraversalMotor : MonoBehaviour
    {
        public CharacterController capsule;
        public OrbitRig orbit;
        public Transform visual;
        public Vector3[] spawnPoints;
        public string[] spawnLabels;
        public int startIndex;
        [Min(.2f)] public float speed = 5.2f;
        public float gravity = -22f, fallLimit = -3.5f, groundSnap = .17f;
        public bool lockOnClick = true;
        public bool Grounded { get; private set; }
        public float Grade { get; private set; }
        public int Recoveries { get; private set; }
        public string Contact { get; private set; }
        public Vector2 LastInput { get; private set; }
        public Vector3 LastCheckpoint { get; private set; }
        [System.NonSerialized] public bool driven;
        float vertical;
        InputAction move, look, reset;
        void Awake()
        {
            if (!capsule) capsule = GetComponent<CharacterController>();
            move = new InputAction("UT04 Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down","<Keyboard>/s")
                .With("Left","<Keyboard>/a").With("Right","<Keyboard>/d");
            look = new InputAction("UT04 Look", InputActionType.PassThrough, "<Mouse>/delta");
            reset = new InputAction("UT04 Recover", InputActionType.Button, "<Keyboard>/r");
        }
        void OnEnable() { move.Enable(); look.Enable(); reset.Enable(); }
        void Start() { Spawn(startIndex); }
        void OnDisable()
        {
            move?.Disable(); look?.Disable(); reset?.Disable();
            if (lockOnClick) Cursor.lockState = CursorLockMode.None;
        }
        void OnDestroy() { move?.Dispose(); look?.Dispose(); reset?.Dispose(); }
        public void Spawn(int index)
        {
            if (spawnPoints == null || spawnPoints.Length == 0) { LastCheckpoint = transform.position; return; }
            startIndex = Mathf.Clamp(index,0,spawnPoints.Length-1);
            Warp(spawnPoints[startIndex],true);
        }
        public void Warp(Vector3 point, bool checkpoint)
        {
            capsule.enabled = false;
            transform.position = point;
            capsule.enabled = true;
            vertical = 0;
            Grounded = false;
            if (checkpoint) LastCheckpoint = point;
        }
        public void Recover() { Recoveries++; Warp(LastCheckpoint, false); }
        void Update()
        {
            if (driven) return;
            Keyboard k = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (lockOnClick && mouse != null && mouse.leftButton.wasPressedThisFrame) Cursor.lockState = CursorLockMode.Locked;
            if (k != null && k.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
            if (reset.WasPressedThisFrame()) Spawn(startIndex);
            if (mouse != null && (Cursor.lockState == CursorLockMode.Locked || mouse.rightButton.isPressed))
                orbit.Look(look.ReadValue<Vector2>());
            LastInput = Vector2.ClampMagnitude(move.ReadValue<Vector2>(),1);
            Vector3 direction = Quaternion.Euler(0,orbit.yaw,0)*new Vector3(LastInput.x,0,LastInput.y);
            float remain = Mathf.Min(.14f,Time.deltaTime);
            while (remain>.000001f) { float dt=Mathf.Min(.01666667f,remain); Step(direction,dt);remain-=dt; }
        }
        bool Probe(out RaycastHit hit)
        {
            Vector3 basePoint = transform.position + capsule.center - Vector3.up*(capsule.height*.5f);
            return Physics.SphereCast(basePoint+Vector3.up*(capsule.radius+.1f),capsule.radius*.85f,Vector3.down,
              out hit,groundSnap+.1f+.15f*capsule.radius,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        }
        public void Step(Vector3 direction,float dt)
        {
            if (transform.position.y<fallLimit || Mathf.Abs(transform.position.x)>120 || Mathf.Abs(transform.position.z)>195)
            { Recover(); return; }
            Contact = "";
            bool hit = Probe(out RaycastHit ground);
            Grade = hit ? Vector3.Angle(Vector3.up,ground.normal) : 0;
            Vector3 v = Vector3.ClampMagnitude(direction,1)*speed;
            if (hit && Grade <= capsule.slopeLimit && Grade>.2f)
                v = Vector3.ProjectOnPlane(v,ground.normal).normalized*v.magnitude;
            if (Grounded && vertical<0) vertical=-2.4f;
            vertical=Mathf.Max(-32f,vertical+gravity*dt);
            CollisionFlags result=capsule.Move((v+Vector3.up*vertical)*dt);
            if ((result&CollisionFlags.Below)==0 && vertical<=0 && Probe(out var g) && Vector3.Angle(g.normal,Vector3.up)<=capsule.slopeLimit)
                result |= capsule.Move(Vector3.down*groundSnap);
            Grounded=(result&CollisionFlags.Below)!=0;
            if(Grounded)vertical=-2.4f;
            if(v.sqrMagnitude>.01f && visual)visual.rotation=Quaternion.RotateTowards(visual.rotation,Quaternion.LookRotation(direction),dt*600);
        }
        void OnControllerColliderHit(ControllerColliderHit h)
        { if (h.normal.y<.55f) Contact=h.collider.name; }
    }
}