using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

namespace Nightfall
{
    // All gameplay units are native pixels. Ground = 0, up = positive.
    public sealed partial class NightGame : MonoBehaviour
    {
        public Sprite[] world, keeper, glyphs;
        public TextAsset alphabet, calendar;
        public Camera gameCamera;
        public AudioSource music, sfx;
        public AudioClip lullaby, roots, jumpTone, hitTone, dashTone, cutTone, chime;
        public Transform canvasRoot;

        public enum Phase { Title, Almanac, Intro, Choose, Action, Mural, Guardian, Truth, Seed, End, Lost, Pause, Map, Reward, Pack, Lobby, Inherit, Descent, Rest }
        public enum Gift { Orion, Pegasus, Andromeda, Leo, Cygnus, Draco }
        [Serializable] public struct Night { public string date; public float age; }
        public struct Command
        {
            public int move, select, vertical, number, cycleRoute;
            public bool drop, enter, tab, escape, restart, data, jump, held, attack, dash, mute, up, interact, quit, fullscreen;
            public bool map, special, cast, aimHeld, release, keyboardAim, pointerValid;
            public bool book,talk,bag,free,tutorial,growth;
            public Vector2 pointer;
        }
        public readonly List<Night> nights = new List<Night>();
        public Phase page;
        public int stage, day, health, stars, chapter, choice;
        public Gift first, second, candidate, alternate, equipped;
        public bool exitOpen, muted;
        public float played;
        public int wounds;
        float clock, elapsed, freeze;
        Night Current => nights[day];
        static readonly string[] names={"오리온","페가수스","안드로메다","사자","백조","용"};
        static readonly string[] icons={"Orion","Pegasus","Andromeda","Leo","Cygnus","Draco"};
        static readonly string[][] descent={
            new[]{"별지기","바람이 멎었어. 샘 아래 길이 보여.","가장 깊은 뿌리에 별이 하나 남아 있어."}
        };
        static readonly string[][] rest={
            new[]{"숲의 파수병","이 너머에 우리 왕이 잠들어 있다.","그분의 뿔에는 마지막 밤이 걸려 있지."},
            new[]{"별지기","이 빛을 데려가면 숲은 어떻게 될까.","잠깐만 쉬어 가자.   /   생명 회복"}
        };
        static readonly string[] talents={"검격 세 번마다 화살","추가 점프와 대시 한 번 더","대시로 적을 묶는다"};
        static readonly string[] powers={"빛의 화살 5발","상승 기류와 활공","별빛 사슬과 구속"};
        static readonly string[][] intro={
            new[]{"하늘고래","작은 별아, 눈을 떠 보렴.","저 검은 하늘이 한때는 눈부셨단다."},
            new[]{"하늘고래","숲의 사슴이 별을 모두 빼앗아 갔어.","내 마지막 빛으로 너를 만들었단다."},
            new[]{"별지기","조금만 기다려. 내가 별을 찾아올게.","네가 다시 하늘을 헤엄칠 수 있게."}
        };
        static readonly string[][] mural={
            new[]{"별지기","별을 돌려줬는데... 꽃이 시들었어.","이 부러진 검도 내 검과 똑같아."},
            new[]{"회랑의 벽화","사슴은 제 생명으로 별을 빚어 나눴다.","별은 땅에 닿으면 나무가 되었다."},
            new[]{"회랑의 벽화","어둠이 두려운 고래는 별지기들을 보내","사슴의 뿔을 꺾었다. 숲에 가시가 돋았다."},
            new[]{"하늘고래","조금만 더... 내게 별이 필요하단다.","별지기는 떨리는 손으로 다시 검을 쥐었다."}
        };
        static readonly string[][] guardian={
            new[]{"가시관을 쓴 수호자","또 그 아이가 너를 보냈구나.","네가 가져간 별은 이 숲의 숨결이란다."},
            new[]{"별지기","가시가 사슴을 삼키고 있어!","공격 뒤에 풀려나는 별을 이어야 해."}
        };
        static readonly string[][] truth={
            new[]{"하얀 사슴","작은 별아, 참 아름답게 자랐구나.","네 심장은 내가 고래에게 남긴 마지막 별."},
            new[]{"별지기","고래가 깨어났어. 그런데 숲이...","별을 심을 땅까지 죽어 버렸어."},
            new[]{"별지기","처음으로 내 뜻대로 검을 들 거야.","이번에는 내가 씨앗이 될게."}
        };
        static readonly string[][] ending={
            new[]{"하늘고래","나는 다시 혼자가 되는 게 두려웠어.","네가 틔운 이 싹에 내 별을 돌려줄게."},
            new[]{"오랜 시간이 흐른 뒤","별이 열리는 나무 아래 사슴이 잠들고","가지 끝엔 금빛 머리핀이 흔들린다."},
            new[]{"별이 잠든 곳","별은 사라지지 않았다.","다만, 잠들 곳을 찾았을 뿐이다."}
        };
        string[][] Story => page switch{
            Phase.Intro=>intro,Phase.Mural=>mural,Phase.Guardian=>guardian,Phase.Truth=>truth,
            Phase.Rest=>rest,Phase.Descent=>descent,_=>ending
        };
        public static int Band(float age) => age<10?0:age<20?1:2;
        public bool Has(Gift g) => first==g || (stage>=1 && second==g);

        void Awake() { Prepare(); StartMusic(); }
#if UNITY_EDITOR
        // Play-mode script reload drops the readonly sprite/sky caches and combat lists.
        // Awake is not repeated. Rebuild them before Update can render the previous page.
        void OnEnable()
        {
            if(!Application.isPlaying||art.Count>0||!gameCamera)return;
            var priorPage=page;
            int priorDay=day,priorLine=chapter;
            Prepare();
            if(priorPage==Phase.Intro){
                Begin(priorDay);chapter=Mathf.Clamp(priorLine,0,intro.Length-1);
            }
            StartMusic();
        }
#endif
        public void Prepare()
        {
            ReadSheets();
            nights.Clear();
            var rows=calendar.text.Trim().Split('\n');
            for(int i=1;i<rows.Length;i++){
                string[] cols=rows[i].Trim().Split(',');
                if(cols.Length!=2 || !DateTime.TryParseExact(cols[0],"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out DateTime date)
                    || date!=new DateTime(2026,12,i) || !float.TryParse(cols[1],NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out float age)
                    || !(age>=0 && age<30)) throw new FormatException("Invalid KASI calendar row "+i);
                nights.Add(new Night{date=cols[0],age=age});
            }
            if(nights.Count!=31)throw new FormatException("Expected 31 lunar ages");
            ReadStars();PrepareOutlines();
            var today=DateTime.Now;
            day=today.Year==2026&&today.Month==12?today.Day-1:13;
            Set(Phase.Title); RenderFrame();
        }
        void StartMusic()
        {
            if(!Application.isPlaying)return;
            var clip = stage==2 && (page==Phase.Action || page==Phase.Guardian || page==Phase.Pause || page==Phase.Map || page==Phase.Pack)?roots:lullaby;
            if(music.clip!=clip){music.clip=clip;music.loop=true;music.volume=.45f;music.Play();}
        }
        void Sound(AudioClip clip,float pitch=1)
        {
            if(!Application.isPlaying || muted)return;
            sfx.pitch=pitch; sfx.PlayOneShot(clip,.67f);
        }
        void Set(Phase next)
        {
            if(next==Phase.Lobby||next==Phase.Title)training=false;
            if(next==Phase.Lobby)ResetLobby();
            if(next==Phase.Title||next==Phase.Lost)ResetMenu();
            if(next!=Phase.Action)EndFocus();
            page=next;chapter=0;elapsed=0;StartMusic();
        }
        public void Begin(int index)
        {
            ledger=false;fragments=defeated=blooms=wards=0;day=index;stage=0;health=5;stars=0;played=0;wounds=0;freeze=0;
            first=second=equipped=Gift.Orion;
            ResetScore();StartRun();ResetRoom(); Set(Phase.Intro);
        }
        void Offer()
        {
            int a=stage==0?Band(Current.age):((int)first+1)%3;
            candidate=(Gift)a; alternate=(Gift)((a+1)%3);choice=0;
            Set(Phase.Choose);
        }
        void EnterRoom()
        {
            if(stage<2){
                equipped=choice==0?candidate:alternate;
                if(stage==0)first=equipped;else second=equipped;
            }
            if(stage==0)LearnRoute((int)equipped);
            else if(stage==1)FindPattern((int)equipped);
            if(stage==0&&firstFlight){StartFlight();return;}
            ResetRoom(); Set(Phase.Action);
            if(stage==1&&HasPattern((int)equipped))Notice(names[(int)equipped]+" 도안   /   증표 4개로 자동 해금",2);
        }
        void StoryNext(bool skip)
        {
            if(!skip && ++chapter<Story.Length){elapsed=0;return;}
            switch(page){
                case Phase.Intro: Offer();break;
                case Phase.Descent: stage=1;Offer();break;
                case Phase.Rest:case Phase.Mural: Set(Phase.Action);break;
                case Phase.Guardian: stage=2; EnterRoom();break;
                case Phase.Truth: Set(Phase.Seed);break;
                case Phase.End: stage=0; Set(Phase.Lobby);break;
            }
        }
        void Retry(){Begin((day+Random.Range(1,nights.Count))%nights.Count);}
        internal static Command ReadCommand(Keyboard k, Mouse mouse, Phase page)
        {
            Command c=default;
            if(mouse!=null){
                c.attack=mouse.leftButton.wasPressedThisFrame;
                c.cast=mouse.rightButton.wasPressedThisFrame;
                c.aimHeld=mouse.rightButton.isPressed;
                c.release=mouse.rightButton.wasReleasedThisFrame;
                if(page==Phase.Action||page==Phase.Pack){
                    float wheel=mouse.scroll.ReadValue().y;
                    if(wheel!=0)c.cycleRoute=wheel>0?-1:1;
                }
                c.pointer=mouse.position.ReadValue();
                c.pointerValid=true;
            }
            if(k!=null){
                c.move=(k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0);
                c.select=(k.dKey.wasPressedThisFrame||k.rightArrowKey.wasPressedThisFrame?1:0)-(k.aKey.wasPressedThisFrame||k.leftArrowKey.wasPressedThisFrame?1:0);
                c.vertical=(k.downArrowKey.wasPressedThisFrame||k.sKey.wasPressedThisFrame?1:0)-(k.upArrowKey.wasPressedThisFrame||k.wKey.wasPressedThisFrame?1:0);
                c.up=k.wKey.isPressed||k.upArrowKey.isPressed;
                c.drop=k.sKey.isPressed||k.downArrowKey.isPressed;
                c.jump=k.spaceKey.wasPressedThisFrame;c.held=k.spaceKey.isPressed;
                c.attack|=k.jKey.wasPressedThisFrame;
                c.dash=k.leftShiftKey.wasPressedThisFrame||k.rightShiftKey.wasPressedThisFrame||k.kKey.wasPressedThisFrame;
                c.enter=k.enterKey.wasPressedThisFrame||k.numpadEnterKey.wasPressedThisFrame;
                // J can confirm menus, but a sword strike must never activate a door.
                c.interact=k.eKey.wasPressedThisFrame||c.enter;
                if(page!=Phase.Action && page!=Phase.Seed)c.enter|=k.jKey.wasPressedThisFrame;
                if(k.digit1Key.wasPressedThisFrame||k.numpad1Key.wasPressedThisFrame)c.number=1;
                else if(k.digit2Key.wasPressedThisFrame||k.numpad2Key.wasPressedThisFrame)c.number=2;
                else if(k.digit3Key.wasPressedThisFrame||k.numpad3Key.wasPressedThisFrame)c.number=3;
                c.bag=k.iKey.wasPressedThisFrame;
                c.free=k.leftCtrlKey.isPressed||k.rightCtrlKey.isPressed;
                c.escape=k.escapeKey.wasPressedThisFrame;c.restart=k.rKey.wasPressedThisFrame;
                c.book=k.bKey.wasPressedThisFrame;c.talk=k.hKey.wasPressedThisFrame;
                c.data=k.cKey.wasPressedThisFrame;c.tab=k.tabKey.wasPressedThisFrame;c.mute=k.vKey.wasPressedThisFrame;
                c.tutorial=k.tKey.wasPressedThisFrame;c.growth=k.gKey.wasPressedThisFrame;
                c.map=k.mKey.wasPressedThisFrame;c.special=k.fKey.wasPressedThisFrame;
                c.keyboardAim=k.lKey.isPressed||k.lKey.wasReleasedThisFrame||k.lKey.wasPressedThisFrame;
                if(c.keyboardAim){
                    c.cast=k.lKey.wasPressedThisFrame;c.aimHeld=k.lKey.isPressed;c.release=k.lKey.wasReleasedThisFrame;
                }
                if(k.qKey.wasPressedThisFrame){
                    if(page==Phase.Action)c.cycleRoute=1;
                    else if(page==Phase.Pause)c.quit=true;
                }
                c.fullscreen=k.f11Key.wasPressedThisFrame;
            }
            return c;
        }
        internal void ProjectPointer(ref Command c)
        {
            if(c.pointerValid && (page==Phase.Action||page==Phase.Title||page==Phase.Lobby||page==Phase.Reward||page==Phase.Inherit||page==Phase.Lost||page==Phase.Pack)){
                var view=gameCamera.pixelRect;
                c.pointerValid=view.Contains(c.pointer);
                if(c.pointerValid){
                    Vector2 uv=UnityEngine.Rect.PointToNormalized(view,c.pointer);
                    var native=V(480*uv.x,270*(1-uv.y));
                    c.pointer=page==Phase.Action?WorldPointer(native):page==Phase.Lobby?native/LobbyScale:native;
                }
            }
        }
        void Update()
        {
            var c=ReadCommand(Keyboard.current,Mouse.current,page);
            if(c.fullscreen)Screen.fullScreen=!Screen.fullScreen;
            ProjectPointer(ref c);
            Tick(Mathf.Min(Time.unscaledDeltaTime,.05f),c);RenderFrame();
        }
        public void Tick(float dt,Command c)
        {
            clock+=dt;elapsed+=dt;
            if(training&&c.tutorial){EndFlight();return;}
            if(training&&page==Phase.Action&&lesson==9){
                if(c.enter||c.tab||c.jump||c.attack||c.interact)EndFlight();
                return;
            }
            if(page==Phase.Lobby&&panel==Panel.Home&&c.tutorial){firstFlight=true;Begin(day);Offer();return;}
            if(c.mute){muted=!muted;music.mute=muted;sfx.mute=muted;}
            // Keep Tab's existing story skip and observatory book navigation.
            if(c.tab&&(page==Phase.Title||page==Phase.Lost||page==Phase.Choose||page==Phase.Reward))c.enter=true;
            if(page==Phase.Title||page==Phase.Lost){MenuInput(c);return;}
            if(page==Phase.Lobby){
                if(c.tab&&((panel==Panel.Home&&Nearby()!=Target.None)||panel==Panel.Camp||panel==Panel.Whale)){
                    c.interact=true;c.tab=false;
                }
                if(c.jump&&panel!=Panel.Home)c.enter=true;
                LobbyTick(dt,c);return;
            }
            // Consume Space once in the current context. An interactable takes priority over a jump.
            if(c.jump && page!=Phase.Map){
                if(page!=Phase.Action)c.enter=true;
                else if(!c.drop && CanInteract){c.interact=true;c.jump=false;}
            }
            int direction=c.vertical!=0?c.vertical:c.select;
            if(page!=Phase.Action && page!=Phase.Seed && (c.enter||page==Phase.Choose&&c.number!=0))Sound(chime);
            else if(page==Phase.Almanac && c.select!=0 || page==Phase.Choose && direction!=0)Sound(chime,.8f);
            switch(page){
                case Phase.Almanac:
                    CalendarInput(c);
                    break;
                case Phase.Choose:
                    if(c.number==1||c.number==2){choice=c.number-1;EnterRoom();break;}
                    if(direction!=0)choice=1-choice;
                    if(c.enter)EnterRoom();break;
                case Phase.Reward:
                    if(c.bag)OpenPack();else RewardInput(c);
                    break;
                case Phase.Inherit:
                    if(c.bag)OpenPack();else InheritInput(dt,c);
                    break;
                case Phase.Pack:PackInput(c);break;
                case Phase.Action:
                    StepUnlockHud(dt);
                    if(c.bag||c.tab&&!CanInteract){OpenPack();break;}
                    if(c.tab)c.interact=true;
                    if(c.map||c.escape){
                        CancelPendingInputs();
                        if(c.map)OpenMap();else Set(Phase.Pause);
                        break;
                    }
                    Simulate(dt,c);break;
                case Phase.Map:
                    MapInput(dt,c);break;
                case Phase.Pause:
                    if(c.bag){OpenPack();break;}
                    if(c.map){OpenMap();break;}
                    if(c.escape||c.tab||c.enter)Set(Phase.Action);
                    else if(c.quit){stage=0;Set(Phase.Title);}
                    break;
                case Phase.Seed:
                    if(c.attack||c.jump||c.tab){Sound(chime,1.5f);Set(Phase.End);}
                    break;
                default:
                    if(c.restart&&page==Phase.End)Retry();
                    else if(c.escape||c.tab)StoryNext(true);
                    else if(c.enter)StoryNext(false);
                    break;
            }
        }
    }
}
