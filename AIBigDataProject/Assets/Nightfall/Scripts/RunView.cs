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
            Label(inside?"숨은 보물":AreaTitle(rewardZone)+"   /   "+chestNames[(int)chestGrade],240,25,Teal,.56f);
            Label(unlockChoice?"별자리 도안을 고르세요":"여정에 가져갈 선물 하나",240,49,Text,.88f);
            for(int i=0;i<offerCount;i++){
                int id=offers[i],x=CardX(i);
                bool active=rewardPick==i;
                var t=loot[id];
                int g=unlockChoice?id:t.sign;
                Color color=unlockChoice?RouteColor((Gift)id):Grade(t.tier);
                Box(x-72,73,144,130,active?Gold:Hex(0x435579));
                if(active){Rect(x-69,77,138,122,Tint(color,.075f));Icon("Mark",x,67,.65f,Gold);}
                Label((i+1).ToString(),x-56,87,active?Gold:Sky,.56f);
                Label(unlockChoice?"도안":grades[t.tier]+(t.relic?" 유물":" 아이템"),x,88,color,.53f);
                Shine(x,119,1.52f,Tint(color,.35f));
                if(unlockChoice)Constellation(id,x,119,.42f,active);
                else PocketIcon(id,x,119,.76f);
                Label(unlockChoice?names[id]+" · "+skills[id]:t.name,x,149,Text,.59f);
                Label(unlockChoice?skillTips[id]:t.tip,x,171,color,.46f);
                string requirement=proofs>=PatternCost?"선택 즉시 해금":NextPattern<0?"증표 "+ProofsLeft+"개 더 필요":"해금 대기 "+(pendingPatterns.Count+1)+"순위";
                Label(unlockChoice?requirement:g<0?"공통":names[g]+(g==rewardSign?"  추천":""),x,190,unlockChoice||g==rewardSign?Gold:Sky,.5f);
            }
            if(fieldReward&&!unlockChoice){
                Label("I  가방    /    별가루  "+stardust,121,221,Gold,.6f);
                Rect(260,209,196,24,PackSelect);
                Label(redrawn?"다시 뽑기 완료":"R  다시 뽑기   /   별가루 "+RedrawCost,358,221,CanRedraw?Teal:Sky,.56f);
            }else Label(unlockChoice?ProofCount+"   /   웨이브 첫 연결 +1   /   4개로 자동 해금":"이번 여정에만 적용   ·   I  가방",240,222,Sky,.54f);
            Label("A D  이동    SPACE / TAB  선택    숫자 / 클릭  바로 선택",240,248,Gold,.56f);
        }
    }
}
