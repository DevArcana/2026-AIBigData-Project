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
            if(chargeTime>0)ChargeView(bossX,2,bossDir,"Guardian1",169);
            float sy=chargeTime>0?1:tell>0?1-.064f*(1-tell/Windup):1+.012f*Mathf.Sin(runTime*3);
            Draw(art[core>0?"Guardian2":chargeTime>0?"Guardian1":"Guardian0"],bossX,220-51*sy,
                bossFlash>0?Teal:tell>0?Pink:White,-bossDir,sy);
            if(core>0){
                float spot=bossX+bossDir*15;
                Shine(spot,183,.9f+.4f*Beat,Teal);Spark(spot,183,1.5f,Text);
                Icon("Diamond",spot,183,1.85f,Teal);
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
                        var a=V(x,y+2);var b=a+V(f.aim.x,-f.aim.y)*Mathf.Min(290,Mathf.Abs(hero.x-x)+54);
                        LinkLine(a.x,a.y,b.x,b.y,Tint(Pink,.24f+.48f*t),.84f);
                        Shine(x,y+2,.55f+t,Tint(Rose,.65f));Spark(x,y+2,1.5f*t,Text);
                    }else Telegraph(x,Mathf.Clamp(x+f.dir*Reach,0,Width),22,t);
                }
                string key=f.altitude>0?wings[(int)(runTime*13)%4]:f.wind>0||f.charge>0?"12_Thorn":"11_Thorn";
                if(f.charge>0&&f.bind<=0)ChargeView(x,1,f.dir,key,y);
                float squash=f.wind>0?1-.13f*t:1+.024f*Mathf.Sin(runTime*5+x*.042f);
                Draw(art[key],x,y+24*(1-squash),f.flash>0?Pink:f.bind>0?Teal:f.ranged?Hex(0xffb7ff):White,-f.dir,squash);
                if(f.bind>0){Rect(x-17,y+8,34,2,Teal);Spark(x,y+8,1,Teal);}
                if(f.ranged&&f.altitude<=0)Icon("Thorn",x+f.dir*6,y-21,.57f);
                if(f.charge<=0){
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
                if(!grounded&&j==nearest){
                    Icon("Mark",x,y-17-2*Beat,.65f,Teal);Label("J",x,y-27,Text,.6f);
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
            if(alpha<=0)return;
            Veil(240,252,26+message.Length*8,27,.74f*alpha);
            Label(message,240,252,Tint(Text,alpha),.56f);
        }
        void Hud()
        {
            for(int i=0;i<5;i++)Icon("09_Heart",16+10*i,14,.7f,i<health?White:Hex(0x796c81));
            Rect(12,21,48,1.15f,Blue);Rect(12,21,48*Mathf.Clamp01(1-cooldown/DashPeriod),1.15f,Teal);
            if(Has(first))Icon(icons[(int)first],73,15,.37f);
            if(Boss||stage==1)Icon(icons[(int)second],93,15,.37f);
            bool nearDoorLabel=!Boss && !inside && Mathf.Abs(Door.x-scroll-240)<98;
            if(inside)Label(stage==0?"고래의 샘":"달빛 금고",240,16,Gold,.6f);
            else if(!nearDoorLabel && (runTime<2.9f || page==Phase.Pause)){
                float a=page==Phase.Pause?1:Mathf.Clamp01((2.9f-runTime)*1.55f);
                Label(zones[stage],240,17,Tint(Text,a),.61f);
            }
            for(int k=0;k<wards;k++){Icon("Diamond",109+12*k,15,.82f,Gold);Spark(109+12*k,15,.4f,Teal);}
            int g=(int)equipped;
            for(int i=1;i<3;i++){
                var a=MapPoint(g,i-1,451,19,.21f);var b=MapPoint(g,i,451,19,.21f);
                LinkLine(a.x,a.y,b.x,b.y,i<stars?Gold:Sky,.65f);
            }
            for(int i=0;i<3;i++){
                var p=MapPoint(g,i,451,19,.21f);
                Icon(i<stars?"Gem1":"Diamond",p.x,p.y,i<stars?.43f:.58f,i<released?Gold:Sky);
                if(i==stars&&i<released)Spark(p.x,p.y,.55f,White);
            }
            if(Shower){
                Icon("Gem0",391,16,.56f);Label((fragments%2)+"/2",407,16,Gold,.52f);
            }
            if(!nearDoorLabel && runTime<3.1f)Label(Shower?"유성우   /   공중 검격으로 유성을 베세요":TodayTitle,240,32,Teal,.49f);
            if(Boss){
                float w=202;
                Rect(138,247,w+2,4,Tint(Ink,.79f));
                Rect(139,248,w,2,Blue);
                Rect(139,248,w*bossLife/MaxLife,2,core>0?Teal:Pink);
                Rect(239.7f,247,.6f,4,Text);
                Icon("Diamond",133,249,.66f,Pink);Icon("Diamond",347,249,.66f,Pink);
                if(core>0){
                    Rect(139,252,w*core/CoreLength,.73f,Teal);
                    Label("별핵 노출    J",240,261,Teal,.5f);
                }else if(pattern==1&&tell>0 && WaveCount==2)Label("뿌리 파동 두 번    발판 위로!",240,260,Gold,.51f);
                else if(stars==0 && released>0 && runTime<7.5f)Label("공격 뒤에 풀린 별을 공중에서 베세요",240,260,Text,.5f);
            }else if(inside || UnderDoor || wardTime>0)VaultHud();else TravelHud();
        }
        void RoomView()
        {
            if(Boss)Back(stage);else if(inside)VaultSky();else Landscape();
            recoil=V(Mathf.Sin(runTime*131),Mathf.Cos(runTime*107))*shake;
            Atmosphere();
            recoil-=V(scroll,lift);
            if(Boss){
                foreach(var p in ledges)Icon("04_Ledge",p.x,229-p.y);
            }else Road();
            DrawFX(false);
            if(Boss)Shrine();else Enemies();
            if(Boss)StarEffects();else if(inside)VaultView();else RailView();
            foreach(var a in bolts){
                if(!a.friendly){
                    var back=a.pos-a.velocity*.08f;
                    LinkLine(a.pos.x,220-a.pos.y,back.x,220-back.y,Pink,1.44f);
                    Shine(a.pos.x,220-a.pos.y,.69f,Tint(Rose,.63f));
                }else Shine(a.pos.x,220-a.pos.y,.5f,Gold);
                Spark(a.pos.x,220-a.pos.y,.9f,a.friendly?Text:Pink);
            }
            MeteorView();KeeperView();DrawFX(true);recoil=Vector2.zero;
            Hud();
            if(crossing>0)Rect(0,0,480,270,Tint(Ink,.71f*crossing/.29f));
        }
    }
}