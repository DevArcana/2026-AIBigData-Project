using System.Collections.Generic;
using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        // World positions stay in combat coordinates until the final draw.
        enum Kind { Dust, Ghost, Hit, Foot }
        struct Effect
        {
            public Kind kind;
            public Vector2 at;
            public float age, life, size;
            public Color color;
            public int pose, dir;
        }
        readonly List<Effect> effects=new List<Effect>(32);
        static readonly string[] dustFrames={"Dust0","Dust1","Dust2","Dust3","Dust4"};
        static readonly string[] cutFrames={"Sickle0","Sickle1","Sickle2","Sickle3","Sickle4","Sickle5"};
        static readonly Color Rose=Hex(0xff476e),Ice=Hex(0xbcffff);
        float shake;
        void Emit(Kind kind,Vector2 p,Color c,float size,float life)
        {
            effects.Add(new Effect{at=p,color=c,life=life,size=size,dir=facing,kind=kind,pose=frame});
        }
        void Dust(Vector2 p,Color c,float size)=>Emit(Kind.Dust,p,c,size,.23f);
        void Flash(Vector2 p,Color c,float size)=>Emit(Kind.Hit,p,c,size,.224f);
        void Footfall()=>Emit(Kind.Foot,hero-V(facing*6,0),Teal,.54f,.252f);
        void Afterimage()=>Emit(Kind.Ghost,hero,Riding?RouteColor(route):Teal,1,.161f);
        void Kick(float scale)=>Dust(hero,Teal,scale);
        void StepFX(float dt)
        {
            shake=Mathf.Max(0,shake-dt*17);
            for(int i=effects.Count-1;i>=0;i--){
                var e=effects[i];e.age+=dt;
                if(e.age>=e.life)effects.RemoveAt(i);else effects[i]=e;
            }
        }
        void DrawFX(bool foreground)
        {
            for(int i=0;i<effects.Count;i++){
                var e=effects[i];if((e.kind==Kind.Hit)!=foreground)continue;
                float t=e.age/e.life,f=1-t,x=e.at.x,y=220-e.at.y,s=e.size;
                if(e.kind==Kind.Ghost){
                    Draw(keeper[e.pose],x,y,Tint(e.color,.53f*f),e.dir);
                    Spark(x-7*e.dir,y-12+8*t,.52f*f,Tint(Ice,f));
                }else if(e.kind==Kind.Dust){
                    Icon(dustFrames[(int)(t*5)],x,y-8*s,s,e.color);
                    Draw(art["Ripple"],x,y-1,Tint(e.color,f*.77f),(.26f+.84f*t)*s,(.065f+.085f*t)*s);
                }else if(e.kind==Kind.Foot){
                    Icon(dustFrames[(int)(t*5)],x,y-4,s,Tint(e.color,.65f*f));
                    Spark(x-e.dir*10*t,y-8*t,.38f*f,Text);
                }else{
                    Icon(impacts[Mathf.Min(3,(int)(t*4))],x,y,s*.65f,Tint(White,.72f));
                    Shine(x,y,s*.85f,Tint(e.color,.40f*f));
                    Draw(art["Ripple"],x,y,Tint(e.color,.72f*f),(.15f+.79f*t)*s,(.15f+.79f*t)*s);
                    for(int j=0;j<9;j++){
                        float rad=j*2.394f+e.at.x*.063f;
                        float d=(1-f*f)*s*(j%2==0?37:24);
                        Draw(art["Shard"],x+d*Mathf.Cos(rad),y-d*Mathf.Sin(rad),
                            Tint(j%3==1?Text:e.color,f),s*(.15f+f*.72f),s*f,rad*Mathf.Rad2Deg);
                    }
                    Spark(x,y,s*1.24f*f,Text);
                }
            }
        }
        void SkyHud()
        {
            Veil(56,37,126,23,.72f);
            Label("F",16,36,energy==3?Gold:Sky,.64f);
            for(int i=0;i<3;i++){
                float x=29+12*i;
                Icon(i<energy?"Gem0":"Diamond",x,36,i<energy?.57f:.72f,i<energy?White:Sky);
                if(energy==3)Shine(x,36,.55f,Tint(Gold,.31f+.16f*Beat));
            }
            LitLabel(arts[(int)equipped],85,36,energy==3?Gold:Text,.49f);
            Color hue=RouteColor(route);
            Veil(390,19,124,53,.9f);
            Veil(405,36,159,30,.91f);
            LitLabel(Cooling?"회복":CanFinish?(manual?"Q":"선택"):Sealed?"봉인":"자유",318,15,CanFinish?Gold:Sky,.49f);
            int slot=0;
            for(int i=0;i<6;i++){
                if(!RouteActive((Gift)i))continue;
                float x=350+slot++*24;
                bool active=route==(Gift)i&&(!HasTrail||CanFinish);
                if(active){Shine(x,15,.78f,Tint(hue,.47f));Rect(x-8,24,16,1,hue);}
                SignIcon(i,x,15,active?.35f:.29f,active?RouteColor((Gift)i):Tint(Sky,HasPair&&!GuideOpen(i)?.26f:.75f));
            }
            LitLabel(Cooling?"별길 회복  "+chartWait.ToString("0.0",Inv)+"초":
                HasTrail&&stars==1?"두 번째 별  자유 조준":HasPair&&!CanFinish?"새 별길 시작":
                names[(int)route]+"  "+skills[(int)route],406,36,Cooling?Sky:HasTrail&&stars==1?Teal:hue,.53f);
            if(!Boss){
                Rect(354,45,108,2,Blue);
                Rect(354,45,108*(1-chartWait/ChartCooldown),2,chartWait>0?Sky:hue);
                if(relayTime>0&&(Own(Loot.Song)||Own(Loot.Prism)||Own(Loot.Eclipse))){
                    Veil(58,55,112,20,.84f);
                    LitLabel(names[previousSign]+" 연계 "+Mathf.CeilToInt(relayTime)+"초",58,54,RouteColor((Gift)previousSign),.49f);
                    Rect(13,61,89*relayTime/RelayWindow,1.25f,RouteColor((Gift)previousSign));
                }
            }
            Label("M 지도",32,247,Sky,.5f);
            Label(CanInteract?"I 가방":"TAB / I 가방",33,258,Teal,.5f);
            PatternHud();
            if(noticeTime>0){
                float a=Mathf.Clamp01(noticeTime*5);
                Veil(240,42,230,30,.91f*a);
                Label(notice,240,42,Tint(Gold,a),.55f);
            }
            if(!Boss){
                Veil(131,36,43,21,.83f);
                Spark(122,36,.54f,Gold);
                LitLabel(stardust.ToString(),137,36,Gold,.52f);
            }
        }
        float proofPulse,unlockTime;
        string proofMessage;
        const float UnlockDuration=2.65f;
        bool ShowUnlock=>unlockShows.Count>0&&!ShowingTargets&&crossing<=0;
        bool UnlockAtFoot=>ShowUnlock&&!Boss&&!CanInteract;
        string ActivationText(int g)=>RouteActive((Gift)g)?"바로 사용   /   "+skills[g]:"가방 보관   /   I  3에서 교체";
        void StepUnlockHud(float dt)
        {
            if(ShowingTargets||crossing>0)return;
            proofPulse=Mathf.Max(0,proofPulse-dt);
            if(unlockShows.Count==0)return;
            if(unlockTime==0)Sound(chime,1.63f);
            unlockTime+=dt;
            if(unlockTime<UnlockDuration)return;
            unlockShows.Dequeue();unlockTime=0;
        }
        void PatternHud()
        {
            const int left=355,mid=415;
            bool complete=routes==63;
            int g=NextPattern;
            bool others=pendingPatterns.Count>1&&!ShowingTargets;
            Color hue=g>=0?RouteColor((Gift)g):complete?Teal:Sky;
            int top=others?218:231;
            Rect(left,top,120,266-top,Tint(Ink,.89f));
            Rect(left,top,1,266-top,hue);
            if(others){
                string line="대기";
                for(int i=1;i<pendingPatterns.Count;i++)line+="  "+names[pendingPatterns[i]];
                Label(line,mid,225,Sky,Mathf.Min(.5f,111f/(line.Length*15)));
            }
            if(complete){
                Spark(368,242,.6f,Gold);
                Label("별자리 해금  6/6",420,242,Gold,.56f);
                Label("I   3    별길 교체",mid,256,Teal,.5f);
                return;
            }
            Label(g>=0?names[g]+" 도안":"도안 없음",361,239,hue,.52f,false);
            Label(ProofCount,449,239,Gold,.52f);
            for(int i=0;i<PatternCost;i++){
                int x=361+27*i;
                Rect(x,246,24,3,i<proofs?Gold:PackEdge);
                if(i<proofs&&proofPulse>0)Shine(x+12,247,.34f,Tint(Gold,.4f*proofPulse));
            }
            string tip=g>=0?ProofsLeft+"개 더 모으면 자동 해금":
                proofs>=PatternCost?"도안 획득 시 즉시 해금":"상자와 계승에서 도안 획득";
            if(proofPulse>0)tip=proofMessage;
            else if(InWave&&!spawning&&!Boss&&!inside&&proofs<PatternCost)
                tip=(provedWaves&(1<<WaveSlot))==0?"이번 웨이브 첫 연결 +1":
                    WaveGuardian>=0&&(piercedGuards&(1<<WaveSlot))==0?"수호자 관통 시 추가 +1":"이번 웨이브 획득 완료";
            Label(tip,mid,257,proofPulse>0?Gold:Text,.5f);
            if(proofPulse>0)Spark(469,248,.6f+.21f*Beat,Gold);
        }
        void UnlockBanner()
        {
            if(!ShowUnlock)return;
            int g=unlockShows.Peek();
            Color hue=RouteColor((Gift)g);
            float a=Mathf.Clamp01(Mathf.Min(unlockTime,UnlockDuration-unlockTime)*6);
            float y=(UnlockAtFoot?245:76)+(1-a)*5;
            float draw=Mathf.Clamp01(unlockTime*1.8f);
            Rect(135,y-17,210,34,Tint(Ink,.94f*a));
            Rect(240-101*a,y-17,202*a,1,Tint(Gold,a));
            Rect(240-101*a,y+16,202*a,1,Tint(hue,a));
            Rect(193,y-11,1,22,Tint(hue,.47f*a));
            Shine(164,y,.9f,Tint(hue,.5f*a));
            Vector2 prev=default;
            for(int i=0;i<3;i++){
                var point=MapPoint(g,i,164,y,.215f);
                float t=Mathf.Clamp01(2*draw+1-i);
                if(i>0){
                    var end=Vector2.Lerp(prev,point,t);
                    LinkLine(prev.x,prev.y,end.x,end.y,Tint(hue,a),1);
                }
                Icon("07_Star",point.x,point.y,.32f+.26f*t,Tint(Gold,a*(.2f+.8f*t)));
                Spark(point.x,point.y,.64f*t,Tint(White,a));
                prev=point;
            }
            for(int i=0;i<8;i++){
                float angle=i*Mathf.PI*.25f+draw*.5f;
                float d=draw*(i%2==0?28:21);
                Spark(164+Mathf.Cos(angle)*d,y+Mathf.Sin(angle)*d,.7f,Tint(Gold,a*(1-draw)));
            }
            Label(names[g]+"자리 해금",269,y-6,Tint(Gold,a),.68f);
            Label(ActivationText(g),269,y+7,Tint(Text,a),.52f);
        }
        void ChainMark(float x,float y)
        {
            for(int k=-1;k<=1;k++)Icon("Diamond",x+k*6,y,k==0?.98f:.63f,ChainColor);
            Spark(x,y,.54f+.18f*Beat,White);
        }
        void RoutePreview(Vector2 at)
        {
            var tint=RouteColor(route);
            var prey=route==Gift.Orion?ArrowTarget(at):null;
            float r=Radius(route,stars==2);
            if(route==Gift.Pegasus){
                Rect(at.x-r,174-at.y,r*2,46+at.y,Tint(tint,.075f));
                Rect(at.x-r,218,r*2,2,Tint(tint,.8f));
                for(int i=-1;i<=1;i+=2)Rect(at.x+i*r,174-at.y,1,46+at.y,Tint(tint,.4f));
            }else if(route==Gift.Andromeda||route==Gift.Cygnus){
                for(int i=0;i<44;i++){
                    float theta=(float)i/22*Mathf.PI+.26f*clock;
                    Rect(at.x+r*Mathf.Cos(theta),220-at.y+r*Mathf.Sin(theta),1.5f,1.5f,Tint(tint,.65f));
                }
            }
            void Highlight(Vector2 p,bool arrow){
                if((int)route>=3){
                    if(!NewHit(route,p,at,hero+V(0,16),(int)Sign(at.x-hero.x),stars==2))return;
                }else if(!arrow&&!WithinRoute(route,p-at,r))return;
                if(route!=Gift.Pegasus)LinkLine(at.x,220-at.y,p.x,220-p.y,Tint(tint,.78f),1);
                Icon("Diamond",p.x,220-p.y,1.48f+.13f*Beat,tint);
                Icon("Mark",p.x,164-p.y-2*Beat,.77f,tint);
                Spark(p.x,220-p.y,.58f,White);
            }
            if(Boss)Highlight(V(bossX,42),route==Gift.Orion);
            else foreach(var f in foes){
                if(route==Gift.Orion&&prey!=f)continue;
                Highlight(V(f.x,Rise(f)+17),route==Gift.Orion);
            }
        }
        void RouteView()
        {
            if(routeEffect<=0)return;
            float f=routeEffect/RouteLife,t=1-f*f,x=routeOrigin.x,y=220-routeOrigin.y;
            var color=RouteColor(effectRoute);
            Icon(rings[Mathf.Clamp((int)((1-f)*4),0,3)],x,y,1.33f,Tint(White,Mathf.Clamp01(f*4)));
            if((int)effectRoute>=3){DrawNewArt(x,y,t,f,color);return;}
            if(effectRoute==Gift.Orion){
                for(int i=-1;i<=1;i+=2){
                    LinkLine(x-13,y+i*24*t,x+9,y,Tint(color,f),1.25f);
                    LinkLine(x-13,y+i*24*t,x-18*f,y,Tint(Text,f),.7f);
                }
            }else if(effectRoute==Gift.Pegasus){
                for(int i=-4;i<=4;i++){
                    float dx=routeRadius*i/4f;
                    float top=Mathf.Lerp(219,y-45+Mathf.Abs(dx)*.5f,t);
                    LinkLine(x+dx*.52f,219,x+dx,top,Tint(Teal,f*.78f),1.4f);
                    Draw(art["Shard"],x+dx,top,Tint(Ice,f),.73f,1.3f,i*10);
                }
                Draw(art["Ripple"],x,217,Tint(Teal,f),t*2.05f,t*.39f);
            }else{
                void Bind(Vector2 p){
                    LinkLine(x,y,p.x,220-p.y,Tint(color,f),1.5f);
                    int count=Mathf.CeilToInt((routeOrigin-p).magnitude/11);
                    for(int j=1;j<count;j++){
                        var pt=Vector2.Lerp(routeOrigin,p,(float)j/count);
                        Icon("Diamond",pt.x,220-pt.y,.62f,Tint(color,f));
                    }
                }
                if(Boss&&coreMarked)Bind(V(bossX,42));
                foreach(var foe in foes)if(foe.mark>0){
                    var p=V(foe.x,Rise(foe)+16);
                    if((p-routeOrigin).magnitude<=routeRadius+10)Bind(p);
                }
                Draw(art["Ripple"],x,y,Tint(color,f*.78f),t*1.73f,t*1.73f);
                for(int j=0;j<10;j++){
                    float a=j*.62832f;
                    Icon("Diamond",x+t*49*Mathf.Cos(a),y+t*31*Mathf.Sin(a),.76f,Tint(color,f));
                }
            }
        }
        void FinisherView()
        {
            if(finisherTime<=0)return;
            float t=1-finisherTime/.7f,f=1-t,u=1-f*f*f;
            float x=castOrigin.x,y=220-castOrigin.y;
            bool wing=finisher==Gift.Pegasus;
            Color ink=wing?Teal:finisher==Gift.Orion?Gold:Hex(0xc5a7ff);
            Shine(x,y,1.8f*f,Tint(ink,.56f*f));
            if(finisher==Gift.Orion){
                for(int i=-2;i<=2;i++){
                    float a=i*.35f;
                    Spark(x+facing*55*u*Mathf.Cos(a),y+56*u*Mathf.Sin(a),.93f*f,Gold);
                }
                return;
            }
            Draw(art["Ripple"],x,y,Tint(ink,.66f*f),u*(wing?3.2f:4.1f),u*.71f);
            if(wing){
                for(int side=-1;side<=1;side+=2){
                    for(int j=0;j<8;j++){
                        float dx=side*(18+j*12)*u,dy=(134-j*12)*u;
                        float v=x+dx+side*11*Mathf.Sin(t*7+j);
                        LinkLine(x+dx*.6f,y+7,v,y-dy,Tint(Teal,.52f*f),1.25f);
                        Draw(art["Shard"],v,y-dy,Tint(Ice,f),.96f,1.65f,side*53);
                        Spark(v,y-dy,.72f*f,Text);
                    }
                }
            }else{
                for(int i=0;i<chainCount;i++){
                    var p=Vector2.Lerp(castOrigin,chainEnds[i],Mathf.Min(1,u*2));
                    LinkLine(x,y,p.x,220-p.y,Tint(ink,f),1.25f);
                    int count=Mathf.CeilToInt((p-castOrigin).magnitude/12);
                    for(int j=1;j<count;j++){
                        var q=Vector2.Lerp(castOrigin,p,(float)j/count);
                        Icon("Diamond",q.x,220-q.y,.58f,Tint(ink,f));
                    }
                    Icon("Diamond",p.x,220-p.y,1.8f* u,Tint(ink,f));
                }
            }
        }
        void KeeperView()
        {
            float x=hero.x,y=220-hero.y;
            if(grounded)Rect(x-10,y,20,1.6f,Hex(0x14102d,176));
            if(rush>0||target>=0){
                Icon("Gust",x-facing*22,y-14,.93f,Tint(Teal,.94f),facing<0);
                Shine(x,y-14,.95f,Tint(Teal,.4f));
                Draw(art["Ripple"],x+facing*10,y-13,Tint(Ice,.59f),.13f,.44f,-facing*13);
            }
            if(Riding){
                var path=hero-approach;
                if(path.sqrMagnitude>64){
                    var axis=path.normalized;
                    var side=V(-axis.y,axis.x);
                    var color=stars==0?Teal:RouteColor(route);
                    for(int j=-2;j<=2;j++){
                        var head=hero+V(0,16)+side*(6*j)-axis*(Mathf.Abs(j)*6);
                        var tail=head-axis*Mathf.Min(path.magnitude,82-Mathf.Abs(j)*17);
                        LinkLine(tail.x,220-tail.y,head.x,220-head.y,Tint(j==0?White:color,j==0?.86f:.58f),j==0?2:1);
                    }
                }
            }
            if(!Boss&&flow>0&&Mathf.Abs(vx)>155){
                Icon("Gust",x-facing*27,y-16,.79f,Tint(Teal,.6f),facing<0);
                Spark(x-facing*21,y-16+Mathf.Sin(runTime*39)*7,.55f,Gold);
            }
            if(!Boss&& (rush>0||Riding)){
                Draw(art["Shard"],x+facing*15,y-16,Text,facing*2.18f,1.12f);
                Spark(x+facing*34,y-16,1,Ice);
            }
            Draw(keeper[frame],x,y,hurt>0?Pink:immune>0 && rush<=0?Tint(Ice,.79f+.18f*Mathf.Cos(runTime*32)):White,facing);
            if(slash>0){
                float t=(1-slash/SlashTime-.09f)/.79f;
                if(t>0 && t<1){
                    int i=(int)(t*6);
                    if(combo==2 && !aerial){
                        float a=Mathf.Sin(t*Mathf.PI);
                        Icon("Gust",x+facing*16,y-16,.89f,Tint(Gold,.85f*a),facing<0);
                        Draw(art["Shard"],x+facing*27,y-16,Tint(Text,a),facing*(1+t),1);
                        Spark(x+facing*42,y-16,1.25f*a,Text);
                        Draw(art[crescents[Mathf.Min(3,(int)(t*4))]],x+facing*24,y-18,White,facing*1.24f,1.22f);
                    }else{
                        float d=(aerial||combo==1?-1:1)*(aerial?1:.78f);
                        Draw(art[cutFrames[i]],x+facing*8,y-19,White,facing,d);
                        float a=Mathf.Min(1.4f,-1.1f+i*.95f);
                        float edge=x+facing*(34*Mathf.Cos(a)),tip=y-19+d*Mathf.Sin(a)*30;
                        Shine(edge,tip,.52f,Tint(Teal,.62f));Spark(edge,tip,.75f*(1-t),Text);
                    }
                }
            }
        }
        void Telegraph(float x,float end,float height,float progress)
        {
            float dx=end-x,dir=Sign(dx);
            if(Mathf.Abs(dx)<4)return;
            float t=Mathf.Clamp01(progress),hot=t*t;
            Rect(Mathf.Min(x,end),216,Mathf.Abs(dx),4,Tint(Rose,.13f+.25f*hot));
            LinkLine(x,218,end,218,Tint(Pink,.64f),.66f);
            LinkLine(x,218,x+dx*t,218,Color.Lerp(Rose,Text,hot),1.25f);
            for(int i=0;i<3;i++){
                float u=(.13f*i+t*.61f+.11f);
                Icon("Chevron",x+dx*u,212,.59f,Tint(Pink,.5f+hot*.49f),dir<0);
            }
            float eye=x+dir*height*.66f;
            Shine(eye,220-height,.61f+hot*.55f,Tint(Rose,.25f+hot*.28f));
            float radius=1.1f-t*.9f;
            Draw(art["Ripple"],eye,220-height,Tint(Pink,.75f),radius,radius);
            Spark(eye,220-height,.6f+hot,Text);
        }
        void ChargeView(float x,float size,int dir,string key,float centerY,float spriteScale)
        {
            for(int i=2;i>0;i--)
                Icon(key,x-dir*size*i*16,centerY,spriteScale,Tint(Rose,.38f/i),dir<0);
            Icon("Gust",x-dir*size*25,220-size*18,1.1f*size,Pink,dir<0);
            Icon("Gust",x-dir*size*34,220-size*14,.82f*size,Tint(Text,.66f),dir<0);
            Draw(art["Ripple"],x+dir*size*16,220-size*21,Tint(Pink,.9f),.19f*size,.69f*size,-dir*16);
            for(int i=0;i<6;i++){
                float t=(runTime*5+i*.164f)%1;
                Spark(x-dir*(t*68-3)*size,217-t*(9+i%3*13)*size,.71f*size*(1-t),i%2==0?Text:Pink);
            }
        }
    }
}
