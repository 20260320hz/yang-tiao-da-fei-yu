using System;
using Unity.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using V=System.Numerics.Vector3;
using U=UnityEngine.Vector3;
using Unit=Luma.TideDuel.Swimmer;

namespace Luma
{
    // A local Unity PhysicsScene keeps the XR rig, lab and other duels out of this simulation.
    public sealed partial class PhysXArena : IDisposable
    {
        const int Terrain=27, Rail=28, Pet=29;
        const float Chest=.343f;
        readonly Scene scene;
        readonly PhysicsScene world;
        readonly Rigidbody[] bodies=new Rigidbody[2], shots=new Rigidbody[2];
        readonly Collider[] overlap=new Collider[24];
        readonly PhysicsMaterial surface;
        bool disposed;
        public float Impulse {get;private set;}
        public V Contact {get;private set;}
        public V Normal {get;private set;}
        static U ToUnity(V p)=>new U(p.X,p.Y,p.Z);
        static V FromUnity(U p)=>new V(p.x,p.y,p.z);
        static U Mouth(V p)=>ToUnity(p)+U.up*Chest;

        public PhysXArena(Unit[] units,bool ramp=false){
#if UNITY_EDITOR
            if(!Application.isPlaying)scene=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            else
#endif
            scene=SceneManager.CreateScene("Duel-"+Guid.NewGuid().ToString("N"),new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            world=scene.GetPhysicsScene();
            surface=new PhysicsMaterial("Sand"){dynamicFriction=.14f,staticFriction=.18f,bounciness=.07f};
            Box("Court",Terrain,new U(0,-.1f,0),new U(5,.2f,5),Quaternion.identity);
            if(ramp)Box("Ramp",Terrain,new U(-.62f,.12f,0),new U(1.65f,.1f,1.5f),Quaternion.Euler(0,0,-12));
            for(int j=0;j<32;j++){
                var q=Quaternion.Euler(0,j*11.25f,0);
                Box("Rail",Rail,q*U.forward*(CurrentPhysics.RingRadius+.1f)+U.up*.65f,new U(.44f,1.5f,.2f),q);
            }
            for(int i=0;i<2;i++){
                var u=units[i];
                var go=Node("Pet",Pet+i);
                go.transform.SetPositionAndRotation(ToUnity(u.pos),Quaternion.LookRotation(ToUnity(u.face)));
                // The keel catches an exhausted or toppled body. Feet carry a standing body.
                var keel=Shape<CapsuleCollider>(go);
                keel.direction=2;keel.radius=.103f*u.Width;
                keel.height=.425f*u.Length;
                keel.center=U.up*(keel.radius+.046f);
                var barrel=Shape<CapsuleCollider>(go);
                barrel.direction=2;barrel.radius=.149f*u.Width;
                barrel.height=.567f*u.Length;barrel.center=new U(0,u.Height,-.03f);
                var shoulders=Shape<BoxCollider>(go);
                shoulders.center=new U(0,u.Height-.032f,.12f*u.Length);
                shoulders.size=new U(.355f*u.Width,.276f,.19f);
                var rb=bodies[i]=go.AddComponent<Rigidbody>();
                rb.mass=u.Mass;
                rb.centerOfMass=U.up*(u.Height*.54f);
                rb.inertiaTensorRotation=Quaternion.identity;
                rb.inertiaTensor=U.one*(.058f*u.Mass);
                rb.solverIterations=10;rb.solverVelocityIterations=3;
                rb.excludeLayers=1<<(Pet+i);
                rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
                rb.maxLinearVelocity=5.6f;rb.maxAngularVelocity=11;rb.linearDamping=.31f;
                rb.linearVelocity=ToUnity(u.vel);
                Attach(i,u);
                var shot=shots[i]=Node("Pulse",0).AddComponent<Rigidbody>();
                shot.useGravity=false;shot.gameObject.SetActive(false);
            }
            Physics.ContactEvent+=ReadContacts;
        }
        GameObject Node(string name,int layer){
            var go=new GameObject(name){layer=layer};
            SceneManager.MoveGameObjectToScene(go,scene);
            return go;
        }
        T Shape<T>(GameObject go) where T:Collider{
            var c=go.AddComponent<T>();c.sharedMaterial=surface;c.contactOffset=.002f;
            c.providesContacts=go.layer>=Pet;
            return c;
        }
        void Box(string name,int layer,U pos,U size,Quaternion rotation){
            var go=Node(name,layer);
            go.transform.SetPositionAndRotation(pos,rotation);
            Shape<BoxCollider>(go).size=size;
        }
        void ReadContacts(PhysicsScene source,NativeArray<ContactPairHeader>.ReadOnly headers){
            if(source!=world)return;
            for(int h=0;h<headers.Length;h++){
                var header=headers[h];
                if(!header.body || !header.otherBody)continue;
                int side=header.body.gameObject.layer-Pet;
                if((uint)side>1 || header.otherBody.gameObject.layer!=Pet+1-side)continue;
                for(int j=0;j<header.pairCount;j++){
                    var pair=header.GetContactPair(j);
                    if(pair.contactCount==0 || pair.isCollisionExit)continue;
                    float impulse=pair.impulseSum.magnitude;
                    if(impulse<=Impulse)continue;
                    var point=pair.GetContactPoint(0);
                    Impulse=impulse;
                    Contact=FromUnity(point.position-U.up*Chest);
                    Normal=FromUnity(point.normal)*(side==0?-1:1);
                    contactParts[side]=links.TryGetValue(header.body as Rigidbody,out var x)?x.part:null;
                    contactParts[1-side]=links.TryGetValue(header.otherBody as Rigidbody,out var y)?y.part:null;
                }
            }
        }
        public void Steer(int i,Unit u,V desired,float grip,V stroke,float yaw){
            Drive(i,u,ToUnity(desired),grip,ToUnity(stroke),yaw);
        }
        public void Push(int i,V impulse)=>bodies[i].AddForce(ToUnity(impulse),ForceMode.Impulse);
        public void Weather(int field,float clock,Unit[] units){
            if(field==0)return;
            float pulse=TideDuel.Pulse(clock);
            for(int i=0;i<2;i++){
                var b=bodies[i];
                if(field==1){
                    if(!units[i].grounded)b.AddForce(-Physics.gravity*.37f,ForceMode.Acceleration);
                    if(pulse>.87f && TideDuel.Pulse(clock-1f/60)<=.87f && units[i].grounded)
                        b.AddForce(U.up*1.85f,ForceMode.VelocityChange);
                }else if(field==2){
                    var flow=U.Cross(U.up,b.position).normalized;
                    b.AddForce(flow*(pulse*6.8f)+U.right*Mathf.Cos(clock)*1.36f,ForceMode.Acceleration);
                }else if(units[i].grounded && pulse>0){
                    b.AddForce(U.ClampMagnitude(U.ProjectOnPlane(b.linearVelocity,U.up),2.6f)*pulse*2.1f,ForceMode.Acceleration);
                }
            }
        }
        public void Advance(Unit[] units,float dt){
            Impulse=0;
            for(int i=0;i<2;i++){
                var g=units[i].gene;
                if(g.Pact(0) && !units[i].grounded){
                    bodies[i].AddForce(-Physics.gravity*(g.Combo==1?.5f:.37f),ForceMode.Acceleration);
                    if(g.Combo==1)bodies[i].AddTorque(U.up*1.6f,ForceMode.Acceleration);
                }
            }
            world.Simulate(dt);
            for(int i=0;i<2;i++){
                var u=units[i];var rb=bodies[i];
                u.pos=FromUnity(rb.position);u.vel=FromUnity(rb.linearVelocity);
                u.face=FromUnity(U.ProjectOnPlane(rb.rotation*U.forward,U.up).normalized);
                Sense(u,i);
            }
        }
        // Unity integrates the projectile. Shape queries include initial overlaps (e.g. a stationary field).
        public void Launch(int i,TideDuel.Spark s,StrokeRecipe spec){
            var shot=shots[i];
            shot.gameObject.SetActive(true);shot.position=Mouth(s.pos);
            shot.linearVelocity=ToUnity(s.vel);shot.useGravity=spec.gravity>0;
            shot.linearDamping=spec.drag;
        }
        public void Aim(int i,V v)=>shots[i].linearVelocity=ToUnity(v);
        public void Stop(int i)=>shots[i].gameObject.SetActive(false);
        public bool ReadShot(int i,TideDuel.Spark s,float radius){
            var shot=shots[i];
            s.pos=FromUnity(shot.position-U.up*Chest);s.vel=FromUnity(shot.linearVelocity);
            return world.OverlapSphere(shot.position,radius,overlap,(1<<Rail)|(1<<Terrain),QueryTriggerInteraction.Ignore)>0;
        }
        public bool Reaches(int target,V start,V end,float radius){
            int mask=1<<(Pet+target);
            U delta=ToUnity(end-start);
            Struck=null;
            int n=world.OverlapSphere(Mouth(start),radius,overlap,mask,QueryTriggerInteraction.Ignore);
            if(n>0){
                int best=0;float min=float.MaxValue;
                for(int j=0;j<n;j++){
                    float d=(overlap[j].ClosestPoint(Mouth(start))-Mouth(start)).sqrMagnitude;
                    if(d<min){min=d;best=j;}
                }
                Identify(overlap[best]);return true;
            }
            if(delta.sqrMagnitude<=1e-9f || !world.SphereCast(Mouth(start),radius,delta.normalized,out var hit,delta.magnitude,mask,QueryTriggerInteraction.Ignore))return false;
            Identify(hit.collider);return true;
        }
        public void Dispose(){
            if(disposed)return;
            disposed=true;
            Physics.ContactEvent-=ReadContacts;
#if UNITY_EDITOR
            if(!Application.isPlaying){
                if(scene.IsValid())UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
                UnityEngine.Object.DestroyImmediate(surface);UnityEngine.Object.DestroyImmediate(tread);
                return;
            }
#endif
            if(scene.IsValid() && scene.isLoaded)SceneManager.UnloadSceneAsync(scene);
            UnityEngine.Object.Destroy(surface);UnityEngine.Object.Destroy(tread);
        }
    }
}
