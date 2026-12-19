using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        // Blessings and the manual F art stay equipped. The right button has its own route.
        public Gift route { get; private set; }
        Gift effectRoute;
        bool coreRoute, coreExtended, coreMarked;
        Vector2 routeOrigin;
        float routeEffect, routeRadius;
        const float RouteLife=.36f, ArrowRange=215;
        static readonly Color ChainColor=Hex(0xd3a5ff);
        static readonly string[] skills={"추적 화살","상승 기류","사슬 구속","황금 포효","서리 깃털","용의 숨결"};
        static readonly string[] skillTips={
            "가까운 적을 화살로 공격",
            "아래 적을 공중으로",
            "적을 묶고 다음 검격 +2",
            "전방을 휩쓰는 충격파",
            "적탄 반사와 빙결",
            "이동 경로에 불길"
        };
        static Color RouteColor(Gift g)=>g==Gift.Orion?Hex(0xffaa5a):g==Gift.Pegasus?Teal:g==Gift.Andromeda?ChainColor:
            g==Gift.Leo?Hex(0xffcf56):g==Gift.Cygnus?Hex(0x83cdff):Hex(0xff8169);

        public bool RouteAvailable(Gift g)=>(routes & (1<<(int)g))!=0;
        void CycleRoute(int step)
        {
            if(Cooling||target>=0||cutQueue>=0)return;
            if(Sealed?stars>0:!CanFinish)return;
            int options=Sealed?activeRoutes:finishMask;
            if((options&(options-1))==0)return;
            int id=(int)route;
            do{id=(id+(step>0?1:5))%6;}while((options&(1<<id))==0);
            route=(Gift)id;
            if(Sealed)Plot();
            else manual=true;
            Sound(chime,.87f+.19f*id);
            Notice(names[id]+"   /   "+(Sealed?"풀린 별로 점프":skillTips[id]),.74f);
        }
        void EndCoreFlight()
        {
            CancelPendingInputs();target=-1;
            coreFire=0;pulse=routeEffect=skyAfterglow=0;manual=coreRoute=coreMarked=coreExtended=false;
        }
        Foe ArrowTarget(Vector2 start)
        {
            Foe victim=null;
            float best=ArrowRange*ArrowRange;
            foreach(var f in foes){
                if(!Visible(f.x,0))continue;
                float d=(V(f.x,Rise(f)+17)-start).sqrMagnitude;
                if(d>best)continue;
                best=d;victim=f;
            }
            return victim;
        }
        float Radius(Gift g,bool last)=>g==Gift.Pegasus?(last?81:55)+(Own(Loot.Plume)?29:0):
            g==Gift.Cygnus?(last?138:98)+(Own(Loot.Frost)?38:0):(last?146:105);
        static bool WithinRoute(Gift g,Vector2 delta,float radius)
        {
            if(g==Gift.Pegasus)return Mathf.Abs(delta.x)<=radius&&delta.y<=46;
            return delta.sqrMagnitude<=radius*radius;
        }
        void RouteStrike(Vector2 at,bool last)
        {
            effectRoute=route;routeOrigin=at;routeEffect=RouteLife;
            routeRadius=Radius(route,last);
            if((int)route>=3){NewStrike(at,last);return;}
            if(route==Gift.Orion){
                var enemy=ArrowTarget(at);
                if(!Boss&&enemy==null)return;
                for(int i=0;i<(last?2:1)+(Own(Loot.Quiver)?1:0);i++)
                    bolts.Add(new Bolt{friendly=true,arrow=true,seek=enemy,pos=at+V(0,i*12),ttl=.84f});
                Sound(cutTone,1.52f);
                return;
            }
            bool wings=route==Gift.Pegasus;
            if(wings){
                glide=Mathf.Max(glide,Own(Loot.Plume)?1.85f:.9f);vy=196;airDash=true;
                Sound(jumpTone,1.37f);
            }else Sound(cutTone,.83f);
            if(Boss){
                if(!WithinRoute(route,V(bossX,42)-at,routeRadius))return;
                if(!coreExtended){core+=.5f;coreExtended=true;}
                if(!wings)coreMarked=true;
                Wound(null);
                return;
            }
            if(!wings){
                for(int i=bolts.Count-1;i>=0;i--){
                    var b=bolts[i];
                    if(b.friendly||!WithinRoute(route,b.pos-at,routeRadius))continue;
                    Flash(b.pos,ChainColor,.55f);bolts.RemoveAt(i);
                }
            }
            for(int i=foes.Count-1;i>=0;i--){
                var f=foes[i];
                if(!WithinRoute(route,V(f.x,Rise(f)+17)-at,routeRadius))continue;
                f.charge=f.wind=0;f.rest=.32f;f.follow=f.locked=false;
                if(wings){
                    f.rise=.85f;f.bind=Mathf.Max(f.bind,.85f);
                    Wound(f,last?2:1);
                }else{
                    f.mark=last?2.4f:1.55f;f.bind=Mathf.Max(f.bind,f.mark);
                    Flash(V(f.x,Rise(f)+17),ChainColor,.61f);
                    Wound(f,1);
                }
            }
        }
    }
}
