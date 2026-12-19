using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        void Landscape()
        {
            bool grove=stage==0;
            float t=scroll/(Width-480);
            Icon(grove?"Sky0":"Sky1",240,135);
            Icon(grove?"Sky1":"Sky0",240,135,1,Tint(White,t*t*.78f));
            float moon=363-scroll*.035f;
            float moonY=54+lift*.044f;
            Shine(moon,moonY,2.1f,Tint(Gold,.26f));
            if(Rule==SkyRule.Full)Icon("MoonCrown",moon,moonY,.74f,Tint(Pink,.73f));
            Icon("Moon"+(Mathf.RoundToInt(Current.age/29.53f*16)%16),moon,moonY,.95f,Rule==SkyRule.Full?Pink:Text);
            float whale=94+scroll*.045f+Mathf.Sin(runTime*.52f)*12;
            Icon("02_Whale",whale,60+Mathf.Sin(runTime*.87f)*5,.72f,Tint(White,.71f));
            for(int i=0;i<18;i++){
                float x=(i*131-scroll*.042f+960)%480;
                Spark(x,13+(i*33)%94,.28f+.14f*Mathf.Sin(i+clock*2),Sky);
            }
            for(int i=0;i<2;i++){
                Icon(grove?"Vista0":"Vista1",480+i*960-Mathf.Repeat(scroll*.203f+runTime*2.5f,960),143+lift*.135f+Mathf.Sin(runTime*.48f)*1.8f);
                Icon(grove?"Ridge0":"Ridge1",384+i*768-(scroll*.429f)%768,151+lift*.215f);
            }
            NightBreeze(runTime,scroll,grove);
            // Mid-ground landmarks move more slowly than the platforms and the rooted enemies.
            int start=Mathf.FloorToInt(scroll*.714f/354)-1;
            for(int i=start;i<=start+4;i++){
                float x=50+i*354-scroll*.714f;
                if(x< -146||x>626)continue;
                float y=lift*.65f;
                if(i%3==1 || (!grove && i%2==0)){
                    Icon("Belfry",x-68,136+y,.92f,Tint(White,.87f));
                    Shine(x-68,87+y,.94f,Tint(Gold,.38f+.17f*Mathf.Sin(runTime*2+i)));
                }
                if((grove&&i%3==1&&Here<5&&cleared<2)||Here==11&&i%3==1){
                    Draw(art["Falls"],x+49,60+y,Tint(White,.69f),1.13f,1.53f);
                    for(int k=0;k<15;k++){
                        float v=x+k*47%91+2,w=13+y+(runTime*(85+k%4*20)+k*102)%194;
                        Rect(v,w,.75f,9+k%9,Tint(Ice,.48f));
                    }
                }
                bool tree=grove?i%3!=2:i%3==2;
                // Continue the canopy past the highest camera crop.
                float baseY=(tree?228:229)+y,h=331;
                float angle=tree?.88f*Mathf.Sin(runTime*1.36f+i*2.7f):0;
                Draw(art[tree?"Cedar":"Archivolt"],x-angle*2.89f,baseY-h*.5f,Tint(White,.86f),i%2==0?-1:1,h/(tree?254:224),angle);
            }
            for(int i=0;i<31;i++){
                float x=(i*131-(scroll*.88f+runTime*7)%514+514)%514-14;
                Rect(x,132+i*49%82+Mathf.Sin(i+clock*1.2f)*7,.86f,.86f,Tint(i%2==0?Teal:Gold,.44f+.34f*Mathf.Sin(clock+i)));
            }
        }
        void Road()
        {
            int left=Mathf.FloorToInt(scroll/160);
            for(int i=left-1;i<=left+4;i++){
                float x=80+i*160,h=RoadHeight(x);
                if(h>0)Rect(x-80,248-h,160,h+31,Ink);
                if(h>RoadHeight(x-160))Icon("Chevron",x-68,203-h,.77f,Teal);
                if(!training)Icon(stage==0?"Road0":"Road1",x,249-h);
                if(!training&&i%3==0){
                    Icon("Beacon",x+16,184-h,.95f);
                    Shine(x+16,168-h,1.08f,Tint(Gold,.38f+.14f*Beat));
                }
                if(!training)Sway("Flora",x-40,205-h,.69f,15,6*Mathf.Sin(runTime*2.64f+i),stage==0?White:Sky,i%2==1);
                if(!training)Sway("Flora",x+56,209-h,.49f,11,5*Mathf.Sin(runTime*2.5f+i+1),stage==0?White:Sky);
            }
            foreach(float x in springs)if(Visible(x)&&SpringLive(x)){
                float h=RoadHeight(x);
                Shine(x,214-h,1.35f,Tint(Teal,.47f));
                Icon("Slipstream",x,198-h-6*Beat,.64f,Tint(Teal,.79f));
                for(int k=0;k<10;k++){
                    float t=(runTime*(.7f+.13f*(k%5))+k*.38f)%1;
                    float u=x-29+k*13%58;
                    Rect(u,215-h-t*102,.75f,8,Tint(Teal,(1-t)*.8f));
                }
            }
            foreach(var p in ledges)if(Visible(p.x)){
                Icon(stage==0?"Step0":"Step1",p.x,234-p.y);
                Sway("Flora",p.x+19,211-p.y,.39f,9,5*Mathf.Sin(runTime*2+p.x),Tint(stage==0?White:Sky,.8f));
            }
            foreach(var p in flowers)if(Visible(p.x)){
                float y=220-p.y-3*Beat;
                Shine(p.x,y,1,Tint(Pink,.53f));Icon("HeartBud",p.x,y,.79f);
                Icon("09_Heart",p.x,y-19,.65f);
            }
        }
        void RoadSignals()
        {
            RegionLandmarks();
            ArenaView();
            Portal(Door);
            if(!InWave&&Door.x-scroll>52&&Door.x-scroll<428){
                float y=Mathf.Max(64-lift,132-Door.y);
                Veil(Door.x,y,94,18,.78f);
                Label("SPACE  숨은 길",Door.x,y,Teal,.55f);
            }
            if(Visible(Gate)){
                if(stage==0){
                    Draw(art["Ripple"],Gate,218,ChainColor,1.65f,.34f);
                    Draw(art["Ripple"],Gate,215-7*Beat,Teal,1.27f,.25f);
                    Rect(Gate-30,218,60,52,Ink);
                    for(int i=0;i<7;i++)Spark(Gate-24+i*8,203+(runTime*18+i*7)%63,.5f,Gold);
                }else Icon("06_Gate",Gate,183);
                if(exitOpen){Shine(Gate,191,1.58f,Teal);Icon("Mark",Gate,137-4*Beat,1,Gold);}
            }
        }
        void ChartView()
        {
            if(Cooling||Boss&&coreRoute&&stars==3){
                if(pulse>0)StarPulse();
                return;
            }
            if(released==0&&!aiming)return;
            Color ink=CanFinish?RouteColor(route):Teal;
            if(HasTrail){
                for(int i=0;i<stars;i++){
                    Vector2 p=points[i];
                    if(i!=0)LinkLine(points[i-1].x,220-points[i-1].y,p.x,220-p.y,Tint(ink,.89f),1.45f);
                    Spark(p.x,220-p.y,.98f,White);
                }
            }
            if(ShowingTargets){
                var from=points[stars-1];
                for(int i=0;i<6;i++){
                    if(!GuideOpen(i))continue;
                    Vector2 p=tips[i];
                    bool chosen=hoverGuide==i;
                    var c=RouteColor((Gift)i);
                    LinkLine(from.x,220-from.y,p.x,220-p.y,Tint(Ink,.83f),chosen?3.9f:2.9f);
                    LinkLine(from.x,220-from.y,p.x,220-p.y,chosen?White:Tint(c,.93f),chosen?1.85f:1.13f);
                    var trail=Vector2.Lerp(from,p,Mathf.Repeat(clock*1.85f,.96f));
                    Spark(trail.x,220-trail.y,chosen?.79f:.57f,White);
                }
            }
            if(aiming&&!freeAim&&hoverGuide<0){
                if(pulse>0)StarPulse();
                return;
            }
            if(aiming||Riding||cutQueue>=0){
                bool free=aiming?freeAim:stars<2;
                Vector2 p=aiming?(free?StepPoint(quickAim):tips[hoverGuide]):points[target>=0?target:cutQueue];
                if(aiming&&!free)RoutePreview(p);
                if(aiming&&secondAim){
                    var a=points[0];
                    for(int j=1;j<11;j++){
                        var dot=Vector2.Lerp(a,p,j/11f);
                        Rect(dot.x-1,219-dot.y,2,2,Tint(Teal,.8f));
                    }
                }
                LinkLine(hero.x,204-hero.y,p.x,220-p.y,Tint(White,.94f),1.06f);
                for(int j=1;j<=4;j++){
                    var q=Vector2.Lerp(hero+V(0,16),p,(j*.22f+clock*1.6f)%1);
                    Spark(q.x,220-q.y,.41f,White);
                }
                if(free){Shine(p.x,220-p.y,1.1f,Teal);Icon("07_Star",p.x,220-p.y,.87f);}
                if(aiming&&free){
                    float x=Mathf.Clamp(p.x,scroll+54,scroll+426),y=220-p.y;
                    float ty=y+lift<97?y+24:y-30;
                    Veil(x,ty,116,24,.92f);
                    LitLabel(secondAim?"두 번째 별":"첫 별  발도",x,ty,White,.53f);
                }
            }
            if(pulse>0)StarPulse();
        }
        void TravelHud()
        {
            int box=NearbyChest;
            if(box>=0)Hint("SPACE / TAB / E   "+chestNames[(int)ChestAt(box)]+" 열기");
            else if(exitOpen && AtGate)Hint(stage==0?"SPACE / TAB / E   마른 샘으로 내려가기":"SPACE / TAB / E   왕사슴에게");
            else if(!InWave&&cleared>0&&WaitingChest(cleared-1)&&Mathf.Abs(hero.x-ChestX(cleared-1))<260)
                Hint(Mathf.Abs(hero.x-ChestX(cleared-1))<43?"아래에 보상 상자   /   S + SPACE":hero.x>ChestX(cleared-1)?"<   보상 상자":"보상 상자   >");
            else if(exitOpen&&Gate-hero.x<245)Hint(stage==0?"마른 샘으로 이동   >":"오른쪽 문으로 이동   >");
            else if(Cooling)Hint("공중 검격 적중 또는 정밀 회피로 별길 즉시 회복");
            else if(aiming&&freeAim&&!secondAim)Hint("놓으면 발도   /   적을 관통하며 이동");
            else if(Middle&&CanFinish)Hint(hoverGuide>=0?"2 / 3    "+names[hoverGuide]+"   /   "+skillTips[hoverGuide]:
                "2 / 3   빛나는 끝별을 겨누고 우클릭   /   CTRL 새로 시작");
            else if(Middle&&HasPair)Hint("이을 수 있는 별이 없어요   /   우클릭 새로 시작");
            else if(Middle)Hint("1 / 3   원하는 위치에 우클릭으로 두 번째 별 놓기");
            else if(cleared==Encounters&&!exitOpen)Hint("별 세 개를 이어 문을 여세요");
            else if(Storm&&strikeX>=0)Hint("번개   /   빛나는 바닥에서 벗어나세요");
            else if(InWave)Hint("우클릭 발도   /   세 별을 이어 기술 발동");
            else if(hero.x<255&&runTime<5)Hint("A D 이동   SPACE 점프   좌클릭 검격   SHIFT 대시");
            else if(!inside)Hint(TravelHint());
        }
    }
}
