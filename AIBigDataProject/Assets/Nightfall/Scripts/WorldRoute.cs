using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        // Areas follow the two columns in the team's WorldRoute. Each column plays
        // continuously. 00 is the observatory and 15 is the final fixed-camera arena.
        readonly struct Region
        {
            public readonly string name;
            public readonly int start,arena,guardian;
            public readonly ChestGrade chest;
            public Region(string name,int start,int arena=0,ChestGrade chest=ChestGrade.Wood,int guardian=-1)
            {this.name=name;this.start=start;this.arena=arena;this.chest=chest;this.guardian=guardian;}
        }
        const int Encounters=4;
        readonly Region[] regions={
            new("고래등",0),
            new("별이 떨어진 자리",0),
            new("우림",800,1300,ChestGrade.Wood),
            new("눈물의 호수",1920,2290,ChestGrade.Silver,(int)Gift.Cygnus),
            new("역류의 계곡",2720),
            new("숲",3840,4620,ChestGrade.Silver),
            new("샘",5120,5490,ChestGrade.Gold,(int)Gift.Pegasus),
            new("빛을 잃은 숲",5920),
            new("세계수로 가는 길",0,600,ChestGrade.Silver),
            new("세계수 입구",1280),
            new("세계수 입구 내부",2400,2800,ChestGrade.Gold,(int)Gift.Leo),
            new("세계수 내부",3200,3920,ChestGrade.Gold),
            new("기억의 회랑",4480),
            new("최후의 파수대",5280,5650,ChestGrade.Starlight,(int)Gift.Orion),
            new("세계수 중심부",6080),
            new("별이 잠든 곳",0)
        };
        static readonly int[,] encounters={{2,3,5,6},{8,10,11,13}};
        int ArenaRegion(int i)=>encounters[stage,i];
        int RegionAt(float x)
        {
            if(training)return 0;
            if(Boss)return 15;
            int id=stage==0?1:8;
            int last=id+6;
            while(id<last&&x>=regions[id+1].start)id++;
            return id;
        }
        int Here=>RegionAt(inside?Door.x:hero.x);
        string AreaTitle(int id)=>id.ToString("00")+"   "+regions[id].name;
        bool HasGuardian(int id)=>id==15||regions[id].guardian>=0;
        int farthest,previousArea;
        bool readMural,rested,routeOverview;
        float areaTime,lightningClock,strikeX;
        bool Storm=>!inside&&Here==5&&cleared<3;
        bool Updraft=>!inside&&stage==0&&cleared<Encounters&&Here>=4&&Here<=6;
        void ResetRegions()
        {
            farthest=previousArea=Here;
            readMural=rested=false;areaTime=3;
            lightningClock=0;strikeX=-1;
            if(stage==0){hero.y=148;grounded=false;vy=-180;}
        }
        void RegionTick(float dt)
        {
            areaTime-=dt;
            marksFade=Mathf.Max(0,marksFade-dt);
            int area=Here;
            farthest=Mathf.Max(farthest,area);
            if(area!=previousArea){
                areaTime=2.4f;
                previousArea=area;
            }
            if(inside)return;
            if(Storm)StormTick(dt);
            else{lightningClock=0;strikeX=-1;}
            if(page!=Phase.Action||InWave||Riding)return;
            if(area==12&&!readMural&&hero.x>=4670){
                readMural=true;CancelPendingInputs();Set(Phase.Mural);
            }else if(area==14&&!rested&&hero.x>=6270){
                rested=true;CancelPendingInputs();health=5;chartWait=0;
                Flash(hero+V(0,21),Gold,1.5f);Sound(chime,1.36f);Set(Phase.Rest);
            }
        }
        void StormTick(float dt)
        {
            lightningClock+=dt;
            if(lightningClock>=2.65f&&strikeX<0){
                strikeX=Mathf.Clamp(hero.x+vx*.15f,3900,5070);
                Sound(chime,.72f);
            }
            if(lightningClock<3.65f)return;
            if(strikeX>=0&&Mathf.Abs(hero.x-strikeX)<37&&hero.y<RoadHeight(strikeX)+15&&!Riding)
                Damage((int)Sign(hero.x-strikeX));
            Flash(V(strikeX,RoadHeight(strikeX)+5),ChainColor,1.12f);
            strikeX=-1;lightningClock=0;
        }
        // World units are pixels. Every upward step is within the base jump.
        const int Slab=160;
        static int GroundStep(int field,int tile)=>field switch{
            0=>tile switch{
                1=>32,2=>62,3=>30,17=>0,18=>42,19=>84,20=>126,21=>92,22=>48,
                25=>36,26=>24,37=>34,38=>62,39=>32,_=>0
            },
            1=>tile switch{
                0=>40,1=>20,7=>24,8=>58,9=>92,10=>58,11=>24,13=>36,
                20=>36,21=>64,22=>32,26=>34,27=>62,28=>26,31=>36,
                38=>24,39=>48,40=>24,_=>0
            },
            _=>0
        };
        float RoadHeight(float x)=>training||inside||Boss?0:GroundStep(stage,Mathf.FloorToInt(x/Slab));
        bool SpringLive(float x)=>inside||stage!=0||x<2720||cleared<Encounters;
        void BuildRegionTerrain()
        {
            if(stage==0){
                springs=new[]{923f,1720f,2825f,3115f,3550f,4000f,4950f,5175f};
                flowers=new[]{V(693,147),V(1840,188),V(3310,249),V(4310,174),V(6250,169)};
                ledges=new[]{
                    V(178,77),V(294,127),V(410,163),V(539,108),V(693,122),V(801,56),
                    V(915,101),V(1017,146),V(1130,71),V(1260,43),V(1356,101),V(1465,54),
                    V(1560,117),V(1690,151),V(1840,163),V(1953,108),V(2060,56),
                    V(2164,43),V(2287,91),V(2400,43),V(2530,88),V(2650,124),
                    V(2806,88),V(2928,143),V(3074,185),V(3200,214),V(3310,224),V(3436,171),
                    V(3560,125),V(3692,77),V(3827,42),V(3935,84),V(4061,130),V(4187,104),
                    V(4310,149),V(4416,96),V(4523,46),V(4645,100),V(4765,54),V(4912,93),
                    V(5056,146),V(5182,101),V(5310,53),V(5423,94),V(5555,52),V(5690,91),
                    V(5820,118),V(5947,83),V(6080,119),V(6250,144),V(6375,88),V(6482,44)
                };
            }else{
                springs=new[]{211f,1035f,1812f,2170f,3370f,4284f,5165f,5908f};
                flowers=new[]{V(1078,173),V(1670,194),V(3480,192),V(4352,214),V(5224,149)};
                ledges=new[]{
                    V(157,88),V(266,133),V(370,77),V(481,47),V(598,101),V(721,52),
                    V(842,97),V(949,121),V(1078,148),V(1204,96),V(1335,124),V(1445,167),
                    V(1540,211),V(1670,169),V(1782,113),V(1900,64),V(2041,90),V(2184,142),
                    V(2304,96),V(2446,54),V(2560,92),V(2668,46),V(2793,100),V(2917,46),
                    V(3050,91),V(3174,48),V(3298,111),V(3480,167),V(3607,95),V(3721,126),
                    V(3828,56),V(3913,97),V(4031,48),V(4139,106),V(4234,148),V(4352,189),
                    V(4488,128),V(4627,74),V(4771,104),V(4885,47),V(5004,93),V(5110,144),
                    V(5224,124),V(5320,83),V(5440,48),V(5551,101),V(5680,49),V(5798,104),
                    V(5906,58),V(6026,94),V(6177,139),V(6282,99),V(6415,128),V(6532,68),V(6680,42)
                };
            }
        }
        void JourneyMap(bool lobby=false)
        {
            int here=lobby?0:Here;
            Icon("Fjord",240,135);
            Rect(0,0,480,270,Tint(Ink,.68f));
            for(int i=0;i<30;i++)Spark((i*107)%480,8+(i*37)%252,.18f+.12f*Beat,Tint(Sky,.68f));
            LitLabel("별지기의 여정",240,23,Gold,.96f);
            Thread(240,40,402,Gold);Thread(240,224,402,Gold);
            for(int i=0;i<regions.Length;i++){
                int x=61+i/8*208,y=58+i%8*21;
                bool current=here==i,known=!lobby&&i<=farthest;
                Color ink=current?Gold:known?Teal:Sky;
                if(current){
                    Rect(x-12,y-9,188,18,Tint(Hex(0x80648c),.87f));
                    Shine(x,y,.84f+.12f*Beat,Tint(Gold,.8f));
                }
                if(i%8!=0)Rect(x-.5f,y-17,1,13,Tint(known?Teal:Sky,.69f));
                Icon("Diamond",x,y,current?.94f:.75f,ink);
                if(known||current)Spark(x,y,current?1:.54f,current?Text:Teal);
                Label(i.ToString("00"),x+15,y,ink,.61f,false);
                Label(regions[i].name,x+46,y,ink,.61f,false);
                if(HasGuardian(i))Label("보스",x+151,y,Pink,.56f);
            }
            Label(NightDate(day)+"    /    "+TodayTitle,148,246,Text,.6f);
            Label(lobby?"M  돌아가기":"SPACE  지형도    M  돌아가기",340,246,Text,.55f);
        }
    }
}
