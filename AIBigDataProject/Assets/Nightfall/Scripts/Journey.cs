using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        // Combat uses world pixels. Only the renderer converts to the moving viewport.
        public float Width=>Boss?480:inside?976:stage==0?2640:3120;
        public float scroll,lift;
        public int paths,defeated,blooms;
        public Vector2[] pathsAt;
        readonly bool[] traced=new bool[5];
        Vector2[] flowers;
        float[] springs,thorns;
        int flying=-1,waypoint,launchDir,airStock,dashId;
        float leg,zoomSpeed,flow,look,launch,windLock,walkTime,gateNotice;
        Vector2 origin;
        public bool Riding=>flying>=0;
        public bool Completed(int index)=>traced[index];
        public Vector2 Node(int index,int step)=>pathsAt[index]+chart[(int)equipped,step].offset;
        float Gate=>Width-48;
        float LaneSpeed=>Rule==SkyRule.Wind?1.125f:1;
        int AirStock=>Has(Gift.Pegasus)?2:1;
        bool Visible(float x,float margin=64)=>x>=scroll-margin && x<=scroll+480+margin;
        void JourneyStart()
        {
            ResetPassage();
            scroll=lift=look=leg=flow=launch=windLock=walkTime=gateNotice=0;
            paths=dashId=0;flying=-1;airStock=AirStock;
            System.Array.Clear(traced,0,traced.Length);
            if(Boss){
                ledges=new[]{V(112,42),V(368,42)};
                return;
            }
            float shift=secondLayout?32:-24;
            if(stage==0){
                pathsAt=new[]{V(404,82),V(922,179),V(1425,87),V(1920,187),V(2440,77)};
                springs=new[]{672f,1686f};thorns=new[]{583f,1220f,1592f,2195f};
                flowers=new[]{V(1119,202),V(2110,190)};
                ledges=new[]{
                    V(224,43),V(320,78),V(436,42),V(565,73),V(655,107),
                    V(780,111),V(871,152),V(1008,128),V(1119,177),V(1240,131),
                    V(1330,77),V(1495,40),V(1580,86),V(1690,135),V(1802,102),
                    V(1890,149),V(1994,194),V(2110,165),V(2214,110),V(2334,54)};
                Pack(176,false);Pack(356+shift,false);Pack(494,true);Pack(612,false);
                Pack(797,false);Pack(897+shift,true,113);Pack(1070,false);Pack(1160,true);
                Pack(1372+shift,false);Pack(1510,true,69);Pack(1630,false);
                Pack(1816,false);Pack(1980,true,142);Pack(2040+shift,true);
                Pack(2220,false);Pack(2360,false);Pack(2490,false);
            }else{
                pathsAt=new[]{V(428,86),V(1110,200),V(1642,92),V(2260,198),V(2928,80)};
                springs=new[]{724f,1470f,2030f};thorns=new[]{286f,638f,963f,1380f,1850f,2360f,2580f,2814f};
                flowers=new[]{V(1244,232),V(2450,225)};
                ledges=new[]{
                    V(173,51),V(276,97),V(386,62),V(525,47),V(628,98),V(726,130),
                    V(854,114),V(956,155),V(1063,187),V(1145,147),V(1244,207),V(1338,168),
                    V(1442,103),V(1540,62),V(1712,60),V(1834,110),V(1951,76),
                    V(2067,126),V(2178,181),V(2310,137),V(2381,163),V(2450,200),
                    V(2548,170),V(2665,117),V(2778,81),V(2894,48)};
                Pack(174,false);Pack(289+shift,true);Pack(445,false);Pack(533,true,70);Pack(624,false);
                Pack(802+shift,false);Pack(935,true,136);Pack(1093,true);Pack(1192,false);
                Pack(1318,true,167);Pack(1406,false);Pack(1568,false);Pack(1706+shift,true);
                Pack(1888,false);Pack(1988,true,85);Pack(2128,false);Pack(2255,true,157);
                Pack(2352,true);Pack(2513,false);Pack(2630+shift,true,108);Pack(2722,false);
                Pack(2870,false);Pack(2984,true);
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
            float goal=Riding?launchDir*53:Mathf.Clamp(vx*.27f,-68,68);
            look=Mathf.MoveTowards(look,goal,dt*335);
            float anchor=Riding?pathsAt[flying].x:hero.x;
            float aimX=Mathf.Clamp(anchor-240+look,0,Width-480);
            scroll=Mathf.Lerp(scroll,aimX,1-Mathf.Exp(-dt*12));
            scroll=Mathf.Clamp(Mathf.Clamp(scroll,hero.x-360,hero.x-100),0,Width-480);
            float high=Mathf.Clamp(hero.y-107,0,145);
            lift=Mathf.Lerp(lift,high,1-Mathf.Exp(-dt*9));
            lift=Mathf.Clamp(lift,Mathf.Max(0,hero.y-165),hero.y+8);
        }
        void TravelTimers(float dt,Command c)
        {
            crossing-=dt;wardTime-=dt;flow-=dt;windLock-=dt;launch-=dt;gateNotice-=dt;
            walkTime=c.move==0||c.move*vx<0?0:Mathf.Min(.48f,walkTime+dt);
            if(launch>0&&c.move*launchDir<0)launch=0;
        }
        float TargetSpeed(int move)
        {
            if(Boss)return move*(slash>0?126:158)*LaneSpeed;
            if(launch>0)return launchDir*zoomSpeed;
            float speed=192+walkTime*76+(flow>0?40:0);
            return move*speed*LaneSpeed*(slash>0?.945f:1);
        }
        void FieldInteractions(float dt)
        {
            foreach(float x in springs){
                if(windLock>0||Riding||rush>0||Mathf.Abs(hero.x-x)>32||hero.y>6||vy>0)continue;
                vy=467;grounded=false;grace=0;airStock=AirStock;cooldown=0;windLock=.54f;
                Kick(1.4f);Sound(jumpTone,1.28f);
            }
            if(hurt<=0&&!Riding&&rush<=0&&hero.y<15)
                foreach(float x in thorns)if(Mathf.Abs(hero.x-x)<22){Damage((int)Sign(vx));break;}
            if(page!=Phase.Action)return;
            for(int i=0;i<flowers.Length;i++){
                var p=flowers[i];
                if(p.x<0||(p-hero-V(0,18)).sqrMagnitude>27*27)continue;
                flowers[i]=V(-999,0);blooms++;health=Mathf.Min(5,health+1);flow=2.2f;
                Sound(chime,1.28f);Flash(p,Pink,1.2f);
            }
            if(inside)VaultStep();
            else if(hero.x>=Gate-15){
                if(exitOpen){
                    health=Mathf.Min(5,health+1);
                    Set(stage==0?Phase.Mural:Phase.Guardian);
                }else gateNotice=3;
            }
            TravelCamera(dt);
        }
        int NearRail()
        {
            if(Boss||inside||Riding)return -1;
            float radius=LinkRange+17;
            for(int i=0;i<pathsAt.Length;i++){
                if(traced[i]||Mathf.Abs(pathsAt[i].x-hero.x)>170)continue;
                if((Node(i,0)-hero-V(0,16)).sqrMagnitude<=radius*radius)return i;
            }
            return -1;
        }
        void Mount(int index,int move)
        {
            flying=index;waypoint=0;leg=0;origin=hero;
            launchDir=move!=0?move:1;grounded=false;applied=true;
            attackQueue=slash=rush=vy=0;
            Sound(dashTone,1.25f);
        }
        void Ride(float dt,Command c)
        {
            // Leg positions are projected HR coordinates; keep the camera looking along the run.
            var end=Node(flying,waypoint)-V(0,16);
            var delta=end-origin;
            leg=Mathf.Min(1,leg+dt/Mathf.Clamp(delta.magnitude/535,.089f,.16f));
            facing=(int)Sign(delta.x);
            hero=Vector2.Lerp(origin,end,leg*(1.35f-.35f*leg))+V(0,Mathf.Sin(leg*Mathf.PI)*4);
            if(leg<1)return;
            Flash(end+V(0,16),waypoint==2?Teal:Gold,.77f);
            Sound(chime,1+waypoint*.24f);
            leg=0;origin=hero;
            if(++waypoint<3)return;
            traced[flying]=true;paths++;
            if(c.move!=0)launchDir=c.move;
            facing=launchDir;flying=-1;
            released=stars=3;exitOpen=true;burst=hero+V(0,16);pulse=.56f;
            Power();
            flow=1.69f;launch=.31f;zoomSpeed=439;vx=launchDir*zoomSpeed;
            vy=79;immune=.36f;cooldown=0;airStock=AirStock;bonusJump=true;
            dashId++;Sound(dashTone,1.4f);
        }
        void DashHit()
        {
            for(int i=foes.Count-1;i>=0;i--){
                var f=foes[i];
                if(f.lastDash==dashId||Mathf.Abs(f.x-hero.x)>29||Mathf.Abs(Rise(f)-hero.y)>33)continue;
                f.lastDash=dashId;
                Wound(f,launch>0?5:3);
                if(f.hp<=0){cooldown=0;airStock=AirStock;}
                shake=Mathf.Max(shake,.7f);
            }
        }
    }
}