using UnityEngine;

namespace Luma {
    public sealed partial class FirstLight {
        // Session-only. Reference identity keeps ordinary rematches separate.
        int questStage,questRetries,questOpponent;
        Genome questRival;
        bool questSettled,heartReady;
        TideDuel.Habit questRead;
        int learnedForms;
        // After two losses to the same character, remember the most costly
        // attack family. Subsequent losses add an unfamiliar family, if any.
        // This is discarded on victory, never written into the fish or ladder.
        void StudyLoss(){
            if(questRetries<2)return;
            var harm=new int[8];
            foreach(var hit in duel.events){
                int form=(int)TideArts.Shape(hit.skill);
                if(hit.side==1 && (learnedForms&(1<<form))==0)harm[form]+=hit.damage;
            }
            int best=0;
            for(int i=1;i<harm.Length;i++)if(harm[i]>harm[best])best=i;
            if(harm[best]>0)learnedForms|=1<<best;
        }

        // No reroll or hidden stat grant. On a rematch the player remembers
        // what actually happened, never the opponent's next move.
        void RecallTrial(){
            if(questRetries>0){
                duel.units[0].reading=questRead;
                duel.units[0].learnedForms=learnedForms;
                duel.units[0].parriesLeft=questRetries==2?2:questRetries>2?4:0;
                if(heartReady)duel.units[0].energy=1;
            }
            heartReady=false;
        }
        bool IsQuestFight=>questRival!=null && enemy==questRival && trial && !ladder &&
            (Step==Chapter.Fight || Step==Chapter.Result);
        int QuestCue {
            get {
                if(IsQuestFight){
                    if(Step==Chapter.Result && questSettled)return questOpponent+(Toast?3:6);
                    return questOpponent;
                }
                if(Step!=Chapter.Hub || challenge<1 || !OwnPet)return -1;
                return questStage==3?9:questStage;
            }
        }
        // Unclaimed scales are session-only. Do not mutate the battle genome
        // before replay or force a visual change without the player's consent.
        int prizeBag;
        int StoredPrize{
            get{
                for(int id=1;id<=9;id++)
                    if((prizeBag & (1<<id))!=0 && friend.primary!=id)return id;
                return 0;
            }
        }
        void ResetQuest(){
            prizeBag=0;ClearDelivery();
            heartReady=false;questRead=TideDuel.Habit.Unknown;learnedForms=0;
            questRival=null;questStage=questRetries=questOpponent=0;questSettled=false;
        }

        // Six feeding memories express three distinct NPC silhouettes. V3 permits
        // an adult without an egg origin, unlike a player-owned fish.
        static Genome QuestChallenger(int index,int retries){
            var rival=index switch {
                0=>new Genome{seed=0x474c51,width=186,length=107,shell=28,lift=5,pulse=7,fin=56},
                1=>new Genome{seed=0x4f4149,width=105,fin=254,lift=48,shell=13,pulse=31,tail=182},
                2=>new Genome{seed=0x434c45,width=161,fin=69,lift=16,shell=15,pulse=39,tail=224},
                _=>throw new System.ArgumentOutOfRangeException(nameof(index))
            };
            var form=index==0?FrameKind.Forge:index==1?FrameKind.Sunbird:FrameKind.Chorus;
            int memory=(int)form-1;
            for(int n=0;n<HatchRounds;n++)rival.Remember(memory/3,memory%3,2);
            // Each unsuccessful attempt tires this opponent, capped at three.
            // Never grant victory, write a bonus into the player or alter the ladder.
            int percent=100-21*Mathf.Clamp(retries,0,3);
            rival.lift=rival.lift*percent/100;
            rival.shell=rival.shell*percent/100;
            rival.pulse=rival.pulse*percent/100;
            rival.Express();
            return rival;
        }
        bool StartQuest(float t){
            if(Frozen || Step!=Chapter.Hub || challenge<1 || !OwnPet ||
               shopping || tasting || greeting || juggling || showing || roaming)return false;
            ChallengeNext(t);
            return true;
        }
        void ChallengeNext(float t){
            if(questStage==3)questStage=questRetries=0;
            questOpponent=questStage;questSettled=false;
            trial=true;teaching=ladder=false;
            enemy=questRival=QuestChallenger(questOpponent,questRetries);
            State(Chapter.Fight,t);
        }
        void ResolveQuest(){
            if(!IsQuestFight || Step!=Chapter.Result || questSettled || duel==null || !duel.Finished)return;
            questSettled=true;
            if(Toast){
                int id=Chronicle.Prize(enemy);
                if(id>=1 && id<=9 && id!=friend.primary)prizeBag|=1<<id;
                questStage++;questRetries=0;deliveryQueued=true;
                questRead=TideDuel.Habit.Unknown;learnedForms=0;
            }else{
                questRetries=Mathf.Min(3,questRetries+1);
                questRead=TideDuel.Observed(duel.units[1]);StudyLoss();
            }
        }
    }
}
