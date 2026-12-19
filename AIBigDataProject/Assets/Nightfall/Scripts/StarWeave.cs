using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        readonly Vector2[] tips=new Vector2[6];
        int finishMask,goldGuide=-1,hoverGuide=-1;
        bool manual,quickHop,quickFree,quickKey,freeAim,secondAim;
        Vector2 quickAim,tipMin,tipMax;
        float linkTime,freeWait;
        bool HasTrail=>Drawing&&stars>0;
        bool Middle=>HasTrail&&!Riding&&cutQueue<0;
        bool Cooling=>!Boss&&chartWait>0;
        bool HasPair=>HasTrail&&stars==2;
        bool CanFinish=>HasPair&&finishMask!=0;
        bool GuideOpen(int i)=>HasPair&&i>=0&&i<tips.Length&&(finishMask&(1<<i))!=0;
        void ClearGuides()
        {
            finishMask=0;goldGuide=hoverGuide=-1;
            manual=secondAim=freeAim=false;
        }
        void ForgetTrail()
        {
            stars=released=0;ArrayClear();ClearGuides();linkTime=0;EndFocus();
        }
        Vector2 StepPoint(Vector2 at)
        {
            var pos=hero+V(0,16);
            var dest=pos+Vector2.ClampMagnitude(at-pos,ReachSky);
            float x=BoundX(Mathf.Clamp(dest.x,scroll+13,scroll+467),3);
            return V(x,Mathf.Clamp(dest.y,Mathf.Max(RoadHeight(x)+17,lift-16),Mathf.Min(283,lift+166)));
        }

        // Use the actual two landing points as an oriented baseline. The catalogue
        // triangle may rotate, reflect and scale, but its third vertex never slides
        // with the pointer, snaps onto a wall or changes the player's first two cuts.
        void ProjectGuides()
        {
            ClearGuides();
            if(!HasPair)return;
            var v=points[1]-points[0];
            if(v.sqrMagnitude<64)return;
            var normal=V(-v.y,v.x);
            float phase=Current.age*2*Mathf.PI/Cycle,bestMoon=float.NegativeInfinity;
            var axis=V(Mathf.Cos(phase),Mathf.Sin(phase));
            float left=BoundX(scroll+14,5),right=BoundX(scroll+466,5);
            float bottom=Mathf.Max(17,lift-5),top=Mathf.Min(283,lift+162);
            tipMin=tipMax=points[1];
            for(int i=0;i<6;i++){
                if(!RouteActive((Gift)i))continue;
                float best=float.NegativeInfinity;
                // Prefer catalogue order. The team rules allow cutting stars in
                // any order, so test the other edges when the usual one won't fit.
                for(int a=0;a<3;a++)for(int b=0;b<3;b++){
                    if(a==b)continue;
                    var edge=chart[i,b].offset-chart[i,a].offset;
                    var tail=chart[i,3-a-b].offset-chart[i,b].offset;
                    float along=Vector2.Dot(edge,tail)/edge.sqrMagnitude;
                    float across=(edge.x*tail.y-edge.y*tail.x)/edge.sqrMagnitude;
                    for(int side=1;side>=-1;side-=2){
                        var p=points[1]+along*v+side*across*normal;
                        if(p.x<left||p.x>right||p.y<bottom||p.y>top||p.y<RoadHeight(p.x)+17)continue;
                        float dist=(p-points[1]).sqrMagnitude;
                        if(dist<22*22||dist>ReachSky*ReachSky||(p-points[0]).sqrMagnitude<18*18)continue;
                        float gap=62;
                        for(int j=0;j<i;j++)if(GuideOpen(j))gap=Mathf.Min(gap,(p-tips[j]).magnitude);
                        if(gap<26)continue;
                        float score=gap-(a*3+b)*9+(side==1?3:0);
                        if(score>best){best=score;tips[i]=p;}
                    }
                }
                if(float.IsNegativeInfinity(best))continue;
                finishMask|=1<<i;
                tipMin=Vector2.Min(tipMin,tips[i]);tipMax=Vector2.Max(tipMax,tips[i]);
                float moon=Vector2.Dot(chart[i,MoonIndex(i)].offset.normalized,axis);
                if(moon>bestMoon){bestMoon=moon;goldGuide=i;}
            }
            if(CanFinish&&!GuideOpen((int)route))route=(Gift)goldGuide;
        }

        void FocusGuide(Vector2 aim,bool key)
        {
            hoverGuide=-1;
            if(!CanFinish||freeAim)return;
            var start=hero+V(0,16);
            var ray=aim-start;
            float best=float.PositiveInfinity;
            for(int i=0;i<6;i++){
                if(!GuideOpen(i))continue;
                var to=tips[i]-start;
                float gap=(aim-tips[i]).magnitude;
                float dot=Vector2.Dot(ray.normalized,to.normalized);
                // Hit the marker itself or flick through it. Q/scroll only gives
                // a preference for a close call, never a free third hit.
                bool hit=key?dot>.58f:gap<=Mathf.Clamp(to.magnitude*.33f,13,25)||
                    ray.sqrMagnitude>to.sqrMagnitude*.48f&&dot>.976f;
                if(!hit)continue;
                // Markers are at least 26px apart. A direct click stays exact
                // even if the hero falls onto or past the target while aiming.
                if(!key&&gap<13){hoverGuide=i;break;}
                float score=(key?0:Mathf.Min(110,gap))+(1-dot)*145;
                if(manual&&i==(int)route)score-=8;
                if(score<best){best=score;hoverGuide=i;}
            }
            if(hoverGuide>=0){
                if(hoverGuide!=(int)route)manual=false;
                route=(Gift)hoverGuide;
            }
        }
        void AimWeave(Command c,Vector2 aim,ref float dt)
        {
            if(Cooling||Boss&&coreRoute&&stars==3){
                aiming=quickHop=false;hoverGuide=-1;
                return;
            }
            if(Riding||cutQueue>=0){
                if(c.cast&&stars<2&&(c.pointerValid||c.keyboardAim)){
                    quickHop=true;quickAim=aim;quickFree=c.free;quickKey=c.keyboardAim;
                }
                return;
            }
            if(HasTrail&&(hero+V(0,16)-points[stars-1]).magnitude>215)ForgetTrail();
            if(quickHop){
                aim=quickAim;c.free=quickFree;c.keyboardAim=quickKey;
                c.pointerValid=!quickKey;c.cast=true;quickHop=false;
            }
            if(!c.keyboardAim&&!c.pointerValid){
                if(!c.aimHeld)aiming=false;
                hoverGuide=-1;return;
            }
            if(c.cast&&!aiming){aiming=true;aimTime=0;}
            secondAim=HasTrail&&stars==1&&!c.free;
            freeAim=!CanFinish||c.free;
            // The short restart lock only applies to starting over, never to star 2.
            if(freeAim&&!secondAim&&freeWait>0){
                aiming=false;hoverGuide=-1;return;
            }
            FocusGuide(aim,c.keyboardAim);
            if(!aiming)return;
            if(c.dash){aiming=false;hoverGuide=-1;return;}
            if(!c.release&&c.aimHeld){
                aimTime+=dt;
                if(!HasPair&&aimTime>.13f&&aimTime<.65f)dt*=.68f;
                quickAim=aim;return;
            }
            aiming=false;
            if(freeAim){
                var end=StepPoint(aim);
                if((end-hero-V(0,16)).sqrMagnitude<64)return;
                if(secondAim){
                    if((end-points[0]).sqrMagnitude<64){Notice("첫 별에서 조금 더 멀리",.5f);return;}
                    points[1]=end;cutQueue=1;
                }else{
                    ForgetTrail();
                    points[0]=end;released=3;cutQueue=0;
                    if(Boss)coreRoute=true;
                }
            }else if(hoverGuide>=0&&GuideOpen(hoverGuide)){
                route=(Gift)hoverGuide;
                points[2]=tips[hoverGuide];cutQueue=2;manual=false;
            }else Notice("빛나는 끝별을 겨누세요",.48f);
            hoverGuide=-1;
        }
        void WeaveArrival(int s)
        {
            linkTime=3.2f;
            if(s==0)freeWait=.28f;
            else if(s==1){
                ProjectGuides();
                if(CanFinish)BeginFocus();
                else Notice("닿는 별이 없어요   /   우클릭 새로 시작",1.15f);
            }else RouteStrike(points[2],true);
            if(!Boss)GainStarlight();
        }
    }
}
