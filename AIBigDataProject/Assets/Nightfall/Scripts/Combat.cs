using System.Collections.Generic;
using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        public sealed class Foe
        {
            public float x, wind, charge, rest, bind, flash, rise, home, altitude, y, mark,burnDelay;
            public int burn;
            public int lastDash=-1, lastCut=-1, max;
            public int dir=-1, hp;
            public bool ranged,follow,locked;
            public bool elite,noDrops;
            public int guardian=-1,volley;
            public Vector2 aim;
        }
        sealed class Bolt {public Vector2 pos,velocity;public Foe seek;public float ttl;public bool friendly, lance, arrow;}
        public readonly List<Foe> foes=new List<Foe>();
        readonly List<Bolt> bolts=new List<Bolt>();
        public readonly Vector2[] points=new Vector2[3];
        readonly int[] order=new int[3];
        public readonly bool[] lit=new bool[3];
        public Vector2 hero;
        public int released, bossLife, pattern, frame;
        public float core, tell, runTime, bossX;
        public bool grounded;
        public Vector2[] ledges;
        int facing, combo, target, strikes, bossDir, extraRush;
        float vy, buffer, grace, cooldown, rush, immune, hurt, land, slash, comboTime, pulse;
        float chargeTime, recovery, wave, rain, aim, bossFlash, waveStart;
        Vector2 approach,burst;
        bool bonusJump, extraJump, airDash, aerial, applied, waveLeft;
        public bool Boss => stage==2;
        const float SlashTime=.247f;
        static Vector2 V(float x,float y)=>new Vector2(x,y);
        static float Sign(float n)=>n<0?-1:1;
        void ResetRoom()
        {
            ClearCombatDisplay();
            facing=1;hero=V(42,0);grounded=true;target=-1;
            frame=combo=stars=released=strikes=0;
            vy=buffer=grace=cooldown=rush=immune=hurt=land=slash=comboTime=pulse=0;
            bonusJump=extraJump=airDash=aerial=applied=exitOpen=false;
            runTime=attackQueue=dashQueue=vx=stride=trailClock=shake=0;foes.Clear();bolts.Clear();effects.Clear();
            bossX=380;bossLife=MaxLife;pattern=0;bossDir=-1;extraRush=0;
            core=tell=chargeTime=wave=rain=bossFlash=0;recovery=.98f;
            JourneyStart();ResetSkyCombat();if(Boss)Plot();ArrayClear();nextFall=2.35f;fallClock=glide=passThrough=0;
        }
        const float DashLength=.158f;
        float glide,passThrough;
        float attackQueue,dashQueue,vx,stride,trailClock;
        // Preserve a tap through a hit pause. Cap integration steps for narrow collisions.
        void Simulate(float dt,Command c)
        {
            UpdateNumbers(dt);
            if(EnterPassage(dt,c))return;
            float realStep=dt;
            ReadSkyInput(ref dt,c);
            ApplyFocus(realStep,ref dt,c);
            if(c.jump && c.drop && grounded && hero.y>0 && rush<=0 && target<0){
                passThrough=.18f;vy=-82;grace=buffer=0;grounded=false;
            }else if(c.jump)buffer=.135f;
            if(c.dash)dashQueue=.105f;
            if(c.attack)attackQueue=.145f;
            float stop=Mathf.Min(dt,freeze);
            freeze-=stop;dt-=stop;
            if(dt<=0)return;
            int count=Mathf.CeilToInt(dt*120-.0001f);
            for(int i=0;i<count && page==Phase.Action;i++){
                if(freeze>0)break;
                played+=dt/count;
                Battle(dt/count,c);
            }
        }
        void Battle(float dt,Command c)
        {
            StepFX(dt);passThrough-=dt;glide-=dt;
            BurnTick(dt);
            if(page!=Phase.Action)return;
            runTime+=dt;cooldown-=dt;immune-=dt;hurt-=dt;land-=dt;rush-=dt;pulse-=dt;comboTime-=dt;slash-=dt;
            grace=grounded?.103f:grace-dt;
            TravelTimers(dt,c);
            StepSkyCombat(dt);
            if(page!=Phase.Action)return;
            if(hurt<=0 && rush<=0 && target<0){
                if(c.move!=0 && (slash<=.145f || dashQueue>0))facing=c.move;
                if(dashQueue>0 && cooldown<=0 && (grounded||(Boss?airDash:airStock>0))){
                    if(!grounded){if(Boss)airDash=false;else airStock--;}
                    dashId++;
                    dashQueue=0;rush=DashLength;cooldown=DashPeriod;immune=Mathf.Max(Boss?.136f:.16f,immune);
                    vy=slash=0;vx=192*facing;Sound(dashTone);Kick(1);
                }else{
                    if(buffer>0 && (grace>0||bonusJump||extraJump)){
                        if(grace<=0){if(bonusJump)bonusJump=false;else extraJump=false;}
                        Kick(grounded?.73f:1.14f);
                        vy=310;grace=buffer=land=0;grounded=false;Sound(jumpTone);
                    }
                    if(cutQueue>=0){
                        StartCut(cutQueue);cutQueue=-1;
                    }else if(attackQueue>0 && slash<=0){Attack(c.move==0);attackQueue=0;}
                }
            }
            buffer-=dt;dashQueue-=dt;attackQueue-=dt;
            if(target>=0)FlyToStar(dt);
            else{
                float acceleration=(c.move==0?3100:c.move*vx<0?5000:3600)*(grounded?1:.79f);
                float desired=TargetSpeed(c.move);
                if(hurt>0)vx=-facing*94;
                else if(rush<=0)vx=Mathf.MoveTowards(vx,desired,acceleration*dt);
                float dx=rush>0?facing*((Boss?238:427)+(Boss?222:333)*rush/DashLength):vx;
                float nextX=BoundX(hero.x+dx*dt);
                if(hero.y+.1f>=RoadHeight(nextX))hero.x=nextX;
                else{vx=0;rush=0;}
                float old=hero.y;
                if(rush<=0){
                    if(!c.held&&windLock<=0&&vy>165)vy=Mathf.MoveTowards(vy,165,3500*dt);
                    float gravity=vy< -45?899:Mathf.Abs(vy)<45 && c.held?478:682;
                    vy=Mathf.Max(-383,vy-gravity*dt);if(glide>0&&c.held)vy=Mathf.Max(vy,-53);hero.y+=vy*dt;
                    if(hero.y>301){hero.y=301;vy=0;}
                }
                float floor=RoadHeight(hero.x);
                foreach(var p in ledges)
                    if(passThrough<=0&&Mathf.Abs(hero.x-p.x)<=42 && old>=p.y-.1f)floor=Mathf.Max(floor,p.y);
                bool contact=hero.y<=floor && vy<=0;
                if(contact){
                    hero.y=floor;
                    if(!grounded && vy< -90){land=.067f;Kick(.8f);}
                    vy=0;bonusJump=false;extraJump=airDash=Has(Gift.Pegasus);airStock=AirStock;
                }
                grounded=contact;
                if(!Boss&&rush>0)DashHit();
                if(!applied && slash>0 && slash<=SlashTime-.079f)Strike();
            }
            if(page!=Phase.Action)return;
            MeteorTick(dt);if(page!=Phase.Action)return;
            if(Boss)BossTick(dt);else Patrol(dt);
            if(page!=Phase.Action)return;
            Projectiles(dt);
            if(page!=Phase.Action)return;
            if(!Boss)FieldInteractions(dt);
            float prev=stride;stride+=Mathf.Abs(vx)*dt/9.6f;
            if(Riding)frame=56+(int)(runTime*32)%6;
            else if(hurt>0)frame=hurt>.07f?62:63;
            else if(rush>0)frame=56+Mathf.Clamp((int)((1-rush/DashLength)*6),0,5);
            else if(slash>0)frame=(aerial?48:24+8*combo)+Mathf.Clamp((int)((1-slash/SlashTime)*8),0,7);
            else if(!grounded)frame=vy>175?17:vy>80?18:vy>0?19:vy>-110?20:21;
            else if(land>0)frame=land>.032f?22:23;
            else frame=Mathf.Abs(vx)<16?(int)(runTime*8)%8:8+(int)stride%8;
            if(grounded && rush<=0 && hurt<=0 && (int)(stride/4)!=(int)(prev/4))Footfall();
            trailClock-=dt;
            if((rush>0 || target>=0) && trailClock<=0){Afterimage();trailClock=Riding?.016f:.023f;}
        }
        int Nearest()
        {
            if(!Sealed || stars>=released)return -1;
            var d=points[stars]-(hero+V(0,16));
            return d.sqrMagnitude<LinkRange*LinkRange?stars:-1;
        }
        void Attack(bool neutral)
        {
            if(neutral && grounded && !Boss){
                // A close pass can leave a target just behind a stationary player.
                bool front=false,behind=false;
                foreach(var f in foes){
                    float d=(f.x-hero.x)*facing;
                    front|=d>=-10 && d<41;
                    behind|=d< -10 && d>=-22;
                }
                if(!front&&behind)facing=-facing;
            }
            combo=comboTime>0?(combo+1)%3:0;comboTime=.61f;
            aerial=!grounded;slash=SlashTime;applied=false;
            Sound(cutTone,.94f+combo*.1f);
            int near=aerial?Nearest():-1;
            if(near>=0)StartCut(near);
        }
        void Fire(Vector2 start,int index)
        {
            Foe enemy=null;float best=300;
            foreach(var f in foes){float d=Mathf.Abs(f.x-start.x);if(d<best){best=d;enemy=f;}}
            if(!Boss&&enemy==null)return;
            bolts.Add(new Bolt{pos=start+V((index-1)*7,index*6),seek=enemy,ttl=2,friendly=true});
        }
        void Wound(Foe f,float amount=1)
        {
            int appliedDamage=Mathf.Min(f==null?bossLife:f.hp,(int)amount);
            if(appliedDamage<=0)return;
            if(f==null){
                if(core<=0)return;
                RecordHit(V(bossX,86),appliedDamage);
                bool wasFurious=Furious;
                bossLife-=appliedDamage;bossFlash=.104f;
                // A brief window to finish the combo or extend the opening with a route.
                if(!wasFurious&&Furious&&bossLife>0){
                    core=Mathf.Min(core,.72f);
                    Flash(V(bossX,74),Rose,2.4f);
                    Notice("왕사슴 격노   /   별핵이 닫힙니다",1.16f);
                }
                Flash(V(bossX,Mathf.Clamp(hero.y+18,22,67)),Gold,1.14f);
                if(bossLife==0){BeginInheritance((int)route);Sound(chime,1.5f);}
            }else{
                RecordHit(V(f.x,Rise(f)+66),appliedDamage);
                f.hp-=appliedDamage;f.flash=.096f;
                Flash(V(f.x,Rise(f)+19),f.hp<=0?Gold:Teal,f.hp<=0?1.4f:.88f);
                if(f.charge<=0&&f.wind<=0)f.x=Mathf.Clamp(f.x+Sign(f.x-hero.x)*3,20,Width-20);
                if(f.hp<=0&&foes.Remove(f)){DropFor(f);defeated++;flow=1.17f;}
            }
            Sound(hitTone,1.25f);
        }
        void Strike()
        {
            applied=true;bool hit=false;
            if(Boss && core>0 && Mathf.Abs(bossX-hero.x)<57 && hero.y<83){
                Wound(null,SwordPower+(coreMarked?(Own(Loot.Needle)?4:2):0)+(coreFire>0&&Own(Loot.Scale)?2:0));coreMarked=false;hit=true;
            }
            for(int j=foes.Count-1;j>=0;j--){
                var f=foes[j];float d=f.x-hero.x;
                if(Mathf.Abs(d)>41 || d*facing< -10 || Mathf.Abs(hero.y-Rise(f))>35) continue;
                int damage=SwordPower;
                if(f.burn>0&&Own(Loot.Scale))damage+=2;
                if(f.mark>0){
                    f.mark=0;Flash(V(f.x,Rise(f)+16),ChainColor,1.3f);damage+=Own(Loot.Needle)?4:2;
                    if(Own(Loot.Knot)){cooldown=0;airStock=AirStock;airDash=true;}
                }
                Wound(f,damage);
                hit=true;
            }
            if(hit){
                if(StarlitDamage>0)swordCharge=0;
                if(combo==2)GainStarlight();
                chartWait=aerial?0:Mathf.Max(0,chartWait-1);
                freeze=combo==2?.036f:.019f;shake=combo==2?1.15f:.54f;}
            if(hit&&aerial&&Own(Loot.Bow))Fire(hero+V(0,16),1);
            if(hit&&Has(Gift.Orion)&&++strikes%3==0)Fire(hero+V(0,16),1);
        }
        void Damage(int dir)
        {
            if(page!=Phase.Action)return;
            if(rush>0){PerfectEvade();return;}
            if(immune>0||target>=0)return;
            if(wards>0){wards--;immune=.85f;Flash(hero+V(0,16),Gold,1.32f);Sound(chime,.73f);return;}
            PlayerHit();wounds++;health--;hurt=.143f;immune=.78f;vy=138;grounded=false;slash=0;
            shake=2.25f;freeze=.047f;Flash(hero+V(0,17),Pink,1.28f);
            facing=-dir;Sound(hitTone,.66f);
            if(health<=0)Set(Phase.Lost);
        }
        static float Rise(Foe f)=>f.y+(f.rise<=0?0:Mathf.Sin(f.rise/.85f*Mathf.PI)*41);
        float WindTime(Foe f)=>f.guardian>=0?(f.follow?.34f:.66f):f.ranged?(f.follow?.34f:.54f):stage==0?.43f:.36f;
        float Reach=>stage==0?158:185;
        float RunSpeed=>stage==0?351:400;
        void Patrol(float dt)
        {
            foreach(Foe f in foes){
                f.bind-=dt;f.flash-=dt;f.rise-=dt;f.mark-=dt;
                float gap=hero.x-f.x;
                if(Mathf.Abs(gap)>325 || (!Visible(f.x,5)&&f.charge<=0)){
                    f.wind=0;f.follow=false;f.rest=Mathf.Max(f.rest,.12f);continue;
                }
                if(f.altitude>0){
                    f.y=f.altitude+Mathf.Sin(runTime*2.7f+f.home)*11;
                    if(f.wind<=0 && f.bind<=0)f.x=f.home+Mathf.Sin(runTime*1.45f+f.home)*32;
                }
                if(rush>0&&Has(Gift.Andromeda)&&Mathf.Abs(gap)<22&&Mathf.Abs(hero.y-Rise(f))<28){
                    f.bind=Mathf.Max(f.bind,.85f);
                    f.charge=f.wind=0;f.follow=false;f.rest=.12f;
                }
                if(f.bind>0)continue;
                if(f.charge>0){
                    f.x=BoundX(f.x+f.dir*ChargeSpeed(f)*dt,9);
                    f.charge-=dt;
                    if(Mathf.Abs(hero.x-f.x)<21&&hero.y<29)Damage(f.dir);
                    if(f.charge<=0 || BoundX(f.x+f.dir,9)==f.x){
                        f.charge=0;f.rest=stage==0?.68f:.47f;
                        GuardianLanding(f);
                        Dust(V(f.x,0),Pink,.74f);
                    }
                }else if(f.wind>0){
                    f.wind-=dt;
                    if(f.wind>.21f || !f.locked){
                        f.dir=(int)Sign(gap);
                        f.aim=(hero+V(0,14)-V(f.x,22+Rise(f))).normalized;
                        if(f.aim.sqrMagnitude<.1f)f.aim=Vector2.right*f.dir;
                        f.locked=true;
                    }
                    if(f.wind<=0){
                        if(f.ranged){
                            FireVolley(f);
                        }else{
                            f.charge=ChargeReach(f)/ChargeSpeed(f);
                            Dust(V(f.x,0),Pink,1);Flash(V(f.x+f.dir*12,18),Pink,.75f);
                        }
                        Sound(dashTone,f.ranged?1.1f:.8f);
                    }
                }else if(f.rest>0)f.rest-=dt;
                else{
                    f.dir=(int)Sign(gap);
                    if(f.ranged||Mathf.Abs(gap)<ChargeReach(f)-12){
                        f.wind=WindTime(f);f.aim=(hero+V(0,14)-V(f.x,22+Rise(f))).normalized;f.locked=false;
                    }else f.x+=f.dir*dt*(stage==0?74:98);
                }
                if(page!=Phase.Action)return;
            }
        }
        void Projectiles(float dt)
        {
            for(int i=bolts.Count-1;i>=0;i--){
                var a=bolts[i];a.ttl-=dt;
                if(a.lance){
                    a.pos+=a.velocity*dt;
                    if(Boss){
                        if(core>0 && Mathf.Abs(a.pos.x-bossX)<28 && Mathf.Abs(a.pos.y-42)<49){Wound(null);a.ttl=0;}
                    }else{
                        for(int j=foes.Count-1;j>=0;j--){
                            Foe f=foes[j];
                            if(Mathf.Abs(a.pos.x-f.x)<17&&Mathf.Abs(a.pos.y-17-Rise(f))<19){
                                Wound(f,2);a.ttl=0;break;
                            }
                        }
                    }
                }else if(a.friendly){
                    if(!Boss&&!foes.Contains(a.seek))a.seek=ArrowTarget(a.pos);
                    if(!Boss&&a.seek==null){bolts.RemoveAt(i);continue;}
                    var dest=Boss?V(bossX,42):V(a.seek.x,19+Rise(a.seek));
                    if(a.arrow)a.velocity=(dest-a.pos).normalized*507;
                    a.pos=Vector2.MoveTowards(a.pos,dest,(a.arrow?507:380)*dt);
                    if((dest-a.pos).sqrMagnitude<9){Wound(a.seek);a.ttl=0;}
                }else{
                    a.pos+=a.velocity*dt;
                    if(Mathf.Abs(a.pos.x-hero.x)<9&&Mathf.Abs(a.pos.y-hero.y-15)<15){
                        Damage((int)Sign(a.velocity.x));a.ttl=0;
                    }
                }
                if(a.ttl<=0)bolts.RemoveAt(i);
                if(page!=Phase.Action)return;
            }
        }
        float CoreLength=>3.14f+(Has(Gift.Pegasus)?.34f:0)+(Has(Gift.Andromeda)?.34f:0);
        int SwordPower=>StarlitDamage+(Rule==SkyRule.Full&&combo==2?2:1)+(aerial&&Own(Loot.Gale)?1:0)+
            (!aerial&&combo==2&&Own(Loot.Blade)?2:0);
        bool Furious=>bossLife*2<=MaxLife;
        float WaveTime=>WaveCount==2?1.83f:1.41f;
        float WavePosition(int n)=>waveStart+(waveLeft?-1:1)*(WaveTime-wave-n*.62f)*(Furious?380:350);
        float Windup=>pattern==0?(extraRush==1?.44f:Furious?.53f:.68f):pattern==1?(Furious?.54f:.68f):Furious?.64f:.77f;
        const float FallDuration=.31f;
        void BossTick(float dt)
        {
            bossFlash-=dt;
            if(core>0){
                core-=dt;
                if(core<=0){
                    stars=released=pattern=extraRush=0;ArrayClear();recovery=.52f;
                    equipped=equipped==first?second:first;
                    // No free star or delayed hit may leak into the next shield.
                    EndCoreFlight();Plot();bolts.RemoveAll(b=>b.friendly);
                }
                return;
            }
            if(chargeTime>0){
                bossX=Mathf.Clamp(bossX+bossDir*(Furious?562:482)*dt,52,428);
                if(Mathf.Abs(bossX-hero.x)<37&&hero.y<43)Damage(bossDir);
                if(bossX<=52||bossX>=428||(chargeTime-=dt)<=0){
                    chargeTime=0;Dust(V(bossX,0),Pink,1.45f);
                    if((Furious||Rule==SkyRule.Full)&&extraRush==0){extraRush=1;tell=Windup;bossDir*=-1;}
                    else{extraRush=0;Advance();}
                }
            }else if(wave>0){
                wave-=dt;
                for(int j=0;j<WaveCount;j++)
                    if(WaveTime-wave>=j*.62f && Mathf.Abs(hero.x-WavePosition(j))<15&&hero.y<30)Damage(waveLeft?-1:1);
                if(wave<=0)Advance();
            }else if(rain>0){
                rain-=dt;
                float lane=Mathf.Round((hero.x-aim)/44);
                if(rain<.115f && Mathf.Abs(lane)<=(Furious?2:1) && Mathf.Abs(hero.x-aim-lane*44)<12)Damage(bossDir);
                if(rain<=0)Advance();
            }else if(tell>0){
                tell-=dt;
                if(pattern==2&&tell>.28f)aim=hero.x;
                if(tell<=0){
                    Sound(dashTone,.6f);
                    if(pattern==0){chargeTime=1;Dust(V(bossX,0),Pink,1.7f);Flash(V(bossX+bossDir*33,44),Pink,1.5f);}
                    if(pattern==1){wave=WaveTime;waveStart=bossX;waveLeft=bossX>240;}
                    if(pattern==2)rain=FallDuration;
                }
            }else if((recovery-=dt)<=0){
                bossDir=bossX>240?-1:1;
                tell=Windup;aim=hero.x;
            }
        }
        void Advance(){released=Mathf.Min(3,released+1);pattern=(pattern+1)%3;recovery=Furious?.39f:.57f;}
        void ArrayClear(){for(int i=0;i<3;i++){lit[i]=false;order[i]=-1;}}
    }
}
