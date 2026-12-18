using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nightfall
{
    public sealed partial class NightGame
    {
        enum Panel { Home, Scope, Book, Coordinates, Camp, Whale, Quit }
        enum Target { None, Scope, Fire, Gate, Whale, Book, Sound, Screen, Close,
                      Earlier, Later, Date, Accept, Coordinates, Cycle, Rest, Quit }
        struct Hotspot
        {
            public UnityEngine.Rect bounds;
            public Target target;
            public int date;
        }

        // All lobby art and hit areas share the web prototype's 640 x 360 coordinates.
        const float LobbyScale=.75f, GroundY=278;
        readonly List<Hotspot> hotspots=new List<Hotspot>(44);
        readonly int[] forecast=new int[3];
        SkyRule ordinaryRule;
        readonly HashSet<int> finishedNights=new HashSet<int>();
        static readonly int[] stops={128,349,547};
        static readonly string[] weekdays={"일","월","화","수","목","금","토"};
        Panel panel;
        Target destination;
        Vector2 pointer;
        float lobbyX,lobbyHeight,walkSpeed,jumpSpeed,walkFrame,dashLeft,dashWait,walkTo;
        int facingLobby,savedNight;
        bool autoWalk,dashedInAir;
        string toast;
        float toastLeft;

        void ReadLobbySheets()
        {
            // Keep lobby assets outside the serialized combat arrays, even for an already open scene.
            foreach(var sprite in Resources.LoadAll<Sprite>("Nightfall/Watchtower"))art.Add(sprite.name,sprite);
            foreach(var sprite in Resources.LoadAll<Sprite>("Nightfall/LobbyUI")){
                if(sprite.name.StartsWith("Glyph_"))
                    type[(char)System.Convert.ToInt32(sprite.name.Substring(6),16)]=sprite;
                else art.Add(sprite.name,sprite);
            }
        }

        void ResetLobby()
        {
            if(page==Phase.End)finishedNights.Add(day);
            panel=Panel.Home;savedNight=day;hotspots.Clear();
            column=0;ledger=false;
            lobbyX=277;facingLobby=1;autoWalk=dashedInAir=false;
            lobbyHeight=walkSpeed=jumpSpeed=walkFrame=dashLeft=dashWait=toastLeft=0;
            pointer=V(-1,-1);
        }

        void ToggleSound()
        {
            muted=!muted;
            music.mute=muted;sfx.mute=muted;
        }

        void ReadLobbyInput(Keyboard k,ref Command input)
        {
            if(k!=null){
                input.interact=k.eKey.wasPressedThisFrame;
                input.book=k.bKey.wasPressedThisFrame;
                input.talk=k.hKey.wasPressedThisFrame;
                input.fullscreen=k.fKey.wasPressedThisFrame;
            }

            var device=Pointer.current;
            if(device==null)return;
            Vector2 pos=device.position.ReadValue();
            var area=gameCamera.pixelRect;
            if(!area.Contains(pos))return;
            input.pointer=true;
            input.pointerPosition=V(640*(pos.x-area.x)/area.width,360*(area.yMax-pos.y)/area.height);
            input.click=device.press.wasPressedThisFrame;
        }

        void Notice(string text)
        {
            toast=text;toastLeft=2.1f;
        }
        int WrapNight(int index)=>(index+nights.Count)%nights.Count;
        int NextEvent(int start,int direction)
        {
            int d=start;
            do{ d=WrapNight(d+direction); }while(d!=start && eventsByDay[d].name==null);
            return d;
        }
        void OpenScope()
        {
            panel=Panel.Scope;
            // Only the opening date can be a non-event. Scrolling adds named events only.
            ordinaryRule=Rule;
            if(day==13||day==16||day==23){
                // Three contrasting nights for the first comparison.
                forecast[0]=13;forecast[1]=16;forecast[2]=23;
            }else{
                forecast[0]=NextEvent(day,-1);forecast[1]=day;forecast[2]=NextEvent(day,1);
            }
        }
        void ScrollNights(int dir)
        {
            int i=System.Array.IndexOf(forecast,day)+dir;
            if(i<0){
                forecast[2]=forecast[1];forecast[1]=forecast[0];
                forecast[0]=NextEvent(day,-1);i=0;
            }else if(i>2){
                forecast[0]=forecast[1];forecast[1]=forecast[2];
                forecast[2]=NextEvent(day,1);i=2;
            }
            day=forecast[i];
        }
        void ReturnToLobby(bool accept)
        {
            if(accept){
                savedNight=day;Notice(NightDate(day)+"   ·   "+NightName(day));
            }else day=savedNight;
            panel=Panel.Home;column=0;
        }
        void WalkTowards(float x,Target to)
        {
            walkTo=Mathf.Clamp(x,46,608);
            destination=to;autoWalk=true;
        }
        Target Nearby()
        {
            if(Mathf.Abs(lobbyX-stops[0])<57)return Target.Scope;
            if(Mathf.Abs(lobbyX-stops[1])<57)return Target.Fire;
            if(Mathf.Abs(lobbyX-stops[2])<57)return Target.Gate;
            return Target.None;
        }
        void Activate(Target action,int date=-1)
        {
            if(action==Target.None)return;
            if(panel==Panel.Home){
                savedNight=day;autoWalk=false;toastLeft=0;
            }
            switch(action){
                case Target.Scope:OpenScope();break;
                case Target.Fire:panel=Panel.Camp;break;
                case Target.Gate:Begin(day);return;
                case Target.Whale:panel=Panel.Whale;break;
                case Target.Book:panel=Panel.Book;column=0;break;
                case Target.Coordinates:panel=Panel.Coordinates;column=0;break;
                case Target.Cycle:column=1-column;break;
                case Target.Sound:ToggleSound();return;
                case Target.Screen:
                    if(Application.isEditor)Notice("전체 화면은 게임 실행 파일에서 사용할 수 있어요");
                    else Screen.fullScreen=!Screen.fullScreen;
                    return;
                case Target.Close:ReturnToLobby(false);break;
                case Target.Accept:ReturnToLobby(true);break;
                case Target.Rest:day=WrapNight(day+1);ReturnToLobby(true);break;
                case Target.Date:day=date;break;
                case Target.Earlier:ScrollNights(-1);break;
                case Target.Later:ScrollNights(1);break;
                case Target.Quit:Application.Quit();return;
            }
            Sound(chime,1.08f);
        }

        void LobbyClick()
        {
            for(int i=hotspots.Count-1;i>=0;i--){
                var hit=hotspots[i];
                if(!hit.bounds.Contains(pointer))continue;
                if(hit.target==Target.Fire||hit.target==Target.Gate){
                    float x=hit.target==Target.Fire?stops[1]:stops[2];
                    if(Mathf.Abs(x-lobbyX)>57){
                        WalkTowards(x+Mathf.Sign(lobbyX-x)*24,hit.target);
                        return;
                    }
                }
                Activate(hit.target,hit.date);return;
            }
            if(panel==Panel.Home && pointer.y>175 && pointer.y<309)WalkTowards(pointer.x,Target.None);
        }
        void PanelKeys(Command c)
        {
            bool accept=c.enter||c.interact;
            if(c.escape){
                if(panel==Panel.Coordinates)Activate(Target.Book);
                else ReturnToLobby(false);
                return;
            }
            switch(panel){
                case Panel.Scope:
                    if(c.select!=0)ScrollNights(c.select);
                    if(c.book||c.skip)Activate(Target.Book);
                    else if(accept)Activate(Target.Accept);
                    else if(c.data)ReturnToLobby(false);
                    break;
                case Panel.Book:
                    day=WrapNight(day+c.select+7*c.vertical);
                    if(c.skip)Activate(Target.Coordinates);
                    else if(c.book)ReturnToLobby(false);
                    else if(accept)Activate(Target.Accept);
                    break;
                case Panel.Coordinates:
                    if(c.select!=0)column=1-column;
                    if(c.skip||c.book)Activate(Target.Book);
                    else if(accept)Activate(Target.Accept);
                    break;
                case Panel.Camp:if(accept)Activate(Target.Rest);break;
                case Panel.Whale:if(accept)Activate(Target.Scope);break;
                case Panel.Quit:if(accept)Activate(Target.Quit);break;
            }
        }

        void LobbyTick(float dt,Command c)
        {
            pointer=c.pointer?c.pointerPosition:V(-1,-1);
            toastLeft-=dt;
            if(c.fullscreen){Activate(Target.Screen);return;}
            if(c.click&&c.pointer){LobbyClick();return;}
            if(panel!=Panel.Home){PanelKeys(c);return;}
            if(c.escape){
                if(autoWalk){autoWalk=false;return;}
                savedNight=day;panel=Panel.Quit;return;
            }
            if(c.data){Activate(Target.Scope);return;}
            if(c.book||c.skip){Activate(Target.Book);return;}
            if(c.talk){Activate(Target.Whale);return;}
            if(c.enter){Begin(day);return;}
            if(c.interact){
                var target=Nearby();
                if(target==Target.None)Notice("망원경이나 모닥불, 숲의 문에 다가가세요");
                else Activate(target);
                return;
            }

            int dir=c.move;
            if(dir!=0||c.jump||c.dash)autoWalk=false;
            if(autoWalk){
                float diff=walkTo-lobbyX;
                if(Mathf.Abs(diff)<5){
                    walkSpeed=0;autoWalk=false;Activate(destination);return;
                }
                dir=diff>0?1:-1;
            }
            dashWait-=dt;
            if(dashLeft<=0){
                if(dir!=0)facingLobby=dir;
                if(c.jump&&lobbyHeight==0){
                    jumpSpeed=351;Sound(jumpTone);
                }
                if(c.dash&&dashWait<=0&&!dashedInAir){
                    dashLeft=.175f;dashWait=.59f;
                    dashedInAir=lobbyHeight>0;jumpSpeed=0;Sound(dashTone);
                }
            }
            if(dashLeft>0){
                walkSpeed=facingLobby*520;dashLeft-=dt;
            }else{
                walkSpeed=Mathf.MoveTowards(walkSpeed,dir*153,2350*dt);
                jumpSpeed-=dt*890;
                if(!c.held&&jumpSpeed>193)jumpSpeed=Mathf.MoveTowards(jumpSpeed,193,1650*dt);
                lobbyHeight=Mathf.Max(0,lobbyHeight+jumpSpeed*dt);
                if(lobbyHeight==0){jumpSpeed=0;dashedInAir=false;}
            }
            lobbyX=Mathf.Clamp(lobbyX+walkSpeed*dt,46,608);
            walkFrame+=Mathf.Abs(walkSpeed)*dt/13;
        }
    }
}
