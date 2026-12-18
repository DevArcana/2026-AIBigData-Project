using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
#endif

namespace Nightfall
{
    public sealed partial class NightGame
    {
        readonly Dictionary<string,Sprite> art=new Dictionary<string,Sprite>();
        readonly Dictionary<char,Sprite> type=new Dictionary<char,Sprite>();
        readonly List<SpriteRenderer> pool=new List<SpriteRenderer>();
        int cursor;
        Vector2 recoil;
        static Color32 Hex(uint n,byte a=255)=>new Color32((byte)(n>>16),(byte)(n>>8),(byte)n,a);
        static readonly Color Ink=Hex(0x090d22), Blue=Hex(0x141936), Text=Hex(0xfff5d9),Gold=Hex(0xffd676),Teal=Hex(0x6af6d9),Pink=Hex(0xff76a8),Sky=Hex(0xafcafa),White=Color.white;
        static Color Tint(Color c,float a){c.a=a;return c;}
        float Beat=>.5f+.5f*Mathf.Sin(clock*4);
#if UNITY_EDITOR
        // Unity can keep the old scene instance when sprite sheets are reimported externally.
        // Recover only the stale references in memory. Never save over an open scene.
        void RefreshStaleReferences()
        {
            const string folder="Assets/Nightfall/Art/";
            const string data="Assets/Nightfall/Data/";
            static IEnumerable<Sprite> Sprites(string name) =>
                AssetDatabase.LoadAllAssetsAtPath(folder+name+".png").OfType<Sprite>();

            if(!alphabet)alphabet=AssetDatabase.LoadAssetAtPath<TextAsset>(data+"Alphabet.txt");
            if(!calendar)calendar=AssetDatabase.LoadAssetAtPath<TextAsset>(data+"KASI_2026_12.csv");
            if(!skyEvents)skyEvents=AssetDatabase.LoadAssetAtPath<TextAsset>(data+"KASI_Events_2026_12.csv");
            if(!catalog)catalog=AssetDatabase.LoadAssetAtPath<TextAsset>(data+"IAU_J2000.csv");
            if(glyphs==null || !alphabet || glyphs.Length!=alphabet.text.Trim().Length || glyphs.Any(s=>!s))
                glyphs=Sprites("Byeolssi").OrderBy(s=>s.name,System.StringComparer.Ordinal).ToArray();
            if(world==null || world.Any(s=>!s) || !world.Any(s=>s.name=="Sky0"))
                world=new[]{"Moonwood","Nightwind","Astral","Wilds"}.SelectMany(Sprites).ToArray();
        }
#endif
        void ReadSheets()
        {
#if UNITY_EDITOR
            RefreshStaleReferences();
#endif
            if(!alphabet || !calendar || !skyEvents || !catalog)
                throw new System.InvalidOperationException("Nightfall is missing text assets. Check Alphabet, Calendar, Sky Events and Catalog in the scene.");
            string chars=alphabet.text.Trim();
            if(glyphs==null || glyphs.Length!=chars.Length || System.Array.Exists(glyphs,s=>!s))
                throw new System.InvalidOperationException(
                    $"Nightfall needs {chars.Length} Byeolssi sprites in Alphabet.txt order. Check the sheet and scene bindings.");
            art.Clear();type.Clear();pool.Clear();
            foreach(var s in world)art.Add(s.name,s);
            for(int i=0;i<chars.Length;i++)type.Add(chars[i],glyphs[i]);
            foreach(Transform t in canvasRoot)pool.Add(t.GetComponent<SpriteRenderer>());
        }
        SpriteRenderer Draw(Sprite s,float x,float y,Color color,float sx=1,float sy=1,float angle=0)
        {
            if(cursor>=pool.Count){
                var obj=new GameObject("Sprite "+cursor);
                obj.transform.SetParent(canvasRoot,false);
                var renderer=obj.AddComponent<SpriteRenderer>();renderer.sortingOrder=cursor;
                pool.Add(renderer);
            }
            var r=pool[cursor++];if(!r.enabled)r.enabled=true;if(r.sprite!=s)r.sprite=s;r.color=color;
            r.transform.SetPositionAndRotation(new Vector3(x-240+recoil.x,135-y+recoil.y,0)/16,Quaternion.Euler(0,0,angle));
            r.transform.localScale=new Vector3(sx,sy,1);
            return r;
        }
        void Icon(string key,float x,float y,float size=1,Color? tint=null,bool flip=false)
            =>Draw(art[key],x,y,tint??White,flip?-size:size,size);
        void Rect(float x,float y,float w,float h,Color color)
        {
            if(w>0&&h>0)Draw(art["08_Pixel"],x+w*.5f,y+h*.5f,color,w,h);
        }
        void LinkLine(float x,float y,float u,float v,Color color,float thick=1)
        {
            var d=V(u-x,v-y);
            Draw(art["08_Pixel"],(x+u)/2,(y+v)/2,color,d.magnitude,thick,-Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
        }
        void Shine(float x,float y,float size,Color tint)=>Icon("10_Light",x,y,size,tint);
        void Spark(float x,float y,float size,Color color)=>Icon("Flare",x,y,size,color);
        static float Advance(char c)=>c==' '?8:c>127&&c!='·'?17:c=='.'||c==','||c=='!'?7:12;
        void Label(string message,float x,float y,Color ink,float size=1,bool center=true)
        {
            float width=0;
            foreach(char c in message)width+=Advance(c);
            if(center)x-=Mathf.Round(width*size*.5f);
            foreach(char c in message){
                float advance=Advance(c)*size;
                if(c!=' '){
                    if(!type.TryGetValue(c,out var symbol))throw new System.Exception("Glyph "+c);
                    Draw(symbol,x+advance/2,y,ink,size,size);
                }
                x+=advance;
            }
        }
        void Box(int x,int y,int w,int h,Color edge)
        {
            Rect(x+2,y+3,w-4,h,Ink);Rect(x,y+4,w,h-8,edge);Rect(x+4,y,w-8,h,edge);
            Rect(x+1,y+4,w-2,h-8,Blue);Rect(x+4,y+1,w-8,h-2,Blue);
            for(int i=0;i<2;i++)for(int j=0;j<2;j++)Rect(x+(w-6)*i+2,y+(h-6)*j+2,2,2,edge);
        }
        void Back(int level,bool full=false)
        {
            Icon(level==0?"01_Moonwood":level==1?"Ruins":"Sanctum",240,135);
            float my=level==1?90:66,mx=level==1?244:294;
            Shine(mx,my,1.8f,Tint(Gold,.28f));
            int m=Mathf.RoundToInt(Current.age/29.53f*16)%16;
            if(page!=Phase.Choose && Rule==SkyRule.Full)Icon("MoonCrown",mx,my,.76f,Tint(Pink,.73f));
            if(page!=Phase.Choose)Icon("Moon"+m,mx,my,level==1?.9f:1,level==2||Rule==SkyRule.Full?Pink:Text);
            if(level==2)Icon("Tree",232,138,1.25f);
            if(level!=2 && page!=Phase.Intro && page!=Phase.Mural)Icon("02_Whale",175+7*Mathf.Sin(clock*.28f),65+Mathf.Sin(clock)*3,1,Tint(White,level==0?.96f:.5f));
            int total=full?115:level*27;
            for(int i=0;i<total;i++){
                float X=30+i*331%420,Y=6+i*137%126;
                var k=Tint(i%2==0?Sky:Text,.55f+.38f*Mathf.Sin(clock*1.8f+i*2.1f));
                if(i%8==1)Spark(X,Y,.44f,k);else Rect(X,Y,1,1,k);
            }
            Icon("03_Path",240,245,1,level==2?Sky:White);
            if(level!=2)Icon("05_Garden",240,201,1,level==0 && (page!=Phase.Action || stars<3)?White:Hex(0x775f7a));
            for(int i=0;i<22;i++){
                float x=14+i*113%452+Mathf.Sin(clock+i)*4,y=184+i*131%35+7*Mathf.Cos(clock*.75f+i);
                Rect(x,y,1,1,Tint(level==2?Pink:Teal,.56f+.4f*Mathf.Sin(clock+i)));
            }
        }
        void Veil(float x,float y,float width,float height,float alpha)
            =>Draw(art["Mist"],x,y,Tint(Ink,alpha),width/192,height/48);
        void Thread(float x,float y,float width,Color tint)
        {
            Rect(x-width/2,y,width/2-5,.45f,Tint(tint,.6f));
            Rect(x+5,y,width/2-5,.45f,Tint(tint,.6f));
            Spark(x,y,.64f,tint);
        }
        void Title()
        {
            Icon("Fjord",240,135);
            for(int i=0;i<26;i++){
                float u=(clock*(.8f+i%4*.3f)+i*3.4f)%30;
                Rect(287+Mathf.Sin(u+i)*12+i%7*2,183+u*1.94f,2+i%5,.6f,
                    Tint(Text,.57f*Mathf.Sin(u*Mathf.PI/30)));
            }
            for(int i=0;i<59;i++){
                float x=7+i*151%464,y=5+i*97%121;
                if(x<209&&y>38)continue;
                float a=.5f+.5f*Mathf.Sin(clock*(1+i%4*.4f)+i*1.9f);
                if(i%4==1)Spark(x,y,.23f+.46f*a,Tint(Text,a));else Rect(x,y,.8f,.8f,Tint(Sky,a));
            }
            for(int i=0;i<2;i++){
                float t=(clock+i*3.2f)%8;
                if(t<1.55f)Icon("Comet",320+i*136-t*114,12+t*33,.85f,Tint(White,.9f*Mathf.Sin(t*2)));
            }
            Icon("02_Whale",259+Mathf.Sin(clock*.23f)*6,85+Mathf.Sin(clock*.7f)*4,.81f,Tint(White,.83f),true);
            Icon("Lookout",384,202.5f);
            Draw(keeper[(int)(clock*8)%8],345,202,White,-1.25f,1.25f);
            float guideX=321+Mathf.Sin(clock*.85f)*5,guideY=163+Mathf.Sin(clock*1.64f)*3;
            Shine(guideX,guideY,.9f,Tint(Gold,.57f));Icon("Guide",guideX,guideY,.75f);
            for(int i=0;i<23;i++){
                float t=(i*3.39f+clock*(.62f+i%3*.17f))%8;
                float x=306+i*73%165-1.8f*t,y=204-t*7;
                Spark(x+Mathf.Sin(t+i)*4,y,.17f+.21f*Beat,Tint(i%2==1?Gold:Teal,Mathf.Sin(t*.3927f)));
            }
            Veil(115,90,254,142,.39f);
            Icon("Starlit",119,80,1,Tint(Ink,.82f));
            Icon("Starlit",119,79);
            Label("W H E R E   T H E   S T A R S   S L E E P",119,108,Sky,.35f);
            Label("12 / "+(day+1).ToString("00")+"   "+(Shower?"유성우":TodayTitle),52,237,Teal,.53f,false);
            for(int i=0;i<4;i++){
                bool focus=i==menu;
                float y=144+20*i;
                string text=i==0?"여행 시작":i==1?"천문 달력":i==2?(muted?"소리 켜기":"소리 끄기"):"종료";
                if(focus){
                    Shine(49,y,.72f,Tint(Gold,.32f));
                    Icon("Diamond",49,y,.88f,Gold);Spark(49,y,.38f+.11f*Beat,Text);
                    Rect(61,y+8,106,.36f,Tint(Gold,.47f));
                }
                Label(text,62,y,focus?Text:Sky,2f/3,false);
                Label(i==0?"ENTER":i==1?"C":i==2?"M":"ESC",153,y,focus?Gold:Hex(0x7a91b6),.46f);
            }
        }
        void Tale()
        {
            bool end=page==Phase.End,seed=page==Phase.Seed,truthful=page==Phase.Truth||seed;
            Back(end?0:page==Phase.Intro?0:page==Phase.Mural?1:2,truthful||end);
            if(end){
                if(chapter==2){
                    Veil(240,23,342,65,.75f);
                    Label(DateStamp+"    /    "+TodayTitle,240,15,Text,.55f);
                    Label(names[(int)first]+"  +  "+names[(int)second]+(Shower?"    유성 조각 "+fragments+"개":""),240,32,Teal,.54f);
                }
                Icon("Bloom",254,116,.87f);
                Icon("Guardian2",354,132,.72f);
                Icon("Pin",255+Mathf.Round(2*Mathf.Sin(clock)),109,.74f);
                Shine(260,106,1,Tint(Gold,.6f));
                for(int i=0;i<12;i++)Spark(160+i*33%170,45+(clock*18+i*40)%94,.5f,Gold);
            }else{
                Draw(keeper[seed?1:(int)(clock*7)%8],150,220,White,1.35f,1.35f);
                
                if(page==Phase.Intro){
                    Icon("02_Whale",292,99+4*Beat,1.6f,White,true);Shine(189,103,1.5f,Tint(Gold,.7f));Spark(189,103,1.1f,Text);
                }else if(page==Phase.Mural){
                    Box(202,46,192,123,Hex(0x907f75));
                    Icon("Guardian2",304,109,.84f,Gold);
                    Icon("02_Whale",260,62,.68f,Text);
                    Icon("Pin",363,76,.66f);
                }else{
                    Icon(truthful?"Guardian2":"Guardian0",322,158,1.23f);
                    if(seed){Shine(182,192,1.2f,Tint(Gold,.78f));Spark(182,192,1.6f,Text);}
                }
            }
            Veil(240,233,584,87,.95f);
            if(seed){
                Label("마지막 별을 땅에 돌려주자.",240,218,Text,.7f);
                Label("J   별을 심는다",240,244,Gold,.7f);Thread(240,256,94,Gold);return;
            }
            var p=Story[chapter];
            Spark(75,215,.6f,Gold);Label(p[0],85,215,Gold,2f/3,false);
            Label(p[1],75,233,Text,2f/3,false);Label(p[2],75,250,Text,2f/3,false);
            Label((end&&chapter==2?"ENTER  처음으로":"ENTER  다음")+"   "+(chapter+1)+"/"+Story.Length,351,215,Teal,.52f);
            if(!end)Label("TAB   건너뛰기",432,16,Sky,.52f);
        }
        public void RenderFrame()
        {
            if(Screen.width>0&&Screen.height>0){
                float aspect=(float)Screen.width/Screen.height;
                float W=Mathf.Min(1,(16f/9)/aspect),H=Mathf.Min(1,aspect/(16f/9));
                gameCamera.rect=new UnityEngine.Rect((1-W)/2,(1-H)/2,W,H);
            }
            cursor=0;
            switch(page){
                case Phase.Title:Title();break;
                case Phase.Almanac:CalendarScreen();break;
                case Phase.Choose:Choices();break;
                case Phase.Action:RoomView();break;
                case Phase.Lost:
                case Phase.Pause:
                    RoomView();Rect(0,0,480,270,Tint(Ink,.74f));Thread(240,120,136,Gold);
                    Label(page==Phase.Lost?"별빛이 꺼졌다":"잠시 쉬어 가기",240,54,Gold,.8f);
                    Label(DateStamp+"   /   "+TodayTitle,240,80,Text,.58f);
                    Label(TodayRule,240,99,Teal,.57f);
                    Label(page==Phase.Lost?"ENTER  같은 밤 재도전     R  다른 밤으로":"ESC  계속하기    R  새로운 밤    M  소리",240,147,Text,.62f);
                    Label(page==Phase.Lost?"C  달력     ESC  처음으로":"S + SPACE   발판 아래로     TAB  처음으로",240,172,Sky,.55f);
                    if(Shower)Label(EventLine+"    유성 조각 "+fragments+"개",240,201,Gold,.55f);
                    Label("처치 "+defeated+"     회복 꽃 "+blooms+"     보호막 "+wards,240,225,Teal,.52f);
                    break;
                default:Tale();break;
            }
            for(int i=cursor;i<pool.Count;i++)if(pool[i].enabled)pool[i].enabled=false;
        }
    }
}
