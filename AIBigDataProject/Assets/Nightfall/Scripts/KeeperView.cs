using UnityEngine;
namespace Nightfall
{
    public sealed partial class NightGame
    {
        void DrawKeeper(Foe host)
        {
            float x=KeeperX;
            var e=Upcoming;
            if(e!=null){
                float left=e.ms*.001f-clipTime;
                float t=Mathf.Clamp01(1-left/.86f);
                if(IsRush(e.kind)){
                    Telegraph(x,CenterX+bossDir*(Boss?176:148),42,t);
                }else if(IsColumn(e.kind)){
                    int n=Lanes(e.kind);
                    for(int j=-n;j<=n;j++){
                        float u=lockX+j*56;
                        Rect(u-13,26,26,194,Tint(Rose,.06f+.21f*t));
                        Rect(u-1,26,2,194,Tint(Pink,t*.58f));
                        Rect(u-13,217,26,3,Gold);
                        Icon("Thorn",u,37+52*t,1.04f,Pink);
                    }
                }else if(IsArrow(e.kind)){
                    int n=e.kind=="volley"?2:Enraged?1:0;
                    var d=(V(lockX,lockY)-V(x,43)).normalized;
                    for(int j=-n;j<=n;j++){
                        var v=(d+V(-d.y,d.x)*(.29f*j)).normalized*418;
                        LinkLine(x,177,x+v.x,177-v.y,Tint(Pink,.23f+.42f*t),1.07f);
                    }
                }else{
                    int dir=(x<CenterX?1:-1)*(e.arg<0?-1:1);
                    float u=e.kind=="pulse"?lockX:CenterX-dir*(Boss?219:182);
                    Rect(CenterX-218,204,436,14,Tint(Rose,.08f+.11f*t));
                    for(int j=0;j<4;j++)Icon("Thorn",u+dir*(10*j+16*t),210,.74f,Tint(Pink,1-j*.18f));
                }
            }
            if(impactTime>0)for(int j=-impactCount;j<=impactCount;j++){
                float u=impactX+j*56;
                Rect(u-12,26,24,194,Tint(Pink,impactTime*3.8f));
                Rect(u-2,26,4,194,Tint(Text,impactTime*5.88f));
                Spark(u,211,1.51f,Text);
            }
            float scale=Boss?.97f:.87f;
            int pose=KeeperClip.Frame(keeperRow==0?idleTime:clipTime);
            Sprite sprite=motions[keeperId][keeperRow*16+pose];
            if(Boss&&core>0)sprite=antlers[3];
            if(Boss&&keeperRow==0&&released>0&&core<=0)sprite=antlers[released];
            Draw(art["Ripple"],x,219,Tint(Ink,.68f),1.81f,.23f);
            if(keeperDash>0)for(int k=1;k<=4;k++)
                Draw(sprite,x-12*bossDir*k,220,Tint(Rose,.48f-.1f*k),-bossDir*scale,scale);
            bool hurtFlash=host==null?bossFlash>0:host.flash>0;
            Draw(sprite,x,220,hurtFlash?Teal:White,-bossDir*scale,scale);
            if(KeeperDying)return;
            if(host!=null){
                if(host.bind>0)Spark(x,185,.74f,Ice);
                if(host.burn>0)Spark(x-14,173,.77f,Rose);
                if(host.mark>0)ChainMark(x,151);
            }
        }
        void GuardianHud()
        {
            var host=keeperHost;
            Color hue=RouteColor((Gift)host.guardian);
            // Keep the right edge clear of the proof tracker at x=355.
            const float center=211;
            Veil(center,250,272,29,.94f);
            Draw(portraits[keeperId][KeeperDying?5:keeperRow],center-116,250,White,.22f,.22f);
            Rect(center-98,257,214,2,Blue);
            Rect(center-98,257,214f*host.hp/host.max,2,hue);
            string hint=KeeperDying?"정화":keeperRow==0?"반격 기회":KeeperHint();
            LitLabel(KeeperClip.title+"   /   "+hint,center-13,247,Enraged?Pink:Gold,.47f);
            LitLabel(host.hp+" / "+host.max,center+94,247,Text,.46f);
        }
    }
}
