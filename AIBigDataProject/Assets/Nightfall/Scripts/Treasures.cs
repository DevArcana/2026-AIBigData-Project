using System.Collections.Generic;
using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        enum Loot { Quiver, Bow, Plume, Gale, Needle, Knot, Claw, Fang, Frost, Halo, Ember, Scale,
                    Sheath, Boots, Cloud, Blade, Lamp, Charm, Heart, Mirror, Song, Prism, Crown, Eclipse,
                    Telescope, Compass }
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
            new("일식의 파편","7초 내 다른 금빛 문양에 폭발",-1,3,true),
            new("고대의 망원경","별길 한 번에 두 별 복원",-1,1,true),
            new("천구의 나침반","마지막 상자에 별자리 도안",-1,2,true)
        };
        const float RelayWindow=7;
        float relayTime;
        int previousSign=-1;
        int routes,lootBits,pathPairs;
        readonly List<int> stash=new List<int>(8);
        readonly int[] offers=new int[3];
        int offerCount,rewardPick;
        bool unlockChoice,fieldReward,redrawn;
        int rewardZone,rewardSign;
        ChestGrade chestGrade;
        enum GearType { Any, Item, Relic }
        System.Random dice;
        bool Own(Loot key)=>(lootBits&(1<<(int)key))!=0;
        void StartRun()
        {
            routes=lootBits=pathPairs=stardust=0;stash.Clear();
            ResetCollection();
            dice=new System.Random(UnityEngine.Random.Range(0,int.MaxValue));
        }
        bool GrantGear(int id)
        {
            if(Own((Loot)id))return false;
            lootBits|=1<<id;stash.Add(id);
            packTab=loot[id].relic?1:0;
            packIndex=CountGear(packTab)-1;
            return true;
        }
        // Zone zero belongs to the hidden vault. Field chests retain their original zone on backtracking.
        void OpenReward(int zone)
        {
            Gather(0,true);
            CancelPendingInputs();fieldReward=zone>0;rewardPick=offerCount=0;redrawn=false;
            rewardZone=zone;
            chestGrade=fieldReward?regions[zone].chest:ChestGrade.Gold;
            rewardSign=GuardianOf(zone)>=0?GuardianOf(zone):previousSign>=0?previousSign:(int)route;
            // Only the first chest and the compass offer an extra path. Boss inheritances are independent.
            if(rewardZone==2||rewardZone==13&&Own(Loot.Compass)){
                for(int i=rewardZone==2?3:0;i<names.Length&&offerCount<offers.Length;i++)
                    if(!Discovered(i))offers[offerCount++]=i;
            }
            unlockChoice=offerCount>0;
            Set(Phase.Reward);
            if(!unlockChoice)OfferItems();
        }
        bool EligibleGear(int id,int excluded,GearType type)
        {
            var t=loot[id];
            if(((lootBits|excluded)&(1<<id))!=0||t.sign>=0&&!RouteAvailable((Gift)t.sign))return false;
            if(type==GearType.Item&&t.relic||type==GearType.Relic&&!t.relic)return false;
            if(id==(int)Loot.Song&&(routes&(routes-1))==0)return false;
            if(id==(int)Loot.Compass&&(stage==1&&cleared>=Encounters||(routes|patterns)==63))return false;
            if(id==(int)Loot.Eclipse&&(stash.Count<4||!Own(Loot.Song)&&!Own(Loot.Prism)))return false;
            return true;
        }
        // Draw a rarity first. A tier with more items must not steal probability from another.
        int RollEquipment(ChestGrade grade,int low,int high,GearType type,int exclude,bool preferSign)
        {
            int possible=0;
            for(int i=0;i<loot.Length;i++){
                int t=loot[i].tier;
                if(t>=low&&t<=high&&EligibleGear(i,exclude,type))possible|=1<<t;
            }
            int total=0;
            for(int t=low;t<=high;t++)if((possible&(1<<t))!=0)total+=odds[(int)grade,t];
            if(total==0)return -1;
            int roll=dice.Next(total);
            for(int tier=low;tier<=high;tier++){
                if((possible&(1<<tier))==0)continue;
                if((roll-=odds[(int)grade,tier])>=0)continue;
                int n=0,choiceId=-1;
                for(int i=0;i<loot.Length;i++){
                    if(loot[i].tier!=tier||!EligibleGear(i,exclude,type))continue;
                    if(preferSign&&loot[i].sign==rewardSign)return i;
                    if(dice.Next(++n)==0)choiceId=i;
                }
                return choiceId;
            }
            return -1;
        }
        int PickCard(int slot,int exclude,int previous)
        {
            // Reserve the middle card for a collection aid or an upper-grade boss relic.
            if(slot==1&&(rewardZone==2||rewardZone==6)){
                int id=(int)(rewardZone==2?Loot.Telescope:Loot.Compass);
                if(EligibleGear(id,exclude,GearType.Relic))return id;
            }
            int reserved=slot==0&&rewardZone==2?1<<(int)Loot.Telescope:
                slot==0&&rewardZone==6?1<<(int)Loot.Compass:0;
            GearType category=!fieldReward||slot==1?GearType.Relic:GearType.Any;
            if(slot==1&&GuardianOf(rewardZone)>=0){
                int rare=RollEquipment(ChestGrade.Starlight,2,3,GearType.Relic,exclude|previous,false);
                if(rare<0&&previous!=0)rare=RollEquipment(ChestGrade.Starlight,2,3,GearType.Relic,exclude,false);
                if(rare>=0)return rare;
            }
            int result=RollEquipment(chestGrade,0,3,category,exclude|reserved|previous,slot==0);
            if(result<0&&previous!=0)result=RollEquipment(chestGrade,0,3,category,exclude|reserved,slot==0);
            // An exhausted pool falls back one grade at a time, never to a duplicate.
            for(int tier=3;tier>=0&&result<0;tier--){
                result=RollEquipment(ChestGrade.Silver,tier,tier,category,exclude|reserved|previous,slot==0);
                if(result<0&&previous!=0)result=RollEquipment(ChestGrade.Silver,tier,tier,category,exclude|reserved,slot==0);
            }
            if(result<0)result=RollEquipment(ChestGrade.Silver,0,3,GearType.Any,exclude,slot==0);
            return result;
        }
        void OfferItems(int previous=0)
        {
            rewardPick=offerCount=0;unlockChoice=false;
            int excluded=0;
            for(int slot=0;slot<offers.Length;slot++){
                int id=PickCard(slot,excluded,previous);
                if(id<0)break;
                offers[offerCount++]=id;excluded|=1<<id;
            }
            if(offerCount==0){
                wards=Mathf.Min(3,wards+1);
                health=Mathf.Min(5,health+1);
                Notice("남은 장비 없음   /   생명과 보호막 회복");
                Set(Phase.Action);
            }
        }
        int OfferMask {
            get {
                int mask=0;
                for(int j=0;j<offerCount;j++)mask|=1<<offers[j];
                return mask;
            }
        }
        bool CanRedraw=>fieldReward&&!unlockChoice&&!redrawn&&stardust>=RedrawCost;
        void RewardInput(Command c)
        {
            if(offerCount<=0)return;
            if(CanRedraw&&(c.restart||c.attack&&c.pointerValid&&new Rect(260,208,196,26).Contains(c.pointer))){
                int previous=OfferMask;
                OfferItems(previous);
                if(OfferMask!=previous){redrawn=true;stardust-=RedrawCost;Sound(chime,1.18f);}
                return;
            }
            int dx=c.select==0?c.vertical:c.select;
            rewardPick=(rewardPick+dx+offerCount)%offerCount;
            int chosen=c.enter?rewardPick:c.number>0?c.number-1:-1;
            if(c.attack&&c.pointerValid&&c.pointer.y>=73&&c.pointer.y<=203){
                for(int i=0;i<offerCount;i++)if(Mathf.Abs(c.pointer.x-CardX(i))<72)chosen=i;
            }
            if(chosen<0||chosen>=offerCount)return;
            int id=offers[chosen];Sound(chime,1.32f);
            if(unlockChoice){
                FindPattern(id);
                rewardSign=id;OfferItems();return;
            }
            GrantGear(id);
            if(rewardZone==3||rewardZone==10)health=Mathf.Min(5,health+1);
            airStock=AirStock;CancelPendingInputs();
            Notice(loot[id].name+"   획득     I  가방",1.4f);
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
