using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        const float HalfArena=194;
        public int cleared { get; private set; }
        public int waveIndex { get; private set; }
        public bool InWave=>waveIndex!=0;
        float arenaX,spawnDelay;
        bool spawning;
        int waveSize;
        readonly Vector2[] beacons=new Vector2[4];
        float ArenaCenter(int i)=>stage==0?(i==0?335:i==1?1300:2260):(i==0?365:i==1?1420:2650);
        float BoundX(float x,float margin=0)=>!InWave?Mathf.Clamp(x,12+margin,Width-12-margin):
            Mathf.Clamp(x,arenaX-HalfArena+margin,arenaX+HalfArena-margin);
        void ResetExpedition()
        {
            cleared=waveIndex=waveSize=0;spawning=false;spawnDelay=0;
        }
        void PrepareWave(int waveNo)
        {
            waveIndex=waveNo;spawning=true;spawnDelay=waveNo==1?.56f:.68f;
            waveSize=2+(cleared==2||stage==1&&waveNo==2?1:0)+(stage==1&&cleared==2&&waveNo==2?1:0);
            for(int i=0;i<waveSize;i++){
                float x=arenaX+((i+.5f)/waveSize-.5f)*343;
                if(waveNo==1&&waveSize==2)x+=43;
                if(Mathf.Abs(x-hero.x)<56)x+=x<hero.x?-60:60;
                bool flying=i==waveSize-1&&(waveNo==2||cleared!=0);
                beacons[i]=V(BoundX(x,34),flying?71+14*stage:0);
            }
            Sound(chime,.73f);
        }
        void EncounterTick(float dt)
        {
            if(!InWave){
                if(cleared>=3||hero.x<ArenaCenter(cleared)-148)return;
                arenaX=ArenaCenter(cleared);PrepareWave(1);
                // Do not let a pre-arena target cross the newly raised barrier.
                if(Middle&&HasPair)ProjectGuides();
            }
            hero.x=BoundX(hero.x);
            foreach(var f in foes)f.x=BoundX(f.x,9);
            if(spawning){
                spawnDelay-=dt;
                if(spawnDelay>0)return;
                spawning=false;
                for(int i=0;i<waveSize;i++){
                    var p=beacons[i];
                    bool ranged=p.y>0 || i==waveSize-1 && (stage==1||cleared>0||waveIndex==2);
                    Pack(p.x,ranged,p.y);
                    var foe=foes[foes.Count-1];
                    foe.rest=.42f+.13f*i;
                    foe.hp=foe.max+=cleared+stage+(waveIndex==2?1:0);
                    Flash(p+V(0,21),ChainColor,.89f);
                }
            }else if(foes.Count==0 && !Riding){
                bolts.Clear();
                if(waveIndex==1){PrepareWave(2);return;}
                cleared++;waveIndex=0;flow=1.6f;
                exitOpen=cleared==3&&memories.Count>0;
                chartWait=0;immune=Mathf.Max(immune,.7f);
                Sound(chime,1.42f);
                OpenReward(true);
            }
        }
        void ArenaView()
        {
            if(!InWave){
                if(cleared<3){
                    float x=ArenaCenter(cleared)-148;
                    if(Visible(x)){
                        Shine(x,180,1.32f,Tint(Gold,.45f));Icon("Diamond",x,180-4*Beat,1.38f,Gold);
                        Veil(x,151,98,23,.94f);LitLabel("전투 구역  "+(cleared+1),x,151,Gold,.52f);
                    }
                }
                return;
            }
            for(int dir=-1;dir<=1;dir+=2){
                float x=arenaX+dir*(HalfArena+9);
                Rect(x-1,0,2,220,Tint(ChainColor,.26f));
                for(int i=0;i<11;i++){
                    float y=219-(i*21+runTime*37)%211;
                    Icon("Diamond",x,y,.57f,Tint(ChainColor,.45f+Beat*.44f));
                    Rect(x+dir*4,y,1,9,Tint(Teal,.35f));
                }
                Shine(x,215,.76f,ChainColor);
            }
            if(spawning)for(int i=0;i<waveSize;i++){
                var p=beacons[i];
                float y=220-p.y;
                Draw(art["Ripple"],p.x,y-1,ChainColor,1.26f,.21f);
                Shine(p.x,y-12,1.27f,Tint(ChainColor,.63f));
                Icon("Diamond",p.x,y-24-14*spawnDelay,1.16f,ChainColor);
                for(int j=-2;j<=2;j++)Rect(p.x+7*j,y-30+5*Mathf.Abs(j),1,28-5*Mathf.Abs(j),Tint(ChainColor,.6f));
            }
        }
    }
}
