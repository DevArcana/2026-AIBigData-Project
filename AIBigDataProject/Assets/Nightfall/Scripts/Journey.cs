using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        // Combat uses world pixels. Only the renderer converts to the moving viewport.
        public float Width=>Boss?480:inside?VaultWidth:RoadWidth;
        public float scroll,lift;
        public int paths,defeated,blooms;
        Vector2[] flowers;
        float[] springs;
        int airStock,dashId;
        float flow,look,windLock,walkTime,gateNotice;
        public bool Riding=>!Sealed && target>=0;
        float Gate=>RoadWidth-48;
        bool AtGate=>!Boss&&!inside&&!Riding&&hero.x>=Gate-42;
        float LaneSpeed=>Rule==SkyRule.Wind?1.125f:1;
        int AirStock=>(Has(Gift.Pegasus)?2:1)+(Own(Loot.Cloud)?1:0);
        bool Visible(float x,float margin=64)=>x>=scroll-margin && x<=scroll+480+margin;
        void JourneyStart()
        {
            ResetPassage();
            scroll=lift=look=flow=windLock=walkTime=gateNotice=0;
            paths=dashId=0;airStock=AirStock;
            ResetAtlas();ResetExpedition();
            if(Boss){
                ledges=new[]{V(112,42),V(368,42)};
                return;
            }
            if(stage==0){
                springs=new[]{672f,1686f};
                flowers=new[]{V(1119,202),V(2110,190)};
                ledges=new[]{
                    V(224,43),V(320,78),V(436,42),V(565,73),V(655,107),
                    V(780,111),V(871,152),V(1008,128),V(1119,177),V(1240,131),
                    V(1330,77),V(1495,40),V(1580,86),V(1690,135),V(1802,102),
                    V(1890,149),V(1994,194),V(2110,165),V(2214,110),V(2334,54)};
            }else{
                springs=new[]{724f,1470f,2030f};
                flowers=new[]{V(1244,232),V(2450,225)};
                ledges=new[]{
                    V(173,51),V(276,97),V(386,62),V(525,47),V(628,98),V(726,130),
                    V(854,114),V(956,155),V(1063,187),V(1145,147),V(1244,207),V(1338,168),
                    V(1442,103),V(1540,62),V(1712,60),V(1834,110),V(1951,76),
                    V(2067,126),V(2178,181),V(2310,137),V(2381,163),V(2450,200),
                    V(2548,170),V(2665,117),V(2778,81),V(2894,48)};
            }
        }
        void Pack(float x,bool ranged,float height=0)
        {
            int hp=height>0?2:ranged?3:stage==0?3:4;
            foes.Add(new Foe{x=x,home=x,altitude=height,y=height,ranged=ranged,hp=hp,max=hp,rest=x<200?.3f:.06f});
        }
        void TravelCamera(float dt)
        {
            if(Boss)return;
            float goal=Riding?facing*39:Mathf.Clamp(vx*.27f,-68,68);
            look=Mathf.MoveTowards(look,goal,dt*335);
            float anchor=hero.x;
            if(InWave){anchor=arenaX;look=0;}
            float aimX=Mathf.Clamp(anchor-240+look,0,Width-480);
            scroll=Mathf.Lerp(scroll,aimX,1-Mathf.Exp(-dt*12));
            if(!InWave)scroll=Mathf.Clamp(Mathf.Clamp(scroll,hero.x-360,hero.x-100),0,Width-480);
            // Keep the whole set visible without panning when the pointer changes signs.
            if(!InWave&&Middle&&CanFinish)
                scroll=Mathf.Clamp(Mathf.Clamp(scroll,tipMax.x-466,tipMin.x-14),0,Width-480);
            float high=Mathf.Clamp(hero.y-107,0,InWave?50:145);
            lift=Mathf.Lerp(lift,high,1-Mathf.Exp(-dt*9));
            if(Middle&&CanFinish)lift=Mathf.Clamp(lift,tipMax.y-173,tipMin.y+10);
            lift=Mathf.Clamp(lift,Mathf.Max(0,hero.y-165),hero.y+8);
        }
        void TravelTimers(float dt,Command c)
        {
            crossing-=dt;wardTime-=dt;flow-=dt;windLock-=dt;gateNotice-=dt;
            walkTime=c.move==0||c.move*vx<0?0:Mathf.Min(.48f,walkTime+dt);
        }
        float TargetSpeed(int move)
        {
            if(Boss)return move*(slash>0?126:158)*LaneSpeed;
            float speed=216+Mathf.Min(.3f,walkTime)*141+(flow>0?52:0);
            return move*speed*LaneSpeed*(slash>0?.945f:1);
        }
        void FieldInteractions(float dt)
        {
            foreach(float x in springs){
                if(windLock>0||Riding||rush>0||Mathf.Abs(hero.x-x)>32||hero.y>6||vy>0)continue;
                vy=467;grounded=false;grace=0;airStock=AirStock;cooldown=0;windLock=.54f;
                Kick(1.4f);Sound(jumpTone,1.28f);
            }
            if(!inside)EncounterTick(dt);
            if(page!=Phase.Action)return;
            for(int i=0;i<flowers.Length;i++){
                var p=flowers[i];
                if(p.x<0||(p-hero-V(0,18)).sqrMagnitude>27*27)continue;
                flowers[i]=V(-999,0);blooms++;health=Mathf.Min(5,health+1);flow=2.2f;
                Sound(chime,1.28f);Flash(p,Pink,1.2f);
            }
            if(inside)VaultStep();
            else if(!exitOpen && AtGate)gateNotice=3;
            TravelCamera(dt);RevealMap();
        }
        void DashHit()
        {
            for(int i=foes.Count-1;i>=0;i--){
                var f=foes[i];
                if(f.lastDash==dashId||Mathf.Abs(f.x-hero.x)>29||Mathf.Abs(Rise(f)-hero.y)>33)continue;
                f.lastDash=dashId;
                if(f.charge>0)PerfectEvade();
                Wound(f,Own(Loot.Fang)?4:3);
                if(f.hp<=0){cooldown=0;airStock=AirStock;}
                shake=Mathf.Max(shake,.7f);
            }
        }
    }
}
