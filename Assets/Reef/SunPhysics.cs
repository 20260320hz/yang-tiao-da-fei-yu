using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using V=UnityEngine.Vector3;

namespace Luma {
    // The ball and the two hand volumes live in their own metre-scale PhysX
    // scene. The pickup does not chase a hand, push the user or touch UI colliders.
    public sealed class SunPhysics:IDisposable {
        const int Palm=24,Partner=25;
        const float dt=1f/90;
        readonly Scene scene;
        readonly PhysicsScene world;
        readonly Rigidbody orb,chin;
        readonly Rigidbody[] hands=new Rigidbody[2];
        readonly Collider[] found=new Collider[4];
        float gravity,carry;
        bool disposed;
        public V Point=>orb.position;
        public V Motion=>orb.linearVelocity;
        public SunPhysics(){
#if UNITY_EDITOR
            if(!Application.isPlaying)scene=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            else
#endif
            scene=SceneManager.CreateScene("Catch-"+Guid.NewGuid().ToString("N"),new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            world=scene.GetPhysicsScene();
            orb=Body("Sun",0,.083f,false);orb.linearDamping=0;orb.mass=.31f;
            for(int i=0;i<2;i++)hands[i]=Body("Fingertip"+i,Palm,.107f,true);
            chin=Body("Buddy",Partner,.13f,true);
        }
        Rigidbody Body(string name,int layer,float radius,bool target){
            var go=new GameObject(name){layer=layer};
            SceneManager.MoveGameObjectToScene(go,scene);
            var sphere=go.AddComponent<SphereCollider>();sphere.radius=radius;
            sphere.isTrigger=target;
            var body=go.AddComponent<Rigidbody>();
            body.isKinematic=target;
            body.useGravity=false;
            body.position=V.down*30;
            return body;
        }
        public void Place(V p){
            orb.position=p;orb.linearVelocity=V.zero;
        }
        public void Send(V to,float duration,float g){
            // Ballistic initial velocity. Integration and contact volumes belong to PhysX.
            gravity=g;
            orb.linearVelocity=(to-Point)/duration+V.up*(.5f*g*(duration+dt));
            orb.WakeUp();
        }
        public void Track(bool left,V a,bool right,V b){
            hands[0].position=left?a:V.down*30;
            hands[1].position=right?b:V.down*30;
        }
        public bool Advance(float elapsed,bool moving,bool outbound,V pet){
            chin.position=pet;
            carry+=Mathf.Clamp(elapsed,0,.1f);
            int mask=1<<(outbound?Partner:Palm);
            bool touch=false;
            while(carry+1e-6f>=dt){
                carry-=dt;
                if(moving)orb.AddForce(gravity*V.down,ForceMode.Acceleration);
                world.Simulate(dt);
                if(world.OverlapSphere(Point,.083f,found,mask,QueryTriggerInteraction.Collide)>0){
                    touch=true;break;
                }
            }
            return touch;
        }
        public void Dispose(){
            if(disposed)return;
            disposed=true;
#if UNITY_EDITOR
            if(!Application.isPlaying){
                if(scene.IsValid())UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
                return;
            }
#endif
            if(scene.IsValid() && scene.isLoaded)SceneManager.UnloadSceneAsync(scene);
        }
    }
}
