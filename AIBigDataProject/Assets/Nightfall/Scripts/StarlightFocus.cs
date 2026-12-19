using System.Collections.Generic;
using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        const float FocusDuration=.65f, ComboWindow=1.5f;
        int focusMode=2; // off, time only, time and lens
        float focusLeft,lens,worldScale=1,focusStrength;
        bool drawWorld;
        Vector2 worldOffset,viewShake;
        public int totalDamage {get;private set;}
        public int bestStreak {get;private set;}
        public int completedFigures {get;private set;}
        int streak,streakDamage;
        float streakLeft,realPlay;

        struct DamageNumber
        {
            public Vector2 pos;
            public float life;
            public int lane,amount;
            public bool player;
        }
        readonly List<DamageNumber> numbers=new List<DamageNumber>(24);

        void ResetScore()
        {
            totalDamage=bestStreak=completedFigures=0;
            realPlay=0;
            ClearCombatDisplay();
        }
        void ClearCombatDisplay()
        {
            numbers.Clear();streak=streakDamage=0;streakLeft=0;
            EndFocus();worldScale=1;worldOffset=viewShake=Vector2.zero;
        }
        void RecordHit(Vector2 p,int amount)
        {
            totalDamage+=amount;
            if(streakLeft<=0){streakDamage=0;streak=0;}
            streak++;streakDamage+=amount;streakLeft=ComboWindow;
            bestStreak=Mathf.Max(bestStreak,streak);
            AddNumber(p,amount,false);
        }
        void PlayerHit()
        {
            streakLeft=0;
            AddNumber(hero+V(0,42),1,true);
        }
        void AddNumber(Vector2 p,int amount,bool player)
        {
            if(numbers.Count>=24)numbers.RemoveAt(0);
            int lane=0;
            foreach(var n in numbers)if((n.pos-p).sqrMagnitude<28*28&&n.life>.19f)lane++;
            numbers.Add(new DamageNumber{pos=p,amount=amount,lane=lane%5,life=.67f,player=player});
        }
        // Keep input, hit labels and the lens on real gameplay time even during a hit-stop.
        void UpdateNumbers(float dt)
        {
            realPlay+=dt;
            streakLeft=Mathf.Max(0,streakLeft-dt);
            for(int i=numbers.Count-1;i>=0;i--){
                var n=numbers[i];n.life-=dt;
                if(n.life<=0)numbers.RemoveAt(i);else numbers[i]=n;
            }
        }
        void DrawNumbers()
        {
            if(!showDamage)return;
            foreach(var n in numbers){
                float t=1-n.life/.67f,a=Mathf.Clamp01(n.life*6);
                float side=n.lane==0?0:(n.lane%2==0?-1:1)*((n.lane+1)/2);
                float x=n.pos.x+side*(11+t*5);
                float y=Mathf.Max(55-lift,220-n.pos.y-22*t*(2-t)-Mathf.Abs(side)*3);
                float size=(n.amount>=3?.86f:.69f)+.25f*Mathf.Clamp01(1-t*4);
                Color c=n.player?Pink:n.amount>=3?Gold:White;
                string number=(n.player?"-":"")+n.amount;
                Label(number,x-1,y,Tint(Ink,a),size);
                Label(number,x+1,y,Tint(Ink,a),size);
                Label(number,x,y+1,Tint(Ink,a),size);
                Label(number,x,y,Tint(c,a),size);
            }
        }
        void DamageCounter()
        {
            if(streakLeft<=0||!showDamage)return;
            float a=Mathf.Clamp01(streakLeft*4);
            float x=424,y=68;
            for(int i=0;i<tips.Length;i++)if(GuideOpen(i)){
                var p=V(tips[i].x-scroll+viewShake.x,220-tips[i].y+lift-viewShake.y)*worldScale+worldOffset;
                if(p.x>368&&p.y<95){x=240;y=220;break;}
            }
            Veil(x,y,108,37,.89f*a);
            Label(streak+" HIT",x,y-7,Tint(streak>=5?Gold:Text,a),.68f);
            Label("피해  "+streakDamage,x,y+6,Tint(Teal,a),.54f);
            Rect(x-33,y+13,66*streakLeft/ComboWindow,1,Tint(Teal,a));
        }

        void BeginFocus()
        {
            if(focusMode!=0){focusLeft=FocusDuration;focusStrength=1;}
        }
        bool ShowingTargets=>Middle&&CanFinish&&!Cooling&&!(aiming&&freeAim);
        void FocusVignette()
        {
            bool lastSeal=Sealed&&stars==2&&released==3&&target<0;
            if((!ShowingTargets&&!lastSeal)||focusMode==0)return;
            // Cover scenery in screen space. Enemy tells, projectiles, targets and HUD stay bright.
            var saved=recoil;
            drawWorld=false;recoil=Vector2.zero;
            float shade=lastSeal?.62f:.38f+.62f*focusStrength;
            Rect(0,0,480,270,Tint(Ink,.27f*shade));
            for(int i=0;i<14;i++){
                float dx=9*i,dy=5*i;
                Color c=Tint(Ink,shade*(.12f-.006f*i));
                Rect(0,0,480,dy+5,c);Rect(0,265-dy,480,dy+5,c);
                Rect(0,dy+5,dx+9,260-2*dy,c);Rect(471-dx,dy+5,dx+9,260-2*dy,c);
            }
            drawWorld=true;recoil=saved;
        }
        void FinishMarkers()
        {
            // Draw the selected target last, even when two projected tips are close.
            for(int pass=0;pass<2;pass++)for(int i=0;i<tips.Length;i++){
                bool chosen=hoverGuide==i;
                if(!GuideOpen(i)||chosen!=(pass==1))continue;
                var p=tips[i];
                StarReticle(p.x,220-p.y,RouteColor((Gift)i),chosen,goldGuide==i,i);
                if(chosen||manual&&i==(int)route)Icon("Mark",p.x,198-p.y-2*Beat,.76f,Gold);
            }
        }
        void StarReticle(float x,float y,Color hue,bool chosen,bool gold,int sign)
        {
            float pulse=.5f+.5f*Mathf.Sin(clock*8+sign*.71f);
            float r=chosen?14:10;
            Color rim=chosen?White:gold?Gold:hue;
            Shine(x,y,(chosen?1.6f:1.15f)+pulse*.27f,Tint(hue,chosen?.98f:.77f));
            for(int j=0;j<4;j++){
                float a=j*Mathf.PI*.5f;
                Vector2 axis=V(Mathf.Cos(a),Mathf.Sin(a)),side=V(-axis.y,axis.x);
                var tip=V(x,y)+axis*(r+3+pulse*3);
                var p=V(x,y)+axis*r;var q=V(x,y)+side*r;
                LinkLine(p.x,p.y,q.x,q.y,Ink,4.5f);
                LinkLine(p.x,p.y,q.x,q.y,rim,chosen?2.3f:1.34f);
                Spark(tip.x,tip.y,.29f+pulse*(chosen?.61f:.33f),rim);
            }
            float d=r*1.19f;
            Draw(art["08_Pixel"],x,y,Ink,d,d,45);
            if(sign>=0)SignIcon(sign,x,y,chosen?.49f:.36f,White);
            else Icon("07_Star",x,y,.92f,Gold);
            if(gold)Spark(x+r*.65f,y-r*.63f,.8f+Beat*.43f,Gold);
        }
        void EndFocus(){focusLeft=lens=focusStrength=0;}
        void ApplyFocus(float dt,ref float step,Command c)
        {
            // Only a real second landing starts this clock. Hovering or cycling never renews it.
            if(!CanFinish||!Middle||c.dash||c.free||c.special||hurt>0)focusLeft=0;
            focusStrength=Mathf.SmoothStep(0,1,Mathf.Clamp01(focusLeft/.19f));
            step*=Mathf.Lerp(1,.50f,focusStrength);
            focusLeft=Mathf.Max(0,focusLeft-dt);
            lens=Mathf.MoveTowards(lens,focusMode==2?focusStrength:0,dt*(focusLeft>0?9:12));
        }
        // Scene and pointer share the same last rendered affine transform. UI stays at 480x270.
        Vector2 WorldPointer(Vector2 native)
        {
            var p=(native-worldOffset)/worldScale;
            return V(scroll+p.x-viewShake.x,lift+220-p.y-viewShake.y);
        }
        void BeginWorldView()
        {
            drawWorld=true;
            worldScale=1;worldOffset=viewShake=Vector2.zero;
            if(lens<=0)return;
            var at=V(hero.x-scroll,204-hero.y+lift);
            Vector2 lo=at,hi=at;
            for(int i=0;i<tips.Length;i++)if(GuideOpen(i)){
                var p=V(tips[i].x-scroll,220-tips[i].y+lift);
                lo=Vector2.Min(lo,p);hi=Vector2.Max(hi,p);
            }
            var span=hi-lo;
            worldScale=Mathf.Clamp(Mathf.Min(1+.07f*Mathf.SmoothStep(0,1,lens),
                452/Mathf.Max(1,span.x),174/Mathf.Max(1,span.y)),1,1.07f);
            float add=worldScale-1;
            var pivot=Vector2.Lerp(at,(lo+hi)*.5f,.42f);
            float Pan(float middle,float low,float high,float min,float max,float extent)
            {
                float shift=Mathf.Clamp(-middle*add,min-low*worldScale,max-high*worldScale);
                return Mathf.Clamp(shift,-extent*add,0);
            }
            worldOffset=V(Pan(pivot.x,lo.x,hi.x,14,466,480),Pan(pivot.y,lo.y,hi.y,51,225,270));
        }
        void FocusBorder()
        {
            if(focusLeft<=0||!CanFinish)return;
            float remain=focusLeft/FocusDuration;
            Color tint=Tint(Teal,focusStrength*.8f);
            Rect(240-remain*48,233,96*remain,.9f,tint);
            Spark(240-remain*48,233,.49f,tint);
            Spark(240+remain*48,233,.49f,tint);
        }
    }
}
