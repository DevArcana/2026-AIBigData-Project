using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        const float Cycle=29.53f, ChartCooldown=2.4f, GoldCooldown=1.2f;
        public int energy;
        public float chartWait;
        int cutQueue=-1,cutId,lastEvade=-1;
        bool aiming;
        float aimTime,flight,specialQueue,noticeTime,finisherTime;
        Vector2 chartCenter,castOrigin,specialAim;
        Gift finisher;
        string notice;
        readonly Vector2[] chainEnds=new Vector2[16];
        int chainCount;
        static readonly string[] arts={"빛의 화살","별의 기류","은하의 사슬"};
        bool Sealed=>Boss&&core<=0;
        bool Drawing=>!Sealed&&released==3&&stars<3;
        float ReachSky=>(Rule==SkyRule.Wind?164:Rule==SkyRule.Link?184:135)+(Own(Loot.Lamp)?30:0);

        // A game rule. Rotate a scoring direction with the KASI age and score
        // the projected IAU stars. This is not the Moon's apparent position.
        int MoonIndex(int g)
        {
            float phase=Current.age*(2*Mathf.PI/Cycle);
            Vector2 axis=V(Mathf.Cos(phase),Mathf.Sin(phase));
            int winner=0;float best=float.NegativeInfinity;
            for(int i=0;i<3;i++){
                float score=Vector2.Dot(chart[g,i].offset,axis);
                if(score>best){best=score;winner=i;}
            }
            return winner;
        }
        void CancelPendingInputs()
        {
            aiming=quickHop=false;hoverGuide=cutQueue=-1;
            buffer=dashQueue=attackQueue=specialQueue=aimTime=0;
        }
        void ResetSkyCombat()
        {
            CancelPendingInputs();
            ClearGuides();freeWait=linkTime=relayTime=0;previousSign=-1;coreFire=0;
            energy=cutId=chainCount=0;lastEvade=-1;
            route=RouteActive(equipped)||activeRoutes==0?equipped:ActiveAt(0);
            coreMarked=coreExtended=coreRoute=false;
            routeEffect=skyAfterglow=0;
            chartWait=noticeTime=flight=finisherTime=0;
            chartCenter=Vector2.zero;
            for(int i=0;i<3;i++)points[i]=Vector2.zero;
        }
        void Notice(string message,float duration=1.5f){notice=message;noticeTime=duration;}
        void GainStarlight()
        {
            if(energy==3)return;
            if(++energy==3){Sound(chime,1.67f);Notice("F   "+arts[(int)equipped]+"   /   별빛 3");}
        }
        void PerfectEvade()
        {
            if(lastEvade==dashId)return;
            lastEvade=dashId;cooldown=Mathf.Min(.2f,cooldown);chartWait=0;
            Flash(hero+V(0,16),Gold,.87f);GainStarlight();
            if(Own(Loot.Mirror)&&!Sealed)Fire(hero+V(0,16),1);
        }
        void RelocateChart()
        {
            finisherTime=routeEffect=skyAfterglow=0;ForgetTrail();
        }
        Vector2 AimAt(Command c)
        {
            if(c.pointerValid&&!c.keyboardAim)return c.pointer;
            int dy=(c.up?1:0)-(c.drop?1:0);
            int dx=c.move==0&&dy==0?facing:c.move;
            return hero+V(dx*110,dy==0?56:16+dy*112);
        }
        void ReadSkyInput(ref float dt,Command c)
        {
            if(c.special){
                specialQueue=.28f;
                specialAim=c.pointerValid?c.pointer-hero-V(0,17):V(c.move,(c.up?1:0)-(c.drop?1:0));
            }
            var aim=AimAt(c);
            if(c.cycleRoute!=0)CycleRoute(c.cycleRoute);
            if(Sealed){
                if(c.cast&&target<0){
                    if(!grounded && stars<released &&
                       (points[stars]-hero-V(0,16)).magnitude<=LinkRange+64)cutQueue=stars;
                    else Notice("풀린 별로 점프한 뒤 마우스 오른쪽");
                }
                return;
            }
            AimWeave(c,aim,ref dt);
        }
        bool restoringCut;
        void StartCut(int index)
        {
            if(lit[index]||index>=released||Sealed&&index!=stars)return;
            target=index;approach=hero;flight=0;cutId++;
            if(index==0)crossedGuardian=false;
            // A finishing dash can itself kill the last enemy before landing.
            restoringCut=index==2&&!Sealed&&(Boss||foes.Count>0);
            if(Mathf.Abs(points[index].x-hero.x)>1)facing=(int)Sign(points[index].x-hero.x);
            grounded=false;applied=true;aerial=true;
            slash=attackQueue=grace=vy=vx=0;
            Sound(dashTone,1.08f+stars*.16f);
        }
        void FlyToStar(float dt)
        {
            Vector2 end=points[target]-V(0,16);
            flight=Mathf.Min(1,flight+dt/Mathf.Clamp((end-approach).magnitude/1220,.054f,.156f));
            hero=Vector2.Lerp(approach,end,flight*(1.45f-.45f*flight));
            hero.y=Mathf.Max(hero.y,RoadHeight(hero.x));
            if(!Boss){
                for(int i=foes.Count-1;i>=0;i--){
                    var f=foes[i];
                    if(f.lastCut==cutId||Mathf.Abs(hero.x-f.x)>25||Mathf.Abs(hero.y-Rise(f))>29)continue;
                    f.lastCut=cutId;
                    if(f.guardian>=0)crossedGuardian=true;
                    if(Has(Gift.Andromeda))f.bind=Mathf.Max(.8f,f.bind);
                    Wound(f,stars==2?3:stars==0&&Own(Loot.Sheath)?3:2);
                }
            }
            if(flight<1)return;
            int s=target;target=-1;lit[s]=true;order[stars++]=s;
            vy=109;vx=facing*124;bonusJump=true;cooldown=0;airStock=AirStock;
            immune=Mathf.Max(immune,.13f);freeze=.009f;
            Flash(points[s],Sealed||s==2&&goldGuide==(int)route?Gold:s==0?White:RouteColor(route),1);Sound(chime,.9f+stars*.22f);
            // The seal already supplied three charges. The exposed core gets one attack route.
            if(Sealed)GainStarlight();
            else WeaveArrival(s);
            if(stars==3)CompleteRoute(s);
        }
        void CompleteRoute(int s)
        {
            burst=points[s];freeze=.039f;pulse=.65f;
            completedFigures++;RevealFigure(burst);
            if(Sealed){
                ResetKeeper();bolts.RemoveAll(b=>!b.friendly);
                core=CoreLength;bossFlash=.25f;
                Notice("별핵 노출   /   F  "+arts[(int)equipped]);
                ProveRoute(true);
            }else{
                bool gold=goldGuide==(int)route;
                bool relay=relayTime>0&&previousSign>=0;
                bool mixed=relay&&previousSign!=(int)route;
                FinishBenefits(gold,mixed,relay&&!mixed);
                previousSign=(int)route;relayTime=RelayWindow;
                int g=(int)route;
                bool collected=false;
                float reduction=0;
                if(restoringCut){
                    collected=CollectStars(g);
                    reduction=StarBenefit(g);
                    if(Ascended(g))Fire(hero+V(0,18),2);
                }
                if(Boss){
                    if(collected)Notice(names[g]+"   별 복원   "+RestoredCount(g)+"/3");
                    return;
                }
                paths++;flow=1.69f;immune=Mathf.Max(.31f,immune);
                if(!inside&&cleared==Encounters)exitOpen=true;
                chartCenter=(points[0]+points[1]+points[2])/3;
                RememberChart();
                float wait=gold?GoldCooldown:ChartCooldown;
                if(mixed&&Own(Loot.Song))wait-=1;
                chartWait=Mathf.Max(.14f,(wait-reduction)*(Own(Loot.Charm)?.7f:1));
                string effect=mixed&&gold&&Own(Loot.Eclipse)?"일식 폭발":mixed&&Own(Loot.Song)?"노래  -1초":
                    relay&&!mixed&&Own(Loot.Prism)?"프리즘 추가타":gold?"금빛 완성":"완성";
                if(collected)effect=restored[g]==7?"복원 3/3   I 가방":"별 복원  "+RestoredCount(g)+"/3";
                Notice(names[g]+"  "+effect+(energy==3?"     F  "+arts[(int)equipped]:""),collected?1.4f:.86f);
                ProveRoute(false);
            }
        }
        void StepSkyCombat(float dt)
        {
            noticeTime-=dt;finisherTime-=dt;routeEffect-=dt;skyAfterglow-=dt;freeWait-=dt;relayTime-=dt;
            if(Middle&&!aiming&&(linkTime-=dt)<=0)ForgetTrail();
            chartWait=Mathf.Max(0,chartWait-dt);
            if(specialQueue<=0)return;
            specialQueue-=dt;
            if(target>=0 || hurt>0 || rush>0)return;
            specialQueue=0;
            if(energy<3){Notice("별을 베어 별빛을 모으세요   "+energy+"/3");return;}
            if(Boss&&core<=0){Notice("별 세 개를 이어 별핵을 여세요");return;}
            Unleash();
        }
        void Unleash()
        {
            finisher=equipped;energy=0;finisherTime=.7f;chainCount=0;castOrigin=hero+V(0,17);
            attackQueue=slash=0;cooldown=0;airStock=AirStock;
            immune=Mathf.Max(immune,.59f);freeze=.066f;shake=1.15f;
            Sound(chime,.9f);Sound(cutTone,.72f);Notice(names[(int)finisher]+"   /   "+arts[(int)finisher],1.05f);
            Flash(castOrigin,Gold,1.4f);
            if(finisher==Gift.Orion){
                var dir=(Boss?V(bossX,42)-castOrigin:specialAim).normalized;
                if(dir.sqrMagnitude<.1f)dir=V(facing,0);
                facing=dir.x<0?-1:1;
                for(int i=-2;i<=2;i++){
                    var normal=V(-dir.y,dir.x);
                    bolts.Add(new Bolt{friendly=true,lance=true,pos=castOrigin+normal*(i*6),
                        velocity=dir*612+normal*(i*(Boss?12:69)),ttl=.87f});
                }
                return;
            }
            bool wings=finisher==Gift.Pegasus;
            if(wings){vy=330;grounded=false;bonusJump=extraJump=true;airDash=true;glide=2.5f;Kick(1.7f);}
            if(Boss){
                chainEnds[chainCount++]=V(bossX,42);
                core+=wings?.5f:1;Wound(null,wings?4:3);
                return;
            }
            for(int i=foes.Count-1;i>=0;i--){
                var f=foes[i];var pos=V(f.x,Rise(f)+17);
                if((pos-castOrigin).magnitude>(wings?125:178))continue;
                if(chainCount<chainEnds.Length)chainEnds[chainCount++]=pos;
                f.charge=f.wind=0;f.rest=.35f;
                if(wings){f.rise=.85f;f.bind=Mathf.Max(f.bind,.9f);}else f.bind=3;
                Wound(f,wings?3:2);
            }
        }
    }
}
