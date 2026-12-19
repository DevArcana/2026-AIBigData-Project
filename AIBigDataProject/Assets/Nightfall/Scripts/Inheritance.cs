using UnityEngine;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        readonly int[] succession=new int[3];
        int heir,linked,legacyPick,legacyRelic;
        bool repeatLegacy,duplicatePattern;
        float legacyWait;
        void BeginInheritance(int id)
        {
            Gather(0,true);
            CancelPendingInputs();
            heir=id;linked=legacyPick=0;legacyWait=0;
            legacyRelic=2*id+1;
            repeatLegacy=!Boss&&RouteAvailable((Gift)id);
            duplicatePattern=!Boss&&HasPattern(id);
            // Use the same order as normal restoration, retaining the catalogue's sky positions.
            int used=0;
            for(int j=0;j<3;j++){
                int selected=BrightestOutside(id,used);
                succession[j]=selected;
                used|=1<<selected;
            }
            Set(Phase.Inherit);
        }
        Vector2 InheritPoint(int n)=>MapPoint(heir,succession[n],240,126,1.44f);
        void InheritInput(float dt,Command c)
        {
            if(linked<3){
                bool click=(c.attack||c.cast)&&c.pointerValid&&(c.pointer-InheritPoint(linked)).sqrMagnitude<=19*19;
                if(!click&&!c.enter&&!c.tab&&c.number!=linked+1)return;
                linked++;Sound(chime,.96f+.22f*linked);
                if(linked<3)return;
                legacyWait=1.8f;
                if(Boss){
                    restored[heir]=7;
                    packTab=2;packIndex=heir;
                }else if(!repeatLegacy){
                    if(duplicatePattern)GainProofs(1,"중복 도안");
                    else FindPattern(heir);
                    ForgetTrail();
                }
                return;
            }
            if(repeatLegacy){
                if(c.select!=0||c.vertical!=0)legacyPick=1-legacyPick;
                int pick=c.enter||c.tab?legacyPick:c.number-1;
                if(c.attack&&c.pointerValid&&new Rect(54,117,372,68).Contains(c.pointer))
                    pick=c.pointer.x<240?0:1;
                if(pick<0||pick>1)return;
                if(pick==0){
                    restored[heir]=7;ascended|=1<<heir;
                    packTab=2;packIndex=heir;
                    Notice(names[heir]+" 각성   /   전투 중 별길 완성 시 화살 +1",2.5f);
                }else if(GrantGear(legacyRelic)){
                    Notice(loot[legacyRelic].name+"   획득",2);
                }else{
                    wards=Mathf.Min(3,wards+1);stardust+=RedrawCost;
                    Notice("보호막 +1   /   별가루 +"+RedrawCost,2);
                }
                Sound(chime,1.63f);
            }else if(!c.enter&&!c.tab&&!c.attack&&!c.cast&&(Boss||(legacyWait-=dt)>0))return;
            Set(Boss?Phase.Truth:Phase.Action);
        }
        void InheritView()
        {
            Icon("Fjord",240,135);
            Rect(0,0,480,270,Tint(Ink,.78f));
            Color hue=RouteColor((Gift)heir);
            for(int i=0;i<52;i++){
                float x=(i*167+37)%480,y=(i*41+clock*(2+i%4))%270;
                Spark(x,y,.19f+.18f*Mathf.Sin(i+clock*2),Tint(hue,.68f));
            }
            Shine(240,130,4.5f,Tint(hue,.16f));
            Thread(240,61,367,hue);
            Label(Boss?"왕사슴이 남긴 마지막 빛":AreaTitle(Here)+"   /   정화",240,18,hue,.59f);
            Label(names[heir]+"자리   "+(Boss?"귀환":repeatLegacy?"공명":"계승"),240,41,Text,.98f);
            if(linked==3&&repeatLegacy){LegacyChoices(hue);return;}
            for(int i=1;i<3;i++){
                Vector2 a=InheritPoint(i-1),b=InheritPoint(i);
                bool done=i<linked;
                LinkLine(a.x,a.y,b.x,b.y,done?Gold:Tint(hue,.34f),done?1.55f:.83f);
                if(linked==i){
                    var p=Vector2.Lerp(a,b,(clock*1.55f)%1);
                    Spark(p.x,p.y,.66f,hue);
                }
            }
            for(int i=0;i<3;i++){
                var p=InheritPoint(i);
                bool lit=i<linked,now=i==linked;
                var color=lit?Gold:now?Text:Sky;
                if(lit||now)Shine(p.x,p.y,now?1.05f+Beat*.34f:.91f,Tint(now?hue:Gold,.69f));
                if(now)Icon("Mark",p.x,p.y-16-Beat*3,.72f,Gold);
                Icon(lit||now?"07_Star":"Diamond",p.x,p.y,lit?.83f:now?.93f:.78f,color);
                LitLabel((i+1).ToString(),p.x+14,p.y,color,.58f);
            }
            Thread(240,195,367,hue);
            if(linked<3){
                var s=chart[heir,succession[linked]];
                Label((linked+1)+" / 3     "+s.name+"     "+s.magnitude.ToString("0.00",Inv)+"등",240,211,Gold,.65f);
                Label(Boss?"밝은 별부터 이어 주세요":repeatLegacy?"세 별을 이으면 각성 또는 유물을 선택할 수 있어요":"밝은 별 3개를 이어 도안을 계승하세요",240,230,Text,.58f);
                Label("빛나는 별 클릭    /    SPACE · TAB    /    숫자 1 2 3",240,252,Sky,.56f);
            }else{
                bool learned=RouteAvailable((Gift)heir);
                string outcome=learned?"   자동 해금":duplicatePattern?"   중복 도안   증표 +1":"   도안 계승";
                Label(Boss?"별빛을 숲으로 돌려보냈다":names[heir]+outcome+"    /    "+(learned?"증표 4개 사용":ProofCount),240,215,Gold,.64f);
                Label(Boss?"I  가방     SPACE / TAB  이야기 계속":learned?ActivationText(heir):
                    NextPattern==heir?"증표 "+ProofsLeft+"개 더 모으면 자동 해금":"다음 해금   "+names[NextPattern]+"    /    I  3  순서 변경",240,242,Teal,.58f);
            }
        }
        void LegacyChoices(Color hue)
        {
            Label("이미 품은 별입니다. 빛을 어디에 담을까요?",240,85,Text,.65f);
            bool owned=Own((Loot)legacyRelic);
            for(int i=0;i<2;i++){
                int x=148+184*i;
                Box(x-88,117,176,68,i==legacyPick?Gold:PackEdge);
                if(i==legacyPick)Icon("Mark",x,110,.62f,Gold);
                Label(i==0?"1   별자리 각성":owned?"2   별가루와 보호막":"2   "+loot[legacyRelic].name,x,137,i==0?hue:Gold,.67f);
                Label(i==0?"완전 복원과 추가 화살":owned?"별가루 +5   보호막 +1":loot[legacyRelic].tip,x,162,Text,.52f);
            }
            Label("각성한 별길을 전투 중 완성하면 화살 한 발 추가",240,209,hue,.56f);
            Label("A D  이동     SPACE / TAB  선택     I  가방",240,244,Text,.6f);
        }
    }
}
