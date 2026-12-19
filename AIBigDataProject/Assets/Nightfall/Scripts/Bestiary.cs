using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        // Order within a habitat alternates close-range and ranged spawns.
        static readonly string[] wildlife={
            "CygnusMossCroc","CygnusRainMedaka","CygnusLilyStrider","CygnusCloudPuffer",
            "CygnusLoneMandarin","CygnusSkyRay","CygnusUmbrellaFrog","CygnusSpoutFish",
            "CygnusWeepingStag","CygnusTearJelly","CygnusRainSnail","CygnusWailingEgret",
            "CygnusBlindCarp","CygnusSilverFlyingFish","CygnusWaterPorter","CygnusMourningPlume",
            "CygnusSunwheelSnail","CygnusFallenEmber","CygnusInvertedHeron","CygnusStarDew",
            "PegasusHeadwindHare","PegasusCloudHerder","PegasusEmptySaddleFoal","PegasusNailfly","PegasusHoofWhelk",
            "LeoStoneheartMole","LeoBoneBellJackal","LeoManeflameSkink","LeoTwinDenHyena","LeoSlabmaneBoar",
            "OrionStartrailHound","OrionStarpinArcher","OrionGateShield","OrionSapMedic","OrionWhitecloakWarden"
        };
        static readonly string[] wildlifeFX={"CygnusMandarinEcho","PegasusStormCloud","PegasusHoofSpring",
            "LeoTwinDen","LeoHeartstone","LeoTailRebirth","OrionSapLight","OrionStarPillar","OrionStarTrace"};
        readonly Sprite[][] creatures=new Sprite[wildlife.Length][],creatureFX=new Sprite[wildlifeFX.Length][];
        int revivedSkin;
        void ReadBestiary()
        {
            for(int i=0;i<creatures.Length;i++)creatures[i]=Sheet(wildlife[i],8);
            for(int i=0;i<creatureFX.Length;i++)creatureFX[i]=Sheet(wildlifeFX[i],8);
        }
        int SpawnSkin(int slot)
        {
            int n=(cleared%2)*7+(waveIndex==2?3:0)+slot;
            if(stage==0&&cleared<2)return (day*6+n)%20;
            return (stage==0?20:cleared<2?25:30)+n%5;
        }
        static bool Flies(int skin)=>skin is 1 or 3 or 5 or 9 or 13 or 15 or 17 or 19 or 23;
        void SetSkin(Foe f,int skin)
        {
            f.skin=skin;
            f.ranged=skin<20?skin%2==1:skin==21||skin==23||skin==26||skin==31||skin==33;
            f.altitude=f.y=Flies(skin)?51:0;
            f.dir=(int)Sign(hero.x-f.x);
        }
        static bool ColumnCaster(Foe f)=>f.skin==21||f.skin==31;
        static int ColumnWidth(Foe f)=>f.skin==31?1:0;
        void CastCreature(Foe f)
        {
            f.after=.33f;
            if(ColumnCaster(f)){
                for(int k=-ColumnWidth(f);k<=ColumnWidth(f);k++){
                    float x=f.markX+54*k;
                    Flash(V(x,12),Gold,.88f);
                    if(Mathf.Abs(hero.x-x)<12&&hero.y<140)Damage(f.dir);
                }
                f.rest=1.15f;
            }else if(f.skin==33){
                Foe ally=null;
                foreach(var other in foes)
                    if(other!=f&&other.guardian<0&&other.hp<other.max&&(ally==null||other.hp<ally.hp))ally=other;
                if(ally!=null){
                    ally.hp=Mathf.Min(ally.max,ally.hp+2);ally.aura=.58f;
                    Flash(V(ally.x,Rise(ally)+17),Teal,1);
                    f.rest=1.62f;
                }else FireVolley(f);
            }else FireVolley(f);
        }
        void DrawBeast(Foe f,float x,float y,float t)
        {
            if(f.skin<0){Spirit(f,x,y,t);return;}
            int id=f.skin;
            int pose=f.wind>0?Mathf.Clamp(1+(int)(t*4),1,4):f.charge>0?5+(int)(runTime*14)%2:
                f.after>0?Mathf.Clamp(7-(int)(f.after*9),5,7):(int)(runTime*4+f.home)%2;
            Sprite sp=creatures[id][pose];
            float size=(sp.rect.width==64?.81f:.64f)*(f.elite?1.09f:1);
            float foot=220-Rise(f),cy=foot-(sp.rect.height*.5f-4)*size;
            Color hue=f.flash>0?Teal:f.bind>0?Ice:White;
            Draw(art["Ripple"],x,218,Tint(Ink,.64f),.79f,.13f);
            if(f.charge>0){
                for(int j=1;j<=3;j++)Draw(sp,x-f.dir*j*10,cy,Tint(Pink,.49f-.12f*j),size*f.dir,size);
                if(id==4)Draw(creatureFX[0][pose],x-f.dir*36,cy,Tint(White,.84f),f.dir*.76f,.76f);
            }
            if(f.wind>0||f.after>0||f.charge>0){
                if(ColumnCaster(f)){
                    for(int k=-ColumnWidth(f);k<=ColumnWidth(f);k++){
                        float tx=f.markX+k*54;
                        bool fired=f.after>0;
                        Rect(tx-12,80,24,139,Tint(fired?Gold:Rose,fired?.38f:.11f+.11f*t));
                        Rect(tx-12,217,24,2,fired?Gold:Pink);
                        Draw(creatureFX[id==21?1:7][pose],tx,id==21?94:170,White,.83f,.92f);
                        if(fired)LinkLine(tx,80,tx,217,Text,2.1f);
                    }
                }else if(id==24)Draw(creatureFX[2][pose],f.home,190,White,.66f,.66f);
                else if(id==28)for(int d=-1;d<=1;d+=2)Draw(creatureFX[3][pose],BoundX(f.home+73*d,12),194,White,.54f,.54f);
                else if(id==30)Draw(creatureFX[8][pose],f.markX,197,White,.77f,.77f);
            }
            Draw(sp,x,cy,hue,size*f.dir,size);
            if(f.aura>0||id==33&&f.wind>0)Draw(creatureFX[6][f.aura>0?Mathf.Clamp(7-(int)(f.aura*13),0,7):pose],x,y,White,.71f,.71f);
            if(f.wind>0)Spark(x+f.dir*12,cy-6,.48f+.64f*t,Pink);
        }
    }
}
