using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        static readonly string[] wings={"Wisp0","Wisp1","Wisp2","Wisp3"};
        void Landscape()
        {
            bool grove=stage==0;
            float t=scroll/(Width-480);
            Icon(grove?"Sky0":"Sky1",240,135);
            Icon(grove?"Sky1":"Sky0",240,135,1,Tint(White,t*t*.78f));
            float moon=363-scroll*.095f;
            float moonY=54+lift*.044f;
            Shine(moon,moonY,2.1f,Tint(Gold,.26f));
            if(Rule==SkyRule.Full)Icon("MoonCrown",moon,moonY,.74f,Tint(Pink,.73f));
            Icon("Moon"+(Mathf.RoundToInt(Current.age/29.53f*16)%16),moon,moonY,.95f,Rule==SkyRule.Full?Pink:Text);
            float whale=94+scroll*.097f+Mathf.Sin(clock*.52f)*9;
            Icon("02_Whale",whale,60+Mathf.Sin(clock*.87f)*4,.72f,Tint(White,.71f));
            for(int i=0;i<18;i++){
                float x=(i*131-scroll*.042f+960)%480;
                Spark(x,13+(i*33)%94,.28f+.14f*Mathf.Sin(i+clock*2),Sky);
            }
            for(int i=0;i<2;i++){
                Icon(grove?"Vista0":"Vista1",480+i*960-(scroll*.203f)%960,143+lift*.135f);
                Icon(grove?"Ridge0":"Ridge1",384+i*768-(scroll*.429f)%768,151+lift*.215f);
            }
            // Mid-ground landmarks move more slowly than the platforms and the rooted enemies.
            for(int i=-1;i<=7;i++){
                float x=50+i*354-scroll*.714f;
                if(x< -146||x>626)continue;
                float y=lift*.65f;
                if(i%3==1 || (!grove && i%2==0)){
                    Icon("Belfry",x-68,136+y,.92f,Tint(White,.87f));
                    Shine(x-68,87+y,.94f,Tint(Gold,.38f));
                }
                if((grove && i%3==1)||i==4||(!grove&&i==3)){
                    Draw(art["Falls"],x+49,60+y,Tint(White,.69f),1.13f,1.53f);
                    for(int k=0;k<15;k++){
                        float v=x+k*47%91+2,w=13+y+(runTime*(85+k%4*20)+k*102)%194;
                        Rect(v,w,.75f,9+k%9,Tint(Ice,.48f));
                    }
                }
                bool tree=grove?i%3!=2:i%3==2;
                // Continue the canopy past the highest camera crop.
                float baseY=(tree?228:229)+y,h=331;
                Draw(art[tree?"Cedar":"Archivolt"],x,baseY-h*.5f,Tint(White,.86f),i%2==0?-1:1,h/(tree?254:224));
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
                float x=80+i*160;
                Icon(stage==0?"Road0":"Road1",x,249);
                if(i%3==0){
                    Icon("Beacon",x+16,184,.95f);
                    Shine(x+16,168,1.08f,Tint(Gold,.38f+.14f*Beat));
                }
                Icon("Flora",x-40,205,.69f,stage==0?White:Sky,i%2==1);
                Icon("Flora",x+56,209,.49f,stage==0?White:Sky);
            }
            foreach(float x in thorns)if(Visible(x)){
                Shine(x,214,.71f,Tint(Rose,.4f));Icon("Thicket",x,207);
            }
            foreach(float x in springs)if(Visible(x)){
                Shine(x,214,1.35f,Tint(Teal,.47f));
                Icon("Slipstream",x,198-6*Beat,.64f,Tint(Teal,.79f));
                for(int k=0;k<10;k++){
                    float t=(runTime*(.7f+.13f*(k%5))+k*.38f)%1;
                    float u=x-29+k*13%58;
                    Rect(u,215-t*102,.75f,8,Tint(Teal,(1-t)*.8f));
                }
            }
            foreach(var p in ledges)if(Visible(p.x)){
                Icon(stage==0?"Step0":"Step1",p.x,234-p.y);
                Icon("Flora",p.x+19,211-p.y,.39f,Tint(stage==0?White:Sky,.8f));
            }
            foreach(var p in flowers)if(Visible(p.x)){
                float y=220-p.y-3*Beat;
                Shine(p.x,y,1,Tint(Pink,.53f));Icon("HeartBud",p.x,y,.79f);
                Icon("09_Heart",p.x,y-19,.65f);
            }
            if(inside)return;
            Portal(Door);
            if(Visible(Door.x)){
                float y=132-Door.y;
                Veil(Door.x,y,64,18,.78f);
                Label("W  숨은 길",Door.x,y,Teal,.55f);
            }
            if(Visible(Gate)){
                Icon("06_Gate",Gate,183);
                if(exitOpen){Shine(Gate,191,1.58f,Teal);Icon("Mark",Gate,137-4*Beat,1,Gold);}
            }
        }
        void RailView()
        {
            for(int i=0;i<pathsAt.Length;i++){
                if(!Visible(pathsAt[i].x,112))continue;
                bool done=traced[i];
                for(int j=0;j<3;j++){
                    var p=Node(i,j);float x=p.x,y=220-p.y;
                    if(j!=2){
                        var b=Node(i,j+1);
                        bool drawn=done||flying==i&&j<waypoint;
                        LinkLine(x,y,b.x,220-b.y,drawn?Gold:Tint(Sky,.6f),drawn?1:.61f);
                        float t=(runTime*1.68f)%1;
                        if(!drawn)Spark(Mathf.Lerp(x,b.x,t),220-Mathf.Lerp(p.y,b.y,t),.41f,Text);
                    }
                    if(done){Spark(x,y,.78f,Teal);continue;}
                    bool next=Riding?flying==i&&waypoint==j:j==0;
                    Shine(x,y,next?1.03f:.64f,Tint(next?Gold:Teal,next?.64f:.48f));
                    if(next)Icon("07_Star",x,y,.88f);else Icon(nodes[j],x,y,.71f);
                    if(next&&!Riding){
                        Icon("Diamond",x,y,2.05f+.18f*Beat,Tint(Gold,.8f));
                        if(Mathf.Abs(hero.x-x)<132){
                            Veil(x,y-24,grounded?64:22,17,.83f);
                            Label(grounded?"SPACE + J":"J",x,y-24,Text,.58f);
                        }
                    }
                }
            }
            if(pulse>0)StarPulse();
        }
        void TravelHud()
        {
            float x=16,y=250;
            for(int i=0;i<5;i++){
                float u=x+76*pathsAt[i].x/Width;
                Icon(traced[i]?"Gem1":"Diamond",u,y,.41f,traced[i]?White:Sky);
            }
            Rect(x,255,76,.67f,Tint(Sky,.48f));
            Rect(x,255,76*hero.x/Width,1,Teal);
            Spark(x+76*hero.x/Width,255,.56f,Text);
            if(exitOpen&&Gate-hero.x<245)Hint("오른쪽 문으로 이동   >");
            else if(gateNotice>0)Hint("<   금빛 별로 점프한 뒤  J");
            else if(!exitOpen&&hero.x>255 && hero.x<573)Hint("금빛 별에서  J    별길 하나를 이으면 문이 열립니다");
            else if(hero.x<255 && runTime<5)Hint("A D  이동     SPACE  점프     J  검격     K  돌진 베기");
            else if(!exitOpen&&hero.x>Width-430)Hint("금빛 별에서  SPACE + J");
            else if(stage==0&&hero.x>595&&hero.x<807)Hint("상승 기류를 타고  K    공중 돌진");
        }
    }
}