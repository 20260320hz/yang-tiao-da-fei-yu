using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
namespace Luma {
    public sealed partial class FirstLight {
        // The first three indices are reserved for the legacy hand targets.
        const int KeyBase=10;
        // Keep the art's angular layout while moving each touch surface into
        // seated reach. Do not scale the root, eye height or the text panels.
        const float DeskDepth=.36f;
        enum Desk { Play, Home, Pause, Quit, Abandon, Restart, Replay, Journal, Trade, Fitting }
        Desk menu;
        readonly Transform[] keys=new Transform[64];
        Transform notes,deskRoot;
        int note=-2;
        float pausedAt,lastKey=-10;
        bool help;
        Genome waiting;
        bool Frozen=>menu!=Desk.Play;
        void BindDesk(){
            var desk=deskRoot=F("TideDesk");
            for(int i=0;i<keys.Length;i++){
                var key=keys[i]=desk.Find("Key"+i);
                // Native gaze rays should still catch the edge of the lettering.
                // At the densest scale the touch target is roughly 75 by 27 mm.
                if(key && key.TryGetComponent<BoxCollider>(out var box))
                    box.size=V.Max(box.size,new V(.157f,.057f,.036f));
            }
            notes=desk.Find("Notes");
            BindGarden();BindRange();BindWarm();BindTrial();BindQuestGifts();BindJournal(desk);BindBooth(desk);
        }
        void SetMenu(Desk next,float t){
            if(next!=Desk.Play)ResetPoke();
            if(!Frozen && next!=Desk.Play){
                pausedAt=t;
                if(!preview)source.Pause();
            }
            if(Frozen && next==Desk.Play){
                if(!preview){start=Time.time-pausedAt;source.UnPause();}
                wasReady=false;
            }
            if((showing || juggling) && circus)Show(circus,false);
            if(juggling){Show(pocket,false);Show(streak,false);}
            if(train)Show(train,false);HideFinds();
            HideCoach();menu=next;CompanionPause();ResetHold();aimArmed=false;tap=default;
            Layout(t);
        }
        bool HasReplay=>Step==Chapter.Result && bestFrameCount>1;
        bool WideRow=>buttons==3 || HasReplay;
        void Layout(float t){
            // Keep Pause and Skip responsive. Discard only a pending pinch
            // crossing the reveal, even when it began on empty space.
            bool film=Step==Chapter.Shell && t<TutorialAt;
            if(filmInput!=film){filmInput=film;tap=default;}
            LayoutGifts(t);
            ulong mask=0;
            void Button(int id,float x,float y,float z=.565f,float scale=1){
                mask|=1UL<<id;
                // Keep the outer columns within 24 degrees. Shrink dense rows together
                // with their colliders, but leave room for the result cards.
                bool dense=!Frozen && Step==Chapter.Hub && (toolsOpen || !compactHub || roaming);
                x=Clamp(x*.81f,-.244f,.244f);
                if(greeting && !Frozen)x=Clamp(x,-.212f,.212f);
                if(dense && id==11 && x<0)x=0;
                y=Clamp(y*(dense?.68f:.76f),-.166f,.134f);
                if(menu==Desk.Journal && y<0)y=-.166f;
                if(Step==Chapter.Result && !Frozen && id!=0 && id!=1)y=id==13 && buttons!=3?-.157f:y+.018f;
                scale*=dense?.85f:.91f;
                float ratio=DeskDepth/z;
                var offset=new V(x*ratio,y*ratio,DeskDepth);
                var key=keys[id];key.localPosition=V.up*eyeY+offset;
                key.localRotation=Quaternion.LookRotation(offset);
                key.localScale=V.one*(scale*ratio);
            }
            int message=-1;
            Show(journal,menu==Desk.Journal);
            if(menu==Desk.Journal)journal.localScale=V.one*.76f;
            Show(booth,menu==Desk.Trade);
            if(menu==Desk.Fitting){
                Button(45,-.182f,-.217f);
                if(model!=null && model.gene.primary!=friend.primary)Button(59,0,-.217f);
                if(friend.RelicCount>1)Button(58,.182f,-.217f);
                Button(60,.296f,.062f,.56f,.93f);
            }else if(menu==Desk.Trade){
                Button(45,-.182f,-.187f);
                if(friend.Pact(stock))Button(51,0,-.187f);
                else if(CanBuy)Button(50,0,-.187f);
                Button(52,.182f,-.187f);
            }else
            if(menu==Desk.Journal){
                if(Step==Chapter.Hub && friend.primary!=0)Button(57,-.298f,.075f,.56f,.92f);
                Button(49,.298f,.075f,.56f,.92f);
                Button(45,CanFuse?-.182f:-.103f,-.201f);
                if(CanFuse)Button(46,0,-.201f);
                if(friend.anomaly!=0 || friend.life.fuel>0)Button(friend.anomaly==0?43:44,CanFuse?.182f:.103f,-.201f);
            }else if(menu==Desk.Home){
                Button(3,-.1f,-.035f);Button(19,.1f,-.035f);
                Button(17,-.1f,-.14f);Button(6,.1f,-.14f);
            }else if(menu==Desk.Pause){
                message=0;
                Button(3,-.099f,-.081f);Button(5,.099f,-.081f);
                if(Step!=Chapter.Shell && Step!=Chapter.Hatch && Step!=Chapter.Resume && Step!=Chapter.Confirm && Step!=Chapter.Hub)Button(4,-.099f,-.176f);
                Button(6,.099f,-.176f);
            }else if(menu==Desk.Replay){
                message=highlightTitle;
                Button(14,-.21f,-.239f);Button(15,0,-.239f);Button(16,.21f,-.239f);
            }else if(Frozen){
                message=menu==Desk.Quit?(Isolated?1:2):menu==Desk.Restart?18:3;
                Button(7,-.117f,-.13f);Button(menu==Desk.Quit?8:menu==Desk.Restart?18:9,.117f,-.13f);
            }else{
                float top=Step==Chapter.Fight?.114f:showing || shopping?.198f:.094f;
                bool inFilm=film;
                if(inFilm){
                    // Keep the two cuts clear of floating controls and their hit targets.
                    if((t<3.44f || t>4.54f) && (t<7.25f || t>7.92f)){
                        Button(1,.29f,-.143f,.56f,.87f);
                        Button(2,-.29f,-.143f,.56f,.87f);
                    }
                }else Button(1,.302f,top,.56f,.87f);
                if(!inFilm && Step!=Chapter.Shell && Step!=Chapter.Hatch && Step!=Chapter.Guide && Step!=Chapter.Resume)
                    Button(0,-.302f,top,.56f,.87f);
                if(Step==Chapter.Hub && shopping && orchard){
                    ClearBooth();
                }else if(Step==Chapter.Hub && shopping){
                    ClearBooth();Slip(!mixing?54:ingredient<0?73:74,0,.224f,.82f);
                    if(challenge==0)Button(mixing?62:61,0,-.235f,.56f,1.07f);
                }else if(Step==Chapter.Hub && tasting){
                    message=-1;
                }else if(Step==Chapter.Hub && juggling){
                    message=RallyHint;
                    Button(36,.323f,-.041f,.56f,.94f);
                }else if(Step==Chapter.Hub && showing){
                    message=TitanHint;
                    if(vast || pocketSize){
                        message=-1;ClearBooth();Slip(vast?46:47,0,vast?-.292f:.21f,.98f);
                    }
                    if(!big)Button(36,.278f,-.169f,.56f,.93f);
                    else if(CanConduct && !vast)Button(38,.294f,-.173f,.56f,.93f);
                    if(CanConduct)Button(vast?54:53,-.294f,-.173f,.56f,.93f);
                    if(!big && reveal>.92f)Button(pocketSize?54:56,-.278f,-.169f,.56f,.93f);
                }else if(Step==Chapter.Hub && greeting){
                    message=depart?-1:CloseMessage();
                    if(!depart && (!compactHub || toolsOpen) && pokePhase==0){
                        Button(29,.302f,-.13f,.56f,.89f);
                        if(approach>.91f)Button(37,-.302f,-.13f,.56f,.89f);
                    }
                }else if(Step==Chapter.Hub && QuietLesson(t)){
                    // Keep the pet in focus during the first rescue.
                    if(t-firstBite>3f)Button(63,.277f,-.088f);
                }else if(Step==Chapter.Hub){
                    message=roaming?52:GardenMessage();
                    if(dishTime>0 && !roaming && visitorLine<0 && !help){
                        message=-1;ClearBooth();Slip(dishLabel,0,.26f,.93f);
                    }
                    if(compactHub && !roaming){
                        if(toolsOpen)Button(63,0,-.243f);
                        else Button(63,.277f,-.088f);
                    }
                    if(compactHub && !toolsOpen && !roaming){
                        // Reach for the trial emblem, touch food or touch the companion.
                        if(!trialStage)Button(KnowsRival?23:10,-.302f,-.202f,.56f,.92f);
                    }else{
                        if(CanTaste)Button(48,.302f,.178f,.56f,.92f);
                        if(!roaming && OwnPet && visitorLine<0)
                            Button(41,-.302f,.178f,.56f,.92f);
                        Button(24+biome,-.302f,-.004f,.56f,.89f);
                        Button(roaming?28:27,.302f,-.004f,.56f,.89f);
                        Button(KnowsRival?23:10,-.207f,-.258f);
                        if(compactHub && !roaming)Button(11,-.146f,.094f,.56f,.92f);
                        else Button(11,0,-.258f);
                        if(visitorLine<0 || completed)Button(completed?12:help?22:21,.207f,-.258f);
                        if(challenge<HatchRounds)Button(completed?31:30,-.302f,-.094f,.56f,.88f);
                        else Button(friend.Ash?33:34,-.302f,-.094f,.56f,.88f);
                        bool recall=completed && friend.Age>0 && !friend.Ash;
                        if(recall)Button(friend.VisibleAge>0?32:33,.302f,-.094f,.56f,.88f);
                        if(completed)Button(37,-.302f,-.17f,.56f,.88f);
                        if(completed || visitorLine<0)Button(35,.302f,recall?-.17f:-.094f,.56f,.88f);
                    }
                }
                if(Step==Chapter.Result){
                    message=VictoryNote(t);
                    if(GiftStage){
                        if(OwnPet && !CanFuse)Button(47,-.296f,-.085f,.56f,.95f);
                    }else{
                        if(OwnPet && t-stolen>4.5f && t-greetedAt>3.06f)Button(55,.296f,-.085f,.56f,.95f);
                        if(OwnPet)Button(CanFuse?42:47,-.296f,-.085f,.56f,.95f);
                        if(t-stolen>4.5f && t-greetedAt>=3.06f)Button(Toast?39:40,-.278f,-.018f,.56f,.93f);
                    }
                }
                if(HasReplay){
                    if(buttons==3)Button(13,.276f,-.015f,.575f,1.12f);
                    else Button(13,0,-.157f,.618f,1.22f);
                }
            }
            for(int i=0;i<keys.Length;i++)Show(keys[i],(mask&(1UL<<i))!=0);
            TrialFrame(t);
            if(!Frozen && compactHub && !toolsOpen && Step==Chapter.Hub && !roaming &&
                !juggling && !showing && !help && visitorLine<0 && (greeting || TrialVisible))message=-1;
            // A reply and a trial hint share the space under the result.
            // Neither replaces the result card or changes the control layout.
            if(menu==Desk.Play && Step==Chapter.Result && trialLine>=0)message=-1;
            Row(notes,message,ref note);
            notes.localPosition=new V(0,eyeY+(menu==Desk.Play?.176f:menu==Desk.Replay?.31f:.064f),menu==Desk.Play?1.23f:.92f);
            notes.localScale=V.one*(menu==Desk.Play?.98f:.80f);
            if(menu==Desk.Play && Step==Chapter.Result){
                notes.localPosition=new V(0,eyeY+.286f,1.23f);
                notes.localScale=V.one*.85f;
            }
            if(menu==Desk.Play && Step==Chapter.Hub){
                // A leaping wing and a visitor may both cross the old caption plane.
                // Hold the prompt still, clear of the jump, at the same angular size.
                notes.localPosition=new V(0,eyeY+(showing && big?-.38f:CanTaste?.253f:.213f),.84f);
                notes.localScale=V.one*.67f;
            }
            if(Frozen){
                Show(beast,false);Show(world,menu==Desk.Replay);
                Show(garden,false);
            }else if(answered>=0 && t-answered>=.48f)Show(world,true);
        }
        int KeyAt(V point,float extra){
            float best=float.PositiveInfinity;int found=-1;
            for(int i=0;i<keys.Length;i++){
                var k=keys[i];if(!k.gameObject.activeSelf)continue;
                float scale=k.localScale.x;
                // Allow the fingertip to stop just before the panel, retaining
                // a physical minimum even on the smallest tools. Resolve any
                // overlap by distance, never by button index.
                if(!InPad(k,point,Max(.04f,.079f*scale),Max(.017f,.032f*scale),.047f,extra))continue;
                float d=(point-k.position).sqrMagnitude;
                if(d<best){best=d;found=KeyBase+i;}
            }
            return found;
        }
        int KeyAim(Pose head){
            float best=6.6f;int id=-1;
            for(int j=0;j<keys.Length;j++){
                if(!keys[j].gameObject.activeSelf)continue;
                float d=V.Angle(head.rotation*V.forward,keys[j].position-head.position);
                if(d<best){best=d;id=j+KeyBase;}
            }
            return id;
        }
        void Back(float t){
            if(menu==Desk.Fitting){Fitting(45,t);return;}
            if(menu==Desk.Trade){Trade(45,t);return;}
            if(menu==Desk.Journal){SetMenu(Desk.Play,t);return;}
            if(Frozen){Key(menu==Desk.Replay?14:menu==Desk.Pause || menu==Desk.Home?3:7,t);return;}
            switch(Step){
                case Chapter.Fight:SetMenu(Desk.Abandon,t);break;
                case Chapter.Hub:if(shopping){RestoreTable();break;}if(tasting){bool tray=pickedSnack>=0;CancelTaste();if(tray)RestoreTable();break;}if(juggling){EndBall();break;}if(showing){Stow();break;}if(greeting){depart=true;break;}help=false;SetMenu(Desk.Home,t);break;
                case Chapter.Confirm:State(Chapter.Resume,t);break;
                case Chapter.Match:if(ladder)State(Chapter.League,t);else GoHome(t);break;
                case Chapter.Result:GoHome(t);break;
                case Chapter.League:case Chapter.Sanctum:GoHome(t);break;
                default:SetMenu(Desk.Pause,t);break;
            }
        }
        void GoHome(float t){
            if(Step==Chapter.Fight){duel?.Dispose();SetTrack(0);}
            if(waiting!=null){friend=waiting;waiting=null;}
            if(teaching){teaching=false;State(Chapter.Guide,t);return;}
            if(Step==Chapter.Guide){NewEgg(t);return;}
            trial=ladder=false;enemy=null;State(Chapter.Hub,t);
        }
        void Key(int k,float t){
            if(k==0){Back(t);return;}
            switch(k){
                case 1:SetMenu(Desk.Pause,t);return;
                case 2:start=Time.time-TutorialAt;source.Stop();AlignStage();Seek(TutorialAt);break;
                case 3:SetMenu(Desk.Play,t);break;
                case 4:if(Step==Chapter.Fight){SetMenu(Desk.Abandon,t);break;}
                    SetMenu(Desk.Play,t);GoHome(t);break;
                case 5:if(AlignStage())SetMenu(Desk.Play,t);break;
                case 6:SetMenu(Desk.Quit,t);break;
                case 7:SetMenu(menu==Desk.Quit?Desk.Pause:Desk.Play,t);break;
                case 8:if(menu==Desk.Quit && !preview){if(Step==Chapter.Hub)SaveLab(Step);Application.Quit();}break;
                case 9:if(menu==Desk.Abandon){SetMenu(Desk.Play,t);GoHome(t);}break;
                case 10:case 23:
                    trial=true;ladder=teaching=false;enemy=KnowsRival?oldRival:Opponent(1);
                    State(Chapter.Fight,t);break;
                case 11:EnterMode(false,t);break;
                case 12:if(completed)EnterMode(true,t);break;
                case 13:OpenReplay(t);break;
                case 14:CloseReplay(t);break;
                case 15:OrbitPlayback();break;
                case 16:scrubHold=replayTime=0;break;
                case 17:SetMenu(Desk.Restart,t);break;
                case 18:if(menu==Desk.Restart){SetMenu(Desk.Play,t);NewEgg(t);}break;
                case 19:
                    SetMenu(Desk.Play,t);waiting=friend;friend=Starter();trial=true;teaching=ladder=false;
                    enemy=Opponent(1);State(Chapter.Fight,t);break;
                case 24:case 25:case 26:SetBiome((biome+1)%landscapes.Length);break;
                case 27:StartTrip();break;
                case 28:ReturnPet();break;
                case 29:if(greeting)depart=true;break;
                case 21:case 22:case 30:case 31:case 32:case 33:case 34:case 35:case 37:
                    CompanionAction(k);break;
                case 36:if(juggling)EndBall();else Stow();break;
                case 38:JumpTogether(0);break;
                case 39:case 40:Acknowledge(t);break;
                case 63:toolsOpen=!toolsOpen;help=false;Layout(t);break;
                case 48:Serve();break;
                case 61:case 62:
                    if(shopping && !Frozen && challenge==0){mixing=k==61;ingredient=-1;Signal(14,.49f);}
                    break;
                case 41:case 42:case 47:OpenBook(t);break;
                case 57:case 58:case 59:case 60:Fitting(k,t);break;
                case 45:if(menu==Desk.Fitting)Fitting(45,t);else if(menu==Desk.Journal)SetMenu(Desk.Play,t);else Trade(k,t);break;
                case 49:case 50:case 51:case 52:Trade(k,t);break;
                case 53:case 54:case 56:ChangeSize(big);break;
                case 55:Gag(t);break;
                case 46:ApplyDiscovery(true,t);break;
                case 43:case 44:ApplyDiscovery(false,t);break;
            }
        }
    }
}
