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
        float reviveLeft,reviveAt,marksFade;
        bool revived;
        bool spawning;
        int waveSize;
        readonly Vector2[] beacons=new Vector2[4];
        float ArenaCenter(int i)=>regions[ArenaRegion(i)].arena;
        float BoundX(float x,float margin=0)=>!InWave&&!PracticeDuel?Mathf.Clamp(x,12+margin,Width-12-margin):
            Mathf.Clamp(x,arenaX-HalfArena+margin,arenaX+HalfArena-margin);
        void ResetExpedition()
        {
            cleared=waveIndex=waveSize=0;spawning=false;spawnDelay=0;
            reviveLeft=marksFade=0;revived=false;
            ResetFieldRewards();
        }
        void PrepareWave(int waveNo)
        {
            waveIndex=waveNo;spawning=true;spawnDelay=waveNo==1?.56f:.68f;
            waveSize=WaveGuardian>=0?2:waveNo==2||cleared==2||stage==1?4:3;
            for(int i=0;i<waveSize;i++){
                float x=arenaX+((i+.5f)/waveSize-.5f)*343;
                if(WaveGuardian>=0)x=arenaX+(i==0?132:-60);
                if(Mathf.Abs(x-hero.x)<56)x+=x<hero.x?-60:60;
                bool flying=(i!=0||WaveGuardian<0)&&Flies(SpawnSkin(i));
                beacons[i]=V(BoundX(x,34),flying?51:0);
            }
            Sound(chime,.73f);
        }
        void EncounterTick(float dt)
        {
            if(!InWave){
                if(cleared>=Encounters||hero.x<ArenaCenter(cleared)-148)return;
                arenaX=ArenaCenter(cleared);PrepareWave(1);
                // Do not let a pre-arena target cross the newly raised barrier.
                if(Middle&&HasPair)ProjectGuides();
            }
            hero.x=BoundX(hero.x);
            foreach(var f in foes)f.x=BoundX(f.x,9);
            if(reviveLeft>0&&(reviveLeft-=dt)<=0){
                Pack(reviveAt,false);
                var shade=foes[foes.Count-1];SetSkin(shade,revivedSkin);shade.noDrops=true;shade.hp=shade.max=3;shade.rest=.62f;
                Flash(V(reviveAt,28),ChainColor,1.2f);
            }
            if(spawning){
                spawnDelay-=dt;
                if(spawnDelay>0)return;
                spawning=false;
                for(int i=0;i<waveSize;i++){
                    var p=beacons[i];
                    bool ranged=p.y>0 || i==waveSize-1 && (stage==1||cleared>0||waveIndex==2);
                    if(Here==11)ranged=i==0||i==waveSize-1;
                    if(i==0&&WaveGuardian>=0)SpawnGuardian(p.x,WaveGuardian);
                    else Pack(p.x,ranged,p.y);
                    var foe=foes[foes.Count-1];
                    foe.rest=Here==11?(ranged?1.02f:.39f):.42f+.13f*i;
                    if(foe.guardian<0){
                        SetSkin(foe,SpawnSkin(i));
                        foe.elite=i==0&&waveIndex==2&&cleared==0;
                        foe.hp=foe.max=Mathf.CeilToInt((foe.max+cleared+stage+(waveIndex==2?1:0)+(foe.elite?2:0))*1.35f);
                    }
                    Flash(p+V(0,21),ChainColor,.89f);
                }
            }else if(foes.Count==0&&!Riding&&reviveLeft<=0){
                bolts.Clear();
                if(waveIndex==1){PrepareWave(2);return;}
                int legacy=WaveGuardian;
                cleared++;waveIndex=0;flow=1.6f;
                if(legacy==(int)Gift.Orion)marksFade=1.68f;
                exitOpen=cleared==Encounters&&memories.Count>0;
                chartWait=0;immune=Mathf.Max(immune,.7f);
                Sound(chime,1.42f);
                LeaveChest(cleared-1);
                if(legacy>=0)BeginInheritance(legacy);
            }
        }
        void ArenaView()
        {
            if(reviveLeft>0){
                Draw(creatureFX[revivedSkin==27?5:4][Mathf.Clamp((int)((1.25f-reviveLeft)*6.4f),0,7)],reviveAt,197,White,.67f,.67f);
                Draw(art["Ripple"],reviveAt,218,ChainColor,.87f,.15f);
                Shine(reviveAt,202,1.45f,Tint(ChainColor,.75f));
                LitLabel("다시 깨어나는 뿌리",reviveAt,154,ChainColor,.52f);
                for(int j=0;j<7;j++)Spark(reviveAt-21+7*j,214-(runTime*34+j*11)%40,.54f,ChainColor);
            }
            if(!InWave){
                if(cleared<Encounters){
                    float x=ArenaCenter(cleared)-148;
                    if(Visible(x)){
                        Shine(x,180,1.32f,Tint(Gold,.45f));Icon("Diamond",x,180-4*Beat,1.38f,Gold);
                        Veil(x,151,98,23,.94f);LitLabel(HasGuardian(ArenaRegion(cleared))?"보스 구역":"전투 구역",x,151,Gold,.52f);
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
