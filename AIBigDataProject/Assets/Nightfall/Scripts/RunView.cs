using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        static readonly string[] grades={"일반","희귀","영웅","전설"};
        static Color Grade(int i)=>i==0?Text:i==1?Teal:i==2?ChainColor:Gold;
        int CardX(int i)=>240+(i*2-offerCount+1)*77;
        void SignIcon(int i,float x,float y,float scale,Color ink)
        {
            if(i<3){Icon(icons[i],x,y,scale,ink);return;}
            if(i==3){
                Icon("MoonCrown",x,y,scale*.37f,ink);Icon("Gem0",x,y,.83f*scale,Gold);
            }else if(i==4){
                for(int j=-1;j<=1;j+=2)Draw(art["Shard"],x+j*scale*6,y,ink,scale,scale*1.16f,-j*34);
                Spark(x,y+3*scale,.95f*scale,Text);
            }else{
                for(int j=-1;j<=1;j++)Icon("Thorn",x+scale*j*7,y+scale*j*j*5,scale*(j==0?.96f:.61f),ink);
            }
        }
        void RewardView()
        {
            RoomView();Rect(0,0,480,270,Tint(Ink,.89f));
            Label(inside?"숨은 보물":zones[stage]+"   /   "+cleared+"번째 구역 정화",240,25,Teal,.56f);
            Label(unlockChoice?"새로운 별길을 새기세요":"여정에 가져갈 선물",240,49,Text,.88f);
            for(int i=0;i<offerCount;i++){
                int id=offers[i],x=CardX(i);
                bool active=rewardPick==i;
                var t=loot[id];
                int g=unlockChoice?id:t.sign;
                Color color=unlockChoice?RouteColor((Gift)id):Grade(t.tier);
                Box(x-72,73,144,130,active?Gold:Hex(0x435579));
                if(active){Rect(x-69,77,138,122,Tint(color,.075f));Icon("Mark",x,67,.65f,Gold);}
                Label((i+1).ToString(),x-56,87,active?Gold:Sky,.56f);
                Label(unlockChoice?"별자리":grades[t.tier]+(t.relic?" 유물":" 아이템"),x,88,color,.53f);
                Shine(x,119,1.52f,Tint(color,.35f));
                if(unlockChoice)Constellation(id,x,119,.42f,active);
                else if(g>=0)SignIcon(g,x,119,.76f,RouteColor((Gift)g));
                else if(t.relic){
                    Icon("Compass",x,119,.46f,color);
                    Spark(x,119,1.55f,color);Icon("Diamond",x,119,1.98f,Text);
                }else Icon("Gem0",x,119,1.12f,color);
                Label(unlockChoice?names[id]+" · "+skills[id]:t.name,x,149,Text,.59f);
                Label(unlockChoice?skillTips[id]:t.tip,x,171,color,.46f);
                Label(unlockChoice?"세 별 완성":g<0?"공통":names[g]+(g==rewardSign?"  추천":""),x,190,g==rewardSign&&!unlockChoice?Gold:Sky,.46f);
            }
            Label(unlockChoice?"기존 별길은 유지됩니다   ·   다음은 장비 선택":"이번 여정에만 적용   ·   I 키로 장비 확인",240,222,Sky,.54f);
            Label("A D  이동     SPACE  선택     숫자 / 클릭  바로 선택",240,248,Gold,.56f);
        }
        void PackView()
        {
            RoomView();Rect(0,0,480,270,Tint(Ink,.94f));
            Label("별지기의 여행 가방",240,23,Gold,.87f);
            int index=0,count=0;
            for(int i=0;i<6;i++)if(RouteAvailable((Gift)i))count++;
            for(int i=0;i<6;i++){
                if(!RouteAvailable((Gift)i))continue;
                float x=240+(index++-(count-1)*.5f)*78;
                SignIcon(i,x,51,.42f,RouteColor((Gift)i));
                Label(names[i],x,68,RouteColor((Gift)i),.49f);
                Label(skills[i],x,81,Text,.47f);
            }
            Thread(240,97,442,Sky);
            if(stash.Count==0)Label("전투 구역을 정화하거나 숨은 수정을 베세요",240,165,Text,.6f);
            for(int i=0;i<stash.Count;i++){
                var t=loot[stash[i]];
                int x=26+224*(i/4),y=115+31*(i%4);
                Label(grades[t.tier]+(t.relic?" 유물":" 장비"),x,y,Grade(t.tier),.48f,false);
                Label(t.name,x+55,y,Text,.54f,false);
                Label(t.tip,x,y+13,Sky,.5f,false);
            }
            Label("두 점 자유 발도   /   끝별을 골라 발동   /   Q 후보 확인   /   I 닫기",240,250,Gold,.51f);
        }
    }
}
