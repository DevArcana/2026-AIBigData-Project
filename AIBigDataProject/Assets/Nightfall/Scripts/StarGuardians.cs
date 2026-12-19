using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        // The two current maps each host two guardians in their second and fourth encounters.
        int GuardianOf(int zone)=>regions[zone].guardian;
        int WaveGuardian=>waveIndex==2?GuardianOf(ArenaRegion(cleared)):-1;
        void SpawnGuardian(float x,int id)
        {
            Gift sign=(Gift)id;
            Pack(x,sign==Gift.Cygnus||sign==Gift.Orion);
            var f=foes[foes.Count-1];
            f.guardian=id;
            f.hp=f.max=sign switch{Gift.Cygnus=>20,Gift.Pegasus=>26,Gift.Leo=>34,_=>36};
        }
        float ChargeReach(Foe f)=>f.guardian==(int)Gift.Pegasus?240:Reach;
        float ChargeSpeed(Foe f)=>f.guardian==(int)Gift.Pegasus?548:f.guardian==(int)Gift.Leo?456:RunSpeed;
        static int FanWidth(Foe f)=>f.guardian==(int)Gift.Cygnus?1:0;
        static Vector2 VolleyDirection(Foe f,int lane)=>(f.aim+V(-f.aim.y,f.aim.x)*(.34f*lane)).normalized;
        void FireVolley(Foe f)
        {
            bool fan=f.guardian==(int)Gift.Cygnus,hunter=f.guardian==(int)Gift.Orion;
            Vector2 at=V(f.x,22+Rise(f));
            int width=FanWidth(f);
            for(int j=-width;j<=width;j++){
                bolts.Add(new Bolt{pos=at,velocity=VolleyDirection(f,j)*(fan?162:hunter?247:211),ttl=2.3f});
            }
            if(hunter)f.volley=(f.volley+1)%3;
            f.follow=hunter?f.volley!=0:!fan&&!f.follow;
            if(f.follow){f.wind=WindTime(f);f.locked=false;}
            else f.rest=fan?1.09f:1.48f;
        }
        void GuardianLanding(Foe f)
        {
            if(f.guardian!=(int)Gift.Leo)return;
            for(int dir=-1;dir<=1;dir+=2)
                bolts.Add(new Bolt{pos=V(f.x,14),velocity=V(162*dir,0),ttl=.97f});
            Flash(V(f.x,12),Gold,1.21f);
        }
        void GuardianAura(Foe f,float x,float y)
        {
            if(f.guardian<0){
                if(f.elite){Icon("MoonCrown",x,y-42,.29f,Gold);Spark(x,y-43,.46f,Text);}
                return;
            }
            Color hue=RouteColor((Gift)f.guardian);
            Shine(x,y-14,1.87f,Tint(hue,.47f));
            Draw(art["Ripple"],x,y+21,hue,1.13f,.15f);
            if(f.guardian==(int)Gift.Leo){
                Icon("MoonCrown",x,y-12,.65f,Tint(Gold,.77f));
                for(int i=0;i<9;i++){
                    float a=i*Mathf.PI/8;
                    Draw(art["Shard"],x+39*Mathf.Cos(a),y-4-39*Mathf.Sin(a),hue,.54f+.23f*Beat,1.35f,a*Mathf.Rad2Deg);
                }
                return;
            }
            if(f.guardian==(int)Gift.Orion){
                float u=x+f.dir*31;
                for(int d=-1;d<=1;d+=2){
                    LinkLine(u,y,u-11*f.dir,y+d*28,hue,1.4f);
                    LinkLine(u-11*f.dir,y+d*28,u-21*f.dir,y,Gold,.78f);
                }
                for(int j=-1;j<=1;j++)Draw(art["Shard"],x-30*f.dir,y+j*9,Gold,.85f,1.46f);
                return;
            }
            if(f.guardian==(int)Gift.Pegasus){
                Icon("Slipstream",x, y-3,.99f,Tint(hue,.85f));
                for(int i=0;i<4;i++){
                    float shift=Mathf.Repeat(runTime*74+i*13,48);
                    Draw(art["Shard"],x-f.dir*(shift+17),y-15+i*9,Tint(hue,1-shift/48),.91f,1.74f,0);
                }
                return;
            }
            for(int side=-1;side<=1;side+=2){
                for(int j=0;j<3;j++){
                    float u=x+side*(22+j*6),v=y-21+j*8+3*Beat;
                    Draw(art["Shard"],u,v,Tint(hue,.84f),.76f,1.89f,side*(33+j*9));
                }
            }
        }
    }
}
