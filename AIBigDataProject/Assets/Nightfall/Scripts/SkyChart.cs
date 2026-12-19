using System;
using System.Globalization;
using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        public TextAsset skyEvents, catalog;
        public enum SkyRule { Dark, Wind, Link, Full, Echo }
        public struct SkyEvent
        {
            public string name, at;
            public int zhr;
        }
        public struct StarRecord
        {
            public string name, hr, spectral;
            public float ra, dec, magnitude;
            public Vector2 offset;
        }
        public readonly StarRecord[,] chart=new StarRecord[6,3];
        readonly SkyEvent[] eventsByDay=new SkyEvent[31];
        public SkyEvent EventToday=>eventsByDay[day];
        public bool Shower=>EventToday.zhr>0;
        public SkyRule Rule{
            get {
                switch(EventToday.name){
                    case "합삭":return SkyRule.Dark;
                    case "상현":return SkyRule.Link;
                    case "망":return SkyRule.Full;
                    case "하현":return SkyRule.Echo;
                }
                float age=Current.age;
                if(age<1.5f||age>=28.5f)return SkyRule.Dark;
                if(age<6)return SkyRule.Wind;
                if(age<13)return SkyRule.Link;
                return age<18?SkyRule.Full:SkyRule.Echo;
            }
        }
        public int MaxLife=>Mathf.CeilToInt((Rule==SkyRule.Full?44:36)*BossMultiplier);
        float LinkRange=>Rule==SkyRule.Link?67:49;
        float DashPeriod=>(Boss?(Rule==SkyRule.Wind?.49f:.68f):(Rule==SkyRule.Wind?.34f:.47f))*(Own(Loot.Boots)?.75f:1);
        int WaveCount=>Furious||Rule==SkyRule.Echo?2:1;
        float CometPeriod=>EventToday.zhr>=100?4.6f:7.2f;
        static readonly string[] nightNames={"빛을 잃은 숲","바람의 밤","별의 인력","붉은 만월","메아리"};
        static readonly string[] nightRules={
            "별을 이을수록 숲이 밝아진다",
            "이동 속도 증가 · 대시 회복 단축",
            "공중에서 더 먼 별까지 벨 수 있다",
            "수호자 강화 · 세 번째 검격 두 배",
            "수호자의 뿌리 파동이 두 번 이어진다"
        };
        static CultureInfo Inv=>CultureInfo.InvariantCulture;
        string TodayTitle=>nightNames[(int)Rule];
        string TodayRule=>nightRules[(int)Rule];
        string EventLine=>EventToday.name==null?"월령에 따른 밤":EventToday.name+"  "+EventToday.at;
        string DateStamp=>Current.date+"    월령 "+Current.age.ToString("0.0",Inv)+"일";
        public bool ledger;
        int column;
        int CalendarGift=>(Band(Current.age)+column)%6;
        void ReadStars()
        {
            Array.Clear(eventsByDay,0,eventsByDay.Length);
            string[] rows=skyEvents.text.Trim().Split('\n');
            if(rows.Length!=8)throw new FormatException("Expected seven sky events");
            for(int i=1;i<rows.Length;i++){
                string[] a=rows[i].Trim().Split(',');
                if(a.Length!=4 || !DateTime.TryParseExact(a[0],"yyyy-MM-dd",Inv,DateTimeStyles.None,out var d)
                   ||nights[d.Day-1].date!=a[0] || eventsByDay[d.Day-1].name!=null || a[1].Length==0
                   || !DateTime.TryParseExact(a[2],"HH:mm",Inv,DateTimeStyles.None,out _))throw new FormatException("Bad KASI event "+i);
                int z=a[3].Length==0?0:int.Parse(a[3],Inv);
                if(z<0 || (z>0)!=a[1].Contains("유성우"))throw new FormatException("Meteor rate "+i);
                eventsByDay[d.Day-1]=new SkyEvent{name=a[1],at=a[2],zhr=z};
            }
            rows=catalog.text.Trim().Split('\n');
            if(rows.Length!=19)throw new FormatException("Expected 18 HR stars");
            for(int g=0;g<6;g++){
                float mean=0;
                for(int i=0;i<3;i++){
                    var a=rows[g*3+i+1].Trim().Split(',');
                    if(a.Length!=8 || a[0]!=icons[g] || int.Parse(a[1],Inv)!=i+1)throw new FormatException("Star group "+g);
                    float ra=float.Parse(a[4],Inv),dec=float.Parse(a[5],Inv);
                    if(!(ra>=0&&ra<360&&dec>=-90&&dec<=90))throw new FormatException("Invalid position "+a[2]);
                    if(!float.TryParse(a[6],NumberStyles.Float,Inv,out float mag) || !(mag>=-2 && mag<=10) ||
                       a[7].Length==0 || "OBAFGKM".IndexOf(a[7][0])<0)throw new FormatException("Star light "+a[3]);
                    chart[g,i]=new StarRecord{name=a[2].ToUpperInvariant(),hr=a[3],ra=ra,dec=dec,
                        magnitude=mag,spectral=a[7]};
                    mean+=dec/3;
                }
                // Local equirectangular projection. East left, north up, same pixels/degree on both axes.
                Vector2 lo=V(1000,1000),hi=-lo;
                for(int i=0;i<3;i++){
                    var star=chart[g,i];
                    var q=V(-Mathf.DeltaAngle(chart[g,0].ra,star.ra)*Mathf.Cos(mean*Mathf.Deg2Rad),star.dec);
                    lo=Vector2.Min(lo,q);hi=Vector2.Max(hi,q);chart[g,i].offset=q;
                }
                var extent=hi-lo;
                if(extent.y<.01f || extent.x<.01f)throw new FormatException("Degenerate chart");
                float scale=Mathf.Min(210/extent.x,74/extent.y);
                for(int i=0;i<3;i++)chart[g,i].offset=(chart[g,i].offset-(hi+lo)*.5f)*scale;
            }
        }
        void Plot()
        {
            var center=V(240,77);
            for(int i=0;i<3;i++)points[i]=center+chart[(int)route,i].offset;
        }
        void CalendarInput(Command c)
        {
            if(c.escape||c.data){if(ledger)ledger=false;else Set(Phase.Title);return;}
            if(c.tab){ledger=!ledger;column=0;}
            if(ledger){
                if(c.select!=0)column=(column+c.select+6)%6;
            }else{
                if(c.restart)day=(day+UnityEngine.Random.Range(1,nights.Count))%nights.Count;
                else day=(day+c.select+31)%31;
                if(c.vertical!=0){
                    for(int i=0;i<31;i++){
                        day=(day+c.vertical+31)%31;
                        if(EventToday.name!=null)break;
                    }
                }
            }
            if(c.enter)Begin(day);
        }

        // The source's peak date selects the whole encounter. ZHR selects a game cadence, not a real-time count.
        float nextFall, fallClock, fallX, fallHeight;
        const float Warning=.82f,Fall=.94f;
        public int fragments;
        public bool Falling=>fallClock>0;
        public Vector2 CometPos{
            get{
                float t=Mathf.Clamp01((Fall-fallClock)/Fall);
                return V(fallX+(1-t)*69,10+(1-t)*fallHeight);
            }
        }
        void MeteorTick(float dt)
        {
            if(!Shower)return;
            if((Boss&&core>0)||(!Boss&&foes.Count==0)){fallClock=0;nextFall=runTime+2;return;}
            if(!Falling){
                if(runTime<nextFall)return;
                fallX=Mathf.Clamp(hero.x+Mathf.Clamp(vx*(Boss?.25f:.77f),-170,170),28,Width-38);
                fallHeight=198+lift;
                fallClock=Warning+Fall;nextFall=runTime+CometPeriod;Sound(chime,.76f);
            }
            fallClock-=dt;
            if(fallClock>Fall)return;
            var pos=CometPos;
            if(!grounded && (slash>0 || Riding) && (pos-hero-V(0,17)).sqrMagnitude<36*36){
                fallClock=0;fragments++;bonusJump=true;
                energy=3;chartWait=0;Notice("유성   /   F  별빛 3");
                Flash(pos,Teal,1.25f);Sound(chime,1.62f);
                if(fragments%2==0)health=Mathf.Min(health+1,5);
            }else if(!Falling){
                Dust(V(fallX,0),Pink,1.2f);Flash(V(fallX,6),Pink,.8f);
                if(Mathf.Abs(hero.x-fallX)<18&&hero.y<24)Damage((int)Sign(hero.x-fallX));
            }
        }
    }
}
