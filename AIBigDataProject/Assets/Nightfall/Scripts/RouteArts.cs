using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        int coreFire,roarDir;
        float fireDelay;
        Vector2 fireStart;
        bool NewHit(Gift g,Vector2 targetPos,Vector2 origin,Vector2 from,int dir,bool last)
        {
            var delta=targetPos-origin;
            if(g==Gift.Leo){
                float reach=last?194:144;
                return delta.x*dir>=-(Own(Loot.Claw)?reach:25)&&delta.x*dir<=reach
                    &&targetPos.y<Mathf.Max(67,origin.y+30);
            }
            if(g==Gift.Cygnus)return delta.magnitude<=Radius(g,last);
            Vector2 line=origin-from;
            Vector2 foot=from+line*Mathf.Clamp01(Vector2.Dot(targetPos-from,line)/Mathf.Max(.01f,line.sqrMagnitude));
            return (targetPos-foot).magnitude<=(last?64:44);
        }
        void NewStrike(Vector2 at,bool last)
        {
            roarDir=facing;fireStart=approach+V(0,16);
            bool lion=route==Gift.Leo,swan=route==Gift.Cygnus;
            Sound(lion?hitTone:swan?chime:cutTone,lion?.63f:swan?1.61f:.79f);
            if(lion){shake=1.17f;routeRadius=last?194:144;}
            if(swan){
                immune=Mathf.Max(immune,last?.63f:.32f);
                if(last&&Own(Loot.Halo))wards=Mathf.Min(3,wards+1);
                foreach(var b in bolts){
                    if(b.friendly||(b.pos-at).magnitude>routeRadius)continue;
                    b.friendly=b.arrow=true;b.seek=ArrowTarget(b.pos);b.ttl=.74f;
                }
            }
            int flames=(last?3:2)+(Own(Loot.Ember)?1:0);
            if(Boss){
                if(!NewHit(route,V(bossX,42),at,fireStart,facing,last))return;
                if(swan&&!coreExtended){core+=.5f;coreExtended=true;}
                if(route==Gift.Draco){coreFire=flames;fireDelay=.24f;}
                Wound(null,lion?2:1);return;
            }
            for(int i=foes.Count-1;i>=0;i--){
                var f=foes[i];
                if(!NewHit(route,V(f.x,Rise(f)+17),at,fireStart,facing,last))continue;
                if(lion||swan){
                    f.charge=f.wind=0;f.locked=f.follow=false;f.rest=.32f;
                    if(swan)f.bind=Mathf.Max(f.bind,(last?1.45f:.85f)+(Own(Loot.Frost)?.6f:0));
                    else f.x=BoundX(f.x+Sign(f.x-at.x)*18,8);
                }else{f.burn=flames;f.burnDelay=.24f;}
                Wound(f,lion?(last?3:2):1);
            }
        }
        void BurnTick(float dt)
        {
            if(Boss){
                if(core>0&&coreFire>0&&(fireDelay-=dt)<=0){coreFire--;fireDelay=.28f;Wound(null);}
                return;
            }
            for(int i=foes.Count-1;i>=0;i--){
                var f=foes[i];
                if(f.burn<=0||(f.burnDelay-=dt)>0)continue;
                f.burn--;f.burnDelay=.28f;
                Flash(V(f.x,Rise(f)+25),RouteColor(Gift.Draco),.58f);Wound(f);
            }
        }
        void DrawNewArt(float x,float y,float t,float f,Color hue)
        {
            if(effectRoute==Gift.Leo){
                for(int side=-1;side<=1;side+=2){
                    if(side!=roarDir&&!Own(Loot.Claw))continue;
                    float tip=x+t*routeRadius*side;
                    for(int i=-3;i<=3;i++){
                        float h=183+i*8;
                        LinkLine(x,y,tip-i*i*side*3,h,Tint(hue,f*.68f),1.6f);
                        Spark(tip-i*i*side*3,h,f*.86f,Text);
                    }
                    Icon("MoonCrown",tip,174,.94f,Tint(hue,f));
                    Draw(art["Ripple"],tip,185,Tint(Gold,f),.35f,1.46f);
                }
            }else if(effectRoute==Gift.Cygnus){
                for(int i=0;i<16;i++){
                    float a=i*Mathf.PI/8+t*.44f,dx=Mathf.Cos(a)*routeRadius*t,dy=Mathf.Sin(a)*routeRadius*t;
                    LinkLine(x+dx*.63f,y+dy*.63f,x+dx,y+dy,Tint(hue,f*.67f),1);
                    Draw(art["Shard"],x+dx,y+dy,Tint(Ice,f),1,1.44f,-a*Mathf.Rad2Deg);
                }
            }else{
                for(int i=0;i<=17;i++){
                    float s=i/17f;
                    Vector2 p=Vector2.Lerp(fireStart,routeOrigin,s);
                    float v=220-p.y-Mathf.Sin(s*9+t*6)*9;
                    Shine(p.x,v,.53f,Tint(hue,f*.64f));
                    Draw(art["Shard"],p.x,v-7*Tide(i),Tint(i%2==0?hue:Gold,f),.8f,1.8f,-27);
                }
            }
            float Tide(int j)=>Mathf.Sin(j*4+t*5);
        }
    }
}
