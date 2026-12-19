using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        // One guardian can be alive in each arena. A single clock drives animation, warnings and hits.
        Foe keeperHost;
        int keeperId,keeperRow,eventIndex;
        float clipTime,idleTime,keeperRest,landingX,keeperDash,impactTime;
        float lockX,lockY;
        int lockedEvent=-1,impactCount;
        float impactX;
        bool KeeperDying=>keeperRow==4;
        MotionClip KeeperClip=>timing.bosses[keeperId].clips[keeperRow];
        float KeeperX {
            get=>keeperHost==null?bossX:keeperHost.x;
            set{if(keeperHost==null)bossX=value;else keeperHost.x=value;}
        }
        float CenterX=>Boss?240:arenaX;
        bool Enraged=>keeperHost==null?Furious:keeperHost.hp*2<=keeperHost.max;
        float Tempo=>1.1f+(Enraged?.19f:0)+(Rule==SkyRule.Full?.045f:0);
        void ResetKeeper(Foe host=null)
        {
            keeperHost=host;keeperId=host==null?4:GuardianSheet(host.guardian);
            keeperRow=eventIndex=pattern=0;
            lockedEvent=-1;idleTime=clipTime=keeperDash=impactTime=0;keeperRest=.68f;
            bossDir=KeeperX>hero.x?-1:1;
        }
        void StartDeath(Foe host)
        {
            ResetKeeper(host);keeperRow=4;
            immune=3;core=0;Sound(chime,1.5f);
            // Bolts may be iterating while the final hit lands. Remove them on the next simulation step.
        }
        void FinishKeeper(float dt)
        {
            bolts.Clear();runTime+=dt;clipTime+=dt;
            if(clipTime*1000<KeeperClip.durationMs)return;
            Flash(V(KeeperX,52),Gold,2.2f);immune=.84f;
            ResetKeeper();
            if(training){lesson=8;BeginInheritance((int)Gift.Cygnus);}
            else if(Boss)BeginInheritance((int)route);
        }
        static bool IsColumn(string kind)=>kind=="bolt"||kind=="rain"||kind=="thorn"||kind=="line"||kind=="stamp";
        static bool IsRush(string kind)=>kind=="dash"||kind=="echo"||kind=="dive";
        static bool IsArrow(string kind)=>kind=="arrow"||kind=="volley";
        int Lanes(string kind)=>kind=="line"||kind=="thorn"&&Enraged?2:
            kind=="bolt"&&!Enraged?0:1;
        MotionEvent Upcoming=>keeperRow>0&&keeperRow<4&&eventIndex<KeeperClip.events.Length?KeeperClip.events[eventIndex]:null;
        string KeeperHint()
        {
            var e=Upcoming;
            if(e==null)return "지금 반격";
            if(IsRush(e.kind))return "돌진   /   점프";
            if(IsColumn(e.kind))return "붉은 선 밖으로";
            if(IsArrow(e.kind))return "화살   /   대시";
            return "파동   /   점프";
        }
        void KeeperStep(Foe host,float dt)
        {
            if(KeeperDying)return;
            if(keeperHost!=host)ResetKeeper(host);
            impactTime-=dt;
            if(keeperDash>0){
                KeeperX=Mathf.MoveTowards(KeeperX,landingX,dt*Mathf.Abs(landingX-KeeperX)/keeperDash);
                keeperDash-=dt;
                if(Mathf.Abs(hero.x-KeeperX)<31&&hero.y<42)Damage(bossDir);
                if(keeperDash<=0){KeeperX=landingX;Dust(V(KeeperX,0),Gold,1.34f);}
            }
            if(keeperRow==0){
                idleTime=(idleTime+dt)%(KeeperClip.durationMs*.001f);
                bossDir=(int)Sign(hero.x-KeeperX);
                if((keeperRest-=dt)>0)return;
                keeperRow=1+pattern;clipTime=0;eventIndex=0;lockedEvent=-1;
                Sound(chime,.74f);
            }
            // A bind slows the guardian without cancelling attacks or freezing the boss indefinitely.
            float tempo=Tempo*(host!=null&&host.bind>0?.79f:1);
            clipTime+=dt*tempo;
            var e=Upcoming;
            while(e!=null){
                float remaining=e.ms*.001f-clipTime;
                if(lockedEvent!=eventIndex||remaining>.35f*tempo){
                    lockX=hero.x;lockY=hero.y+15;lockedEvent=eventIndex;
                    if(keeperDash<=0)bossDir=IsRush(e.kind)?(KeeperX>CenterX?-1:1):(int)Sign(hero.x-KeeperX);
                }
                if(remaining>0)break;
                AttackEvent(e);
                eventIndex++;e=Upcoming;
            }
            if(clipTime*1000>=KeeperClip.durationMs){
                if(Boss)released=Mathf.Min(3,released+1);
                pattern=(pattern+1)%3;keeperRow=0;clipTime=0;keeperRest=Enraged?.15f:.29f;
            }
        }
        void BoltFrom(Vector2 from,Vector2 speed)
        {
            bolts.Add(new Bolt{pos=from,velocity=speed,ttl=1.9f});
        }
        void AttackEvent(MotionEvent e)
        {
            string kind=e.kind;
            if(IsRush(kind)){
                bossDir=KeeperX>CenterX?-1:1;
                landingX=CenterX+bossDir*(Boss?176:148);
                keeperDash=(e.arg>0?e.arg*.001f:.41f)/Tempo;
                Dust(V(KeeperX,2),Rose,1.5f);
            }else if(IsColumn(kind)){
                impactTime=.17f;impactCount=Lanes(kind);impactX=lockX;
                for(int i=-impactCount;i<=impactCount;i++){
                    float x=impactX+56*i;
                    if(Mathf.Abs(hero.x-x)<13)Damage(bossDir);
                    Dust(V(x,0),Pink,1);
                }
            }else if(IsArrow(kind)){
                Vector2 origin=V(KeeperX,43);
                Vector2 aimDir=(V(lockX,lockY)-origin).normalized;
                int n=kind=="volley"?2:Enraged?1:0;
                for(int j=-n;j<=n;j++)
                    BoltFrom(origin,(aimDir+V(-aimDir.y,aimDir.x)*(.29f*j)).normalized*(Enraged?382:335));
            }else if(kind=="wave"||kind=="root"||kind=="beetle"||kind=="pulse"){
                int dir=KeeperX<CenterX?1:-1;
                if(e.arg<0)dir=-dir;
                float speed=Enraged?383:322;
                if(kind=="pulse"){
                    for(int j=-1;j<=1;j+=2)BoltFrom(V(lockX,14),V(j*speed,0));
                }else{
                    float x=CenterX-dir*(Boss?219:182);
                    BoltFrom(V(x,14),V(dir*speed,0));
                    if((kind=="root"&&WaveCount==2)||(Enraged&&e.arg<0))BoltFrom(V(x-dir*74,14),V(dir*speed,0));
                }
            }else return;
            Sound(dashTone,.78f);
            Flash(V(KeeperX+bossDir*24,32),Rose,.91f);
        }
    }
}
