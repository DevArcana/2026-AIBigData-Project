using System.Collections.Generic;
using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        // Keep catalogue indices stable for the actual triangle. Lower Vmag is brighter.
        readonly int[] restored=new int[6], primary=new int[6];
        const int RouteLimit=3;
        const int PatternCost=4;
        // Shared proofs pay for the oldest pending pattern unless the player pins another.
        readonly List<int> pendingPatterns=new(6);
        readonly Queue<int> unlockShows=new(6);
        int proofs,provedWaves,piercedGuards;
        int NextPattern=>pendingPatterns.Count==0?-1:pendingPatterns[0];
        bool AllPatternsKnown=>CountBits(routes)+pendingPatterns.Count==names.Length;
        bool crossedGuardian;
        bool HasPattern(int g)=>pendingPatterns.Contains(g);
        bool Discovered(int g)=>HasPattern(g)||RouteAvailable((Gift)g);
        string ProofCount=>proofs>=PatternCost?"증표 "+proofs+"개":"증표 "+proofs+"/"+PatternCost;
        int ProofsLeft=>PatternCost-proofs;
        void PrioritizePattern(int g)
        {
            if(g==NextPattern||!pendingPatterns.Remove(g))return;
            pendingPatterns.Insert(0,g);
            Sound(chime,1.25f);
        }
        void FindPattern(int g)
        {
            if(Discovered(g))return;
            pendingPatterns.Add(g);
            packTab=2;packIndex=g;
            ResolvePatterns();
        }
        void GainProofs(int amount,string source)
        {
            proofs+=amount;
            proofMessage=source+"  +"+amount;
            proofPulse=1.9f;
            ResolvePatterns();
        }
        // Called for both arrival orders. Only the visual notification waits for gameplay.
        void ResolvePatterns()
        {
            while(NextPattern>=0&&proofs>=PatternCost){
                int g=NextPattern;
                proofs-=PatternCost;
                LearnRoute(g);
                unlockShows.Enqueue(g);
                proofMessage="해금에 증표 "+PatternCost+"개 사용";
                proofPulse=2.25f;
            }
        }
        // Count each of the 16 field waves, the two side paths and the final
        // seal once per run. Revisiting a vault or repeating a combo cannot farm it.
        int WaveSlot=>(stage*Encounters+cleared)*2+waveIndex-1;
        void ProveRoute(bool seal)
        {
            int slot;
            if(Boss){
                if(!seal)return;
                slot=18;
            }else{
                if(!restoringCut||!inside&&(!InWave||spawning))return;
                slot=inside?16+stage:WaveSlot;
            }
            bool extra=!Boss&&!inside&&crossedGuardian&&(piercedGuards&(1<<slot))==0;
            int gain=(provedWaves&(1<<slot))==0?1:0;
            provedWaves|=1<<slot;
            if(extra){piercedGuards|=1<<slot;gain++;}
            if(gain==0||routes==63)return;
            GainProofs(gain,seal?"봉인 해제":extra?"수호자 관통":inside?"숨은 길":"세 별 연결");
        }
        int activeRoutes,ascended;
        public bool RouteActive(Gift sign)=>(activeRoutes&(1<<(int)sign))!=0;
        bool Ascended(int g)=>(ascended&(1<<g))!=0;
        int ActiveCount=>CountBits(activeRoutes);
        static int CountBits(int bits)
        {
            int count=0;
            for(;bits!=0;bits&=bits-1)count++;
            return count;
        }
        Gift ActiveAt(int slot)
        {
            for(int i=0;i<names.Length;i++)
                if(RouteActive((Gift)i)&&slot--==0)return (Gift)i;
            throw new System.ArgumentOutOfRangeException(nameof(slot));
        }
        // Blessings keep their passive and F skill independently of the three combat paths.
        bool LoadoutLocked=>target>=0||Sealed&&stars>0;
        bool ChangeRoutes(int add,int remove)
        {
            if(LoadoutLocked)return false;
            int mask=activeRoutes;
            if(remove>=0)mask&=~(1<<remove);
            if(add>=0)mask|=1<<add;
            if(mask==0||(mask&~routes)!=0||CountBits(mask)>RouteLimit||mask==activeRoutes)return false;
            activeRoutes=mask;
            CancelPendingInputs();
            if(!RouteActive(route))route=add>=0?(Gift)add:ActiveAt(0);
            if(Sealed)Plot();
            else if(HasPair)ProjectGuides();
            return true;
        }
        int shieldLights, swordCharge;
        int RestoredCount(int g)=> (restored[g]&1)+((restored[g]>>1)&1)+((restored[g]>>2)&1);
        bool LitStar(int g,int i)=>(restored[g]&(1<<i))!=0;
        int BrightestMissing(int g)=>BrightestOutside(g,restored[g]);
        int BrightestOutside(int g,int used)
        {
            int next=-1;
            for(int i=0;i<3;i++)
                if((used&(1<<i))==0&&(next<0||chart[g,i].magnitude<chart[g,next].magnitude))next=i;
            return next;
        }
        void ResetCollection()
        {
            System.Array.Clear(restored,0,restored.Length);
            System.Array.Clear(primary,0,primary.Length);
            activeRoutes=ascended=shieldLights=swordCharge=0;
            proofs=provedWaves=piercedGuards=0;crossedGuardian=false;
            pendingPatterns.Clear();unlockShows.Clear();
            proofPulse=unlockTime=0;proofMessage=null;
            packTab=2;packIndex=0;
        }
        void LearnRoute(int g)
        {
            if(RouteAvailable((Gift)g))return;
            pendingPatterns.Remove(g);
            routes|=1<<g;
            if(ActiveCount<RouteLimit)activeRoutes|=1<<g;
            primary[g]=BrightestMissing(g);
            restored[g]=1<<primary[g];
            packTab=2;packIndex=g;
        }
        bool CollectStars(int g)
        {
            if(!RouteAvailable((Gift)g)||restored[g]==7)return false;
            int amount=Own(Loot.Telescope)?2:1;
            while(amount-- > 0 && restored[g]!=7)restored[g]|=1<<BrightestMissing(g);
            Sound(chime,restored[g]==7?1.75f:1.4f);
            return true;
        }

        // Effects are game rules keyed by the primary spectral class of the selected star.
        static string LightTip(char type)=>type switch{
            'O' or 'B'=>"필드 별길 대기 -0.35초",
            'A'=>"추적 화살 한 발 추가",
            'F' or 'G'=>"세 번 완성 시 보호막 +1",
            'K'=>"다음 검격 피해 +1",
            _=>"다음 3타 피해 +2"
        };
        float StarBenefit(int g)
        {
            if(restored[g]!=7)return 0;
            switch(chart[g,primary[g]].spectral[0]){
                case 'O':case 'B':return .35f;
                case 'A':Fire(hero+V(0,16),1);break;
                case 'F':case 'G':
                    if(++shieldLights==3){shieldLights=0;wards=Mathf.Min(3,wards+1);}
                    break;
                case 'K':swordCharge=1;break;
                case 'M':swordCharge=2;break;
            }
            return 0;
        }
        int StarlitDamage=>swordCharge==2&&combo!=2?0:swordCharge;
    }
}
