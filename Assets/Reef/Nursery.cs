using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
namespace Luma
{
    public sealed partial class FirstLight
    {
        const string Slot="resonance.lab.2";
        public const int HatchRounds=6;
        public int Cycle=>round;
        public int Trial=>challenge;
        public int Cards=>Step==Chapter.Course?3:buttons;
        public int StageRank=>rank;
        public bool Tutorial=>teaching;
        public void SeedPreview(int n){if(preview)rng=new System.Random(n);}
        int buttons,parameter,formIndex,locus,challenge,rank,rivalIndex,quest,encounter,mode;
        int learned=-1;
        static readonly int[] ShapeMetric={0,1,2,5,4,11};
        bool teaching,ladder,trial,firstDuel,completed,summit;
        Chapter craftReturn;
        [Serializable] sealed class Checkpoint {
            public Habitat habitat;
            public string genome;
            public int round,challenge,stage,quest,encounter,left,right,rank;
            public bool firstDuel,completed;
            public string enemy;
        }
        static Genome Starter(){
            var g=new Genome{seed=524,lift=34,shell=5,pulse=0,memory=1,fin=194};
            g.Express();g.Focus(2,1,2);g.Focus(2,2,0);
            return g;
        }
        void NewEgg(float t){
            if(fryVoice)fryVoice.ResetSession();
            ResetQuest();
            teachingMeal=false;HideCoach();
            ForgetSparring();
            teaching=trial=ladder=firstDuel=completed=false;
            friend=new Genome{seed=(uint)rng.Next()};
            // Simulated eggs are reproducible. A real hatch receives an independent
            // local ID. Do not filter out unusual genes to force a quadruped.
            friend.origin=preview?((ulong)friend.seed<<32)|0x52f711u:
                System.BitConverter.ToUInt64(System.Guid.NewGuid().ToByteArray(),0);
            if(friend.origin==0)friend.origin=1;
            friend.fin=108;friend.width=112;
            friend.Express();enemy=null;
            round=challenge=encounter=score=0;learned=-1;
            quest=rng.Next(2);ResetGarden(null);
            State(Chapter.Hub,t);
        }
        static string Encode(Genome g)=>g==null?"":Convert.ToBase64String(g.Pack());
        void SaveLab(Chapter screen){
            if(Isolated || waiting!=null || teaching || screen==Chapter.Shell || screen==Chapter.Hatch || screen==Chapter.Guide ||
               screen==Chapter.Fight || screen==Chapter.Result || screen==Chapter.Resume || screen==Chapter.Confirm || screen==Chapter.Change)return;
            PlayerPrefs.SetString(Slot,CheckpointJson(screen));PlayerPrefs.Save();
        }
        string CheckpointJson(Chapter screen){
            var back=screen==Chapter.Sculpt || screen==Chapter.Forge || screen==Chapter.Tune ?craftReturn:screen;
            if(back==Chapter.Match || back==Chapter.League || back==Chapter.Sanctum)back=Chapter.Hub;
            var save=new Checkpoint{habitat=habitat,genome=Encode(friend),enemy=Encode(enemy),round=round,stage=(int)back,
                quest=quest,encounter=encounter,left=samples[0],right=samples[1],challenge=challenge,
                firstDuel=firstDuel,rank=rank,completed=completed};
            return JsonUtility.ToJson(save);
        }
        void RestoreLab(float t)=>ResumeCheckpoint(PlayerPrefs.GetString(Slot),t);
        void ResumeCheckpoint(string snapshot,float t){
            try{
                var saved=JsonUtility.FromJson<Checkpoint>(snapshot);
                var data=ReadSnapshot(Convert.FromBase64String(saved.genome));
                if(data==null || saved.round<0 || saved.round>9 || saved.challenge<0 ||
                   saved.challenge>HatchRounds || saved.left<0 || saved.left>6 || saved.right<0 || saved.right>5 ||
                   saved.encounter<0 || saved.encounter>=Events.Length)throw new FormatException();
                friend=data;round=saved.round;challenge=saved.challenge;
                enemy=string.IsNullOrEmpty(saved.enemy)?null:ReadSnapshot(Convert.FromBase64String(saved.enemy));
                quest=saved.quest;encounter=saved.encounter;firstDuel=saved.firstDuel;completed=saved.completed;
                // Migrate the former lanes, quiz and crafting screens into one living room.
                if(challenge>=HatchRounds)completed=true;
                ResetQuest();ResetGarden(saved.habitat);
                State(Chapter.Hub,t);
            }catch(Exception e){Debug.LogWarning("Invalid checkpoint: "+e.Message);NewEgg(t);}
        }
        bool restored;
        static readonly int[] Events={84,90,93,96,87,102,99};
        int Menu(int header,int left,int right,int middle=-1){
            labels[0]=left;labels[1]=right;labels[2]=middle;
            buttons=middle<0?2:3;
            return header;
        }
        int LabScreen(Chapter next,float t){
            buttons=0;
            switch(next){
            case Chapter.Guide:return Menu(34,32,33);
            case Chapter.Resume:return Menu(111,118,119);
            case Chapter.Confirm:return Menu(165,175,119);
            case Chapter.Sanctum:return Menu(111,round<9 && friend.Mass<300?113:114,117,54);
            case Chapter.Hub:return -1;
            case Chapter.Sculpt:return Menu(43+parameter,41,42,39);
            case Chapter.Forge:return Menu(68+locus,152,153,40);
            case Chapter.Tune:return Menu(68+locus,140+locus*4+((friend.Variant(formIndex)>>(2*locus))&3),71,40);
            case Chapter.Feed:
                if(!restored){
                    samples[0]=enemy!=null && round>=3?6:rng.Next(3);
                    samples[1]=round==0?(samples[0]+1+rng.Next(2))%3:rng.Next(3,6);
                }
                restored=false;
                return Menu(79+Min(3,round),72+samples[0],72+samples[1]);
            case Chapter.Event:
                int e=Events[encounter];return Menu(e,e+1,e+2);
            case Chapter.Course:
                BeginCourse(t);return Menu(168+encounter,160,161,162);
            case Chapter.Debrief:
                return Menu(112,156,challenge==HatchRounds?109:157,105);
            case Chapter.League:return Menu(55,50,51);
            case Chapter.Match:
                enemy=Opponent(rivalIndex);
                return Menu(rivalIndex==8?5:rivalIndex==9?26:56+rivalIndex,52,53,54);
            case Chapter.Result:
                if(teaching)return Menu(67,35,127);
                if(trial)return Menu(duel.Draw?31:duel.Victory?17:18,114,IsQuestFight && Toast?159:127);
                return Menu(duel.Draw?31:duel.Victory?(ladder?(summit?154:115):17):18,114,ladder && duel.Victory?167:127,54);
            }
            return -1;
        }
        void FinishRound(float t){
            if(completed){State(Chapter.League,t);return;}
            int branch=quest%2;
            encounter=challenge==0?0:challenge==1?1+branch:challenge==2?3:
                challenge==3?((friend.gifts&32)!=0?4:5):challenge==4?2-branch:6;
            State(Chapter.Event,t);
        }
        void Consequence(bool second,float t){
            var g=friend;
            byte Plus(byte n,int k)=>(byte)Clamp(n+k,0,255);
            switch(encounter){
                case 0:if(!second)g.gifts|=32;else g.memory|=16;break;
                case 1:if(second){g.width=Plus(g.width,-44);g.lift=Min(100,g.lift+8);}
                    else{g.width=Plus(g.width,40);g.shell=Min(100,g.shell+12);}break;
                case 2:if(second)g.fin=Plus(g.fin,67);else g.length=Plus(g.length,64);break;
                case 3:
                    int key=g.Dominant-1;
                    if(!second)for(int j=0;j<3;j++)if(g.Trait(j)<g.Trait(key))key=j;
                    if(key==0)g.lift=Min(100,g.lift+12);else if(key==1)g.shell=Min(100,g.shell+12);else g.pulse=Min(100,g.pulse+12);
                    break;
                case 4:g.gifts=(g.gifts&~32)|(second?2:1);break;
                case 5:if(second)g.lift=Min(100,g.lift+14);else g.gifts|=4;break;
                case 6:g.gifts|=second?8:16;break;
            }
            g.Express();Play(2);State(Chapter.Course,t);
        }
        void Sculpt(int amount,bool click){
            byte Alter(byte v)=>(byte)Clamp(v+amount,0,255);
            switch(parameter){
                case 0:friend.length=Alter(friend.length);break;
                case 1:friend.width=Alter(friend.width);break;
                case 2:friend.fin=Alter(friend.fin);break;
                case 3:friend.eye=Alter(friend.eye);break;
                case 4:friend.tail=Alter(friend.tail);break;
                case 5:friend.arch=Alter(friend.arch);break;
            }
            Stats(friend);
            if(click){SaveLab(Step);Play(2);}
        }
        Genome Opponent(int n){
            if(n==0)return Starter();
            if(n==8 && best!=null)return best;
            if(n==9 && imported!=null)return imported;
            return MakeChallenger(n,ladder?rank:2,ladder,friend);
        }
        // A pet's local exhibition roster is distinct from ranked fixtures.
        // Step through a prime-sized ring to avoid duplicate silhouettes and
        // skip our current form. Looking at a card never rolls player RNG.
        static int GuestBody(uint key,int n,int avoid){
            int slot=(int)(key%11);
            int step=1+(int)(LifePlan.Fold(key^0x7429f3bu)%10);
            while(true){
                if(slot!=avoid && --n==0)return slot;
                slot=(slot+step)%11;
            }
        }
        static Genome MakeChallenger(int n,int tier,bool ranked,Genome partner){
            if(n<1 || n>7)throw new System.ArgumentOutOfRangeException(nameof(n));
            bool local=!ranked && partner!=null && partner.origin!=0;
            int fixedSeed=351+997*n+tier*29;
            var us=local?new LifePlan(partner):default;
            var r=new System.Random(local?(int)(LifePlan.Fold(us.identity^(uint)fixedSeed)&0x7fffffffu):fixedSeed);
            var g=new Genome{seed=(uint)r.Next()};
            int recipe=new[]{0,0,1,0,2,3,4,5}[n];
            int doses=ranked?2+tier/3:n==1?(local?3:1):n>=6?4:3;
            for(int j=0;j<doses;j++)g.Inherit(j==0||j%2==1?recipe:r.Next(6),null,r);
            if(local && n==1){
                // An adult with one old training dose used to fight a fully trained
                // youngster. Roll a moderate sparring budget, independent of player
                // stats or result. The starter and the ladder keep their old draws.
                int budget=r.Next(79,93);
                float ratio=budget/(float)g.Mass;
                g.lift=RoundToInt(g.lift*ratio);g.shell=RoundToInt(g.shell*ratio);
                g.pulse=Max(0,budget-g.lift-g.shell);
                g.Express();
            }
            g.length=(byte)(n==3?237:r.Next(45,198));g.width=(byte)(n==2?237:r.Next(42,196));
            g.arch=(byte)r.Next(45,210);g.fin=(byte)r.Next(59,219);
            if(tier>=6)g.gifts=1<<(tier%5);
            // Opponents follow the same rules and serialization as the player's pet.
            int home=(n*5+tier*2)%9;
            g.origin=((ulong)g.seed<<32)|(uint)(n+1);
            for(int j=0;j<6;j++){
                int source=j==1 || j==4?r.Next(9):home;
                g.Remember(source/3,source%3,r.Next(4));
            }
            if(local){
                int wanted=GuestBody(us.identity,n,(int)us.frame);
                if(wanted==0)g.keepsake=1;
                else if(wanted==10)g.keepsake=7;
                else{
                    // Keep every candidate legal and reversible. A first assignment
                    // may inherit a secondary body, so vary only the NPC identity.
                    int path=wanted-1;
                    for(int j=0;j<6;j++)if(j!=1 && j!=4)
                        g.seasons[j]=(byte)((g.seasons[j]&0xf0)+path+1);
                    for(int tries=0;tries<32 && (int)new LifePlan(g).frame!=wanted;tries++)
                        g.origin=((ulong)(uint)r.Next()<<32)|((uint)n+1);
                }
            }
            return g;
        }
        void OpenSculpt(float t){parameter=0;craftReturn=Step;State(Chapter.Sculpt,t);}
        void EnterMode(bool ranked,float t){
            ladder=ranked;trial=false;mode=0;rivalIndex=ranked?1+(rank%7):firstDuel || (friend!=null && friend.origin!=0)?1:0;
            State(Chapter.Match,t);
        }
        void NextOpponent(float t){
            if(ladder){mode=(mode+1)%3;rivalIndex=1+(rank+mode*2)%7;}
            else do{rivalIndex=(rivalIndex+1)%10;}while(rivalIndex==8&&best==null||rivalIndex==9&&imported==null);
            State(Chapter.Match,t);
        }
        void LabChoice(int side,float t){
            bool left=side==0,center=side==2;
            switch(Step){
                case Chapter.Resume:if(left)RestoreLab(t);else State(Chapter.Confirm,t);break;
                case Chapter.Confirm:if(left)RestoreLab(t);else NewEgg(t);break;
                case Chapter.Guide:
                    if(left){teaching=true;enemy=Opponent(1);State(Chapter.Fight,t);}
                    else NewEgg(t);
                    break;
                case Chapter.Hub:break;
                case Chapter.Sculpt:
                    if(center){if(++parameter>5)State(craftReturn,t);else State(Chapter.Sculpt,t);}
                    else Sculpt(left?-24:24,true);
                    break;
                case Chapter.Forge:
                    if(center)State(craftReturn,t);
                    else if(left){formIndex=(formIndex+1)%(TideArts.Level(friend)+1);State(Chapter.Forge,t);}
                    else{locus=0;State(Chapter.Tune,t);}
                    break;
                case Chapter.Tune:
                    if(center){locus=0;State(Chapter.Forge,t);}
                    else if(left){
                        int option=(friend.Variant(formIndex)>>(locus*2))&3;
                        friend.Focus(formIndex,locus,(option+1)%4);
                        State(Chapter.Tune,t);
                    }else{
                        locus=(locus+1)%3;
                        State(locus==0?Chapter.Forge:Chapter.Tune,t);
                    }
                    break;
                case Chapter.Event:Consequence(!left,t);break;
                case Chapter.Course:Steer(side,t);break;
                case Chapter.Debrief:
                    if(left)OpenSculpt(t);
                    else if(center){enemy=Opponent(1+challenge%7);ladder=false;trial=true;State(Chapter.Fight,t);}
                    else{
                        if(challenge==HatchRounds){completed=true;firstDuel=true;Play(6);}
                        State(Chapter.Hub,t);
                    }
                    break;
                case Chapter.League:
                    if(center)State(Chapter.Sanctum,t);
                    else EnterMode(!left,t);
                    break;
                case Chapter.Sanctum:
                    if(center)State(Chapter.Hub,t);
                    else if(left && round<9 && friend.Mass<300)State(Chapter.Feed,t);
                    else if(!left)State(Chapter.Confirm,t);
                    else State(Chapter.Hub,t);
                    break;
                case Chapter.Match:
                    if(left)State(Chapter.Fight,t);else if(center)State(Chapter.League,t);else NextOpponent(t);
                    break;
                case Chapter.Result:
                    if(IsQuestFight && !left && !center){ChallengeNext(t);break;}
                    if(!left && !center){if(ladder && duel.Victory)EnterMode(true,t);else State(Chapter.Fight,t);}
                    else if(teaching)NewEgg(t);
                    else if(trial)GoHome(t);
                    else if(center)EnterMode(ladder,t);else GoHome(t);
                    break;
            }
        }
    }
}
