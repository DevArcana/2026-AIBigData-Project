using System.Collections.Generic;
using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        const float VaultWidth=976, Sector=80;
        // Keep the vault and the road on the same horizontal axis, even when
        // the scene has temporarily swapped the road geometry for the vault.
        float RoadWidth=>training?1344:Boss?480:stage==0?6720:6880;
        float AtlasX(float x,bool vault)=>vault?Mathf.Lerp(Door.x,Bridge.x,x/VaultWidth):x;
        readonly bool[] seenRoad=new bool[86],seenVault=new bool[13];
        readonly List<Vector2> memories=new List<Vector2>();
        readonly List<Vector2> vaultMemories=new List<Vector2>();
        Vector2[] vaultLedges;
        bool overview;
        float focusX;
        void ResetAtlas()
        {
            System.Array.Clear(seenRoad,0,seenRoad.Length);
            System.Array.Clear(seenVault,0,seenVault.Length);
            vaultLedges=null;memories.Clear();vaultMemories.Clear();RevealMap();
        }
        void RevealMap()
        {
            if(inside)vaultLedges=ledges;
            var seen=inside?seenVault:seenRoad;
            int from=Mathf.Max(0,(int)(scroll/Sector));
            int to=Mathf.Min(seen.Length-1,Mathf.CeilToInt((scroll+480)/Sector)-1);
            for(int i=from;i<=to;i++)seen[i]=true;
        }
        bool Known(float x,bool vault)
        {
            var seen=vault?seenVault:seenRoad;
            return seen[Mathf.Clamp((int)(x/Sector),0,seen.Length-1)];
        }
        void RememberChart()
        {
            var list=inside?vaultMemories:memories;
            foreach(var previous in list)if((chartCenter-previous).sqrMagnitude<52*52)return;
            list.Add(chartCenter);
        }
        float ViewSpan=>overview?RoadWidth:Boss?286:940;
        void OpenMap(){routeOverview=overview=true;focusX=AtlasX(hero.x,inside);Set(Phase.Map);}
        void MapInput(float dt,Command c)
        {
            if(c.bag||c.tab){OpenPack();return;}
            if(c.map||c.escape||c.enter){Set(Phase.Action);return;}
            if(routeOverview){
                if(c.jump||c.vertical!=0)routeOverview=false;
                return;
            }
            if(c.vertical!=0){routeOverview=true;return;}
            if(c.jump){overview=!overview;focusX=AtlasX(hero.x,inside);}
            if(!overview)focusX=Mathf.Clamp(focusX+c.move*ViewSpan*dt,ViewSpan/2,RoadWidth-ViewSpan/2);
        }
        void Atlas()
        {
            if(routeOverview){JourneyMap();return;}
            Icon("Fjord",240,135);Rect(0,0,480,270,Tint(Ink,.93f));
            Rect(364,45,101,174,Tint(Blue,.72f));
            Label("별길 지도",16,18,Gold,.85f,false);
            Label(AreaTitle(Here)+"   /   "+(overview?"전체":"확대"),108,18,Text,.57f,false);
            Label(DateStamp,391,18,Teal,.49f);
            Thread(240,33,448,Gold);

            const float left=23,right=345;
            float span=ViewSpan,lo=Mathf.Clamp(focusX-span/2,0,RoadWidth-span);
            float X(float x,bool v=false)=>left+(AtlasX(x,v)-lo)*(right-left)/span;
            float Y(float y,bool v=false)=>Boss?199-y*.78f:(v?95:196)-y*(v?.235f:.295f);
            bool On(float x)=>x>=left&&x<=right;
            void Pin(float x,float y,string id,Color c,float scale){
                if(On(x))Icon(id,x,y,scale,c);
            }
            void Unknown(float x,float y){
                if(On(x))Label("?",x,y,Sky,.59f);
            }
            void Strip(float x,float end,float y,Color c,float h){
                float a=Mathf.Max(left,x),b=Mathf.Min(right,end);
                if(b>a)Rect(a,y,b-a,h,c);
            }
            void Terrain(Vector2[] geometry,bool vault){
                float width=vault?VaultWidth:RoadWidth;
                for(float a=0;a<width;a+=Sector){
                    float x=X(a,vault),end=X(Mathf.Min(width,a+Sector),vault);
                    bool known=Known(a,vault);
                    float h=vault||Boss?0:GroundStep(stage,(int)(a/Slab));
                    Strip(x,end,Y(h,vault),known?Sky:Hex(0x35425a),3);
                    if(known)Strip(x,end,Y(h,vault)+3,Tint(Teal,.065f),6+h*.295f);
                }
                if(geometry==null)return;
                foreach(var p in geometry)
                    Strip(X(p.x-42,vault),X(p.x+42,vault),Y(p.y,vault),
                        Known(p.x,vault)?Text:Hex(0x425277),2);
            }
            void Trace(List<Vector2> list,bool vault){
                foreach(var p in list)Pin(X(p.x,vault),Y(p.y,vault),"Gem1",Teal,.48f);
            }
            Box(13,44,342,175,Hex(0x394c77));
            for(int j=0;j<12;j++)Rect(26+j*29,49,.55f,158,Tint(Sky,.09f));
            for(int j=0;j<6;j++)Rect(18,56+j*27,332,.55f,Tint(Sky,.09f));
            Terrain(inside?savedLedges:ledges,false);
            if(!Boss){
                var gardens=inside?savedFlowers:flowers;
                foreach(var p in gardens){
                    if(p.x<0)continue;
                    if(Known(p.x,false))Pin(X(p.x),Y(p.y)-3,"09_Heart",Pink,.65f);
                    else Unknown(X(p.x),Y(p.y)-3);
                }
                foreach(float spring in inside?savedSprings:springs){
                    float x=X(spring);
                    if(!On(x)||!Known(spring,false))continue;
                    if(stage==0&&spring>=2720&&cleared==Encounters)continue;
                    for(int j=0;j<3;j++)Rect(x-1,Y(GroundStep(stage,(int)(spring/Slab)))-6-j*4,2,2,Teal);
                }
                for(int j=0;j<Encounters;j++){
                    float x=X(ArenaCenter(j));
                    if(WaitingChest(j)){float u=X(ChestX(j));if(On(u))ChestIcon(u,185,ChestInk(j),.56f);}
                    else if(Known(ArenaCenter(j),false))Pin(x,179,j<cleared?"Gem1":"Diamond",j<cleared?Teal:Gold,.81f);
                    else Unknown(x,179);
                }
                if(visited){
                    Terrain(vaultLedges,true);
                    Label(stage==0?"고래의 샘":"달빛 금고",30,57,Sky,.48f,false);
                    if(!shrineTaken){
                        if(Known(Altar.x,true))Pin(X(Altar.x,true),Y(Altar.y,true)-5,"Gem0",Gold,.56f);
                        else Unknown(X(Altar.x,true),Y(Altar.y,true)-5);
                    }
                    Trace(vaultMemories,true);
                }
                for(int i=0;i<2;i++){
                    Vector2 p=i==0?Door:Bridge;
                    float x=X(p.x);
                    if(!On(x)||(!visited&&i==1))continue;
                    if(!visited&&!Known(p.x,false)){Unknown(x,Y(p.y)-7);continue;}
                    if(visited){
                        for(float y=101;y<Y(p.y)-11;y+=5)Rect(x,y,1,2,Tint(Teal,.78f));
                        Pin(x,91,"Diamond",Teal,.92f);
                    }
                    Pin(x,Y(p.y)-5,"06_Gate",Teal,.28f);
                }
                if(On(X(Gate))){
                    float gateX=X(Gate);
                    Shine(gateX,188,.87f,Tint(exitOpen?Gold:Sky,.48f));
                    Icon("06_Gate",gateX,187,.32f,exitOpen?Gold:Sky);
                    Icon("Mark",gateX,169,.7f,exitOpen?Gold:Sky);
                }
                Trace(memories,false);
            }else{
                Pin(X(bossX),176,"Guardian0",core>0?Teal:Pink,.33f);
                Label("별핵   "+bossLife+" / "+MaxLife,28,58,Pink,.6f,false);
            }
            if(Sealed||HasTrail){
                for(int j=0;j<(Sealed?released:stars);j++){
                    bool gold=Sealed&&j==stars;
                    Pin(X(points[j].x,inside),Y(points[j].y,inside),gold?"07_Star":"Gem1",
                        lit[j]?Sky:White,overview?.43f:.65f);
                }
            }
            float px=X(hero.x,inside),py=Y(hero.y,inside)-6;
            if(On(px)){
                Rect(px-4,py-4,8,8,Ink);Rect(px-3,py-3,6,6,Teal);Rect(px-1,py-1,2,2,White);
                Spark(px,py-8-Beat,.73f,Teal);
            }else Icon("Chevron",px<left?left:right,py,.64f,Teal,px<left);
            Rect(left,211,right-left,1,Hex(0x47577c));
            Rect(left+(right-left)*lo/RoadWidth,210,(right-left)*span/RoadWidth,2,Teal);
            int g=(int)route;
            Label(names[g],414,54,Gold,.64f);
            Constellation(g,414,88,.39f,true);
            Label(skills[g],414,113,RouteColor(route),.53f);
            if(!Boss)Label(Middle&&CanFinish?"금빛  "+names[goldGuide]:"I   가방",414,125,Gold,.5f);
            Label("F   "+energy+" / 3",414,142,energy==3?Gold:Text,.61f);
            Label(arts[(int)equipped],414,155,Teal,.51f);
            Thread(414,170,84,Sky);
            Label(Boss?(Sealed?"풀린 별  "+released+"/3":"별핵 노출"):"별길  "+paths,414,187,Text,.54f);
            Label(Boss?"연결  "+stars+"/3":exitOpen?"열린 문":cleared==Encounters?"별 세 개 연결":"구역 "+cleared+"/"+Encounters,414,206,Gold,.5f);
            Rect(28,230,5,5,Teal);Label("내 위치",39,232,Text,.48f,false);
            Icon("09_Heart",114,232,.61f,Pink);Label("회복 꽃",124,232,Text,.48f,false);
            Icon("06_Gate",204,232,.23f,Teal);Label("숨은 길",216,232,Text,.48f,false);
            Icon("Gem1",300,232,.58f,Teal);Label("이은 별",310,232,Text,.48f,false);
            if(chestMask!=0){ChestIcon(385,232,Gold,.58f);Label("보상 상자",418,232,Gold,.48f);}
            else Label("?   어두운 곳",409,232,Sky,.48f);
            Label("SPACE  "+(overview?"확대":"전체")+"    A D  이동    W S  여정    TAB  가방    M / ESC  돌아가기",240,254,Gold,.52f);
        }
    }
}
