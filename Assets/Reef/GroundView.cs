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
        void BindForum(){
            forum=world.Find("Forum");
            for(int i=0;i<2;i++)runners[i]=forum.Find("Runner"+i);
        }
        static void Bone(Transform part,V root,V end){
            V v=end-root;
            part.localPosition=root;
            part.localRotation=Quaternion.FromToRotation(V.up,v.normalized);
            part.localScale=new V(1,v.magnitude,1);
        }
        void PoseRunner(int i,TideDuel.Swimmer u,float t,float fade){
            var rig=runners[i];
            Show(rig,fade>.01f);
            if(fade<=.01f)return;
            var g=u.gene;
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
            float height=u.Height+u.feet.Bob*.027f-.067f*brace-.026f*push-.035f*hurt;
            var p=floor+V.up*height;
            var rot=yaw*Quaternion.Euler(9*brace-12*hurt+6*push,0,-lean*4);
            // Collapse towards the planted feet on defeat.
            rig.localScale=new V(1,fade,1);
            var coat=rig.GetChild(0);
            coat.localPosition=p;coat.localRotation=rot;
            coat.localScale=new V(u.Width,1+g.shell*.0013f+.11f*u.Build,u.Length);
            var face=rig.GetChild(1);
            face.localPosition=p+rot*new V(0,.112f+.008f*Sin(t*4),.245f*u.Length);
            face.localRotation=yaw*Quaternion.Euler(guard*15+load*7-hurt*17,0,-lean*3);
            face.localScale=V.one*u.HeadScale;
            var eyes=rig.GetChild(2);
            eyes.localPosition=face.localPosition;eyes.localRotation=face.localRotation;
            eyes.localScale=V.Scale(face.localScale,new V(1,.67f+g.eye*.0027f,1));
            var plume=rig.GetChild(3);
            plume.localPosition=p-rot*V.forward*(.222f*u.Length);
            plume.localRotation=rot*Quaternion.Euler(g.Bend*13+11*Sin(t*4),Sin(t*4.3f)*19+lean*12,0);
            plume.localScale=new V(u.Width,.8f+g.fin*.0016f,.68f+g.tail*.0024f-.2f*u.Build);
            var shade=rig.GetChild(4);
            shade.localPosition=new V(floor.x,.004f,floor.z);shade.localRotation=yaw;
            shade.localScale=new V(.348f*u.Width,1,.586f*u.Length);
            var dust=rig.GetChild(5);
            if(footCount[i]!=u.feet.Steps){
                footCount[i]=u.feet.Steps;
                if(u.grounded && (u.vel.LengthSquared()>3.5f || hurt>.1f || push>.2f)){
                    stamped[i]=t;
                    dust.localPosition=floor-f*.1f;
                }
            }
            float age=(t-stamped[i])/.165f;
            Show(dust,age>=0 && age<1);
            if(age>=0 && age<1)dust.localScale=new V(.76f+age,.3f+Sin(age*PI)*1.3f,.76f+age);
            for(int j=0;j<4;j++){
                Transform limb=rig.GetChild(j+6);
                V hip=ToScene(GroundPaws.Anchor(u.pos,u.face,j,u.Length,u.Width))+V.up*(height-.006f);
                var foot=ToScene(u.feet.toe[j]);
                V ankle=foot+V.up*.061f;
                // Two equal length links. Front and rear knees bend opposite ways.
                V axis=(ankle-hip).normalized;
                V bend=V.ProjectOnPlane(f*(j<2?-1:1)+right*(j%2==0?-.24f:.24f),axis).normalized;
                float link=.188f-.023f*u.Build;
                float offset=Sqrt(Max(.0004f,link*link-.25f*(ankle-hip).sqrMagnitude));
                V knee=(hip+ankle)*.5f+bend*offset;
                Bone(limb.GetChild(0),hip,knee);
                Bone(limb.GetChild(1),knee,ankle);
                limb.GetChild(2).localPosition=foot;
                limb.GetChild(2).localRotation=yaw;
                var print=limb.GetChild(3);
                print.localPosition=new V(foot.x,.006f,foot.z);
                print.localScale=new V(.124f,1,.153f)*Clamp01(1-5f*foot.y);
                print.localRotation=yaw;
            }
        }
    }
}
