using UnityEngine;
namespace Nightfall
{
    public sealed partial class NightGame
    {
        void Shrine()
        {
            if(tell>0 && pattern!=2){
                Telegraph(bossX,bossDir==1?462:18,pattern==0?43:16,1-tell/Windup);
                if(pattern==1)for(int j=0;j<3;j++)
                    Icon("Thorn",bossX+bossDir*(26+j*14),213,.54f,Pink);
            }
            if(pattern==2 && (tell>0||rain>0)){
                int lanes=Furious?2:1;
                for(int n=-lanes;n<=lanes;n++){
                    float x=aim+n*44;
                    Rect(x-12,48,24,172,Tint(Rose,tell>.28f?.11f:.23f));
                    Rect(x-12,217,24,2,tell>.28f?Rose:Pink);
                    Rect(x-.5f,58,1,158,Tint(Pink,.5f));
                    Icon("Thorn",x,rain>0?Mathf.Min(207,51+(FallDuration-rain)*800):51,1.23f,Pink);
                }
            }
            if(wave>0){
                for(int n=0;n<WaveCount;n++){
                    if(WaveTime-wave<n*.62f)continue;
                    float x=WavePosition(n);
                    for(int j=0;j<4;j++)Icon("Thorn",x+(waveLeft?1:-1)*j*10,206+j*3,1-j*.17f);
                    Shine(x,208,.92f,Tint(Rose,.55f));
                }
            }
            CrownBearer();
            if(core>0){
                float spot=bossX+bossDir*15;
                Shine(spot,183,.9f+.4f*Beat,Teal);Spark(spot,183,1.5f,Text);
                Icon("Diamond",spot,183,1.85f,Teal);
                if(coreMarked)ChainMark(spot,160);
            }else{
                for(int j=released;j<3;j++)Spark(bossX+bossDir*(18+j*9),130+5*Mathf.Sin(clock+j),.85f,Gold);
            }
        }
        void Enemies()
        {
            foreach(var f in foes){
                if(!Visible(f.x))continue;
                float x=f.x,y=196-Rise(f);
                float t=1-Mathf.Max(0,f.wind)/WindTime(f);
                if(f.wind>0 && f.bind<=0){
                    if(f.ranged){
                        int width=FanWidth(f);
                        float reach=Mathf.Min(290,(hero-V(x,Rise(f))).magnitude+54);
                        for(int j=-width;j<=width;j++){
                            var d=VolleyDirection(f,j)*reach;
                            LinkLine(x,y+2,x+d.x,y+2-d.y,Tint(Pink,.24f+.48f*t),.84f);
                        }
                        Shine(x,y+2,.42f+t*.45f,Tint(Rose,.43f));Spark(x,y+2,1.5f*t,Text);
                    }else Telegraph(x,BoundX(x+f.dir*ChargeReach(f),9),22,t);
                }
                GuardianAura(f,x,y);
                Spirit(f,x,y,t);
                if(f.bind>0){Rect(x-17,y+8,34,2,Teal);Spark(x,y+8,1,Teal);}
                if(f.burn>0)Spark(x,y-18-3*Beat,.88f,RouteColor(Gift.Draco));
                if(f.mark>0)ChainMark(x,y-19);
                if(f.charge<=0){
                    if(f.guardian>=0){
                        y-=21;
                        SignIcon(f.guardian,x,y-47,.51f,RouteColor((Gift)f.guardian));
                        Rect(x-37,y-35,74,5,Ink);
                        Rect(x-36,y-34,72,3,Blue);
                        Rect(x-36,y-34,72f*f.hp/f.max,3,RouteColor((Gift)f.guardian));
                        Rect(x-.5f,y-34,1,3,Ink);
                        continue;
                    }else if(f.elite)y-=18;
                    int max=f.max;
                    Rect(x-max*2.5f-1,y-34,5*max+1,3,Tint(Ink,.76f));
                    for(int j=0;j<f.hp;j++)Rect(x-max*2.5f+j*5,y-33.3f,4,1.4f,Pink);
                }
            }
        }
        void StarEffects()
        {
            for(int j=1;j<stars;j++){
                var a=points[order[j-1]];var b=points[order[j]];
                LinkLine(a.x,220-a.y,b.x,220-b.y,Gold,1);
            }
            int nearest=Nearest();
            if(released>0 && stars<3){
                for(int i=Mathf.Max(1,stars);i<3;i++){
                    var a=points[i-1];var b=points[i];
                    for(int n=1;n<8;n++){
                        var s=Vector2.Lerp(a,b,n/8f);
                        Rect(s.x,220-s.y,1,1,Tint(Sky,.64f));
                    }
                }
            }
            for(int j=0;j<3;j++){
                var a=points[j];float x=a.x,y=220-a.y;
                if(lit[j]){Shine(x,y,.65f,Tint(Teal,.72f));Spark(x,y,1,White);continue;}
                if(released==0)continue;
                if(j!=stars || j>=released){
                    Icon("Diamond",x,y,.79f,Tint(Sky,.85f));
                    if(j<released)Spark(x,y,.47f,Sky);
                    continue;
                }
                Shine(x,y,1.16f,Tint(Gold,.48f+.11f*Beat));
                Icon("07_Star",x,y,.84f);
                if(j==2)StarReticle(x,y,Gold,true,true,-1);
                if(!grounded&&j==nearest){
                    Icon("Mark",x,y-17-2*Beat,.65f,Teal);AttackMark(x,y-30);
                }else{
                    var p=Vector2.Lerp(hero+V(0,24),a,.47f);
                    Icon("Guide",p.x,214-p.y-3*Beat,.66f);
                }
            }
            if(pulse>0)StarPulse();
        }
        void StarPulse()
        {
            {
                float t=1-pulse/.65f;
                Shine(burst.x,220-burst.y,2+t*4,Tint(Gold,.72f*(1-t)));
                for(int i=0;i<18;i++){
                    float a=i*Mathf.PI/9;
                    Spark(burst.x+Mathf.Cos(a)*t*94,220-burst.y+Mathf.Sin(a)*t*78,1-t,i%2==0?Teal:Gold);
                }
            }
        }
        void Hint(string message,float alpha=1)
        {
            if(alpha<=0||string.IsNullOrEmpty(message)||UnlockAtFoot)return;
            float width=0;
            foreach(char c in message)width+=Advance(c);
            float scale=Mathf.Min(.56f,270/width);
            Veil(211,252,20+width*scale,27,.74f*alpha);
            Label(message,211,252,Tint(Text,alpha),scale);
        }
        void Hud()
        {
            for(int i=0;i<5;i++)Icon("09_Heart",16+10*i,14,.7f,i<health?White:Hex(0x796c81));
            Rect(12,21,48,1.15f,Blue);Rect(12,21,48*Mathf.Clamp01(1-cooldown/DashPeriod),1.15f,Teal);
            if(Has(first))Icon(icons[(int)first],73,15,.37f);
            if(Boss||stage==1)Icon(icons[(int)second],93,15,.37f);
            bool nearDoorLabel=!Boss && !inside && Mathf.Abs(Door.x-scroll-240)<98;
            if(InWave){
                Veil(234,16,140,26,.96f);
                string heading=WaveGuardian>=0?names[WaveGuardian]+"의 파수꾼":AreaTitle(Here);
                LitLabel(heading+"   "+waveIndex+"/2",234,16,Gold,.49f);
            }
            else if(inside)Label(stage==0?"고래의 샘":"달빛 금고",240,16,Gold,.6f);
            else if(!nearDoorLabel){
                Veil(235,16,148,26,.88f);
                LitLabel(AreaTitle(Here),235,16,areaTime>0?Gold:Text,.56f);
            }
            for(int k=0;k<wards;k++){Icon("Diamond",109+12*k,15,.82f,Gold);Spark(109+12*k,15,.4f,Teal);}
            if(!Cooling&&(!HasTrail||CanFinish))MiniChart();
            if(Shower){
                Icon("Gem0",147,16,.56f);Label((fragments%2)+"/2",163,16,Gold,.52f);
            }
            SkyHud();
            DrawRoomHints(nearDoorLabel);
        }
        void MiniChart()
        {
            int g=(int)route;
            for(int i=1;i<3;i++){
                bool drawn=i<stars;
                var a=MapPoint(g,drawn?order[i-1]:i-1,451,19,.21f);
                var b=MapPoint(g,drawn?order[i]:i,451,19,.21f);
                LinkLine(a.x,a.y,b.x,b.y,drawn?Teal:Sky,.65f);
            }
            for(int i=0;i<3;i++){
                var p=MapPoint(g,i,451,19,.21f);
                Icon(lit[i]?"Gem1":"Diamond",p.x,p.y,lit[i]?.43f:.58f,lit[i]?Teal:i<released?Gold:Sky);
                if(!lit[i] && (Sealed?i==stars&&i<released:i==2&&stars==2&&goldGuide==g))Spark(p.x,p.y,.55f,Gold);
            }
        }
        void DrawRoomHints(bool nearDoorLabel)
        {
            if(!InWave && noticeTime<=0 && !nearDoorLabel && runTime<3.1f)Label(Shower?"유성우   /   공중 검격으로 유성을 베세요":TodayTitle,240,32,Teal,.49f);
            if(Boss){
                float w=202;
                Rect(138,247,w+2,4,Tint(Ink,.79f));
                Rect(139,248,w,2,Blue);
                Rect(139,248,w*bossLife/MaxLife,2,core>0?Teal:Pink);
                Rect(239.7f,247,.6f,4,Text);
                Icon("Diamond",133,249,.66f,Pink);Icon("Diamond",347,249,.66f,Pink);
                if(core>0){
                    Rect(139,252,w*Mathf.Clamp01(core/CoreLength),.73f,Teal);
                    string prompt=coreRoute&&stars==3?"검격":"마우스 오른쪽   별길 공격";
                    Label(prompt+(energy==3?"    F   "+arts[(int)equipped]:""),240,261,Teal,.5f);
                }else if(pattern==1&&tell>0 && WaveCount==2)Label("뿌리 파동 두 번    발판 위로!",240,260,Gold,.51f);
                else if(stars<released)Label("풀린 별로 점프   /   마우스 오른쪽",240,260,Text,.5f);
            }else if(inside || UnderDoor || wardTime>0)VaultHud();else TravelHud();
        }
        void RoomView()
        {
            BeginWorldView();
            if(Boss)Back(stage);else if(inside)VaultSky();else{Landscape();RegionSky();}
            recoil=V(Mathf.Sin(runTime*131),Mathf.Cos(runTime*107))*shake;
            Atmosphere();
            viewShake=recoil;
            recoil-=V(scroll,lift);
            if(Boss){
                foreach(var p in ledges)Icon("04_Ledge",p.x,229-p.y);
            }else Road();
            ConstellationSky();
            FocusVignette();
            if(!Boss&&!inside)RoadSignals();
            DrawFX(false);
            if(Boss)Shrine();else{Enemies();FieldLootView();}
            if(Sealed||Boss&&!coreRoute&&!aiming)StarEffects();
            else{if(inside)VaultView();ChartView();}
            RouteView();FinisherView();
            foreach(var a in bolts){
                if(!a.friendly){
                    var back=a.pos-a.velocity*.08f;
                    LinkLine(a.pos.x,220-a.pos.y,back.x,220-back.y,Pink,1.44f);
                    Shine(a.pos.x,220-a.pos.y,.69f,Tint(Rose,.63f));
                    AnimateNeedle(a,a.pos.x,220-a.pos.y);
                }else if(a.lance){
                    var tail=a.pos-a.velocity*.053f;
                    LinkLine(tail.x,220-tail.y,a.pos.x,220-a.pos.y,Gold,1.6f);
                    LinkLine(tail.x,220-tail.y,a.pos.x,220-a.pos.y,White,.62f);
                    Shine(a.pos.x,220-a.pos.y,.87f,Gold);
                }else if(a.arrow){
                    var tail=a.pos-a.velocity*.054f;
                    LinkLine(tail.x,220-tail.y,a.pos.x,220-a.pos.y,RouteColor(Gift.Orion),2.3f);
                    LinkLine(tail.x,220-tail.y,a.pos.x,220-a.pos.y,White,.75f);
                    Shine(a.pos.x,220-a.pos.y,.81f,Gold);
                }else Shine(a.pos.x,220-a.pos.y,.5f,Gold);
                Spark(a.pos.x,220-a.pos.y,.9f,a.friendly?Text:Pink);
            }
            MeteorView();KeeperView();DrawFX(true);DrawNumbers();
            if(ShowingTargets)FinishMarkers();
            recoil=Vector2.zero;drawWorld=false;
            if(page==Phase.Action){FocusBorder();Hud();DamageCounter();UnlockBanner();}
            if(crossing>0)Rect(0,0,480,270,Tint(Ink,.71f*crossing/.29f));
        }
    }
}
