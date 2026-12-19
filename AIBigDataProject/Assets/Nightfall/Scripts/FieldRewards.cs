using System.Collections.Generic;
using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        enum ChestGrade { Wood, Silver, Gold, Starlight }
        static readonly string[] chestNames={"나무 상자","은빛 상자","황금 상자","별빛 상자"};
        ChestGrade ChestAt(int index)=>regions[ArenaRegion(index)].chest;
        static readonly int[,] odds={
            {70,25,5,0},{30,50,18,2},{0,40,50,10},{0,0,70,30}
        };
        const int DustDrop=-1,HealDrop=-2,RedrawCost=5;
        sealed class Pickup
        {
            public Vector2 origin;
            public int id;
            public float age;
        }
        readonly List<Pickup> pickups=new();
        int pendingGear,stardust,chestMask;
        void ResetFieldRewards()
        {
            pickups.Clear();pendingGear=chestMask=0;
        }
        void DropFor(Foe foe)
        {
            if(foe.noDrops)return;
            if(!inside&&InWave&&Here==8&&!revived){
                revivedSkin=foe.skin;revived=true;reviveAt=foe.x;reviveLeft=1.25f;
            }
            Vector2 origin=V(foe.x,Rise(foe)+24);
            pickups.Add(new Pickup{origin=origin,id=DustDrop});
            if(foe.guardian>=0)return;
            if(!foe.elite&&dice.Next(100)<5)
                pickups.Add(new Pickup{origin=origin+V(-12,4),id=HealDrop});
            if(!foe.elite&&dice.Next(100)>=3)return;
            int id=RollEquipment(foe.elite?ChestGrade.Gold:ChestGrade.Wood,foe.elite?1:0,foe.elite?3:1,
                foe.elite?GearType.Any:GearType.Item,pendingGear,false);
            if(id<0){stardust+=foe.elite?RedrawCost:1;return;}
            pendingGear|=1<<id;
            pickups.Add(new Pickup{origin=origin+V(13,5),id=id});
        }
        Vector2 DropPosition(Pickup drop)
        {
            float t=Mathf.Clamp01((drop.age-.17f)/.34f);
            return Vector2.Lerp(drop.origin,hero+V(0,19),t*t)+V(0,Mathf.Sin(drop.age*6.16f)*20);
        }
        // Settle before transitions so a vault switch or a quick chest open cannot lose or duplicate loot.
        void Gather(float dt,bool all=false)
        {
            for(int i=pickups.Count-1;i>=0;i--){
                var p=pickups[i];p.age+=dt;
                if(!all&&p.age<.51f)continue;
                pickups.RemoveAt(i);
                if(p.id==DustDrop){stardust++;continue;}
                if(p.id==HealDrop){
                    if(health<5){health++;Notice("생명 +1");}
                    else{stardust++;Notice("생명 가득   /   별가루 +1");}
                }else{
                    pendingGear&=~(1<<p.id);
                    if(GrantGear(p.id))Notice(loot[p.id].name+"  획득   /   I  가방",1.9f);
                }
                Flash(hero+V(0,19),p.id==HealDrop?Pink:Grade(loot[p.id].tier),.72f);
                Sound(chime,1.48f);
            }
        }
        float ChestX(int index)=>ArenaCenter(index)+(stage==1&&index==1?-56:44);
        bool WaitingChest(int i)=>(chestMask&(1<<i))!=0;
        int NearbyChest {
            get {
                if(inside||Boss||InWave||Riding||hero.y>38)return -1;
                for(int i=0;i<Encounters;i++)if(WaitingChest(i)&&Mathf.Abs(hero.x-ChestX(i))<43)return i;
                return -1;
            }
        }
        void LeaveChest(int index)
        {
            chestMask|=1<<index;
            Notice(chestNames[(int)ChestAt(index)]+"   /   지도에 표시됨",2);
        }
        void TakeChest(int index)
        {
            if(!WaitingChest(index)||index!=NearbyChest)return;
            chestMask&=~(1<<index);
            Sound(chime,1.13f);
            OpenReward(ArenaRegion(index));
        }
        Color ChestInk(int index)=>ChestAt(index) switch{
            ChestGrade.Wood=>Hex(0xf2ae70),ChestGrade.Silver=>Ice,ChestGrade.Gold=>Gold,_=>ChainColor
        };
        void ChestIcon(float x,float y,Color edge,float size)
        {
            void Block(int u,int v,int w,int h,Color c)=>Rect(x+u*size,y+v*size,w*size,h*size,c);
            Block(-13,-7,26,16,Ink);Block(-10,-10,20,4,Ink);
            Block(-9,-9,18,2,edge);Block(-12,-6,24,5,edge);
            Block(-11,-5,22,4,Blue);Block(-12,0,24,8,edge);Block(-11,1,22,6,PackSelect);
            Block(-7,-7,14,2,PackSelect);Block(-6,-6,12,1,Tint(edge,.66f));
            Block(-7,3,14,1,Tint(edge,.48f));Block(-7,6,14,1,Ink);
            Block(-9,-9,6,1,Text);Block(-11,-6,1,2,Text);
            for(int d=-1;d<=1;d+=2)Block(d*8-1,-7,2,14,edge);
            Block(-3,-3,6,7,Ink);Block(-2,-2,4,5,edge);Block(-1,-1,2,2,Text);Block(0,1,1,2,Ink);
        }
        void FieldLootView()
        {
            foreach(var p in pickups){
                var at=DropPosition(p);
                float y=220-at.y;
                if(p.id==DustDrop){Shine(at.x,y,.5f,Gold);Spark(at.x,y,.81f,Text);}
                else if(p.id==HealDrop)Icon("09_Heart",at.x,y,.95f);
                else{
                    Shine(at.x,y,1.2f,Grade(loot[p.id].tier));
                    PocketIcon(p.id,Mathf.RoundToInt(at.x),Mathf.RoundToInt(y),.54f);
                }
            }
            if(inside||InWave)return;
            for(int i=0;i<Encounters;i++){
                if(!WaitingChest(i))continue;
                float x=ChestX(i);
                if(!Visible(x))continue;
                Color ink=ChestInk(i);
                Shine(x,204,1.27f,Tint(ink,.5f+.23f*Beat));
                ChestIcon(x,211,ink,1);
                for(int j=0;j<4;j++)Spark(x-13+9*j,200-(runTime*19+j*17)%32,.35f,ink);
                Icon("Mark",x,181-3*Beat,.77f,ink);
            }
        }
    }
}
