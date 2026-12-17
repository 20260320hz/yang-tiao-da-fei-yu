using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Actor=Luma.TideDuel.Swimmer;

namespace Luma {
    public sealed partial class FirstLight {
        // The same sockets and physical positions drive all three actors, including replays.
        sealed partial class LifeRig {
            readonly Transform root;
            readonly Transform[] bodies=new Transform[11],marks=new Transform[5],heads=new Transform[3],
                feet=new Transform[8],fins=new Transform[4],arms=new Transform[6],links=new Transform[6];
            readonly Transform brush;
            readonly Dictionary<Renderer,Material> materials=new Dictionary<Renderer,Material>();
            readonly Sockets bones;
            Actor fitted;
            static readonly int colorId=Shader.PropertyToID("_BaseColor");
            public LifeRig(Transform rig,Sockets sockets){
                root=rig.Find("Lineage");bones=sockets;
                if(!root)return;
                void Grab(Transform[] slots,string name){
                    for(int i=0;i<slots.Length;i++)slots[i]=root.Find(name+i);
                }
                Grab(bodies,"Body");Grab(marks,"Mark");Grab(heads,"Head");Grab(feet,"Foot");
                Grab(fins,"Fin");Grab(arms,"Arm");Grab(links,"Link");
                brush=root.Find("Brush");BindGrafts();
                if(root.Find("Fry"))fry=new FryView(root.Find("Fry"));
            }
            public void Dispose(){
                foreach(var mat in materials.Values){
                    if(!mat)continue;
                    if(Application.isPlaying)Object.Destroy(mat);else Object.DestroyImmediate(mat);
                }
                materials.Clear();
            }
            void Tint(Transform node,Color color){
                var r=node.GetComponent<MeshRenderer>();
                if(!materials.TryGetValue(r,out var mat)){
                    // PICO Spatial mirrors native material instances. Do not use MaterialPropertyBlock.
                    if(Application.isPlaying)mat=r.material;
                    else{
                        mat=new Material(r.sharedMaterial){hideFlags=HideFlags.HideAndDontSave};
                        r.sharedMaterial=mat;
                    }
                    materials.Add(r,mat);
                }
                mat.SetColor(colorId,color);
            }
            void Fit(Actor u,bool fish){
                fitted=u;
                var k=u.plan;
                var a=u.anatomy;
                young=fish;
                Show(root,k.expressed);
                if(fry!=null){
                    Show(fry.rig,young);
                    if(young){
                        foreach(Transform part in root)Show(part,part==fry.rig);
                        DressFish(k);
                        return;
                    }
                }
                if(!k.expressed)return;
                DressGrafts(k);
                for(int i=0;i<bodies.Length;i++)Show(bodies[i],(int)k.frame==i);
                var torso=bodies[(int)k.frame];
                Tint(torso.GetChild(0),k.body);Tint(torso.GetChild(1),k.trim);
                for(int i=0;i<marks.Length;i++)Show(marks[i],k.HasFace && i==k.pattern);
                Tint(marks[k.pattern],k.light);
                for(int i=0;i<heads.Length;i++){
                    var head=heads[i];
                    Show(head,k.HasFace && i<a.heads);
                    if(i>=a.heads)continue;
                    int face=(int)k.mask;
                    int crest=(int)k.crest;
                    for(int j=0;j<6;j++){
                        Show(head.GetChild(j),j==face);
                        Show(head.GetChild(13+j),j==k.Eyes(i));
                    }
                    for(int j=0;j<7;j++)Show(head.GetChild(6+j),j==crest && k.frame!=FrameKind.Bud && k.frame!=FrameKind.Ember);
                    Tint(head.GetChild(face).GetChild(0),i==1 && a.heads==3?k.light:k.body);
                    Tint(head.GetChild(6+crest),k.trim);
                }
                for(int i=0;i<feet.Length;i++){
                    var leg=feet[i];
                    bool banana=k.frame==FrameKind.Crescent;
                    bool wisp=k.frame==FrameKind.Bell;
                    Show(leg,i<a.legs && (!banana || i<2));
                    if(i>=a.legs)continue;
                    Show(leg.GetChild(0),!wisp);Show(leg.GetChild(1),!wisp);
                    Show(leg.GetChild(6),wisp);Show(leg.GetChild(7),banana);
                    if(wisp)Tint(leg.GetChild(6),i%2==0?k.light:k.trim);
                    Tint(leg.GetChild(0),k.body);
                    Tint(leg.GetChild(1),k.light);
                    for(int j=0;j<4;j++)Show(leg.GetChild(j+2),!wisp && !banana && j==(int)k.limb && a.parts[i].kind!=Organ.Roller);
                    Tint(leg.GetChild((int)k.limb+2),k.trim);
                }
                for(int i=0;i<arms.Length;i++){
                    var arm=arms[i];
                    Show(arm,i<k.arms);
                    if(i>=k.arms)continue;
                    Tint(arm.GetChild(0),k.body);Tint(arm.GetChild(1),k.trim);
                }
                for(int j=0;j<fins.Length;j++){
                    var wing=fins[j];Show(wing,j<a.wings);
                    if(j>=a.wings)continue;
                    Tint(wing.GetChild(0),k.trim);Tint(wing.GetChild(1),k.light);
                }
                for(int j=0;j<links.Length;j++){
                    bool live=(j<3?j<a.heads:j-3<a.tails) && (j>=3 || k.HasFace);
                    Show(links[j],live);
                    if(live)Tint(links[j],k.body);
                }
                Show(brush,a.tails>0);if(a.tails>0)Tint(brush,k.trim);
            }
            public void Portrait(Transform bust,Actor u,Quaternion local,V centre){
                Show(bust,u.plan.expressed);
                if(!u.plan.expressed)return;
                if(portraitActor!=u){
                    portraitActor=u;
                    var source=new List<Transform>();var target=new List<Transform>();
                    void Match(Transform piece,Transform copy,bool anchor){
                        // A portrait can first appear with open eyes. Include dormant
                        // expression layers in the binding so later reactions also play.
                        bool face=young && (piece.name=="BlinkLids" || piece.name=="SmileLids" ||
                            piece.name=="BrowL" || piece.name=="BrowR");
                        bool active=face || piece.gameObject.activeSelf || piece.name.StartsWith("Motion");
                        Show(copy,active);
                        if(!active)return;
                        if(young || anchor || piece.name.StartsWith("Eyes") || piece.name=="Accent" || piece.name.StartsWith("Motion")){
                            source.Add(piece);target.Add(copy);
                        }
                        var renderer=piece.GetComponent<MeshRenderer>();
                        if(renderer && materials.TryGetValue(renderer,out var mat))Tint(copy,mat.GetColor(colorId));
                        copy.localScale=piece.localScale;
                        for(int j=0;j<piece.childCount;j++)Match(piece.GetChild(j),copy.GetChild(j),false);
                    }
                    foreach(Transform item in bust)Match(root.Find(item.name),item,true);
                    subject=source.ToArray();inset=target.ToArray();
                }
                for(int k=0;k<subject.Length;k++){
                    Transform from=subject[k],to=inset[k];
                    Show(to,from.gameObject.activeSelf);
                    if(to.parent==bust){
                        to.localPosition=local*(from.localPosition-centre);
                        to.localRotation=local*from.localRotation;
                    }else to.SetLocalPositionAndRotation(from.localPosition,from.localRotation);
                    to.localScale=from.localScale;
                }
            }
            Actor portraitActor;
            Transform[] subject,inset;
            public void Face(Actor u){
                if(young || !u.plan.expressed || !root || !u.plan.HasFace)return;
                var k=u.plan;
                for(int j=0;j<u.anatomy.heads;j++){
                    Transform from=bones.faces[j],head=heads[j];
                    head.localPosition=from.localPosition;head.localRotation=from.localRotation;
                    head.localScale=V.Scale(from.localScale,new V(k.roundness,1,1));
                    var eye=head.GetChild(13+k.Eyes(j));
                    float lid=bones.eyes[j].localScale.y/Max(.001f,from.localScale.y);
                    float width=.85f+.3f*k.Gene(90+j);
                    eye.localScale=new V(width,lid,1);
                    var crest=head.GetChild(6+(int)k.crest);
                    crest.localScale=new V(k.spread,k.reach,k.reach);
                }
                var primary=heads[u.anatomy.heads==3?1:0];
                var mark=marks[k.pattern];
                mark.localPosition=primary.localPosition;mark.localScale=primary.localScale;
                mark.localRotation=primary.localRotation;
            }
            public void Pose(Actor u,Transform plume,V centre,Quaternion rot,float t,float charge,float guard,float recoil,bool fish){
                if(!root)return;
                if(fitted!=u || young!=fish)Fit(u,fish);
                if(!u.plan.expressed || young)return;
                // Roll away on the actual sidestep. Only move the upper body;
                // contact points and planted feet stay on their simulated bones.
                guard=Max(guard,clash.brace);
                float duck=SmoothStep(0,1,u.dodge/.123f)*(1-guard)*(1-Clamp01(u.stagger*8));
                float bank=duck*Clamp((u.face.X*u.slip.Z-u.face.Z*u.slip.X)*2,-1,1);
                float deflect=clash.parried*(1-guard)*(1-duck);
                float brace=clash.compression;
                if(duck+deflect+brace>0){
                    centre.y-=.024f*brace+.018f*duck;
                    rot*=Quaternion.Euler(7*duck-9*deflect-5*brace,6*bank,12*bank);
                }
                LifePlan k=u.plan;
                var a=u.anatomy;
                var body=bodies[(int)k.frame];
                float live=Sin(t*3.62f*k.spring);
                body.localPosition=centre;
                body.localScale=new V(u.Width*k.bodyScale, k.roundness*(1+.024f*live),u.Length*k.aspect);
                body.localRotation=rot;
                if(k.frame==FrameKind.Bud || k.frame==FrameKind.Ember){
                    float roll=k.frame==FrameKind.Bud?Sin(t*6)*4:0;
                    body.localRotation=rot*Quaternion.Euler(0,0,roll);
                    body.localPosition=centre-V.up*.018f;
                    body.localScale=V.one*(k.frame==FrameKind.Bud?.97f:1);
                }
                var trim=body.GetChild(1);
                float sway=k.frame==FrameKind.Bloom || k.frame==FrameKind.Bell?6:2;
                trim.localRotation=k.frame==FrameKind.Ember?Quaternion.Euler(0,51*t,0):Quaternion.Euler(0,sway*.47f*live,sway*live);
                trim.localScale=V.one*(1+.022f*live+.048f*charge);
                if(k.frame==FrameKind.Crescent || k.frame==FrameKind.Forge || k.frame==FrameKind.Bell){
                    trim.localScale=V.one;trim.localRotation=Quaternion.identity;
                }
                Wonder(body,k,t,charge,guard,recoil);
                MoveGrafts(u,body,t,charge,guard,recoil);
                Face(u);
                if(k.frame==FrameKind.Bud && Abs(u.shellTumble)>.001f){
                    var tumble=rot*Quaternion.Euler(u.shellTumble,0,0)*Quaternion.Inverse(rot);
                    body.localRotation=tumble*body.localRotation;
                    var face=heads[0];
                    face.localPosition=body.localPosition+tumble*(face.localPosition-body.localPosition);
                    face.localRotation=tumble*face.localRotation;
                }
                for(int i=0;i<a.legs;i++){
                    var source=bones.legs[i];
                    var leg=feet[i];
                    if(k.frame==FrameKind.Bell){
                        var wisp=leg.GetChild(6);
                        var point=source.GetChild(2).localPosition;
                        var arc=centre+rot*new V(a.parts[i].seat.x,.064f,a.parts[i].seat.z*.82f);
                        Bone(wisp,arc,point+V.up*.009f);
                        wisp.localRotation*=Quaternion.Euler(0,i*87+66*Sin(t*3.6f+i),0);
                        continue;
                    }
                    for(int j=0;j<2;j++){
                        var src=source.GetChild(j);var dst=leg.GetChild(j);
                        dst.localPosition=src.localPosition;
                        dst.localRotation=src.localRotation;
                        float radius=(k.frame==FrameKind.Crescent?.54f:k.limb==LimbKind.Root?.62f:k.limb==LimbKind.Servo?1.18f:.90f)*k.roundness;
                        dst.localScale=new V(radius,src.localScale.y,radius);
                    }
                    var toe=leg.GetChild(k.frame==FrameKind.Crescent?7:(int)k.limb+2);
                    var paw=source.GetChild(2);
                    toe.localPosition=paw.localPosition;
                    toe.localRotation=paw.localRotation;
                    toe.localScale=new V(k.roundness,1,k.reach);
                }
                for(int n=0;n<k.arms;n++){
                    var arm=arms[n];
                    float s=n%2==0?-1:1;
                    int rank=n/2;
                    float wave=Sin(t*(4.13f+rank*.33f)*k.spring+n*.71f);
                    float reach=k.reach*(.95f+.16f*charge);
                    arm.localPosition=centre+rot*new V(.168f*s,.128f-.109f*rank,.021f-.051f*rank);
                    arm.localScale=V.one*reach*(k.frame==FrameKind.Chorus?1.23f:1);
                    // Fold in for a block. Swing the leading pair on a real acceleration.
                    float fold=deflect/(1+.6f*rank);
                    float tuck=23*guard+17*brace-26*fold,thrust=36*recoil-20*fold+11*bank*s;
                    Quaternion swivel=Quaternion.Euler(12+thrust+wave*9,-s*tuck,-s*(45+rank*34+wave*11+7*charge-18*guard+21*fold));
                    arm.localRotation=rot*swivel;
                    var fore=arm.GetChild(1);
                    fore.localPosition=new V(.028f*s,.233f,0);
                    fore.localRotation=Quaternion.Inverse(swivel)*Quaternion.Euler(18-21*guard+wave*10+rank*7-26*fold,
                        s*(11+wave*14-39*guard-15*brace+22*fold),-s*(12+rank*9)+18*bank);
                }
                for(int j=0;j<a.wings;j++){
                    var target=fins[j];var source=bones.wings[j];
                    target.localPosition=source.localPosition;target.localRotation=source.localRotation;
                    target.localScale=source.localScale*(k.frame==FrameKind.Ray?.71f:k.frame==FrameKind.Sunbird?1.19f:.85f)*k.spread;
                }
                for(int i=0;i<links.Length;i++){
                    if(!links[i].gameObject.activeSelf)continue;
                    var src=bones.links[i];var dst=links[i];
                    dst.localPosition=src.localPosition;dst.localRotation=src.localRotation;
                    dst.localScale=V.Scale(src.localScale,new V(.87f,1,.87f));
                }
                if(a.tails>0){
                    brush.localPosition=plume.localPosition;brush.localRotation=plume.localRotation;
                    brush.localScale=plume.localScale*k.spread;
                }
            }
        }
        void ReleaseLife(){
            cubSockets?.display?.Dispose();
            foreach(var s in sockets)s?.display?.Dispose();
        }
    }
}
