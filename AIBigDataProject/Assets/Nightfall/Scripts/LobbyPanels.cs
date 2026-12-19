using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        bool Hit(float x,float y,float w,float h,Target target,int date=-1)
        {
            var area=new UnityEngine.Rect(x-w/2,y-h/2,w,h);
            hotspots.Add(new Hotspot{bounds=area,target=target,date=date});
            return area.Contains(pointer);
        }

        void Plate(float x,float y,float w,float h,Color edge,Color fill,float border=.65f)
        {
            Fill(x-w/2,y-h/2+2,w,h-4,edge);Fill(x-w/2+2,y-h/2,w-4,h,edge);
            Fill(x-w/2+border,y-h/2+2+border,w-2*border,h-4-2*border,fill);
            Fill(x-w/2+2+border,y-h/2+border,w-4-2*border,h-2*border,fill);
        }
        void Frame(float y,float w,float h)
        {
            Plate(320,y,w,h,Honey,Ink);
            Plate(320,y,w-5,h-5,Hex(0x766447),Hex(0x131a38),.5f);
        }
        void Button(float x,float y,float width,string text,Target to,bool primary=false)
        {
            bool hover=Hit(x,y,width,24,to);
            Color face=primary?(hover?Ivory:Honey):hover?Hex(0x383960):Hex(0x222b4c);
            Plate(x,y,width,24,primary||hover?Ivory:PanelEdge,face);
            if(primary)Stamp("Diamond",x-width/2+11,y,.6f,Ink);
            LText(text,x+(primary?4:0),y,primary?Ink:Ivory,.55f);
        }
        void CloseButton(float x,float y)
        {
            bool over=Hit(x,y,23,23,Target.Close);
            Plate(x,y,18,18,over?Honey:PanelEdge,Blue);
            Stroke(x-3,y-3,x+3,y+3,Ivory);Stroke(x-3,y+3,x+3,y-3,Ivory);
        }
        void Tool(float x,float width,Target to,string icon)
        {
            bool over=Hit(x,25,width,23,to);
            Plate(x,25,width,22,over?Honey:PanelEdge,over?Hex(0x333960):Blue);
            Stamp(icon,x-width/2+11,25,1,Honey);
            if(to==Target.Book)LText("관측 수첩",x+8,25,Ivory,.51f);
        }
        void Flag(int x,int y,string label,Target to)
        {
            bool hover=Hit(x,(y+278)/2,86,298-y,to);
            bool near=Nearby()==to;
            Plate(x,y,near?57:43,18,near||hover?Honey:PanelEdge,Ink);
            if(near){
                Plate(x-19,y,11,11,Ivory,Honey);
                LText("E",x-19,y,Ink,.52f);
            }
            LText(label,x+(near?7:0),y,near||hover?Honey:Ivory,.55f);
            Stamp("DownArrow",x,y+13+Beat,1,Ivory);
        }
        void KeyCap(float x,string key,string action,float w=13)
        {
            Plate(x+w/2,337,w,13,Hex(0xa1a6c0),Hex(0x1b213c));
            LText(key,x+w/2,337,Text,.43f);
            LText(action,x+w+5,337,Hex(0xdadcf0),.49f,false);
        }
        void LobbyTools()
        {
            bool over=Hit(94,29,168,36,Target.Scope);
            Stamp("MoonDial",33,30);Stamp(PhaseSprite(day),33,30,.24f);
            LText("00  고래등 관측소",55,23,over?Honey:Ivory,.86f,false);
            LText(NightDate(day),55,40,Text,.49f,false);
            Stamp("Diamond",103,40,.36f,Honey);LText(NightName(day),110,40,Honey,.49f,false);
            Tool(535,70,Target.Book,"Notes");
            Tool(585,22,Target.Sound,muted?"Muted":"Sound");
            Tool(612,22,Target.Screen,"Expand");
            bool whale=Hit(244,97,163,82,Target.Whale);
            float y=63+Beat*1.2f;
            Plate(272,y,22,12,whale?Honey:PanelEdge,Blue);
            for(int i=-1;i<=1;i++)Fill(271+i*4,y-1,2,2,Honey);
            Flag(128,164,"망원경",Target.Scope);
            Flag(349,202,"모닥불",Target.Fire);
            Flag(547,130,"땅으로",Target.Gate);
            KeyCap(562,"M","여정");
            KeyCap(58,"A","");KeyCap(75,"D","이동");KeyCap(120,"SPACE","점프 / 상호작용",35);
            KeyCap(240,"SHIFT","대시",34);KeyCap(315,"C","밤 고르기");KeyCap(397,"B","수첩");KeyCap(448,"ENTER","출발",35);KeyCap(515,"T","연습");
            if(toastLeft>0){
                Veil(240,223,295,26,1);LText(toast,320,297,Honey,.58f);
            }
        }

        string Benefit(int d)
        {
            switch(eventsByDay[d].name){
                case "합삭":return "별길로 시야 확장";
                case "상현":return "더 먼 별까지 검격";
                case "망":return "세 번째 검격 두 배";
                case "하현":return "뿌리 파동 두 번";
            }
            if(eventsByDay[d].zhr>0)return "유성 두 개로 체력 회복";
            switch(ordinaryRule){
                case SkyRule.Wind:return "이동과 대시 회복이 빨라짐";
                case SkyRule.Link:return "더 먼 별까지 검격";
                case SkyRule.Dark:return "별길로 시야 확장";
                case SkyRule.Full:return "세 번째 검격 두 배";
                default:return "뿌리 파동 두 번";
            }
        }
        void ScopeView()
        {
            Frame(245,506,166);
            Stroke(229,182,267,182,PanelEdge,.64f);Stroke(373,182,411,182,PanelEdge,.64f);
            LText("밤하늘 관측",320,182,Ivory,.82f);
            CloseButton(554,181);
            for(int i=0;i<3;i++){
                int d=forecast[i],x=175+145*i;
                bool active=d==day,over=Hit(x,248,138,63,Target.Date,d);
                Plate(x,248,138,63,active||over?Honey:Hex(0x536183),active?Hex(0x373252):Blue);
                if(active)Stamp("Diamond",x,216,.52f,Honey);
                Stamp(PhaseSprite(d),x-48,238,.36f);
                if(eventsByDay[d].zhr>0)Stamp("Comet",x-49,228,.54f);
                LText(NightDate(d)+"  "+weekdays[(d+2)%7],x-27,230,Sky,.46f,false);
                LText(NightName(d),x-27,245,active?Honey:Text,.52f,false);
                Fill(x-62,259,124,.5f,Tint(Sky,.4f));
                LText(Benefit(d),x,269,Teal,.49f);
            }
            for(int i=-1;i<=1;i+=2){
                int x=320+i*230;
                bool over=Hit(x,247,23,42,i<0?Target.Earlier:Target.Later);
                Plate(x,247,18,28,over?Honey:PanelEdge,Blue);
                LText(i<0?"<":">",x,247,Honey,.76f);
            }
            LText(Shower?"공중에서 유성 두 개를 베면 체력을 한 칸 회복해.":TodayRule,320,293,Text,.56f);
            Button(267,311,94,"달력 전체 보기",Target.Book);
            Button(375,311,110,"이 밤으로 정하기",Target.Accept,true);
        }

        void BookView()
        {
            Frame(180,504,276);CloseButton(552,61);
            LText("관측 수첩",88,68,Ivory,.84f,false);
            LText("천문 달력",198,68,Honey,.55f);
            Fill(174,78,48,.6f,Honey);
            bool over=Hit(288,68,110,20,Target.Coordinates);
            LText("TAB   별자리와 출처",288,68,over?Honey:Sky,.52f);
            Fill(338,93,.62f,202,Tint(Sky,.35f));
            LText("2026년 12월",88,101,Honey,.62f,false);
            for(int i=0;i<7;i++)LText(weekdays[i],103+i*33,121,Sky,.5f);
            for(int i=0;i<31;i++){
                int x=103+(i+2)%7*33,y=143+(i+2)/7*28;
                bool here=i==day,special=eventsByDay[i].name!=null;
                bool on=Hit(x,y,32,26,Target.Date,i);
                Plate(x,y,31,25,here||on?Honey:Blue,here?Hex(0x52415a):special?Hex(0x352e4b):Hex(0x1e2644));
                Stamp(PhaseSprite(i),x-7,y,.145f);
                LText((i+1).ToString(),x+6,y,special||here?Honey:Text,.48f);
                if(finishedNights.Contains(i))Point(x+11,y-8,.5f,Teal);
            }
            LText("금빛 날짜에 특별한 천문현상이 있어.",88,284,Honey,.49f,false);
            LText("돌아온 밤   "+finishedNights.Count+" / 31",88,299,Teal,.46f,false);
            Stamp(PhaseSprite(day),375,115,.43f);
            LText(NightDate(day)+"  "+weekdays[(day+2)%7],405,105,Text,.57f,false);
            LText(NightName(day),405,124,Honey,.68f,false);
            LText("월령 "+Current.age.ToString("0.0",Inv)+"일",356,151,Sky,.53f,false);
            LText(EventLine,356,168,Text,.51f,false);
            if(Shower)LText("ZHR "+EventToday.zhr,356,183,Teal,.48f,false);
            Fill(356,194,188,.57f,Tint(Sky,.41f));
            LText("숲에서 생기는 일",356,210,Honey,.62f,false);
            LText(TodayRule,356,230,Text,.5f,false);
            if(Shower)LText("공중에서 유성 두 개를 베면 체력 회복",356,246,Teal,.48f,false);
            Button(430,278,149,"이 밤으로 정하기",Target.Accept,true);
        }

        void Conversation()
        {
            Frame(263,430,119);CloseButton(516,222);
            bool camp=panel==Panel.Camp,quit=panel==Panel.Quit;
            LText(camp?"모닥불":quit?"별이 잠든 곳":"하늘고래",129,223,Honey,.69f,false);
            string first,second;
            if(camp){
                int next=WrapNight(day+1);
                first="불을 쬐며 다음 밤까지 쉴까?";
                second=NightDate(day)+"   >   "+NightDate(next)+(next==0?"    첫날로 돌아가":"");
            }else if(quit){
                first="타이틀로 돌아갈까요?";second="ESC   돌아가기";
            }else{
                first=Shower?"별지기야, 오늘은 별비가 쏟아지는 밤이야.":"별지기야, 오늘은 "+TodayTitle+".";
                second=Shower?"떨어지는 유성 두 개를 베면 체력을 회복할 수 있어.":TodayRule;
            }
            LText(first,129,250,Text,.64f,false);LText(second,129,271,Text,.6f,false);
            Button(329,300,89,"돌아가기",Target.Close);
            Button(450,300,127,camp?"다음 밤까지 쉬기":quit?"타이틀로":"망원경 보기",
                   camp?Target.Rest:quit?Target.Quit:Target.Scope,true);
        }
    }
}
