using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
namespace Luma
{
    public sealed partial class FirstLight {
        const float CourtDepth=3.56f,FloorDrop=1.04f,Chest=.343f;
        Transform forum;
        readonly Transform[] runners=new Transform[2];
        readonly int[] footCount={-1,-1};
        readonly float[] stamped={-1,-1};
        sealed class Sockets {
            public Transform[] legs=new Transform[Anatomy.MaxSupports],wheels=new Transform[Anatomy.MaxSupports],
                faces=new Transform[Anatomy.MaxHeads],eyes=new Transform[Anatomy.MaxHeads],
                wings=new Transform[Anatomy.MaxWings],belly=new Transform[3],links=new Transform[Anatomy.MaxHeads+Anatomy.MaxTails];
            public Transform bar,bed,armor,tailFan;
            public readonly LifeRig display;
            public Sockets(Transform rig){
                var node=rig.Find("Anatomy");
                display=new LifeRig(rig,this);
                armor=node.Find("Carapace");tailFan=node.Find("PulseFan");
                bar=node.Find("Stamina");bed=node.Find("Capacity");
                for(int j=0;j<legs.Length;j++){
                    legs[j]=(j<4?rig:node).Find("Leg"+j);wheels[j]=node.Find("Wheel"+j);
                }
                for(int j=0;j<faces.Length;j++){
                    faces[j]=j==0?rig.GetChild(1):node.Find("Mask"+j);
                    eyes[j]=j==0?rig.GetChild(2):node.Find("Iris"+j);
                }
                for(int j=0;j<wings.Length;j++)wings[j]=node.Find("Wing"+j);
                for(int j=0;j<belly.Length;j++)belly[j]=node.Find("Belly"+j);
                for(int j=0;j<links.Length;j++)links[j]=node.Find("Joint"+j);
            }
        }
        readonly Sockets[] sockets=new Sockets[2];
        void BindForum(){
            forum=world.Find("Forum");
            for(int i=0;i<2;i++){
                runners[i]=forum.Find("Runner"+i);
                sockets[i]=new Sockets(runners[i]);
                signs[i]=new Signs(runners[i].Find("Signs"));
            }
            BindFestival();
        }
        static void Bone(Transform part,V root,V end){
            V v=end-root;
            part.localPosition=root;
            if(v.sqrMagnitude>.000001f)part.localRotation=Quaternion.FromToRotation(V.up,v.normalized);
            part.localScale=new V(1,v.magnitude,1);
        }
        void PoseRunner(int i,TideDuel.Swimmer u,float t,float fade,bool nursery=false){
            var rig=nursery?cub:runners[i];
            Show(rig,fade>.01f);
            if(fade<=.01f)return;
            var g=u.gene;var a=u.anatomy;var slots=nursery?cubSockets:sockets[i];
            var f=ToScene(u.face);
            var yaw=Quaternion.LookRotation(f,V.up);
            var floor=ToScene(u.pos);
            var right=yaw*V.right;
            float lean=Clamp(V.Dot(right,ToScene(u.vel)),-3,3);
            float load=u.wind>0?1-u.wind/u.prep:0;
            float guard=Clamp01(u.guard*8);
            float hurt=Clamp01(u.impact*4);
            float push=Clamp01(u.force*.018f);
            float brace=Max(guard,load);
            float height=u.Height+a.bob*.019f-.05f*brace-.023f*push-.025f*hurt;
            var p=floor+a.rotation*V.up*height;
            var rot=a.rotation*Quaternion.Euler(7*brace-8*hurt+4*push,0,-lean*2);
            rig.localScale=new V(1,fade,1);
            var coat=rig.GetChild(0);
            bool legacy=!u.plan.expressed;
            bool juvenile=IsFry(g) && !(nursery && showing && g.VisibleAge>=2);
            Show(coat,legacy);
            coat.localPosition=p;coat.localRotation=rot;
            coat.localScale=new V(u.Width,1+g.shell*.0013f+.11f*u.Build,u.Length);
            for(int j=0;j<slots.faces.Length;j++){
                var mask=slots.faces[j];var iris=slots.eyes[j];var neck=slots.links[j];
                Show(mask,legacy && j<a.heads);Show(iris,legacy && j<a.heads);Show(neck,legacy && j<a.heads);
                if(j>=a.heads)continue;
                var head=a.Head(j);
                var bend=Quaternion.Euler(guard*14+load*8-hurt*12+head.strain*16,
                    (j-(a.heads-1)*.5f)*(u.activeHead==j?5:28)+Sin(t*3+j)*6,-lean*3);
                mask.localPosition=iris.localPosition=head.position;
                mask.localRotation=iris.localRotation=a.rotation*bend;
                mask.localScale=V.one*head.scale;
                iris.localScale=V.Scale(mask.localScale,new V(1,.67f+g.eye*.0027f,1));
                Bone(neck,p+rot*V.forward*.125f,head.position);
            }
            var plume=rig.GetChild(3);
            Show(plume,legacy && a.tails>0);
            V joint=p-rot*V.forward*(.188f*u.Length);
            for(int j=0;j<Anatomy.MaxTails;j++){
                var link=slots.links[j+Anatomy.MaxHeads];
                Show(link,legacy && j<a.tails);if(j>=a.tails)continue;
                var tail=a.parts[a.TailStart+j];Bone(link,joint,tail.position);
                link.localScale=V.Scale(link.localScale,new V(tail.scale,1,tail.scale));
                if(j==a.tails-1){
                    plume.localPosition=tail.position;
                    plume.localRotation=Quaternion.LookRotation((joint-tail.position).normalized,V.up)*Quaternion.Euler(g.Bend*12+10,0,0);
                    plume.localScale=new V(u.Width,.72f+g.fin*.0014f,.52f+g.tail*.0012f)*tail.scale;
                }
                joint=tail.position;
            }
            for(int j=0;j<slots.wings.Length;j++){
                var fan=slots.wings[j];Show(fan,legacy && j<a.wings);if(j>=a.wings)continue;
                var part=a.parts[a.WingStart+j];float side=j%2==0?-1:1;
                V socket=p+rot*new V(side*.117f,.121f,j<2?.036f:-.128f);
                V d=Quaternion.Inverse(rot)*(part.position-socket);
                fan.localPosition=socket;
                fan.localRotation=rot*Quaternion.Euler(0,side*(guard*34+17+part.strain*26),
                    side*Clamp(Atan2(d.y,Abs(d.x))*Rad2Deg,-48,66));
                fan.localScale=V.one*part.scale;
            }
            Show(slots.armor,legacy && g.shell>=12);
            if(g.shell>=12){
                slots.armor.localPosition=p;slots.armor.localRotation=rot;
                slots.armor.localScale=new V(u.Width,1,u.Length)*(.91f+.0026f*g.shell);
            }
            Show(slots.tailFan,legacy && g.pulse>=15 && a.tails>0);
            if(slots.tailFan.gameObject.activeSelf){
                slots.tailFan.localPosition=plume.localPosition;
                slots.tailFan.localRotation=rot*Quaternion.Euler(0,22*Sin(6*t),0);
                slots.tailFan.localScale=V.one*(.68f+.005f*g.pulse+.108f*Sin(t*11));
            }
            var shade=rig.GetChild(4);
            Show(shade,!nursery || !greeting && !showing && biome!=1);
            shade.localPosition=new V(floor.x,.004f,floor.z);shade.localRotation=yaw;
            shade.localScale=new V(.348f*u.Width,1,.586f*u.Length)*Clamp(1-floor.y*.6f,.44f,1);
            var dust=rig.GetChild(5);
            if(!nursery && footCount[i]!=a.steps){
                footCount[i]=a.steps;
                if(u.grounded && (u.vel.LengthSquared()>3.5f || hurt>.1f || push>.2f)){
                    stamped[i]=t;
                    dust.localPosition=new V(floor.x,0,floor.z)-f*.1f;
                }
            }
            float age=(t-stamped[i])/.165f;
            Show(dust,age>=0 && age<1);
            if(age>=0 && age<1)dust.localScale=new V(.76f+age,.3f+Sin(age*PI)*1.3f,.76f+age);
            for(int j=0;j<slots.belly.Length;j++){
                Show(slots.belly[j],!juvenile && a.legs==0 && (legacy || u.plan.frame==FrameKind.Ray));
                if(a.legs!=0)continue;
                slots.belly[j].localPosition=a.parts[j].position;
                slots.belly[j].localRotation=rot;
            }
            for(int j=0;j<slots.legs.Length;j++){
                Transform limb=slots.legs[j];var wheel=slots.wheels[j];
                Show(limb,!juvenile && j<a.legs);Show(wheel,!juvenile && j<a.legs && a.parts[j].kind==Organ.Roller);
                if(j>=a.legs)continue;
                var part=a.parts[j];bool rolling=part.kind==Organ.Roller;
                V hip=p+rot*new V(part.seat.x*.79f,-.006f,part.seat.z*.88f);
                V foot=part.position-V.up*part.radius;
                foot.y=Max(0,foot.y);
                V ankle=part.position+V.up*.015f;
                V axis=(ankle-hip).normalized;
                V bend=V.ProjectOnPlane(f*(part.seat.z>=0?-1:1)+right*(j%2==0?-.24f:.24f),axis).normalized;
                float link=.188f-.023f*u.Build;
                float offset=Sqrt(Max(.0004f,link*link-.25f*(ankle-hip).sqrMagnitude));
                V knee=(hip+ankle)*.5f+bend*offset;
                Bone(limb.GetChild(0),hip,knee);Bone(limb.GetChild(1),knee,ankle);
                Show(limb.GetChild(0),legacy);Show(limb.GetChild(1),legacy);
                Show(limb.GetChild(2),legacy && !rolling);
                limb.GetChild(2).localPosition=foot;limb.GetChild(2).localRotation=yaw;
                if(rolling){
                    wheel.localPosition=part.position;
                    wheel.localRotation=yaw*Quaternion.Euler(0,90,0)*Quaternion.Euler(0,0,-a.roll);
                }
                var print=limb.GetChild(3);
                print.localPosition=new V(foot.x,.006f,foot.z);
                print.localScale=new V(.124f,1,.153f)*Clamp01(1-8*foot.y);print.localRotation=yaw;
            }
            slots.display.delight=nursery && greeting?Clamp01(happy/1.48f):0;
            slots.display.Pose(u,plume,p,rot,t,load,guard,push,juvenile);
            if(slots.display.young){
                slots.display.PoseFry(u,t,load,guard,push,nursery,Clamp01(nursery?runSpeed*3:u.vel.Length()*.44f),
                    nursery && Step==Chapter.Hub && hatchAge>=0 && !greeting && !showing && !Frozen ?
                        SmoothStep(0,1,Clamp01(hatchAge/.61f)):1);
                if(nursery && !greeting)slots.display.Expression(t,FirstBiteSmile);
                if(nursery)slots.display.Temper(g,t,Clamp01(runSpeed*3),Max(Clamp01(joy),slots.display.delight),tasting,HoldingFood,greeting);
                shade.localScale=new V(.32f,1,.24f);
            }
            if(nursery){Show(slots.bar,false);Show(slots.bed,false);Show(dust,false);return;}
            // Thin gold gauge below HP. Coordinates are relative to the arena root.
            const float plane=1.12f,scale=plane/2.75f;
            float dir=i==0?-1:1;
            float fraction=Clamp01(u.stamina*.01f);
            slots.bed.localPosition=new V(dir*.82f*scale,(FloorDrop+.366f)/fade,plane-CourtDepth+.008f);
            slots.bed.localScale=V.one*scale;
            slots.bar.localPosition=new V(dir*(1.35f-fraction*.53f)*scale,(FloorDrop+.366f)/fade,plane-CourtDepth);
            slots.bar.localScale=new V(Max(.001f,fraction),1,1)*scale;
        }
    }
}
