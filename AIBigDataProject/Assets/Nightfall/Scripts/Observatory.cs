using UnityEngine;
namespace Nightfall
{
    public sealed partial class NightGame
    {
        static readonly string[] meteors={"Meteor0","Meteor1","Meteor2","Meteor3"};
        static readonly string[] nodes={"Gem0","Gem1","Gem2"};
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
                if(i==MoonIndex(g)){
                    Shine(p.x,p.y,.72f,Tint(Gold,.72f));
                    Icon("07_Star",p.x,p.y,.73f,Gold);
                }else Icon("Gem1",p.x,p.y,.56f,active?White:Sky);
            }
        }
        void StarLedger()
        {
            int g=CalendarGift;
            Label("관측 수첩   /   "+names[g],240,26,Gold,.77f);
            Label("A D   별자리 전환      ·      월령에 따라 금빛 별이 달라집니다",240,47,Sky,.49f);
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
            Label("국제천문연맹   IAU   /   J2000   단위는 도",319,180,Sky,.47f);
            Label("동쪽은 왼쪽 · 북쪽은 위",121,198,Sky,.49f);
            Label("한국천문연구원  월별천문현상    /    "+DateStamp,240,219,Text,.54f);
            Label(page==Phase.Lobby?"TAB  달력으로      SPACE  이 밤으로 정하기":"TAB  달력으로      SPACE  이 밤에 출발",240,249,Gold,.59f);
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
                Label("ZHR "+EventToday.zhr+"    유성 검격 +3    두 개마다 체력 회복",182,144,Gold,.5f,false);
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
            Label("SPACE   이 밤에 출발     R   다른 밤     ESC   돌아가기",240,247,Text,.58f);
        }
        void Choices()
        {
            Back(stage,true);Rect(0,0,480,270,Tint(Ink,.85f));
            Veil(240,51,416,103,.66f);
            Label(stage==0?"한 별자리로 시작합니다":"두 번째 축복을 고르세요",240,22,Text,.74f);
            Label(DateStamp+"   /   "+TodayTitle,240,43,Gold,.54f);
            Label(Shower?EventLine+"    공중 검격으로 유성을 베세요":TodayRule,240,60,Teal,.54f);
            for(int i=0;i<2;i++){
                int x=152+176*i,g=(int)(i==0?candidate:alternate);
                bool active=choice==i;
                Veil(x,145,176,158,active?.77f:.52f);
                if(active){
                    Shine(x,117,2,Tint(Teal,.27f));Thread(x,207,110,Gold);
                }
                Icon(icons[g],x-42,87,.43f,active?White:Sky);
                Label((i+1)+"   "+names[g],x+14,87,active?Gold:Sky,.68f);
                Constellation(g,x,122,.49f,active);
                Label((stage==0||RouteAvailable((Gift)g)?"별길   ":"도안   ")+skills[g],x,155,RouteColor((Gift)g),.57f);
                Label("F  "+powers[g],x,174,active?Teal:Sky,.58f);
                Label(talents[g],x,191,active?Text:Sky,.55f);
            }
            Label(stage==0?"우클릭으로 두 점을 자유롭게 찍고   >   끝별을 골라 기술 발동":"축복과 F 즉시 적용    /    새 별길은 가방에서 증표 4개로 개방",240,224,Text,.54f);
            Label("1 / 2   바로 선택      A D   이동      SPACE / TAB   확정",240,248,Gold,.59f);
        }
        void Atmosphere()
        {
            if(Rule==SkyRule.Dark){
                // Only the scenery dims. Keep combat cues and silhouettes readable.
                int light=Boss?stars:Mathf.Min(3,paths+stars);
                float x=hero.x-scroll,y=220-hero.y+lift-16,r=151+light*29;
                Color shadow=Tint(Ink,.85f-light*.13f);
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
                if(!grounded&&Vector2.Distance(hero+V(0,16),p)<40)AttackMark(p.x+14,y);
            }
        }
    }
}
