using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        enum CoverPanel { Main, Options, Exit }
        CoverPanel cover;
        int menuIndex;
        bool showDamage=true;
        Vector2 menuPointer;
        static readonly string[] frontActions={"여정 시작","설정","종료"};
        static readonly string[] focusNames={"끄기","감속만","감속과 확대"};
        static readonly string[] lossActions={"다시 도전","다른 밤","관측소"};
        static readonly string[] exitActions={"돌아가기","게임 종료"};
        void ResetMenu()
        {
            cover=CoverPanel.Main;menuIndex=0;menuPointer=V(-999,-999);
        }
        void MenuLayout(int i,out float x,out float y,out float w)
        {
            if(cover==CoverPanel.Options){x=240;y=102+i*26;w=196;}
            else if(cover==CoverPanel.Exit){x=188+104*i;y=161;w=96;}
            else if(page==Phase.Lost){x=240+(i-1)*106;y=223;w=97;}
            else{x=240;y=156+30*i;w=132;}
        }
        int MenuCount=>cover==CoverPanel.Options?5:cover==CoverPanel.Exit?2:3;
        void MenuInput(Command c)
        {
            bool result=page==Phase.Lost;
            if(result&&elapsed<.65f)return;
            if(c.escape){
                if(cover!=CoverPanel.Main)ResetMenu();
                else if(result){stage=0;Set(Phase.Lobby);}
                else{cover=CoverPanel.Exit;menuIndex=0;}
                return;
            }
            if(result&&c.restart){Retry();return;}
            if(result&&c.data){ledger=false;Set(Phase.Almanac);return;}
            int direction=c.vertical!=0?c.vertical:c.select;
            if(direction!=0)menuIndex=(menuIndex+direction+MenuCount)%MenuCount;
            int hit=-1;
            if(c.pointerValid){
                for(int i=0;i<MenuCount;i++){
                    MenuLayout(i,out float x,out float y,out float w);
                    if(Mathf.Abs(c.pointer.x-x)<w/2&&Mathf.Abs(c.pointer.y-y)<11)hit=i;
                }
                if(hit>=0&&(c.attack||direction==0&&menuPointer.x>=0&&(c.pointer-menuPointer).sqrMagnitude>1))menuIndex=hit;
                menuPointer=c.pointer;
            }
            if(!(c.enter||c.jump||c.interact||c.attack&&hit>=0))return;
            Sound(chime,1.15f);
            if(result){
                if(menuIndex==0)Begin(day);
                else if(menuIndex==1)Retry();
                else{stage=0;Set(Phase.Lobby);}
            }else if(cover==CoverPanel.Options){
                switch(menuIndex){
                    case 0:focusMode=(focusMode+1)%3;break;
                    case 1:showDamage=!showDamage;break;
                    case 2:ToggleSound();break;
                    case 3:Screen.fullScreen=!Screen.fullScreen;break;
                    default:ResetMenu();break;
                }
            }else if(cover==CoverPanel.Exit){
                if(menuIndex==0)ResetMenu();
                else{
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying=false;
#else
                    Application.Quit();
#endif
                }
            }else if(menuIndex==0)Set(Phase.Lobby);
            else{cover=menuIndex==1?CoverPanel.Options:CoverPanel.Exit;menuIndex=0;}
        }
        string MenuCaption(int i)
        {
            if(page==Phase.Lost)return lossActions[i];
            if(cover==CoverPanel.Exit)return exitActions[i];
            if(cover==CoverPanel.Main)return frontActions[i];
            switch(i){
                case 0:return "끝별 조준     "+focusNames[focusMode];
                case 1:return "피해 표시     "+(showDamage?"켜짐":"꺼짐");
                case 2:return "소리     "+(muted?"꺼짐":"켜짐");
                case 3:return "화면     "+(Screen.fullScreen?"전체 화면":"창 모드");
                default:return "돌아가기";
            }
        }
        void DrawMenu()
        {
            for(int i=0;i<MenuCount;i++){
                MenuLayout(i,out float x,out float y,out float w);
                float l=x-w*.5f;
                bool hot=i==menuIndex;
                Color edge=hot?Gold:Hex(0x606f9c);
                Rect(l+3,y-11,w-6,23,Tint(Ink,.90f));Rect(l,y-8,w,17,Tint(Ink,.87f));
                Rect(l+3,y-11,w-6,1,edge);Rect(l+3,y+11,w-6,1,edge);
                Rect(l,y-8,1,17,edge);Rect(l+w-1,y-8,1,17,edge);
                for(int j=0;j<3;j++){
                    Rect(l+j,y-8-j,1,1,edge);Rect(l+w-1-j,y-8-j,1,1,edge);
                    Rect(l+j,y+8+j,1,1,edge);Rect(l+w-1-j,y+8+j,1,1,edge);
                }
                if(hot){
                    Rect(l+3,y-10,w-6,21,Tint(Gold,.105f));
                    Spark(l+11,y,.67f+.14f*Beat,Gold);Spark(l+w-11,y,.67f+.14f*Beat,Gold);
                }
                LitLabel(MenuCaption(i),x,y,hot?Gold:Sky,cover==CoverPanel.Options?.58f:.65f);
            }
        }
        void Opening()
        {
            float drift=Mathf.Sin(clock*.22f)*1.6f;
            Icon("FirstPromise",240+drift,135,.506f);
            for(int i=0;i<3;i++){
                float x=(i==0?192:i==1?249:281)+drift,y=i==0?59:i==1?24:51;
                float b=.5f+.5f*Mathf.Sin(clock*2.3f-i*1.56f);
                Shine(x,y,1.06f,Tint(Gold,.31f+.35f*b));Spark(x,y,.73f+.65f*b,Text);
            }
            for(int i=0;i<28;i++){
                float t=(i*.314f+clock*(.053f+.012f*(i%4)))%1;
                float x=5+i*131%470+Mathf.Sin(i+t*5)*8;
                float y=270-t*142;
                Spark(x,y,.28f+(i%3)*.075f,Tint(i%3==0?Gold:Ice,Mathf.Sin(t*Mathf.PI)*.8f));
            }
            for(int i=0;i<10;i++){
                float x=352+i*17%16+drift,y=112+(i*7+clock*23)%34;
                Rect(x,y,.65f,3,Tint(Ice,.23f));
            }
            if(cover==CoverPanel.Main){
                Veil(243,93,294,81,.87f);Veil(243,94,267,64,.68f);
                const string logo="별이잠든곳";
                for(int i=0;i<logo.Length;i++){
                    float x=240+(i-2)*33+(i<2?-10:i==4?10:0);
                    string glyph=logo[i].ToString();
                    Label(glyph,x+2,90,Ink,1.76f);
                    Label(glyph,x,89,Hex(0xac7351),1.76f);
                    Label(glyph,x,87,i==0?Gold:Ivory,1.76f);
                }
                Thread(240,111,166,Gold);
                LitLabel("W H E R E    S T A R S    S L E E P",240,122,Text,.48f);
                Veil(240,243,390,49,.81f);
                LitLabel("W S   선택      SPACE / TAB   결정",240,246,Text,.52f);
            }else{
                bool settings=cover==CoverPanel.Options;
                Rect(0,0,480,270,Tint(Ink,.6f));
                Box(121,settings?48:90,238,settings?174:103,PanelEdge);
                LitLabel(settings?"환경 설정":"여정을 마칠까요?",240,settings?70:117,Gold,.83f);
                Thread(240,settings?82:134,145,Teal);
            }
            DrawMenu();
        }

        string PlayClock=>((int)realPlay/60).ToString("00")+":"+((int)realPlay%60).ToString("00");
        void NightResult()
        {
            // Let the fatal impact register, then close the stage and show this run only.
            if(elapsed<.42f){
                RoomView();
                Rect(0,0,480,270,Tint(Ink,Mathf.Clamp01(elapsed/.42f)));
                return;
            }
            Icon("Evensong",240,135);
            Rect(0,0,480,270,Tint(Ink,.42f));
            for(int i=0;i<26;i++){
                float t=(i*.73f+elapsed*(.09f+i%4*.02f))%1;
                Spark(18+i*39%448,7+250*t,.31f+i%3*.08f,Tint(Gold,1-t));
            }
            Veil(240,35,308,87,.8f);
            var title=font.ResultTitle();
            Draw(title,241,32,Ink,2,2);
            Draw(title,240,31,Text,2,2);
            Thread(240,50,201,Gold);
            string place=inside?(stage==0?"고래의 샘":"달빛 금고"):AreaTitle(Here);
            LitLabel(NightDate(day)+"    /    "+place+(Boss?"":"    "+cleared+" / "+Encounters+" 구역 정화"),240,64,Gold,.57f);
            Rect(95,80,290,121,Tint(Ink,.86f));
            Thread(240,80,290,PanelEdge);Thread(240,201,290,PanelEdge);
            for(int j=0;j<2;j++)Rect(192+96*j,90,1,65,Tint(Sky,.2f));
            DrawStat(144,96,"전투 시간",PlayClock);
            DrawStat(240,96,"처치",defeated.ToString());
            DrawStat(336,96,"완성한 별자리",completedFigures.ToString());
            DrawStat(144,134,"총 피해",totalDamage.ToString());
            DrawStat(240,134,"최대 연속 적중",bestStreak+" HIT");
            DrawStat(336,134,"획득 장비",stash.Count.ToString());
            Rect(109,164,262,1,Tint(Sky,.2f));
            int count=0;
            for(int i=0;i<6;i++)if(RouteAvailable((Gift)i))count++;
            int slot=0;
            for(int i=0;i<6;i++)if(RouteAvailable((Gift)i)){
                float x=240+(slot++-(count-1)*.5f)*41;
                SignIcon(i,x,178,.43f,RouteColor((Gift)i));
                Label(names[i],x,192,Text,.44f);
            }
            DrawMenu();
            LitLabel("SPACE / TAB  선택     R  다른 밤     C  달력     ESC  관측소",240,249,Sky,.5f);
            Rect(0,0,480,270,Tint(Ink,Mathf.Clamp01(1-(elapsed-.42f)*4)));
        }
        void DrawStat(float x,float y,string caption,string value)
        {
            Label(caption,x,y,Sky,.51f);Label(value,x,y+15,Text,.72f);
        }
    }
}
