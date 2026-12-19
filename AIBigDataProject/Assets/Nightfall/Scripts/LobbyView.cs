using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        static readonly Color Honey=Hex(0xffdb8c),Ivory=Hex(0xfff3ce),PanelEdge=Hex(0xb3a483);
        static readonly string[] hearth={"Hearth0","Hearth1","Hearth2","Hearth3","Hearth4","Hearth5"};
        static readonly string[] moonPhases=MoonSprites();
        static string[] MoonSprites()
        {
            var names=new string[32];
            for(int i=0;i<names.Length;i++)names[i]="Luna"+i;
            return names;
        }
        static readonly Vector2[] skyPoints={V(91,98),V(120,83),V(145,88),V(158,67),V(180,62),V(203,38)};
        static readonly Vector2[] lights={V(17,132),V(19,173),V(47,173),V(19,231),V(47,231),
            V(84,202),V(520,135),V(580,111),V(108,237),V(216,237),V(457,237)};
        static readonly Vector2[] cometStarts={V(348,35),V(492,36),V(266,11),V(614,45),V(187,43),V(392,-9)};
        const float S=LobbyScale;
        string PhaseSprite(int d)=>moonPhases[Mathf.RoundToInt(nights[d].age/29.53f*32)%32];
        static string NightDate(int d)=>"12월 "+(d+1)+"일";
        string NightName(int d)
        {
            string e=eventsByDay[d].name;
            if(e==null)return d==day?TodayTitle:nightNames[(int)ordinaryRule];
            if(e=="망")return "보름달";
            return e.Replace(" 극대기","");
        }
        void Stamp(string key,float x,float y,float scale=1,Color? color=null)
            =>Icon(key,x*S,y*S,scale*S,color);
        void Glow(float x,float y,float r,Color color,float opacity)
            =>Stamp("Halo",x,y,r/64,Tint(color,opacity));
        void Point(float x,float y,float size,Color color)=>Spark(x*S,y*S,size*S,color);
        void Stroke(float x,float y,float u,float v,Color color,float thickness=1)
            =>LinkLine(x*S,y*S,u*S,v*S,color,thickness*S);
        void LText(string text,float x,float y,Color c,float size=.58f,bool center=true)
            =>Label(text,x*S,y*S,c,Mathf.Max(.5f,size)*S,center);
        void Fill(float x,float y,float w,float h,Color color)=>Rect(x*S,y*S,w*S,h*S,color);

        void LobbySky()
        {
            Stamp("Dusk",320,180);
            Color sky=Rule==SkyRule.Full?Hex(0xb72f3b):Rule==SkyRule.Dark?Hex(0x060722):
                Rule==SkyRule.Link?Hex(0x05899a):Rule==SkyRule.Echo?Hex(0x562696):Blue;
            if(Rule!=SkyRule.Wind)Fill(0,0,640,260,Tint(sky,Rule==SkyRule.Dark?.49f:.21f));
            for(int i=1;i<skyPoints.Length;i++){
                var a=skyPoints[i-1];var b=skyPoints[i];
                Stroke(a.x,a.y,b.x,b.y,Tint(Sky,.39f),.62f);
                Glow(b.x,b.y,8,Ice,.41f);Point(b.x,b.y,.52f,Ice);
            }
            for(int i=0;i<74;i++){
                float x=7+(i*257)%628,y=4+(i*163)%134;
                var c=Tint(i%3==0?Honey:Ice,.47f+.38f*Mathf.Sin(clock*1.92f+i));
                if(i%4==1)Point(x,y,.53f,c);else Fill(x,y,1,1,c);
            }

            bool red=Rule==SkyRule.Full;
            Glow(428,80,126,red?Hex(0xff8763):Hex(0x64d9ff),Rule==SkyRule.Dark?.25f:.62f);
            Glow(428,80,76,red?Pink:Ice,.41f);
            Stamp(PhaseSprite(day),428,80,1,red?Hex(0xffb181):White);
            if(Rule!=SkyRule.Dark)Glow(451,95,44,Ivory,.4f);

            if(Shower)for(int i=0;i<(EventToday.zhr>=100?6:2);i++){
                float t=(clock*(.16f+i*.012f)+.49f+i*.334f+i*i*.047f)%1;
                float x=cometStarts[i].x-t*168,y=cometStarts[i].y+t*76;
                Color lit=Tint(Ice,Mathf.Min(1,Mathf.Sin(t*Mathf.PI)*3));
                Draw(art["Comet"],(x+27)*S,(y-11)*S,lit,S*1.1f,S,10);
                Glow(x,y,13,Ice,.65f*lit.a);Point(x,y,.5f,lit);
            }
            Stamp("Valley",320,180);
            for(int i=0;i<28;i++)
                Fill(307+i*67%113+4*Mathf.Sin(clock+i),219+i*17%58,1+i%9,.7f,Tint(Ivory,.42f));
            float wx=241+12*Mathf.Sin(clock*.24f),wy=100+4*Mathf.Sin(clock*.98f);
            Glow(wx,wy,86,Hex(0x569aff),.25f);
            Stamp("02_Whale",wx,wy,1.07f);
            for(int i=0;i<5;i++){
                float x=wx-9+i*7,y=wy-8-(i==2?11:i%2*6);
                Fill(x,y,1,2,Honey);Glow(x,y,6,Honey,.42f);
            }
            Glow(wx+55,wy+19,10,Teal,.5f);
        }
        void LobbyTerrace()
        {
            Stamp("Woods",320,180);Sway("SideTree",556*S,148*S,S,88,.9f*Mathf.Sin(clock*1.29f),White);
            Stamp("LookoutTower",39,159);
            Stamp("Terrace",320,288);
            foreach(var p in lights){
                Glow(p.x,p.y,30,Hex(0xff862f),.37f+.07f*Mathf.Sin(clock*2+p.x));
                Glow(p.x,p.y,13,Honey,.32f);
            }
            Stamp("Telescope",130,234);
            Glow(162,202,20,Ice,.52f);Point(161,199,.7f+.2f*Beat,White);
            Glow(349,267,62,Hex(0xff7624),.58f+.06f*Mathf.Sin(clock*8));
            Stamp(hearth[(int)(clock*11)%6],349,256);
            Glow(349,264,22,Gold,.5f);
            for(int i=0;i<18;i++){
                float v=(clock*(i%5+12)+i*11)%51;
                Fill(349+Mathf.Sin(clock*1.7f+i)*(v+15)/4,267-v,1,i%4==2?2:1,i%3==0?Honey:Hex(0xff954e));
            }
            Stamp("PortalLight",547,228);
            for(int i=0;i<21;i++)
                Fill(521+i*17%53,277-(i*13+clock*11)%76,.85f,i%5==0?8:1,Tint(Ice,.58f));
            Stamp("Compass",547,223,.54f);
            Stamp("Gem1",547,222+Beat*2);Point(547,222+Beat*2,.51f,White);
            Glow(547,240,77,Hex(0x12e9ee),.31f);
            Stamp("StarGate",547,217.5f);
            Glow(547,171,14,Ice,.53f);Glow(547,274,57,Teal,.4f);
            for(int i=0;i<Mathf.Min(12,finishedNights.Count);i++)
                Stamp("HeartBud",195+i*11,271-Mathf.Sin(i)*4,.6f);
            for(int i=0;i<43;i++){
                float x=i*647%637+5*Mathf.Sin(clock*.45f+i),y=284-i*63%76+4*Mathf.Sin(clock*.74f+i);
                Color c=i%3==0?Honey:Teal;
                float a=.56f+.4f*Mathf.Sin(clock*2+i);
                Glow(x,y,7,c,a*.68f);Fill(x,y,1,1,Tint(c,a));
                if(i%7==0)Point(x,y,.32f,Tint(Ivory,a));
            }
            float py=GroundY-lobbyHeight;
            int frame=dashLeft>0?56+(int)(clock*34)%6:lobbyHeight>0?(jumpSpeed>0?18:21):
                Mathf.Abs(walkSpeed)>12?8+(int)walkFrame%8:(int)(clock*8)%8;
            if(dashLeft>0)for(int i=3;i>0;i--)
                Draw(keeper[58],(lobbyX-facingLobby*i*12)*S,py*S,Tint(Teal,.29f/i),facingLobby*1.07f,1.07f);
            Draw(keeper[frame],lobbyX*S,py*S,White,facingLobby*1.07f,1.07f);
            float u=lobbyX-24+Mathf.Sin(clock*1.2f)*4,vv=py-43+4*Beat;
            Glow(u,vv,23,Teal,.53f);Stamp("Guide",u,vv,.8f);
            Stamp("DuskFade",320,180);
        }

        void ObservatoryLobby()
        {
            hotspots.Clear();
            if(panel==Panel.Route){JourneyMap(true);return;}
            LobbySky();LobbyTerrace();
            if(panel==Panel.Home){LobbyTools();return;}
            if(panel==Panel.Coordinates){
                Fill(0,0,640,360,Tint(Ink,.94f));
                StarLedger();CloseButton(608,28);
                Hit(204,332,135,30,Target.Book);Hit(428,332,224,30,Target.Accept);
                Hit(320,62,283,29,Target.Cycle);
                return;
            }
            if(panel==Panel.Book){
                Fill(0,0,640,360,Tint(Ink,.61f));BookView();
            }else{
                Stamp("PanelFade",320,180);
                if(panel==Panel.Scope)ScopeView();else Conversation();
            }
        }
    }
}
