using System.Collections.Generic;
using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        enum Loot { Quiver, Bow, Plume, Gale, Needle, Knot, Claw, Fang, Frost, Halo, Ember, Scale,
                    Sheath, Boots, Cloud, Blade, Lamp, Charm, Heart, Mirror, Song, Prism, Crown, Eclipse }
        readonly struct Treasure
        {
            public readonly string name,tip;
            public readonly int sign,tier;
            public readonly bool relic;
            public Treasure(string name,string tip,int sign,int tier,bool relic=false)
            {this.name=name;this.tip=tip;this.sign=sign;this.tier=tier;this.relic=relic;}
        }
        readonly Treasure[] loot={
            new("은깃 화살통","추적 화살 한 발 추가",0,1),
            new("사냥꾼의 활","공중 검격 적중 시 화살",0,2,true),
            new("바람의 깃","기류 폭과 활공 시간 증가",1,0),
            new("하늘 신발","공중 검격 피해 +1",1,1,true),
            new("은바늘","사슬 표식 검격 피해 +2",2,1),
            new("푸른 매듭","표식 검격으로 대시 회복",2,0,true),
            new("갈기 장식","포효가 뒤쪽까지 타격",3,1),
            new("황금 송곳니","대시로 벨 때 피해 +1",3,1,true),
            new("서리 날개","깃털 범위와 구속 강화",4,0),
            new("새벽의 고리","백조 완성 시 보호막 1칸",4,2,true),
            new("용의 불씨","불길 피해 한 번 추가",5,1),
            new("붉은 비늘","불붙은 적 검격 피해 +2",5,1,true),
            new("낡은 검집","첫 별 발도 피해 +1",-1,0),
            new("달빛 장화","대시 대기 시간 25% 단축",-1,0),
            new("구름 망토","공중 대시 한 번 추가",-1,1),
            new("별철 날","지상 세 번째 검격 +2",-1,0),
            new("등불 조각","첫 별 사거리 30 증가",-1,0),
            new("달의 부적","별길 대기 시간 30% 단축",-1,1,true),
            new("숲의 심장","별길 두 번 완성 시 회복",-1,2,true),
            new("거울 조각","정밀 회피 시 반격 화살",-1,1,true),
            new("고래의 노래","7초 내 다른 문양 완성 -1초",-1,1,true),
            new("밤의 프리즘","7초 내 같은 문양 완성 시 화살",-1,2,true),
            new("여명의 왕관","금빛 완성 시 보호막 1칸",-1,2,true),
            new("일식의 파편","7초 내 다른 금빛 문양에 폭발",-1,3,true)
        };
        const float RelayWindow=7;
        float relayTime;
        int previousSign=-1;
        int routes,lootBits,pathPairs;
        readonly List<int> stash=new List<int>(8);
        readonly int[] offers=new int[3];
        int offerCount,rewardPick;
        bool unlockChoice,fieldReward;
        System.Random dice;
        bool Own(Loot key)=>(lootBits&(1<<(int)key))!=0;
        void StartRun()
        {
            routes=lootBits=pathPairs=0;stash.Clear();
            dice=new System.Random(UnityEngine.Random.Range(0,int.MaxValue));
        }
        void OpenReward(bool field)
        {
            CancelPendingInputs();fieldReward=field;rewardPick=offerCount=0;
            int n=stage*3+cleared;
            unlockChoice=field&&(n==1||n==3||n==5);
            if(unlockChoice){
                // The last choice can recover the basic route passed over at the hall.
                // It only adds a path, never a third passive or F art.
                for(int i=n==5?0:3;i<6&&offerCount<offers.Length;i++)
                    if(!RouteAvailable((Gift)i))offers[offerCount++]=i;
            }
            if(offerCount==0)OfferItems();
            Set(Phase.Reward);
        }
        int Weight(int i,int slot)
        {
            var t=loot[i];
            if(Own((Loot)i)||t.sign>=0&&!RouteAvailable((Gift)t.sign))return 0;
            if(i==(int)Loot.Song&&(routes&(routes-1))==0)return 0;
            if(t.tier==3&&(stash.Count<4||!Own(Loot.Song)&&!Own(Loot.Prism)))return 0;
            for(int j=0;j<offerCount;j++)if(offers[j]==i)return 0;
            if(slot==3&&t.sign!=rewardSign)return 0;
            if(slot==0&&t.sign<0 || slot==1&&!t.relic || slot==2&&t.relic)return 0;
            int w=t.tier==0?12:t.tier==1?9:t.tier==2?5:3;
            return t.sign>=0&&t.sign==rewardSign?w*3:w;
        }
        int rewardSign;
        void OfferItems(int learned=-1)
        {
            rewardPick=offerCount=0;unlockChoice=false;
            rewardSign=learned>=0?learned:previousSign>=0?previousSign:(int)equipped;
            for(int slot=0;slot<3;slot++){
                int pool=slot==0?3:slot,count=0;
                while(true){
                    for(int i=0;i<loot.Length;i++)count+=Weight(i,pool);
                    if(count>0||pool<0)break;
                    pool=pool==3?0:-1;
                }
                if(count==0)break;
                int roll=dice.Next(count);
                for(int i=0;i<loot.Length;i++)if((roll-=Weight(i,pool))<0){offers[offerCount++]=i;break;}
            }
        }
        void RewardInput(Command c)
        {
            int dx=c.select==0?c.vertical:c.select;
            rewardPick=(rewardPick+dx+offerCount)%offerCount;
            int chosen=c.enter?rewardPick:c.number>0?c.number-1:-1;
            if(c.attack&&c.pointerValid&&c.pointer.y>=73&&c.pointer.y<=203){
                for(int i=0;i<offerCount;i++)if(Mathf.Abs(c.pointer.x-CardX(i))<72)chosen=i;
            }
            if(chosen<0||chosen>=offerCount)return;
            int id=offers[chosen];Sound(chime,1.32f);
            if(unlockChoice){
                routes|=1<<id;
                if(!HasTrail){route=(Gift)id;manual=false;}
                else if(HasPair)ProjectGuides();
                OfferItems(id);return;
            }
            lootBits|=1<<id;stash.Add(id);
            if(fieldReward&&cleared==2)health=Mathf.Min(5,health+1);
            airStock=AirStock;CancelPendingInputs();
            Notice(loot[id].name+"   획득     I  장비",1.4f);
            Set(Phase.Action);
        }
        void FinishBenefits(bool gold,bool mixed,bool repeated)
        {
            if(Own(Loot.Heart)&&++pathPairs%2==0)health=Mathf.Min(5,health+1);
            if(gold&&Own(Loot.Crown))wards=Mathf.Min(3,wards+1);
            if(repeated&&Own(Loot.Prism))Fire(hero+V(0,18),1);
            if(gold&&mixed&&Own(Loot.Eclipse)){
                Flash(hero+V(0,18),Gold,2);
                if(Boss)Wound(null,3);
                else for(int i=foes.Count-1;i>=0;i--)
                    if((V(foes[i].x,Rise(foes[i]))-hero).magnitude<165)Wound(foes[i],5);
            }
        }
    }
}
