using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        string TravelHint()
        {
            if(Here==1)return hero.x<365?"SPACE 길게   /   분화구를 올라가세요":"우클릭 두 번   /   빛나는 끝별을 이으세요";
            if(Here==2&&cleared==0)return "빗줄기를 따라 호수로   >";
            if(Here==3&&cleared>=2)return "비가 멎었습니다   /   계곡으로   >";
            if(Here==4)return "상승 기류와 공중 대시로 계곡을 넘으세요";
            if(Here==5&&Storm)return "번개가 닿지 않는 발판 위로";
            if(Here==7)return "바람이 멎은 숲   /   마른 샘을 찾으세요";
            if(Here==8&&cleared==0)return "보랏빛 뿌리가 정령을 깨웁니다";
            if(Here==9)return "돌기둥을 지나 세계수 안으로   >";
            if(Here==11&&cleared<3)return "사슴 병사들의 진형을 돌파하세요";
            if(Here==12)return "기억의 회랑   /   마지막 파수대로   >";
            if(Here==14)return "생명의 나무 아래에서 쉬어 가세요";
            return "오른쪽으로 이동   /   전투 구역  "+cleared+" / "+Encounters;
        }
        // Blend scenery as it enters the camera, independently of discrete encounter boundaries.
        float Blend(int first,int last)
        {
            float x=scroll+240;
            float a=first==1||first==8?1:Mathf.InverseLerp(-180,180,x-regions[first].start);
            float b=last==7||last==14?1:Mathf.InverseLerp(180,-180,x-regions[last+1].start);
            return Mathf.Min(a,b);
        }
        void RegionSky()
        {
            if(stage==0){
                float rain=cleared<2?Blend(2,3):0;
                float lake=Blend(3,3);
                float wind=Blend(4,6);
                if(rain>0){
                    Rect(0,0,480,270,Tint(Hex(0x033f59),.35f*rain));
                    int n=36+(int)(Mathf.InverseLerp(780,1900,hero.x)*42);
                    for(int i=0;i<n;i++){
                        float y=Mathf.Repeat(runTime*(192+17*(i%6))+i*61,287)-15;
                        float x=Mathf.Repeat(i*73-scroll*.72f-y*.24f,492);
                        LinkLine(x,y,x-3,y+13,Tint(Ice,rain*(.21f+.06f*(i%4))),.78f);
                    }
                }
                if(lake>0){
                    Icon("Fjord",240,135,1,Tint(White,.8f*lake));
                    float y=174+lift*.61f;
                    Rect(0,y,480,96,Tint(Hex(0x145880),.72f*lake));
                    for(int i=0;i<41;i++){
                        float x=Mathf.Repeat(i*41-scroll*.38f+runTime*9,490)-5;
                        Rect(x,y+Mathf.Repeat(i*17,48),4+12*(.5f+.5f*Mathf.Sin(i+clock*2)),1,Tint(i%2==0?Ice:Teal,.49f*lake));
                    }
                    for(int i=0;i<2;i++)Icon("Falls",i==0?16:454,68+lift*.55f,1.04f,Tint(Ice,.71f*lake));
                }
                if(wind>0&&cleared<Encounters){
                    Rect(0,0,480,270,Tint(Here==5?Hex(0x381954):Hex(0x136c77),.23f*wind));
                    for(int j=0;j<22;j++){
                        float x=Mathf.Repeat(runTime*(120+j*7)-scroll*.39f+81*j,546)-52;
                        float y=54+j*37%161+Mathf.Sin(j+runTime*3)*11;
                        LinkLine(x,y,x+20+j%4*7,y-5,Tint(Ice,wind*(.16f+.1f*(j%4))),.75f);
                    }
                }
                float dusk=cleared==Encounters?Blend(5,7):Blend(7,7);
                if(dusk>0){
                    Rect(0,0,480,270,Tint(Hex(0x06091e),.69f*dusk));
                    Shine(hero.x-scroll,203-hero.y+lift,2.16f,Tint(Teal,.29f*dusk));
                }
            }else{
                float tree=Blend(8,8),cave=Blend(9,10),village=Blend(11,11),hall=Blend(12,12),guard=Blend(13,13),heart=Blend(14,14);
                if(tree>0){
                    Shine(361-scroll*.142f,95,4,Tint(Gold,.22f*tree));
                    Icon("Bloom",361-scroll*.142f,111+lift*.2f,1.18f,Tint(Ice,.78f*tree));
                }
                if(cave>0){
                    Icon("Ruins",240,135,1,Tint(White,.97f*cave));
                    Rect(0,0,480,270,Tint(Hex(0x100f29),.34f*cave));
                    for(int j=0;j<7;j++){
                        float x=Mathf.Repeat(j*87-scroll*.61f,609)-64;
                        Draw(art["Cedar"],x,11+lift*.38f-j*21%52,Tint(Blue,.96f*cave),.81f,-.87f);
                        float d=Mathf.Repeat(runTime*31+j*60,158);
                        Spark(x,d+55,.4f,Tint(Teal,cave*(1-d/158)));
                    }
                }
                if(village>0){
                    Rect(0,0,480,270,Tint(Hex(0x896041),.24f*village));
                    for(int j=0;j<5;j++){
                        float x=Mathf.Repeat(j*140-scroll*.53f,700)-100,y=160+lift*.6f;
                        Icon("Belfry",x,y+5,.85f,Tint(Ivory,village),j%2==0);
                        Icon("Lookout",x+42,y+36,.58f,Tint(Ivory,village));
                        Shine(x,y-40,1.33f,Tint(Gold,.41f*village));
                        Spark(x,y-40,.96f,Tint(Gold,village));
                    }
                }
                if(hall+guard>0){
                    Icon("Sanctum",240,135,1,Tint(White,(hall+guard)*.9f));
                    for(int j=0;j<5;j++){
                        float x=Mathf.Repeat(j*160-scroll*.68f,800)-160;
                        Icon("Archivolt",x,110+lift*.58f,1.22f,Tint(hall>guard?ChainColor:Gold,(hall+guard)*.74f));
                    }
                }
                if(heart>0){
                    Icon("01_Moonwood",240,135,1,Tint(White,heart));
                    Icon("Bloom",260+(6350-hero.x)*.13f,117+lift*.43f,1.52f,Tint(Ivory,.95f*heart));
                    Shine(250,110,3.88f,Tint(Gold,heart*.35f));
                }
            }
        }
        void RegionLandmarks()
        {
            if(stage==0){
                if(Visible(67)){
                    Draw(art["Ripple"],67,216,Gold,1.97f,.31f);
                    for(int j=-2;j<=2;j++)Draw(art["Shard"],67+23*j,212+4*(j%2),Teal,.7f,1.9f,67+j*17);
                    Shine(67,209,1.56f,Tint(Gold,.54f));
                }
                if(Here==2&&cleared<2)for(int i=0;i<11;i++){
                    float x=scroll+(i*137+61)%480;
                    float t=Mathf.Repeat(runTime*1.7f+i*.27f,1);
                    Draw(art["Ripple"],x,219-RoadHeight(x),Tint(Ice,.65f*(1-t)),.44f*t,.09f*t);
                }
                if(Storm&&strikeX>=0){
                    float charge=Mathf.Clamp01(lightningClock-2.65f),y=220-RoadHeight(strikeX);
                    Rect(strikeX-37,y-5,74,5,Tint(Rose,.42f+charge*.51f));
                    for(int j=-3;j<=3;j++)LinkLine(strikeX+j*10-3,y,strikeX+j*10+3,y-6,Pink,1);
                    float x=strikeX;
                    for(int j=1;j<=12;j++){
                        float u=strikeX+Mathf.Sin(4*j+Mathf.Floor(runTime*11))*13;
                        LinkLine(x,y-(j-1)*22,u,y-j*22,Tint(charge>.85f?Text:ChainColor,.39f+.6f*charge),.75f+1.2f*charge);
                        x=u;
                    }
                    Icon("Mark",strikeX,y-20-3*Beat,.88f,Pink);
                }
                if(Visible(5490,130)){
                    Draw(art["Ripple"],5490,216,Teal,3.72f,.4f);
                    if(cleared<Encounters)for(int j=0;j<3;j++){
                        float t=Mathf.Repeat(runTime*.59f+j/3f,1);
                        Draw(art["Ripple"],5490,212-133*t,Tint(Teal,.57f*(1-t)),1.55f+.9f*t,.36f);
                    }
                }
                if(Visible(Gate))for(int d=-1;d<=1;d+=2)
                    Icon("Archivolt",Gate+d*76,160,.54f,Tint(ChainColor,.59f),d==1);
            }else{
                if(Visible(2800,100))Icon("MoonCrown",2800,88,.86f,Tint(Gold,.54f));
                for(int i=0;i<3;i++){
                    float x=4660+i*229;
                    if(Visible(x,110)){
                        Icon("06_Gate",x,100,1.56f,ChainColor);
                        Icon(i==0?"02_Whale":i==1?"Guardian2":"Tree",x,97,i==2?.38f:.55f,Gold);
                        Spark(x,36,.88f,Gold);
                    }
                    x=5510+i*141;
                    if(Visible(x)){
                        float y=86-Mathf.Sin(i*1.57f)*29;
                        bool lit=cleared<Encounters||marksFade>(i+1)*.45f;
                        Icon("Diamond",x,y,1.26f,lit?Gold:PackEdge);
                        if(lit){Shine(x,y,1.35f,Gold);Spark(x,y,1.04f,White);}
                    }
                }
                if(Visible(6337)){
                    Icon(hearth[(int)(clock*11)%6],6337,147,.77f);
                    Shine(6337,156,1.66f,Tint(Gold,.58f));
                    Icon("Guardian2",6400,160,.65f,Ivory);
                }
            }
        }
    }
}
