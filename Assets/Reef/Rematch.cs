using System;
using UnityEngine;
namespace Luma {
    public sealed partial class TideDuel {
        // Facts available at the end of one exhibition fight. Never expose hidden
        // timings, next action, hit outcome or the rival's random stream.
        public enum Habit { Unknown, Brace, Charge, Slip, Sweep }
        public static Habit Observed(Swimmer u){
            // Compare evasions with defensive choices, not the far more frequent
            // swings. A single sidestep cannot establish a habit.
            if(u.evades>=2 && u.evades>u.blocks && 2*u.evades>=u.ramCount)return Habit.Slip;
            if(u.blocks>=2 && u.blocks>=u.evades && u.blocks>=u.ramCount)return Habit.Brace;
            if(u.ramCount>=2 && u.ramCount>=u.sweeps)return Habit.Charge;
            if(u.sweeps>=2)return Habit.Sweep;
            return Habit.Unknown;
        }
        // Adapt only the opening and never directly award damage or free actions.
        static float HabitScore(Swimmer me,Form form,Tone tone,float distance,int frame){
            if(me.reading==Habit.Unknown || frame>=Hz*9)return 0;
            float weight=1-frame/(9f*Hz);
            return weight*(me.reading switch {
                Habit.Brace => (tone==Tone.Stone?.81f:0)+(form==Form.Fan?.33f:0),
                Habit.Slip => form==Form.Fan?.95f:form==Form.Rush?-.39f:0,
                Habit.Charge => form==Form.Fan && distance<1.25f?.74f:0,
                Habit.Sweep => form==Form.Rush?.93f:0,
                _ => 0f
            });
        }
    }

    public sealed partial class FirstLight {
        Genome oldRival;
        uint trainer;
        TideDuel.Habit readThem,readUs;
        int scoutingNote=-1;
        bool Exhibition=>!teaching && !ladder && waiting==null;
        bool KnowsRival=>oldRival!=null && trainer==friend.seed;
        void ForgetSparring(){
            oldRival=null;readThem=readUs=TideDuel.Habit.Unknown;scoutingNote=-1;
        }
        void RecallOpening(){
            scoutingNote=-1;
            if(!Exhibition || !KnowsRival || oldRival.seed!=enemy.seed)return;
            duel.units[0].reading=readThem;duel.units[1].reading=readUs;
        }
        void RememberSparring(){
            if(!Exhibition || !duel.Finished)return;
            oldRival=ReadSnapshot(enemy.Pack());trainer=friend.seed;
            readThem=TideDuel.Observed(duel.units[1]);
            readUs=TideDuel.Observed(duel.units[0]);
            if(readThem!=TideDuel.Habit.Unknown)scoutingNote=47+(int)readThem;
        }
    }
}
