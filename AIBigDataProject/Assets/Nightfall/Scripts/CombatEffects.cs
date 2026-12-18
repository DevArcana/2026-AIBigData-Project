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
        void Afterimage()=>Emit(Kind.Ghost,hero,Teal,1,.161f);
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
                    Shine(x,y,s*.96f,Tint(e.color,.65f*f));
                    Draw(art["Ripple"],x,y,Tint(e.color,.72f*f),(.15f+.79f*t)*s,(.15f+.79f*t)*s);
                    for(int j=0;j<9;j++){
                        float rad=j*2.394f+e.at.x*.063f;
                        float d=(1-f*f)*s*(j%2==0?37:24);
                        Draw(art["Shard"],x+d*Mathf.Cos(rad),y-d*Mathf.Sin(rad),
                            Tint(j%3==1?Text:e.color,f),s*(.15f+f*.72f),s*f,rad*Mathf.Rad2Deg);
                    }
                    Spark(x,y,s*2.14f*f,Text);
                }
            }
        }
        void KeeperView()
        {
            float x=hero.x,y=220-hero.y;
            if(grounded)Rect(x-10,y,20,1.6f,Hex(0x14102d,176));
            if(rush>0||target>=0||Riding||launch>0){
                Icon("Gust",x-facing*22,y-14,.93f,Tint(Teal,.94f),facing<0);
                Shine(x,y-14,.95f,Tint(Teal,.4f));
                Draw(art["Ripple"],x+facing*10,y-13,Tint(Ice,.59f),.13f,.44f,-facing*13);
            }
            if(!Boss&&flow>0&&Mathf.Abs(vx)>155){
                Icon("Gust",x-facing*27,y-16,.79f,Tint(Teal,.6f),facing<0);
                Spark(x-facing*21,y-16+Mathf.Sin(runTime*39)*7,.55f,Gold);
            }
            if(!Boss&& (rush>0||launch>0)){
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
            Shine(eye,220-height,.74f+hot,Tint(Rose,.35f+hot*.5f));
            float radius=1.1f-t*.9f;
            Draw(art["Ripple"],eye,220-height,Tint(Pink,.75f),radius,radius);
            Spark(eye,220-height,.6f+hot,Text);
        }
        void ChargeView(float x,float size,int dir,string key,float centerY)
        {
            for(int i=2;i>0;i--)
                Icon(key,x-dir*size*i*16,centerY,1,Tint(Rose,.38f/i),dir>0);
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