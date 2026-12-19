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
        float Gate=>RoadWidth-105;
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
            if(training){springs=System.Array.Empty<float>();flowers=System.Array.Empty<Vector2>();ledges=System.Array.Empty<Vector2>();return;}
            ResetRegions();
            if(Boss){ledges=new[]{V(112,42),V(368,42)};return;}
            if(stage==1)hero.y=RoadHeight(hero.x);
            BuildRegionTerrain();
        }
        void Pack(float x,bool ranged,float height=0)
        {
            int hp=height>0?2:ranged?3:stage==0?3:4;
            foes.Add(new Foe{x=x,home=x,altitude=height,y=height,ranged=ranged,hp=hp,max=hp,rest=x<200?.3f:.06f});
            if(inside){
                var f=foes[foes.Count-1];
                SetSkin(f,stage==0?(ranged?13:4):(ranged?26:28));
                f.altitude=f.y=height;
                f.hp=f.max+=2;
            }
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
            if(Updraft&&!grounded&&move>0)speed+=42;
            return move*speed*LaneSpeed*(slash>0?.945f:1);
        }
        void FieldInteractions(float dt)
        {
            if(training){TravelCamera(dt);FlightTick(dt);return;}
            Gather(dt);
            RegionTick(dt);
            if(page!=Phase.Action)return;
            foreach(float x in springs){
                if(!SpringLive(x)||windLock>0||Riding||rush>0||Mathf.Abs(hero.x-x)>32||hero.y>RoadHeight(x)+6||vy>0)continue;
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
