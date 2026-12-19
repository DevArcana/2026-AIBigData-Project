using System;
using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        [Serializable] sealed class MotionEvent {public int ms, arg; public string kind;}
        [Serializable] sealed class MotionClip {
            public string title;
            public int[] frameMs;
            public int durationMs;
            public MotionEvent[] events;
            public int Frame(float time){
                int ms=Mathf.FloorToInt(time*1000);
                for(int i=0;i<15;i++){ms-=frameMs[i];if(ms<0)return i;}
                return 15;
            }
        }
        [Serializable] sealed class Film {public MotionClip[] clips;}
        [Serializable] sealed class Timings {public Film[] bosses;}
        Timings timing;
        Sprite[] trainingLandscape;
        readonly Sprite[][] motions=new Sprite[5][],portraits=new Sprite[5][];
        Sprite[] antlers;
        Sprite motherFace,twoStars;
        static readonly string[] bossSheets={"01_cygnus","02_pegasus","03_leo","04_orion","05_mother"};
        static Sprite[] Sheet(string key,int count){
            var result=new Sprite[count];
            foreach(var sp in Resources.LoadAll<Sprite>("Nightfall/"+key)){
                if(!sp.name.StartsWith(key,StringComparison.Ordinal))continue;
                if(int.TryParse(sp.name.Substring(key.Length).TrimStart('_'),out int k)&&k>=0&&k<count)result[k]=sp;
            }
            for(int i=0;i<count;i++)if(!result[i])throw new InvalidOperationException("Missing sprite "+key+" "+i);
            return result;
        }
        void LoadPackArt()
        {
            timing=JsonUtility.FromJson<Timings>(Resources.Load<TextAsset>("Nightfall/MotionTiming").text);
            for(int i=0;i<5;i++){
                motions[i]=Sheet("Motion"+bossSheets[i],80);
                portraits[i]=Sheet("Pose"+bossSheets[i],6);
            }
            antlers=Sheet("Motion05_mother_stars",4);
            motherFace=Sheet("Pose05_mother_portrait",1)[0];
            twoStars=Sheet("Pose05_mother_two_stars",1)[0];
            trainingLandscape=Sheet("Land00",4);
            ReadBestiary();
        }
        static int GuardianSheet(int gift)=>gift==(int)Gift.Cygnus?0:gift==(int)Gift.Pegasus?1:gift==(int)Gift.Leo?2:3;
        static float LegacyLife(int id)=>id==0?20:id==1?26:id==2?34:36;
        const float BossMultiplier=3.25f;

        // The practice floor is part of the panorama. The campaign uses the original scenery and road tiles.
        void TrainingSky()
        {
            var set=trainingLandscape;
            const float ratio=.753f;
            float height=220+lift,t=scroll/(Width-480);
            float h=Mathf.Max((height+6)/ratio,(276-height)/(1-ratio));
            float w=Mathf.Max(482,h*set[0].rect.width/set[0].rect.height);
            float start=-Mathf.Clamp01(t)*((set.Length-1)*w-480);
            Color ink=White;
            for(int j=0;j<set.Length-1;j++){
                float x=start+j*w;
                if(x>480||x+w<0)continue;
                Draw(set[j],x+w*.5f,height+(.5f-ratio)*h,ink,(w+.4f)/set[j].rect.width,h/set[j].rect.height);
            }
            Rect(0,0,480,270,Tint(Ink,.09f));
            for(int i=0;i<26;i++){
                float x=Mathf.Repeat(i*153-scroll*.63f+runTime*6,494)-7;
                float v=26+i*47%171+6*Mathf.Sin(runTime*1.17f+i);
                Color c=Tint(i%3==0?Gold:Ice,.48f+.37f*Mathf.Sin(runTime*1.6f+i));
                if(i%5==0)Spark(x,v,.4f,c);else Rect(x,v,1,1,c);
            }
        }
    }
}
