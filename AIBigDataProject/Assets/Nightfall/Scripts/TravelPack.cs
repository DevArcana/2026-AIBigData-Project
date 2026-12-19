using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        const int VisibleRows=6, RowPitch=26;
        static readonly string[] packTitles={"아이템","유물","별자리"};
        static readonly Color PackEdge=Hex(0x445078),PackSelect=Hex(0x263459);
        Phase packReturn;
        int packTab,packIndex,swapSlot=-1;
        int CountGear(int tab)
        {
            int count=0;
            foreach(int id in stash)if(loot[id].relic==(tab==1))count++;
            return count;
        }
        int GearId(int tab,int index)
        {
            foreach(int id in stash)if(loot[id].relic==(tab==1)&&index--==0)return id;
            return -1;
        }
        int ListSize=>packTab==2?names.Length:CountGear(packTab);
        int FirstRow=>Mathf.Clamp(packIndex-VisibleRows+1,0,Mathf.Max(0,ListSize-VisibleRows));
        void OpenPack()
        {
            showGrowth=false;packReturn=page;
            swapSlot=-1;
            CancelPendingInputs();
            packIndex=Mathf.Clamp(packIndex,0,Mathf.Max(0,ListSize-1));
            Set(Phase.Pack);
        }
        void ChangeTab(int tab)
        {
            if(tab==packTab)return;
            packTab=tab;
            packIndex=tab==2?(int)route:0;
            Sound(chime,1.1f);
        }
        void PackInput(Command c)
        {
            if(showGrowth){if(c.escape||c.growth||c.bag||c.tab||c.enter)showGrowth=false;return;}
            if(c.growth){showGrowth=true;return;}
            if(swapSlot>=0){SwapInput(c);return;}
            if(c.escape||c.bag||c.tab){
                Set(packReturn);return;
            }
            // A reward is still pending. No shortcut may resume play through the map.
            if(c.map&&packReturn!=Phase.Reward&&packReturn!=Phase.Inherit){
                if(packReturn==Phase.Map)Set(Phase.Map);else OpenMap();
                return;
            }
            if(c.number>=1&&c.number<=3){
                ChangeTab(c.number-1);
                if(packTab==2&&NextPattern>=0)packIndex=NextPattern;
                return;
            }
            if(c.select!=0){ChangeTab((packTab+c.select+3)%3);return;}
            int count=ListSize;
            int delta=c.vertical!=0?c.vertical:c.cycleRoute;
            if(delta!=0&&count>0){packIndex=(packIndex+delta+count)%count;return;}
            int picked=-1;
            if(c.attack&&c.pointerValid){
                Vector2 p=c.pointer;
                if(p.y>=35&&p.y<62&&p.x>=15&&p.x<465){
                    ChangeTab((int)(p.x-15)/150);return;
                }
                if(p.x>=16&&p.x<178&&p.y>=72&&p.y<72+RowPitch*VisibleRows){
                    int row=FirstRow+(int)(p.y-72)/RowPitch;
                    if(row<count)packIndex=row;
                    return;
                }
                if(p.x>=282&&p.x<455&&p.y>=128&&p.y<185)picked=(int)(p.y-128)/19;
            }
            if(packTab!=2)return;
            bool press=c.interact&&!c.enter||c.attack&&c.pointerValid&&new Rect(349,72,108,25).Contains(c.pointer);
            if(HasPattern(packIndex)){
                if(press)PrioritizePattern(packIndex);
                return;
            }
            if(!RouteAvailable((Gift)packIndex))return;
            if(press){
                bool on=RouteActive((Gift)packIndex);
                if(LoadoutLocked||on&&ActiveCount==1){Sound(chime,.6f);return;}
                if(!on&&ActiveCount==RouteLimit){swapSlot=0;Sound(chime);return;}
                if(ChangeRoutes(on?-1:packIndex,on?packIndex:-1))Sound(chime,on?.8f:1.35f);
                return;
            }
            if(restored[packIndex]!=7)return;
            if(c.enter)picked=(primary[packIndex]+1)%3;
            if(picked>=0&&picked<3&&picked!=primary[packIndex]){
                primary[packIndex]=picked;
                Sound(chime,1.45f);
            }
        }

        void SwapInput(Command c)
        {
            if(c.escape||c.tab||c.bag||c.cast){swapSlot=-1;return;}
            int delta=c.select!=0?c.select:c.vertical!=0?c.vertical:c.cycleRoute;
            swapSlot=(swapSlot+delta+RouteLimit)%RouteLimit;
            int slot=c.enter||c.interact?swapSlot:c.number-1;
            if(c.attack&&c.pointerValid){
                if(!new Rect(65,106,350,73).Contains(c.pointer)){swapSlot=-1;return;}
                slot=(int)(c.pointer.x-65)/117;
            }
            if(slot<0||slot>=RouteLimit)return;
            if(ChangeRoutes(packIndex,(int)ActiveAt(slot)))Sound(chime,1.35f);
            swapSlot=-1;
        }
        void SwapView()
        {
            Rect(0,0,480,270,Tint(Ink,.83f));
            Box(48,65,384,142,Gold);
            Label(names[packIndex]+" 활성화   /   교체할 별자리 선택",240,87,Text,.69f);
            for(int i=0;i<RouteLimit;i++){
                var sign=ActiveAt(i);
                int x=123+117*i;
                Box(x-55,106,110,73,swapSlot==i?Gold:PackEdge);
                if(swapSlot==i)Rect(x-52,109,104,67,PackSelect);
                Label((i+1).ToString(),x-41,118,Gold,.56f);
                SignIcon((int)sign,x,128,.67f,RouteColor(sign));
                Label(names[(int)sign],x,150,Text,.61f);
                Label(skills[(int)sign],x,166,RouteColor(sign),.51f);
            }
            Label("A D   이동     SPACE / 클릭   교체     ESC   취소",240,193,Teal,.56f);
        }

        void PackView()
        {
            if(showGrowth){Icon("Fjord",240,135);GrowthGuide(false);return;}
            int routesKnown=CountBits(routes),starCount=0;
            for(int g=0;g<6;g++){
                starCount+=RestoredCount(g);
            }
            Icon("Fjord",240,135);
            Rect(0,0,480,270,Tint(Ink,.84f));
            Spark(24,19,.95f,Gold);
            Label("별지기의 가방",38,19,Text,.89f,false);
            Label("별가루 "+stardust,188,20,Gold,.55f);
            Label(ProofCount,268,20,proofs>=PatternCost?Gold:Sky,.55f);
            Label("활성 "+ActiveCount+"/3",345,20,Teal,.55f);
            Label("별 "+starCount+"/18",425,20,Gold,.55f);
            for(int i=0;i<3;i++){
                int x=16+i*150;
                bool selected=i==packTab;
                Color hue=selected?Gold:Sky;
                Rect(x,35,148,26,selected?PackSelect:Tint(Blue,.92f));
                Rect(x,59,148,selected?2:1,selected?Gold:PackEdge);
                Label((i+1).ToString(),x+17,48,hue,.63f);
                Label(packTitles[i],x+65,47,selected?Text:Sky,.69f);
                Label(i<2?CountGear(i).ToString():routesKnown+"/6",x+120,48,hue,.6f);
            }
            Box(16,68,162,164,PackEdge);
            Box(185,68,279,164,PackEdge);
            int count=ListSize;
            if(count==0)EmptyPocket();
            else{
                int top=FirstRow;
                for(int i=top;i<Mathf.Min(count,top+VisibleRows);i++){
                    int y=85+(i-top)*RowPitch;
                    bool selected=i==packIndex;
                    if(selected){Rect(20,y-12,154,24,PackSelect);Rect(20,y-11,2,22,Gold);}
                    if(packTab==2){
                        bool owned=RouteAvailable((Gift)i);
                        bool on=RouteActive((Gift)i);
                        var hue=on?RouteColor((Gift)i):owned?Sky:HasPattern(i)?Gold:PackEdge;
                        SignIcon(i,36,y,.37f,hue);
                        Label(names[i],50,y,owned?Text:Sky,.59f,false);
                        Label(on?"활성":owned?"보관":HasPattern(i)?"도안":"잠김",123,y,on?Teal:HasPattern(i)?Gold:Sky,.5f);
                        if(HasPattern(i))Label(i==NextPattern?proofs+"/"+PatternCost:(pendingPatterns.IndexOf(i)+1)+"순위",155,y,i==NextPattern?Gold:Sky,.5f);
                        if(owned)Label(RestoredCount(i)+"/3",155,y,restored[i]==7?Gold:hue,.51f);
                    }else{
                        int id=GearId(packTab,i);
                        PocketIcon(id,37,y,.37f);
                        Label(loot[id].name,53,y,selected?Text:Grade(loot[id].tier),.62f,false);
                        Rect(165,y-5,2,10,Grade(loot[id].tier));
                    }
                }
                if(count>VisibleRows)Rect(174,73+top*154/count,2,154*VisibleRows/count,Gold);
                if(packTab==2)SignDetail(packIndex);else GearDetail(GearId(packTab,packIndex));
            }
            Thread(240,240,443,PackEdge);
            Label("A D  분류   W S  목록   1 2 3  탭   G  성장 안내   I  "+(packReturn==Phase.Action?"닫기":"돌아가기"),240,254,Text,.54f);
            if(swapSlot>=0)SwapView();
        }
        void EmptyPocket()
        {
            Icon(packTab==0?"Gem0":"Compass",97,139,packTab==0?1.45f:.48f);
            Label(packTab==0?"아이템 없음":"유물 없음",97,176,Sky,.65f);
            Spark(324,100,.87f,Gold);
            Label("아직 가방이 비어 있어요",324,127,Text,.68f);
            Label("웨이브 보상 상자를 열거나",324,156,Sky,.59f);
            Label("숨은 길의 금빛 수정을 베세요",324,174,Sky,.59f);
            Label("3   보유 별자리 보기",324,206,Teal,.56f);
        }
        void PocketIcon(int id,int x,int y,float scale)
        {
            var t=loot[id];
            if(t.sign>=0){
                SignIcon(t.sign,x,y,scale,RouteColor((Gift)t.sign));
                if(t.relic)Spark(x+17*scale,y-15*scale,.83f*scale,Gold);
                return;
            }
            switch((Loot)id){
                case Loot.Telescope:Icon("Telescope",x,y,.58f*scale);break;
                case Loot.Compass:
                    Icon("Compass",x,y,.47f*scale,Text);
                    Draw(art["Shard"],x,y,Gold,1.42f*scale,scale,48);
                    Spark(x,y,scale,Teal);break;
                case Loot.Charm:Icon("MoonDial",x,y,1.22f*scale);break;
                case Loot.Heart:Icon("HeartBud",x,y,1.28f*scale);break;
                case Loot.Crown:Icon("MoonCrown",x,y,.4f*scale,Gold);break;
                case Loot.Eclipse:Icon("Umbra",x,y,.12f*scale);break;
                case Loot.Song:Icon("02_Whale",x,y,.37f*scale);break;
                case Loot.Mirror:Icon("StarHalo2",x,y,.83f*scale);break;
                case Loot.Prism:Icon("Gem1",x,y,1.9f*scale,ChainColor);break;
                case Loot.Lamp:Icon("Guide",x,y,1.88f*scale);break;
                case Loot.Boots:Icon("Gust",x,y,.65f*scale);break;
                case Loot.Cloud:
                    for(int j=-1;j<=1;j++)Draw(art["Shard"],x+9*j*scale,y+(j==0?1:4)*scale,Ice,.93f*scale,1.9f*scale,-j*56);
                    Icon("Gem1",x,y-7*scale,.8f*scale,Text);break;
                case Loot.Blade:Draw(art["Shard"],x,y,Text,2*scale,1.8f*scale,46);break;
                default:Icon("Gem2",x,y,1.56f*scale);break;
            }
        }
        void GearDetail(int id)
        {
            var t=loot[id];
            Color hue=Grade(t.tier);
            Shine(324,110,1.37f,Tint(hue,.24f));
            PocketIcon(id,324,110,.93f);
            Label(grades[t.tier]+" "+packTitles[packTab],198,84,hue,.55f,false);
            Label("적용 중",430,84,Teal,.53f);
            Label(t.name,324,144,Text,.85f);
            Thread(324,159,215,hue);
            Label(t.tip,324,176,Text,.63f);
            if(t.sign>=0){
                Label(names[t.sign]+"  /  "+skills[t.sign],324,201,RouteColor((Gift)t.sign),.59f);
                int pair=id^1;
                Label((Own((Loot)pair)?"함께 보유   ":"추천 조합   ")+loot[pair].name,324,218,Sky,.55f);
            }else{
                string tip=(Loot)id switch{
                    Loot.Telescope=>"전투 중 세 별을 잇는 즉시 복원 완료",
            Loot.Compass=>AllPatternsKnown?"모든 도안을 모았습니다":"13 최후의 파수대 상자에서 도안 선택",
                    Loot.Heart=>"다음 회복까지  "+(2-pathPairs%2)+"회",
                    Loot.Song or Loot.Prism or Loot.Eclipse=>relayTime>0?"연계 가능   "+names[previousSign]+"  "+Mathf.CeilToInt(relayTime)+"초":"별길을 완성하면 7초간 연계 가능",
                    Loot.Crown=>"보호막   "+wards+"/3",
                    _=>"모든 별자리와 함께 사용"
                };
                Label(tip,324,201,Teal,.56f);
                Label("이번 여정에만 적용",324,218,Sky,.52f);
            }
        }
        void SignDetail(int g)
        {
            Gift sign=(Gift)g;
            bool known=RouteAvailable(sign),blessed=Has(sign),full=restored[g]==7;
            Color hue=known?RouteColor(sign):Sky;
            Label(names[g],198,85,hue,.79f,false);
            bool on=RouteActive(sign);
            string state=!known?"미획득":LoadoutLocked?"연결 중":on?ActiveCount==1?"최소 1개 유지":"E   해제":ActiveCount==3?"E   교체":"E   활성화";
            if(HasPattern(g))state=NextPattern==g?"다음 해금  "+proofs+"/"+PatternCost:"E   우선 지정";
            Rect(349,74,108,21,PackSelect);
            Label(state,403,85,known?Teal:HasPattern(g)?Gold:Sky,.56f);
            if(Ascended(g))Label("각성",314,85,Gold,.55f);
            Label("우클릭  "+skills[g]+"  /  "+skillTips[g],198,104,known?Text:Sky,.59f,false);
            Label(blessed?"축복   "+talents[g]+(sign==equipped?"   /   F "+arts[g]:""):known?"별길 전용   /   지속 효과 없음":HasPattern(g)?"도안 보유   /   증표 4개로 자동 해금":"별길을 얻으면 첫 별이 켜집니다",198,119,blessed?Gold:Sky,.52f,false);
            float scale=.63f;
            for(int i=0;i<3;i++)scale=Mathf.Min(scale,35f/Mathf.Max(1,Mathf.Abs(chart[g,i].offset.x)));
            for(int i=1;i<3;i++){
                var a=MapPoint(g,i-1,237,156,scale);
                var b=MapPoint(g,i,237,156,scale);
                LinkLine(a.x,a.y,b.x,b.y,LitStar(g,i-1)&&LitStar(g,i)?hue:PackEdge,1.1f);
            }
            for(int i=0;i<3;i++){
                var s=chart[g,i];
                var p=MapPoint(g,i,237,156,scale);
                int y=137+i*19;
                bool lit=LitStar(g,i),active=full&&primary[g]==i;
                if(active){
                    Rect(282,y-9,172,18,PackSelect);Rect(282,y-8,2,16,Gold);
                    Shine(p.x,p.y,.49f,Tint(Gold,.4f));
                }
                var color=active?Gold:lit?hue:Sky;
                Icon(lit?"07_Star":"Diamond",p.x,p.y,lit?.38f:.54f,color);
                Icon(lit?"07_Star":"Diamond",292,y,.38f,color);
                Label(s.name,302,y,color,.55f,false);
                Label(s.magnitude.ToString("0.00",Inv)+"등",400,y,color,.57f);
                Label(s.spectral[0]+"형",440,y,color,.57f);
            }
            Thread(324,190,235,PackEdge);
            if(HasPattern(g)){
                Label(NextPattern==g?"증표 "+ProofsLeft+"개 더 모으면 자동 해금   /   "+(ActiveCount==RouteLimit?"가방 보관":"바로 활성화"):
                    "해금 대기 "+(pendingPatterns.IndexOf(g)+1)+"순위   /   E로 첫 순서로 변경",324,202,Gold,.54f);
                Label("웨이브마다 첫 연결 +1    /    수호자 관통 +1",324,219,Teal,.5f);
                return;
            }
            if(full){
                var selected=chart[g,primary[g]];
                Label("주성   "+LightTip(selected.spectral[0]),324,202,Gold,.61f);
                Label((Ascended(g)?"각성 화살 +1     ":"")+"SPACE / 별 클릭   주성 변경",324,219,Teal,.55f);
            }else{
                Label(known?"다음 별   "+chart[g,BrightestMissing(g)].name:"아직 닿지 않은 별",324,202,Gold,.59f);
                string hint=sign switch {
                    Gift.Cygnus=>"03 눈물의 호수   /   백조의 별 계승",
                    Gift.Pegasus=>"축복 선택 또는 06 샘 계승",
                    Gift.Leo=>"10 세계수 입구 내부   /   사자 계승",
                    Gift.Orion=>"축복 선택 또는 13 최후의 파수대 계승",
                    Gift.Draco=>"02 우림 상자 또는 나침반 보상",
                    _=>"축복 선택 또는 나침반 보상"
                };
                int gain=Mathf.Min(3-RestoredCount(g),Own(Loot.Telescope)?2:1);
                Label(known?"전투 중 별길 완성   /   복원 +"+gain:hint,324,219,Teal,.55f);
            }
        }
    }
}
