using System.Collections.Generic;
using UnityEngine;
namespace Nightfall
{
    public sealed partial class NightGame
    {
        public bool inside;
        public int wards;
        public bool shrineTaken;
        public Vector2 Door=>stage==0?V(1560,117):V(1204,96);
        Vector2 Bridge=>stage==0?V(1840,163):V(2184,142);
        Vector2 Altar=>V(505,stage==0?81:115);
        readonly List<Foe> roadway=new List<Foe>(),vault=new List<Foe>();
        Vector2[] savedLedges,savedFlowers;
        float[] savedSprings;
        bool visited;
        float pull;
        Vector2 pullOrigin;
        bool UnderDoor=>!Boss&&!inside&&!InWave&&!Riding&&Mathf.Abs(hero.x-Door.x)<65&&hero.y<Door.y+48;
        bool VaultExit=>inside&&!Riding&&crossing<=0&&(hero.x<=65||hero.x>=Width-65);
        bool CanInteract=>training?AtTrainingChest:pull<=0 && (NearbyChest>=0 || UnderDoor || VaultExit || AtGate&&exitOpen);
        bool EnterPassage(float dt,Command c)
        {
            if(training){
                if(c.interact&&AtTrainingChest){OpenTrainingChest();return true;}
                return false;
            }
            if(pull<=0){
                if(c.interact&&NearbyChest>=0){
                    TakeChest(NearbyChest);
                    return true;
                }
                if(c.interact && AtGate && exitOpen){
                    Gather(0,true);
                    health=Mathf.Min(5,health+1);
                    CancelPendingInputs();
                    Set(stage==0?Phase.Descent:Phase.Guardian);
                    return true;
                }
                if(c.interact && VaultExit){
                    Transfer(false,hero.x>=Width-65);
                    return true;
                }
                if(!UnderDoor || !(c.interact || !aiming&&!c.cast&&(c.vertical<0 || c.up && crossing<=0)))return false;
                if(AtDoor){Transfer(true);return true;}
                pull=.2f;pullOrigin=hero;grounded=false;
                Kick(1.35f);Sound(jumpTone,1.42f);
                rush=slash=trailClock=0;CancelPendingInputs();
            }
            pull=Mathf.Max(0,pull-dt);
            StepFX(dt);runTime+=dt;
            float t=1-pull/.2f;
            hero=Vector2.Lerp(pullOrigin,Door,t*(2-t));
            frame=t<.7f?17:18;trailClock-=dt;
            if(trailClock<=0){Afterimage();trailClock=.029f;}
            TravelCamera(dt);
            if(pull<=0)Transfer(true);
            return true;
        }
        float crossing,wardTime;
        bool AtDoor=>!Boss&&!inside && !Riding && Mathf.Abs(hero.x-Door.x)<44 && Mathf.Abs(hero.y-Door.y)<48;
        void ResetPassage()
        {
            visited=inside=shrineTaken=false;roadway.Clear();vault.Clear();
            pull=wardTime=crossing=0;
        }
        void Transfer(bool enter,bool far=false)
        {
            Gather(0,true);
            if(enter){
                roadway.Clear();roadway.AddRange(foes);foes.Clear();
                savedLedges=ledges;savedSprings=springs;savedFlowers=flowers;
                inside=true; // Vault packs use their own habitats during construction.
                ledges=stage==0?
                    new[]{V(141,48),V(247,100),V(352,96),V(505,62),V(640,93),V(764,48),V(873,86)}:
                    new[]{V(136,60),V(262,114),V(374,52),V(505,96),V(622,146),V(767,102),V(885,52)};
                springs=stage==0?new[]{346f}:new[]{217f,667f};
                flowers=System.Array.Empty<Vector2>();
                if(!visited){
                    Pack(182,false);Pack(315,true,87);Pack(428,false);Pack(597,true);Pack(756,false);
                    if(stage==1){Pack(648,true,123);Pack(881,false);}
                }else foes.AddRange(vault);
                visited=true;hero=V(65,0);
            }else{
                vault.Clear();vault.AddRange(foes);foes.Clear();foes.AddRange(roadway);
                ledges=savedLedges;springs=savedSprings;flowers=savedFlowers;
                hero=far?Bridge:Door;
            }
            inside=enter;
            ClearCombatDisplay();
            bolts.Clear();effects.Clear();target=-1;grounded=true;
            rush=slash=fallClock=pulse=passThrough=0;
            CancelPendingInputs();
            nextFall=runTime+2.15f;windLock=.38f;
            facing=enter||far?1:-1;cooldown=vy=vx=look=hurt=0;immune=.68f;crossing=.29f;
            airStock=AirStock;extraJump=Has(Gift.Pegasus);bonusJump=false;
            scroll=Mathf.Clamp(hero.x-191,0,Width-480);lift=Mathf.Max(0,hero.y-107);
            RelocateChart();RevealMap();
            Sound(chime,enter?.82f:1.42f);
        }
        void VaultStep()
        {
            if(!shrineTaken && (hero+V(0,17)-Altar).sqrMagnitude<38*38 && (slash>0||rush>0)){
                shrineTaken=true;wards=Mathf.Min(3,wards+1);wardTime=1.7f;
                Sound(chime,1.55f);Flash(Altar,Gold,1.61f);
                OpenReward(0);return;
            }
            if(!Riding && hero.x>=Width-27)Transfer(false,true);
            else if(!Riding && hero.x<=22)Transfer(false);
        }
        void Portal(Vector2 p)
        {
            if(!Visible(p.x))return;
            Icon("06_Gate",p.x,183-p.y,.99f,Sky);
            Shine(p.x,191-p.y,1.26f,Tint(Teal,.44f+.17f*Beat));
            Icon("Gem1",p.x,188-p.y-3*Beat,.83f);
        }
        void VaultSky()
        {
            Icon(stage==0?"Ruins":"Sanctum",240,135,1,stage==0?Sky:Hex(0xffdda0));
            Rect(0,0,480,270,Tint(Ink,.37f));
            float x=327-scroll*.34f;
            Shine(x,94,4.6f,Tint(stage==0?Teal:Gold,.26f));
            if(stage==0){
                Icon("02_Whale",x,79+6*Beat,1.21f,Tint(Ice,.78f));
                for(int i=0;i<5;i++)Icon("Falls",89+i*191-scroll*.57f,108+lift*.41f,.98f,Tint(Sky,.56f));
            }else{
                Icon("Tree",x,130+lift*.4f,1.29f,Tint(Gold,.73f));
                Icon("MoonCrown",x,85+lift*.4f,1.03f,Gold);
            }
            for(int i=0;i<4;i++){
                float u=65+i*249-scroll*.71f;
                Icon("Archivolt",u,109+lift*.47f,1.28f,Tint(stage==0?Sky:Pink,.81f));
                Shine(u,69+lift*.47f,.82f,Tint(Gold,.6f));
                Icon("Beacon",u,78+lift*.47f,.52f);
            }
            for(int i=0;i<33;i++){
                float v=(runTime*17+i*49)%181;
                Spark(i*83%480,216-v,.32f,Tint(Gold,Mathf.Sin(v*.017f)));
            }
        }
        void VaultView()
        {
            Portal(V(23,0));Portal(V(Width-28,0));
            Icon("Chevron",41,194,.9f,Teal,true);Icon("Chevron",Width-49,194,.9f,Teal);
            if(!shrineTaken){
                float x=Altar.x,y=220-Altar.y;
                Shine(x,y,1.65f,Tint(Gold,.62f));Icon("Compass",x,y,.52f,Gold);
                Icon("Gem0",x,y-2*Beat,1.32f);Spark(x,y,.7f,White);
                if(Mathf.Abs(hero.x-x)<145){
                    Veil(x,y-37,144,21,.87f);
                    Label(AttackKey+"   달빛 보호막",x,y-37,Text,.57f);
                }
            }
        }
        void VaultHud()
        {
            if(UnderDoor)Hint("SPACE / TAB / E   숨은 길로 들어가기");
            else if(wardTime>0)Hint("달빛 보호막   /   피해 한 번 흡수");
            else if(inside){
            if(VaultExit)Hint("SPACE / TAB / E   돌아가기");
                else if(hero.x<185)Hint("<   돌아가기      금빛 수정을 베세요   >");
                else if(hero.x>705)Hint("오른쪽 문으로 이동   >");
                else if(!shrineTaken)Hint("금빛 수정에  "+AttackKey+"  또는  SHIFT");
            }
        }
    }
}
