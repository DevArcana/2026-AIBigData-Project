using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        // 0..2 are the three navigable catalogue stars. Additional J2000 positions
        // complete a traditional figure. Only the illustration uses these extra stars.
        readonly Vector2[][] outlines=new Vector2[6][];
        static readonly int[][] edges={
            new[]{0,3, 3,4, 4,5, 5,6, 5,1, 1,7, 7,2, 2,3, 2,9, 9,8, 9,10, 8,11, 1,12},
            new[]{0,5, 5,4, 4,1, 1,3, 3,10, 10,2, 2,1, 2,6, 2,7, 7,8, 8,9},
            new[]{0,3, 3,1, 1,6, 6,2, 1,4, 4,5, 3,8, 3,9, 9,7},
            new[]{0,7, 7,3, 3,6, 6,8, 8,4, 3,1, 1,2, 2,5, 5,1, 5,0},
            new[]{2,1, 1,8, 8,4, 1,0, 0,6, 6,7, 1,3, 3,5},
            new[]{3,4, 4,0, 0,5, 5,6, 6,12, 12,7, 7,8, 8,9, 9,2, 2,10, 10,11, 11,1, 1,10}
        };
        void PrepareOutlines()
        {
            // Degrees from the bright-star tables listed in Data/Source.txt.
            var extra=new[]{
                // Orion
                new[]{V(83.002f,-0.299f),V(84.053f,-1.202f),V(85.19f,-1.943f),V(86.939f,-9.67f),V(83.784f,9.934f),V(72.459f,6.961f),V(72.802f,5.605f),V(73.563f,2.441f),V(72.653f,8.9f),V(90.596f,9.647f)},
                // Pegasus
                new[]{V(3.309f,15.184f),V(340.365f,10.831f),V(332.549f,6.198f),V(340.751f,30.221f),V(342.5f,24.602f),V(331.752f,25.345f),V(326.161f,25.645f),V(chart[2,0].ra,chart[2,0].dec)},
                // Andromeda
                new[]{V(9.832f,30.861f),V(14.188f,38.499f),V(12.453f,41.079f),V(24.2f,41.406f),V(11.835f,24.267f),V(9.22f,33.719f),V(9.64f,29.312f)},
                // Leo
                new[]{V(154.992f,19.842f),V(146.463f,23.774f),V(168.56f,15.43f),V(154.173f,23.417f),V(151.833f,16.763f),V(148.191f,26.007f)},
                // Cygnus
                new[]{V(311.552f,33.969f),V(292.68f,27.96f),V(318.234f,30.227f),V(292.426f,51.729f),V(289.275f,53.368f),V(299.077f,35.084f)},
                // Draco
                new[]{V(172.851f,69.331f),V(188.371f,69.788f),V(231.232f,58.966f),V(240.474f,58.564f),V(257.197f,65.715f),V(275.26f,72.734f),V(297.043f,70.268f),V(268.382f,56.872f),V(262.608f,52.301f),V(245.998f,61.514f)}
            };
            for(int g=0;g<extra.Length;g++){
                var pts=outlines[g]=new Vector2[extra[g].Length+3];
                float dec=0;
                for(int i=0;i<pts.Length;i++){
                    pts[i]=i<3?V(chart[g,i].ra,chart[g,i].dec):extra[g][i-3];
                    dec+=pts[i].y/pts.Length;
                }
                // East left and north up. Orthographic sky projection also handles
                // the zero-hour crossing in Pegasus and the long arc of Draco.
                float d=dec*Mathf.Deg2Rad,s=Mathf.Sin(d),c=Mathf.Cos(d);
                Vector2 lo=Vector2.one*100,hi=-lo;
                for(int i=0;i<pts.Length;i++){
                    float a=(pts[i].x-chart[g,1].ra)*Mathf.Deg2Rad,b=pts[i].y*Mathf.Deg2Rad;
                    pts[i]=V(-Mathf.Cos(b)*Mathf.Sin(a),s*Mathf.Cos(b)*Mathf.Cos(a)-c*Mathf.Sin(b));
                    lo=Vector2.Min(lo,pts[i]);hi=Vector2.Max(hi,pts[i]);
                }
                float scale=Mathf.Min(204/(hi.x-lo.x),113/(hi.y-lo.y));
                for(int i=0;i<pts.Length;i++)pts[i]=(pts[i]-(lo+hi)*.5f)*scale;
            }
        }
        const float EchoDuration=1.04f;
        float skyAfterglow,echoPan;
        int echoFacing;
        Gift echoSign;
        void RevealFigure(Vector2 point)
        {
            skyAfterglow=EchoDuration;echoSign=route;echoFacing=facing;
            // Keep the centre legible when the last cut ends high in the air.
            float x=point.x-scroll-240;
            if(220-point.y+lift<162)x+=x<0?88:-88;
            echoPan=Mathf.Clamp(x,-110,110);
        }
        // A second layer of the sky stays behind all combatants and their telegraphs.
        void ConstellationSky()
        {
            if(skyAfterglow<=0||ShowingTargets)return;
            float t=1-skyAfterglow/EchoDuration;
            float alpha=Mathf.SmoothStep(0,1,t*15)*Mathf.SmoothStep(0,1,(1-t)*1.91f);
            if(alpha<=.002f)return;
            int g=(int)echoSign;
            var pts=outlines[g];var lines=edges[g];
            var hue=RouteColor(echoSign);var light=Color.Lerp(hue,White,.58f);
            float ease=1-(1-t)*(1-t);
            Vector2 center=V(scroll+240+echoPan*.86f,117-lift-9*ease);
            float scale=.91f+.09f*ease;
            Shine(center.x,center.y,4.6f,Tint(hue,alpha*.34f));
            for(int j=0;j<lines.Length;j+=2){
                var p=center+pts[lines[j]]*scale;var q=center+pts[lines[j+1]]*scale;
                float progress=Mathf.Clamp01(t*9-(float)j/lines.Length);
                var end=Vector2.Lerp(p,q,progress);
                LinkLine(p.x,p.y,end.x,end.y,Tint(hue,.19f*alpha),3.6f);
                LinkLine(p.x,p.y,end.x,end.y,Tint(light,.8f*alpha),1.08f);
                if(progress<1)Spark(end.x,end.y,.55f,Tint(White,alpha));
            }
            for(int i=0;i<pts.Length;i++){
                var p=center+pts[i]*scale;
                float twinkle=.86f+.14f*Mathf.Cos(t*17+i*3.5f);
                float k=twinkle*(i<3?1.25f-.09f*chart[g,i].magnitude:.6f);
                Shine(p.x,p.y,.94f*k,Tint(hue,.8f*alpha));
                Spark(p.x,p.y,k,Tint(i<3?White:light,alpha*.96f));
            }
            EchoMotion(center,hue,t,alpha);
        }
        void EchoMotion(Vector2 center,Color hue,float t,float alpha)
        {
            for(int i=0;i<12;i++){
                float u=(t*1.3f+i*.381966f)%1;
                float a=i*Mathf.PI/6,side=i%2==0?1:-1;
                float opacity=alpha*Mathf.Sin(u*Mathf.PI);
                Color ink=Tint(hue,opacity*.62f);
                float x=center.x,y=center.y;
                switch(echoSign){
                    case Gift.Orion: // three flights of shooting stars
                        x+=echoFacing*(u*250-116);y+=38*(i%3-1)+i*1.5f-31*u;
                        LinkLine(x,y,x-echoFacing*24,y+3,ink);
                        break;
                    case Gift.Pegasus:
                        x+=20*(i-5.5f)+side*u*u*25;y+=82-153*u;
                        LinkLine(x,y,x-side*u*9,y+21,ink);
                        break;
                    case Gift.Andromeda:
                        x+=119*Mathf.Cos(a+t*3);y+=44*Mathf.Sin(a*2+t*6);
                        Icon("Diamond",x,y,.72f,ink);
                        break;
                    case Gift.Leo:
                        x+=echoFacing*(244*u-127);y+=side*(45+14*Mathf.Sin(a)-27*u);
                        LinkLine(x,y,x-echoFacing*(22+15*u),y+side*5,ink,1.6f);
                        break;
                    case Gift.Cygnus:
                        x+=side*(31+105*u);y+=47*Mathf.Sin(a)-29*Mathf.Sin(u*3);
                        Draw(art["Shard"],x,y,ink,1,1.8f,side*(60-40*u));
                        break;
                    default:
                        x+=echoFacing*(226*u-113);y+=31*Mathf.Sin(u*10+t*7)+i*1.9f-16;
                        Shine(x,y,.76f,ink);
                        break;
                }
                Spark(x,y,.58f,Tint(Color.Lerp(hue,White,.46f),opacity*.8f));
            }
        }
    }
}
