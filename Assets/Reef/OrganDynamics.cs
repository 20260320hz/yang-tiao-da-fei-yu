using UnityEngine;
using U=UnityEngine.Vector3;
using V=System.Numerics.Vector3;
using Unit=Luma.TideDuel.Swimmer;
namespace Luma
{
    public sealed partial class PhysXArena
    {
        sealed class Motor {
            public Anatomy.Part part;
            public Rigidbody rb;
            public ConfigurableJoint joint;
        }
        readonly Motor[][] motors=new Motor[2][];
        readonly Anatomy[] plans=new Anatomy[2];
        readonly System.Collections.Generic.Dictionary<Rigidbody,Motor> links=new();
        readonly PhysicsMaterial tread=new PhysicsMaterial("Grip"){staticFriction=.68f,dynamicFriction=.48f,bounciness=0};
        void Attach(int side,Unit unit){
            var a=plans[side]=unit.anatomy;
            var root=bodies[side];
            var group=motors[side]=new Motor[a.parts.Length];
            for(int k=0;k<group.Length;k++){
                var p=a.parts[k];
                var node=Node(p.kind.ToString(),Pet+side);
                var parent=p.parent<0?root:group[p.parent].rb;
                node.transform.SetPositionAndRotation(parent.position+root.rotation*p.seat,root.rotation);
                var c=Shape<SphereCollider>(node);
                c.radius=p.radius;
                if(p.Support && p.kind!=Organ.Roller)c.sharedMaterial=tread;
                var rb=node.AddComponent<Rigidbody>();
                rb.mass=p.mass;rb.linearVelocity=root.linearVelocity;
                rb.maxLinearVelocity=9;rb.maxDepenetrationVelocity=2;
                rb.excludeLayers=1<<(Pet+side);
                rb.solverIterations=9;rb.solverVelocityIterations=2;
                var j=node.AddComponent<ConfigurableJoint>();
                j.autoConfigureConnectedAnchor=false;
                j.connectedBody=parent;j.anchor=U.zero;j.connectedAnchor=p.seat;
                j.angularXMotion=j.angularYMotion=j.angularZMotion=ConfigurableJointMotion.Locked;
                j.xMotion=j.yMotion=j.zMotion=ConfigurableJointMotion.Limited;
                j.linearLimit=new SoftJointLimit{limit=p.Support?.118f:.077f};
                float kSpring=p.Support?385:p.kind==Organ.Tail?76:185;
                var drive=new JointDrive{positionSpring=kSpring,positionDamper=2*Mathf.Sqrt(p.mass*kSpring),maximumForce=55};
                j.xDrive=j.yDrive=j.zDrive=drive;
                group[k]=new Motor{part=p,rb=rb,joint=j};
                links.Add(rb,group[k]);
                p.position=rb.position;
            }
        }
        void Refit(int i,Unit u){
            foreach(var m in motors[i]){
                links.Remove(m.rb);
                m.rb.gameObject.SetActive(false);
                if(Application.isPlaying)UnityEngine.Object.Destroy(m.rb.gameObject);
                else UnityEngine.Object.DestroyImmediate(m.rb.gameObject);
            }
            Attach(i,u);
        }
        void Sense(Unit u,int i){
            var a=u.anatomy;var root=bodies[i];
            a.loaded=0;a.rotation=root.rotation;
            a.altitude=Mathf.Max(0,root.position.y);
            foreach(var m in motors[i]){
                var p=m.part;
                p.position=m.rb.position;
                if(!p.Support)continue;
                p.touching=world.Raycast(p.position,U.down,out _,p.radius+.012f,1<<Terrain,QueryTriggerInteraction.Ignore);
                if(p.touching)a.loaded++;
            }
            u.grounded=a.loaded>0 && root.linearVelocity.y<.58f;
        }
        void Drive(int i,Unit u,U desired,float grip,U stroke,float yaw){
            if(plans[i]!=u.anatomy)Refit(i,u);
            const float dt=1f/TideDuel.Hz;
            var a=u.anatomy;var root=bodies[i];var rot=root.rotation;
            var up=rot*U.up;
            var planar=U.ProjectOnPlane(root.linearVelocity,U.up);
            float speed=planar.magnitude;
            var dir=Quaternion.Inverse(rot)*U.ClampMagnitude(desired+planar,1);
            dir.y=0;
            float pace=Mathf.Clamp(.4f*speed+.38f*desired.magnitude,0,1);
            float old=a.phase;
            a.phase=Mathf.Repeat(a.phase+dt*(1.45f+Mathf.Min(speed*1.65f,3.1f))*pace,1);
            if(a.phase<old)a.steps++;
            a.roll=Mathf.Repeat(a.roll+U.Dot(planar,rot*U.forward)*dt*680,360);
            a.bob=pace*Mathf.Abs(Mathf.Sin(a.phase*Mathf.PI*2));
            float flap=u.flap>0?1:0;
            if(flap>0 && !a.flapping)a.beat=0;
            a.flapping=flap>0;
            a.beat+=dt*(flap>0?23:4);
            float tailBalance=0;
            for(int k=a.TailStart;k<a.parts.Length;k++)tailBalance+=a.parts[k].Output;
            float yawLimit=6.8f+tailBalance*1.28f;
            float yawGoal=Mathf.Clamp(yaw,-yawLimit,yawLimit);
            a.bank=Mathf.MoveTowards(a.bank,yawGoal*.05f,dt*4);
            // Upright motor, not a rotation lock. Ground contacts can pitch the trunk.
            var angular=root.angularVelocity;
            var correction=U.Cross(up,U.up)*255-U.ProjectOnPlane(angular,U.up)*25;
            correction+=U.up*(yawGoal-angular.y)*(u.grounded?19:7);
            root.AddTorque(correction,ForceMode.Acceleration);
            var traction=U.ClampMagnitude((desired-planar)*11,grip*Physics.gravity.magnitude);
            U drive=traction*a.totalMass+stroke;
            foreach(var m in motors[i]){
                var p=m.part;var target=p.seat;
                p.strain=Mathf.Max(0,p.strain-dt*.72f);
                float phase=Mathf.Repeat(a.phase+p.phase,1);
                float sign=Mathf.Sign(p.seat.x);
                if(p.Support){
                    if(p.kind==Organ.Paw){
                        float t=phase<.38f?phase/.38f:(1-phase)/.62f;
                        target+=dir*((t-.5f)*.128f*pace);
                        if(phase<.38f)target.y+=Mathf.Sin(t*Mathf.PI)*.075f*pace;
                        target.y-=.006f;
                    }else if(p.kind==Organ.Segment){
                        target.x+=Mathf.Sin(phase*Mathf.PI*2)*.069f*pace;
                        target.y+=Mathf.Sin(phase*Mathf.PI*2)*.013f*pace;
                    }
                    if(p.touching && u.grounded){
                        var f=drive*(p.Output/Mathf.Max(1,a.loaded));
                        if(p.kind==Organ.Roller)f-=rot*U.right*(U.Dot(f,rot*U.right)*.62f);
                        m.rb.AddForce(f,ForceMode.Force);
                    }
                }else if(p.kind==Organ.Head){
                    target.x+=.023f*Mathf.Sin(a.beat*.49f+p.index*2);
                    target.y+=.015f*Mathf.Cos(a.beat*.52f+p.index*2)-Mathf.Clamp01(u.guard*6)*.065f;
                    if(p.index==u.activeHead)target.z+=u.wind>0?-.036f:u.flash>0?.071f:0;
                }else if(p.kind==Organ.Wing){
                    float beat=a.beat+p.phase*6.283f;
                    float wave=Mathf.Sin(beat);
                    target.y+=wave*(.035f+.128f*flap)-.06f*sign*a.bank;
                    target.x+=sign*(.036f*flap-.063f*Mathf.Clamp01(u.guard*6));
                    if(flap>0){
                        // The stroke applies force at the actual wing. No vertical position or velocity assignment.
                        float lift=8.1f*p.scale*p.scale*p.Output*(1-.79f*Mathf.Cos(beat));
                        var push=up*lift+U.ClampMagnitude(desired,1)*lift*.135f;
                        m.rb.AddForce(push);
                    }
                }else{
                    float sweep=Mathf.Sin(a.beat*1.82f-p.index*.83f);
                    target.x+=.042f*sweep+.09f*a.bank+.092f*sweep*Mathf.Clamp01(u.beam*6);
                    target.y+=.028f*Mathf.Cos(a.beat*1.5f-p.index*.73f);
                }
                m.joint.connectedAnchor=target;
            }
        }
        public void Jolted(int side,Anatomy.Part part,V impulse){
            if(part==null){Push(side,impulse);return;}
            foreach(var m in motors[side])if(m.part==part){
                part.strain=Mathf.Min(1,part.strain+.55f);
                var kick=ToUnity(impulse);
                m.rb.AddForce(kick*.11f,ForceMode.Impulse);
                bodies[side].AddForceAtPosition(kick*.89f,m.rb.position,ForceMode.Impulse);
                return;
            }
        }
        public Anatomy.Part Struck {get;private set;}
        public readonly Anatomy.Part[] contactParts=new Anatomy.Part[2];
        void Identify(Collider c){
            Struck=c && c.attachedRigidbody && links.TryGetValue(c.attachedRigidbody,out var m)?m.part:null;
        }
    }
}
