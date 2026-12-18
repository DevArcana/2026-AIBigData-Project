using System.Collections.Generic;
using UnityEngine;

namespace Nightfall
{
    // 별결 16. Hand-drawn pixel strokes on a 16x16 em. No font file or OS rasterizer.
    sealed class StarFont
    {
        readonly Dictionary<char,Sprite> cache=new();
        readonly List<Texture2D> pages=new();
        readonly Color32[] pixels=new Color32[256];
        bool dirty;
        const string Latin="0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        // Seven rows of five bits, two pixels per dot.
        static readonly string[] rows={
            "0E11131519110E","040C040404040E","0E11010204081F","1E01010E01011E","02060A121F0202",
            "1F10101E01011E","0608101E11110E","1F010204080808","0E11110E11110E","0E11110F01020C",
            "0E11111F111111","1E11111E11111E","0F10101010100F","1E11111111111E","1F10101E10101F",
            "1F10101E101010","0F10101711110F","1111111F111111","0E04040404040E","0702020212120C",
            "11121418141211","1010101010101F","111B1515111111","11191915131311","0E11111111110E",
            "1E11111E101010","0E11111115120D","1E11111E141211","0F10100E01011E","1F040404040404",
            "1111111111110E","11111111110A04","1111111515150A","11110A040A1111","11110A04040404","1F01020408101F"
        };
        static readonly int[] endA={-1,0,1,0,2,2,2,3,5,5,5,5,5,5,5,5,6,7,7,9,10,11,12,14,15,16,17,18};
        static readonly int[] endB={-1,-1,-1,9,-1,12,18,-1,-1,0,6,7,9,16,17,18,-1,-1,9,-1,-1,-1,-1,-1,-1,-1,-1,-1};
        void Dot(int x,int y)
        {
            if((uint)x<16&&(uint)y<16)pixels[(15-y)*16+x]=new Color32(255,255,255,255);
        }
        void H(int x,int r,int y,int w=1){for(int i=x;i<=r;i++)for(int j=0;j<w;j++)Dot(i,y+j);}
        void V(int x,int y,int b,int w=1){for(int j=y;j<=b;j++)for(int i=0;i<w;i++)Dot(x+i,j);}
        void Stroke(int x,int y,int r,int b,int w)
        {
            int n=Mathf.Max(1,Mathf.Max(Mathf.Abs(r-x),Mathf.Abs(b-y)));
            for(int i=0;i<=n;i++){
                int v=Mathf.RoundToInt(Mathf.Lerp(x,r,(float)i/n));
                H(v,v+w-1,Mathf.RoundToInt(Mathf.Lerp(y,b,(float)i/n)));
            }
        }
        void Consonant(int id,int l,int t,int r,int b)
        {
            if(id==1||id==4||id==8||id==10||id==13){
                int mid=(l+r)/2;
                Consonant(id-1,l,t,mid-1,b);Consonant(id-1,mid+1,t,r,b);return;
            }
            int x=(l+r)/2,y=(t+b)/2;
            int w=r-l>=5?2:1,h=b-t>=6?2:1;
            void Top()=>H(l,r,t,h);
            void Low()=>H(l,r,b-h+1,h);
            void Left()=>V(l,t,b,w);
            void Right()=>V(r-w+1,t,b,w);
            switch(id){
                case 0:Top();Right();break;
                case 2:Left();Low();break;
                case 3:Left();Top();Low();break;
                case 5:Top();V(r-w+1,t,y,w);H(l,r,y,b-t>=8?2:1);V(l,y,b,w);Low();break;
                case 6:Left();Right();Top();Low();break;
                case 7:Left();Right();H(l,r,y,h);Low();break;
                case 9:case 12:case 14:
                    if(id==14){H(x-1,x+1,t);t+=2;}
                    if(id!=9){H(l,r,t,h);t+=h;}
                    int fork=t+(b-t)/3;
                    V(x,t,fork,w);Stroke(x,fork,l,b,w);Stroke(x,fork,r-w+1,b,w);break;
                case 11:case 18:
                    if(id==18){
                        H(x-1,x+1,t);H(l,r,t+2);t+=3;
                        if(b-t>=4)t++;
                        if(r-l>=6){l++;r--;}
                    }
                    int ch=b-t>=6?2:1;
                    H(l+1,r-1,t,ch);H(l+1,r-1,b-ch+1,ch);
                    V(l,t+1,b-1,w);V(r-w+1,t+1,b-1,w);break;
                case 15:Top();Right();H(l,r,y,h);break;
                case 16:Left();Top();H(l,r,y,h);Low();break;
                case 17:Top();Low();V(l+1,t,b,w);V(r-w,t,b,w);break;
            }
        }
        void VerticalVowel(int v,int l,int r,int b)
        {
            if(v==20){V(r-1,0,b,2);return;}
            bool pair=(v&1)!=0,left=v>=4,two=(v&2)!=0;
            int bar=left?(pair?r-4:r-1):l,w=pair?1:2;
            if(pair)V(r,0,b);
            V(bar,0,b,w);
            int start=left?bar-2:bar,end=left?bar:pair?r-2:r;
            int mid=b/2;
            if(two){H(start,end,mid-2,2);H(start,end,mid+2,2);}
            else H(start,end,mid,2);
        }
        void Syllable(int code)
        {
            int first=code/588,v=code/28%21,last=code%28;
            bool tail=last!=0;
            int bottom=tail?8:14;
            if(v<8||v==20){
                int right=v==20?10:v==5||v==7?6:v>=4?8:(v&1)!=0?7:9;
                Consonant(first,0,1,right,bottom-(tail?0:1));
                VerticalVowel(v,right+2,14,bottom);
            }else{
                bool both=v==9||v==10||v==11||v==14||v==15||v==16||v==19;
                int right=!both?14:v==15?6:v==14||v==10?8:v==9?9:10;
                int cut=tail?5:8;
                Consonant(first,1,0,right-1,first==18?cut:cut-1);
                bool up=v<=12;
                int baseY=up||v>=18?bottom-1:cut+1;
                H(0,right,baseY,!tail||v==18||v==19?2:1);
                if(v<18){
                    int y=up?cut+1:baseY,z=up?baseY:bottom,x=right/2;
                    if(v==12||v==17){V(x-3,y,z,2);V(x+2,y,z,2);}
                    else V(x,y,z,2);
                }
                if(both)VerticalVowel(v==9?0:v==10?1:v==14?4:v==15?5:20,right+2,14,bottom);
            }
            if(tail){
                if(endB[last]>=0){Consonant(endA[last],1,10,6,15);Consonant(endB[last],8,10,13,15);}
                else Consonant(endA[last],2,10,12,15);
            }
        }
        void DrawChar(char c)
        {
            System.Array.Clear(pixels,0,pixels.Length);
            if(c>='가'&&c<='힣'){Syllable(c-'가');return;}
            int id=Latin.IndexOf(c);
            string bits=id>=0?rows[id]:c switch{
                '?'=>"0E110102040004",'!'=>"04040404040004",'.'=>"00000000000004",','=>"00000000000408",
                '/'=>"01010204081010",'+'=>"0004041F040400",'-'=>"0000001F000000",'·'=>"00000004000000",
                '<'=>"01020408040201",'>'=>"10080402040810",'['=>"0E08080808080E",']'=>"0E02020202020E",
                '%'=>"19190204081313",'*'=>"00150E1F0E1500",':'=>"00040000000400",'\''=>"04040000000000",_=>"1F11151115111F"
            };
            for(int j=0;j<7;j++){
                int mask=System.Convert.ToInt32(bits.Substring(j*2,2),16);
                for(int i=0;i<5;i++)if((mask&(16>>i))!=0)H(3+2*i,4+2*i,1+j*2,2);
            }
        }
        public Sprite Glyph(char c)
        {
            if(cache.TryGetValue(c,out var glyph))return glyph;
            int slot=cache.Count%256;
            if(slot==0){
                Flush();
                pages.Add(new Texture2D(256,256,TextureFormat.RGBA32,false){
                    name="Byeolgyeol 16",filterMode=filter,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave});
            }
            DrawChar(c);
            var sheet=pages[pages.Count-1];int x=slot%16*16,y=slot/16*16;
            sheet.SetPixels32(x,y,16,16,pixels);dirty=true;
            glyph=Sprite.Create(sheet,new Rect(x,y,16,16),new Vector2(.5f,.5f),16,0,SpriteMeshType.FullRect);
            glyph.hideFlags=HideFlags.DontSave;cache.Add(c,glyph);return glyph;
        }
        Sprite resultTitle;
        public Sprite ResultTitle()
        {
            if(resultTitle)return resultTitle;
            // 별빛이 잠든 밤 — use one point-filtered mask so adjacent strokes always share a pixel grid.
            string[] rows={
                "#....#....#  #....#...#.  .........#.       ........#..  .#########.       #....#..#..",
                "#....#....#  #....#...#.  .........#.       #######.#..  .#.........       #....#..#..",
                "#....#..###  #....#...#.  ..###....#.       ...#....#..  .#.........       #....#..#..",
                "######....#  ######...#.  .##.##...#.       ..###...###  .#.........       ######..###",
                "#....#..###  #....#...#.  ##...##..#.       .##.##..#..  .#########.       #....#..#..",
                "######....#  ######...#.  #.....#..#.       ##...##.#..  ...........       ######..#..",
                "..........#  .........#.  #.....#..#.       ........#..  ###########       ........#..",
                "...........  ....###....  #.....#..#.       ...........  ...........       ...........",
                ".##########  ...........  ##...##..#.       .########..  .#.........       .########..",
                "..........#  .#########.  .##.##...#.       .#......#..  .#.........       .#......#..",
                ".##########  ....###....  ..###....#.       .#......#..  .#.........       .#......#..",
                ".#.........  ..###.###..  .........#.       .#......#..  .#.........       .#......#..",
                ".##########  .##.....##.  .........#.       .########..  .#########.       .########..",
            };
            int width=rows[0].Length,height=rows.Length;
            var pixels=new Color32[width*height];
            for(int y=0;y<height;y++)
                for(int x=0;x<width;x++)
                    if(rows[y][x]=='#')pixels[(height-1-y)*width+x]=new Color32(255,255,255,255);
            var mask=new Texture2D(width,height,TextureFormat.RGBA32,false){
                name="별빛이 잠든 밤",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
            mask.SetPixels32(pixels);
            mask.Apply(false,true);
            resultTitle=Sprite.Create(mask,new Rect(0,0,width,height),new Vector2(.5f,.5f),16,0,SpriteMeshType.FullRect);
            resultTitle.hideFlags=HideFlags.DontSave;
            return resultTitle;
        }
        FilterMode filter=FilterMode.Point;
        public void Fit(int width)
        {
            var mode=width<1024?FilterMode.Bilinear:FilterMode.Point;
            if(mode==filter)return;
            filter=mode;foreach(var p in pages)p.filterMode=filter;
        }
        public void Flush()
        {
            if(!dirty)return;
            pages[pages.Count-1].Apply(false,false);dirty=false;
        }
        public void Dispose()
        {
            if(resultTitle){
                Object.Destroy(resultTitle.texture);
                Object.Destroy(resultTitle);
                resultTitle=null;
            }
            foreach(var s in cache.Values)Object.Destroy(s);
            foreach(var p in pages)Object.Destroy(p);
            cache.Clear();pages.Clear();dirty=false;
        }
    }
}
