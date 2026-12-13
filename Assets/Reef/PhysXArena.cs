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
    public sealed class PhysXArena : IDisposable
    {
        const int Terrain=27, Rail=28, Pet=29;
        const float Chest=.343f;
        readonly Scene scene;
        readonly PhysicsScene world;
        readonly Rigidbody[] bodies=new Rigidbody[2], shots=new Rigidbody[2];
        readonly Collider[] overlap=new Collider[8];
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
                // Footprint, barrel, shoulders and head. All share one mass and one velocity.
                var basePad=Shape<CapsuleCollider>(go);
                basePad.direction=2;basePad.radius=.116f*u.Width;
                basePad.height=.455f*u.Length;
                basePad.center=U.up*basePad.radius;
                var barrel=Shape<CapsuleCollider>(go);
                barrel.direction=2;barrel.radius=.149f*u.Width;
                barrel.height=.567f*u.Length;barrel.center=new U(0,u.Height,-.03f);
                var shoulders=Shape<BoxCollider>(go);
                shoulders.center=new U(0,.264f,.12f*u.Length);
                shoulders.size=new U(.355f*u.Width,.45f,.19f);
                var head=Shape<CapsuleCollider>(go);
                head.center=new U(0,.305f,.245f*u.Length);head.radius=.151f*u.HeadScale;head.height=.55f;
                var rb=bodies[i]=go.AddComponent<Rigidbody>();
                rb.mass=u.Mass;
                // Compound shapes can tilt the principal axes. Lock pitch and roll in the creature's frame.
                rb.inertiaTensorRotation=Quaternion.identity;
                rb.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;
                rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
                rb.maxLinearVelocity=5.6f;rb.maxAngularVelocity=11;rb.linearDamping=.31f;
                rb.linearVelocity=ToUnity(u.vel);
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
                if(!(header.body==bodies[0] && header.otherBody==bodies[1] ||
                     header.body==bodies[1] && header.otherBody==bodies[0]))continue;
                for(int j=0;j<header.pairCount;j++){
                    var pair=header.GetContactPair(j);
                    if(pair.contactCount==0 || pair.isCollisionExit)continue;
                    float impulse=pair.impulseSum.magnitude;
                    if(impulse<=Impulse)continue;
                    var point=pair.GetContactPoint(0);
                    Impulse=impulse;
                    Contact=FromUnity(point.position-U.up*Chest);
                    Normal=FromUnity(point.normal)*(header.body==bodies[0]?-1:1);
                }
            }
        }
        public void Steer(int i,Unit u,V desired,float grip,V stroke,float yaw){
            var rb=bodies[i];
            var v=rb.linearVelocity;v.y=0;
            if(u.grounded){
                var drive=U.ClampMagnitude((ToUnity(desired)-v)*10,grip*Physics.gravity.magnitude);
                rb.AddForce(drive,ForceMode.Acceleration);
                rb.AddForce(ToUnity(stroke),ForceMode.Force);
            }
            rb.angularVelocity=U.up*Mathf.MoveTowards(rb.angularVelocity.y,yaw,2.2f);
        }
        public void Push(int i,V impulse)=>bodies[i].AddForce(ToUnity(impulse),ForceMode.Impulse);
        public void Advance(Unit[] units,float dt){
            Impulse=0;
            world.Simulate(dt);
            for(int i=0;i<2;i++){
                var u=units[i];var rb=bodies[i];
                u.pos=FromUnity(rb.position);u.vel=FromUnity(rb.linearVelocity);
                u.face=FromUnity(rb.rotation*U.forward);
                u.grounded=world.Raycast(rb.position+U.up*.12f,U.down,out _,.135f,1<<Terrain,QueryTriggerInteraction.Ignore)
                    && rb.linearVelocity.y<.4f;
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
            return world.OverlapSphere(Mouth(start),radius,overlap,mask,QueryTriggerInteraction.Ignore)>0 ||
                   (delta.sqrMagnitude>1e-9f && world.SphereCast(Mouth(start),radius,delta.normalized,out _,delta.magnitude,mask,QueryTriggerInteraction.Ignore));
        }
        public void Dispose(){
            if(disposed)return;
            disposed=true;
            Physics.ContactEvent-=ReadContacts;
#if UNITY_EDITOR
            if(!Application.isPlaying){
                if(scene.IsValid())UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
                UnityEngine.Object.DestroyImmediate(surface);
                return;
            }
#endif
            if(scene.IsValid() && scene.isLoaded)SceneManager.UnloadSceneAsync(scene);
            UnityEngine.Object.Destroy(surface);
        }
    }
}
