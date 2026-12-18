using UnityEngine;
namespace Nightfall
{
    public sealed partial class NightGame
    {
        static readonly string[] meteors={"Meteor0","Meteor1","Meteor2","Meteor3"};
        static readonly string[] nodes={"Gem0","Gem1","Gem2"};
        static readonly string[] stepNames={"1","2","3"};
        Vector2 MapPoint(int g,int i,float x,float y,float size)
        {
            var p=chart[g,i].offset;
            return V(x+p.x*size,y-p.y*size);
        }
        void Constellation(int g,float x,float y,float size,bool active)
        {
            for(int i=1;i<3;i++){
                var a=MapPoint(g,i-1,x,y,size);var b=MapPoint(g,i,x,y,size);
                LinkLine(a.x,a.y,b.x,b.y,active?Gold:Sky,.65f);
                if(active){
                    var p=Vector2.Lerp(a,b,(clock*.74f)%1);
                    Spark(p.x,p.y,.45f,White);
                }
            }
            for(int i=0;i<3;i++){
                var p=MapPoint(g,i,x,y,size);
                Shine(p.x,p.y,.44f,Tint(Teal,.53f));
                Icon(nodes[i],p.x,p.y,.48f,active?White:Sky);
                Label(stepNames[i],p.x+(p.x>x?9:-9),p.y,active?Text:Sky,.48f);
            }
        }
        void StarLedger()
        {
            int g=CalendarGift;
            Label("관측 수첩   /   "+names[g],240,26,Gold,.77f);
            Label("A D   별자리 전환      ·      대표 별 세 개의 연결 순서는 게임 규칙",240,47,Sky,.49f);
            Icon("Compass",121,124,1.34f,Tint(White,.57f));
            Constellation(g,121,124,.89f,true);
            Label("이름",212,77,Sky,.55f,false);Label("적경",324,77,Sky,.55f);Label("적위",405,77,Sky,.55f);
            Rect(204,87,230,.5f,Tint(Sky,.5f));
            for(int i=0;i<3;i++){
                float y=104+25*i;
                var s=chart[g,i];
                Icon(nodes[i],201,y,.47f);
                Label(s.name,212,y,Text,.53f,false);
                Label(s.ra.ToString("0.000",Inv),324,y,Teal,.58f);
                Label(s.dec.ToString("0.000",Inv),405,y,Teal,.58f);
            }
            Label("국제천문연맹   IAU WGSN  1   /   J2000   단위는 도",319,180,Sky,.47f);
            Label("동쪽은 왼쪽 · 북쪽은 위",121,198,Sky,.49f);
            Label("한국천문연구원  월별천문현상    /    "+DateStamp,240,219,Text,.54f);
            Label(page==Phase.Title?"TAB  달력으로      ENTER  이 밤으로 정하기":
                "TAB  달력으로      ENTER  이 밤에 출발",240,249,Gold,.59f);
        }
        void CalendarScreen()
        {
            Icon("Fjord",240,135);Rect(0,0,480,270,Tint(Ink,.91f));
            Veil(342,85,358,256,.72f);
            if(ledger){StarLedger();return;}
            Label("별지기의 달력",240,24,Text,.82f);
            Label("한국천문연구원   ·   2026년 12월 월별천문현상",240,43,Sky,.5f);
            int m=Mathf.RoundToInt(Current.age/29.53f*16)%16;
            Shine(102,110,2.8f,Tint(Rule==SkyRule.Full?Pink:Teal,.33f));
            Icon("Compass",102,110,1.06f);
            Icon("Moon"+m,102,110,1.23f,Rule==SkyRule.Full?Pink:Text);
            Label(DateStamp,182,73,Gold,.69f,false);
            Label(EventLine,182,98,Text,.64f,false);
            Label(TodayTitle+"   /   "+TodayRule,182,121,Teal,.53f,false);
            if(Shower){
                Label("ZHR "+EventToday.zhr+"    공중에서 유성 두 개를 베면 체력 회복",182,144,Gold,.5f,false);
            }else{
                int a=Band(Current.age);
                Label("첫 축복    "+names[a]+"   /   "+names[(a+1)%3],182,144,Sky,.55f,false);
            }
            Rect(45,184,390,.5f,Tint(Sky,.47f));
            for(int i=0;i<31;i++){
                float x=45+i*13;
                bool special=eventsByDay[i].name!=null;
                if(day==i){Shine(x,184,.8f,Tint(Gold,.49f));Icon("Diamond",x,184,.95f,Gold);Spark(x,184,.52f,Text);}
                else if(special)Icon(eventsByDay[i].zhr>0?"Gem0":"Gem1",x,184,.51f);
                else Rect(x,182,1,4,Tint(Sky,.71f));
                if(i%5==0||i==day&&i%5>1&&i%5<4)Label((i+1).ToString(),x,200,i==day?Gold:Sky,.46f);
            }
            Label("A D   날짜 이동       W S   천문현상 이동       TAB   관측 수첩",240,222,Sky,.53f);
            Label("ENTER   이 밤에 출발       ESC   돌아가기",240,247,Text,.62f);
        }
        void Choices()
        {
            Back(stage,true);Rect(0,0,480,270,Tint(Ink,.85f));
            Veil(240,51,416,103,.66f);
            Label(stage==0?"첫 별자리를 고르세요":"두 번째 별자리를 고르세요",240,22,Text,.74f);
            Label(DateStamp+"   /   "+TodayTitle,240,43,Gold,.54f);
            Label(Shower?EventLine+"    공중 검격으로 유성을 베세요":TodayRule,240,60,Teal,.54f);
            for(int i=0;i<2;i++){
                int x=152+176*i,g=(int)(i==0?candidate:alternate);
                bool active=choice==i;
                Veil(x,145,176,158,active?.77f:.52f);
                if(active){
                    Shine(x,117,2,Tint(Teal,.27f));Thread(x,207,110,Gold);
                }
                Icon(icons[g],x-42,90,.43f,active?White:Sky);
                Label(names[g],x+9,90,active?Gold:Sky,.73f);
                Constellation(g,x,134,.52f,active);
                Label(powers[g],x,173,active?Teal:Sky,.6f);
                Label(talents[g],x,190,active?Text:Sky,.56f);
            }
            Label("금빛 별로 점프한 뒤 J로 별길을 타세요",240,224,Text,.54f);
            Label("A D   선택      ENTER   확정",240,248,Gold,.63f);
        }
        void Atmosphere()
        {
            if(Rule==SkyRule.Dark){
                // Only the scenery dims. Keep combat cues and silhouettes readable.
                float x=hero.x-scroll,y=220-hero.y+lift-16,r=151+stars*29;
                Color shadow=Tint(Ink,.85f-stars*.13f);
                Icon("Umbra",x,y,r/192,shadow);
                Rect(0,0,x-r,270,shadow);Rect(x+r,0,480-x-r,270,shadow);
                Rect(x-r,0,2*r,y-r,shadow);Rect(x-r,y+r,2*r,270-y-r,shadow);
                Shine(x,y,1.54f,Tint(Teal,.24f));
            }
            if(Shower){
                for(int i=0;i<(EventToday.zhr>100?6:3);i++){
                    float t=(runTime*.91f+i*.79f)%1.9f;
                    if(t>=1)continue;
                    Icon("Comet",83+i*79-t*114,28+((19*i)%43)+t*32,.66f,Tint(Sky,Mathf.Sin(t*Mathf.PI)*.8f));
                }
            }
        }
        void MeteorView()
        {
            if(!Falling)return;
            float x=fallX,t=1-Mathf.Max(0,fallClock-Fall)/Warning;
            Rect(x-18,216,36,3,Tint(Rose,.33f+t*.48f));
            LinkLine(x+69,210-fallHeight,x,210,Tint(Gold,.18f+.3f*t),.72f);
            Draw(art["Ripple"],x,218,Pink,.63f,.11f);
            Vector2 p=CometPos;
            float y=220-p.y;
            Shine(p.x,y,1.15f,Tint(Gold,.64f));
            if(fallClock>Fall){
                Icon("Gem0",p.x,y,.88f);Spark(p.x,y,.46f+Beat,Text);
            }else{
                Draw(art[meteors[(int)(runTime*16)%4]],p.x+8,y-24,White,.78f,.78f,-19);
                if(!grounded&&Vector2.Distance(hero+V(0,16),p)<40)Label("J",p.x+14,y,Text,.62f);
            }
        }
    }
}
