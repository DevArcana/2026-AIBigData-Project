using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        static readonly string[] stags={"CrownStag0","CrownStag1","CrownStag2","CrownStag3",
            "CrownStag4","CrownStag5","CrownStag6","CrownStag7"};
        static readonly string[] moths={"NightMoth0","NightMoth1","NightMoth2","NightMoth3",
            "NightMoth4","NightMoth5","NightMoth6","NightMoth7"};
        static readonly string[] rings={"StarHalo0","StarHalo1","StarHalo2","StarHalo3"};
        static readonly string[] needles={"StarHalo4","StarHalo5","StarHalo6","StarHalo7"};
        static readonly string[] crescents={"Starlit0","Starlit1","Starlit2","Starlit3"};
        static readonly string[] impacts={"Starlit4","Starlit5","Starlit6","Starlit7"};
        static readonly int[] flutter={0,1,2,3,2,1};
        static readonly string[] nightSheets={"ThornCourt","Starlit","FirstPromise","Evensong","MoonMoth","StarHalo"};
        void ReadNightArt()
        {
            foreach(string sheet in nightSheets)
                foreach(var sprite in Resources.LoadAll<Sprite>("Nightfall/"+sheet))art.Add(sprite.name,sprite);
        }

        // Keep the moth's luminous chest at its firing position across all eight poses.
        void Spirit(Foe f,float x,float y,float wind)
        {
            Color ink=f.flash>0?Pink:f.bind>0?Teal:White;
            if(f.altitude>0){
                int flap=flutter[(int)(runTime*14+f.home)%flutter.Length];
                Draw(art[moths[flap+(f.wind>0?4:0)]],x-12*f.dir,y+1,ink,-f.dir*.81f,.81f);
                if(f.wind>0)Shine(x,y+2,.39f+wind*.37f,Tint(Rose,.68f));
                return;
            }
            float size=f.guardian>=0?.89f:f.elite?.74f:f.ranged?.64f:.61f;
            int pose=f.charge>0?2:f.wind>0?(f.ranged?3:1):f.flash>0?3:0;
            if(f.charge>0)ChargeView(x,1,f.dir,stags[pose],y,size);
            float stretch=f.wind>0?1-.08f*wind:1+.026f*Mathf.Sin(runTime*4+x*.021f);
            Draw(art[stags[pose]],x,y+24-46*size*stretch,ink,f.dir*size,size*stretch);
            if(f.ranged||f.wind>0){
                float coreX=x+f.dir*(pose==1?6:pose==3?9:7),coreY=y+(pose==1?8:pose==3?-2:4);
                float hot=f.wind>0?wind:.16f;
                Shine(coreX,coreY,.38f+hot*.28f,Tint(Rose,.5f));
                Icon("Diamond",coreX,coreY,(f.ranged?.94f:.5f)+hot*.33f,Pink);
                Spark(coreX,coreY,.47f+hot*.48f,Text);
            }
        }
        void CrownBearer()
        {
            int pose=core>0?1:chargeTime>0?2:tell>0?(pattern==0?1:3):0;
            float sy=1.22f+.017f*Mathf.Sin(runTime*3);
            if(chargeTime>0)ChargeView(bossX,2,bossDir,stags[6],171,1.24f);
            Draw(art[stags[4+pose]],bossX,220-46*sy,bossFlash>0?Teal:tell>0?Pink:White,bossDir*1.24f,sy);
            if(core<=0)Shine(bossX+bossDir*(pose==1?31:13),pose==1?153:131,1.45f,Tint(Furious?Rose:Gold,tell>0?.84f:.24f));
        }
        void AnimateNeedle(Bolt b,float x,float y)
        {
            var dir=b.velocity.normalized;
            float angle=Mathf.Atan2(-dir.y,-dir.x)*Mathf.Rad2Deg;
            Draw(art[needles[(int)(runTime*16)%4]],x-dir.x*4,y+dir.y*4,White,.59f,.57f,angle);
        }
        void Sway(string key,float x,float y,float scale,float root,float degrees,Color tint,bool flip=false)
        {
            // Rotate around the root without moving gameplay coordinates.
            float a=degrees*Mathf.Deg2Rad;
            Draw(art[key],x-root*Mathf.Sin(a),y+root*(1-Mathf.Cos(a)),tint,flip?-scale:scale,scale,degrees);
        }
        void NightBreeze(float time,float offset,bool grove)
        {
            Color leaf=grove?Teal:Gold;
            for(int j=0;j<6;j++){
                float x=Mathf.Repeat(j*159+time*(3+j%3)-offset*.12f,695)-106;
                float y=85+j*19+Mathf.Sin(time*.45f+j)*3;
                Draw(art["Mist"],x,y,Tint(grove?Sky:ChainColor,.037f),1.74f,.84f);
            }
            for(int j=0;j<14;j++){
                float t=Mathf.Repeat(time*(.06f+.011f*(j%4))+j*.317f,1);
                float x=Mathf.Repeat(j*163+time*13+8*Mathf.Sin(j+t*12)-offset*.69f,512)-16;
                float y=40+t*178+6*Mathf.Cos(t*13+j);
                float w=.13f+.15f*Mathf.Abs(Mathf.Sin(t*15));
                Draw(art["Shard"],x,y,Tint(j%3==0?Text:leaf,.68f*Mathf.Sin(t*Mathf.PI)),w,.31f,time*76+j*22);
            }
        }
    }
}

#if UNITY_EDITOR
namespace Nightfall
{
    // Retain the source atlas. Give the thorns a moonlit rim when Unity imports
    // the sprites, so dark legs and antlers remain distinct from the forest.
    internal sealed class ThornCourtImporter : UnityEditor.AssetPostprocessor
    {
        void OnPostprocessTexture(Texture2D texture)
        {
            if(assetPath!="Assets/Nightfall/Resources/Nightfall/ThornCourt.png")return;
            int width=texture.width;
            if(width!=384||texture.height!=192)return;
            var pixels=texture.GetPixels32();
            var lit=(Color32[])pixels.Clone();
            int[] adjacent={-1,1,width,-width};
            byte Lift(byte x,int ambient)=> (byte)Mathf.Min(255,x*1.36f+ambient);
            for(int y=0;y<192;y++)for(int x=0;x<width;x++){
                int p=x+y*width;
                var c=pixels[p];
                if(c.a<88)continue;
                bool edge=false;
                foreach(int step in adjacent){
                    int q=p+step;
                    if(q<0||q>=pixels.Length||q%width/96!=x/96||q/width/96!=y/96||pixels[q].a<88){edge=true;break;}
                }
                var hue=new Color32(Lift(c.r,18),Lift(c.g,8),Lift(c.b,25),c.a);
                if(edge){
                    bool up=y%96==95||pixels[p+width].a<88;
                    Color32 rim=y<96?new Color32(250,153,150,c.a):new Color32(215,141,244,c.a);
                    hue=Color32.Lerp(hue,rim,up?.71f:.36f);
                }
                lit[p]=hue;
            }
            texture.SetPixels32(lit);
        }
    }
}
#endif
