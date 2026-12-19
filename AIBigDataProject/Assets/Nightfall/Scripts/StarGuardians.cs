using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        int GuardianOf(int zone)=>regions[zone].guardian;
        int WaveGuardian=>waveIndex==2?GuardianOf(ArenaRegion(cleared)):-1;
        void SpawnGuardian(float x,int id)
        {
            Pack(x,false);
            var f=foes[foes.Count-1];
            f.guardian=id;
            f.hp=f.max=Mathf.CeilToInt(LegacyLife(GuardianSheet(id))*BossMultiplier);
            ResetKeeper(f);
        }
        float ChargeReach(Foe f)=>Reach+(f.skin==22||f.skin==30?36:0);
        float ChargeSpeed(Foe f)=>RunSpeed+(f.skin==20||f.skin==30?52:0);
        static int FanWidth(Foe f)=>f.skin==3||f.skin==5||f.skin==26?1:0;
        static Vector2 VolleyDirection(Foe f,int lane)=>(f.aim+V(-f.aim.y,f.aim.x)*(.34f*lane)).normalized;
        void FireVolley(Foe f)
        {
            Vector2 at=V(f.x,22+Rise(f));
            int width=FanWidth(f);
            for(int j=-width;j<=width;j++)
                bolts.Add(new Bolt{pos=at,velocity=VolleyDirection(f,j)*(width>0?209:stage==0?252:279),ttl=2.3f});
            f.follow=width==0&&!f.follow;
            if(f.follow){f.wind=WindTime(f);f.locked=false;}
            else f.rest=width>0?1.02f:1.21f;
        }
        void GuardianLanding(Foe f)
        {
            if(f.skin!=28&&f.skin!=24)return;
            for(int dir=-1;dir<=1;dir+=2)
                bolts.Add(new Bolt{pos=V(f.x,14),velocity=V(196*dir,0),ttl=.97f});
            Flash(V(f.x,12),Gold,1.21f);
        }
    }
}
