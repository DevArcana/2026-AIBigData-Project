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

        public enum Phase { Title, Almanac, Intro, Choose, Action, Mural, Guardian, Truth, Seed, End, Lost, Pause }
        public enum Gift { Orion, Pegasus, Andromeda }
        [Serializable] public struct Night { public string date; public float age; }
        public struct Command
        {
            public int move, select, vertical;
            public bool drop, enter, skip, escape, restart, data, jump, held, attack, dash, mute, swing, up;
        }
        public readonly List<Night> nights = new List<Night>();
        public Phase page;
        public int stage, day, health, stars, chapter, choice;
        public Gift first, second, candidate, alternate, equipped;
        public bool exitOpen, muted;
        public float played;
        public int wounds;
        float clock, elapsed, freeze;
        bool secondLayout;
        int menu;
        Night Current => nights[day];
        static readonly string[] names={"오리온","페가수스","안드로메다"};
        static readonly string[] icons={"Orion","Pegasus","Andromeda"};
        static readonly string[] zones={"별 없는 숲","무너진 회랑","수호자의 제단"};
        static readonly string[] talents={"검격 세 번마다 화살","추가 점프와 대시 한 번 더","대시로 적을 묶는다"};
        static readonly string[] powers={"추적 화살 세 발","기류와 짧은 활공","사슬로 2초간 구속"};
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
        string[][] Story => page==Phase.Intro?intro:page==Phase.Mural?mural:page==Phase.Guardian?guardian:page==Phase.Truth?truth:ending;
        public static int Band(float age) => age<10?0:age<20?1:2;
        public bool Has(Gift g) => first==g || (stage>=1 && second==g);

        void Awake() { Prepare(); StartMusic(); }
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
            ReadStars();
            var today=DateTime.Now;
            day=today.Year==2026&&today.Month==12?today.Day-1:13;
            Set(Phase.Title); RenderFrame();
        }
        void StartMusic()
        {
            if(!Application.isPlaying)return;
            var clip = stage==2 && (page==Phase.Action || page==Phase.Guardian || page==Phase.Pause)?roots:lullaby;
            if(music.clip!=clip){music.clip=clip;music.loop=true;music.volume=.45f;music.Play();}
        }
        void Sound(AudioClip clip,float pitch=1)
        {
            if(!Application.isPlaying || muted)return;
            sfx.pitch=pitch; sfx.PlayOneShot(clip,.67f);
        }
        void Set(Phase next){page=next;if(next==Phase.Title)menu=0;chapter=0;elapsed=0;StartMusic();}
        public void Begin(int index)
        {
            ledger=false;fragments=defeated=blooms=wards=0;day=index;stage=0;health=5;stars=0;played=0;wounds=0;freeze=0;
            secondLayout=day%2==0;
            first=second=equipped=Gift.Orion;
            ResetRoom(); Set(Phase.Intro);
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
            ResetRoom(); Set(Phase.Action);
        }
        void StoryNext(bool skip)
        {
            if(!skip && ++chapter<Story.Length){elapsed=0;return;}
            switch(page){
                case Phase.Intro: Offer();break;
                case Phase.Mural: stage=1;Offer();break;
                case Phase.Guardian: stage=2; EnterRoom();break;
                case Phase.Truth: Set(Phase.Seed);break;
                case Phase.End: stage=0; Set(Phase.Title);break;
            }
        }
        void Retry(){Begin((day+Random.Range(1,nights.Count))%nights.Count);}
        void Update()
        {
            var k=Keyboard.current;
            Command c=default;
            if(k!=null){
                c.move=(k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0);
                c.select=(k.dKey.wasPressedThisFrame||k.rightArrowKey.wasPressedThisFrame?1:0)-(k.aKey.wasPressedThisFrame||k.leftArrowKey.wasPressedThisFrame?1:0);
                c.vertical=(k.downArrowKey.wasPressedThisFrame||k.sKey.wasPressedThisFrame?1:0)-(k.upArrowKey.wasPressedThisFrame||k.wKey.wasPressedThisFrame?1:0);
                c.up=k.wKey.isPressed||k.upArrowKey.isPressed;
                c.drop=k.sKey.isPressed||k.downArrowKey.isPressed;
                c.jump=k.spaceKey.wasPressedThisFrame;c.held=k.spaceKey.isPressed;
                c.attack=k.jKey.wasPressedThisFrame;c.swing=k.jKey.isPressed;c.dash=k.kKey.wasPressedThisFrame;
                c.enter=k.enterKey.wasPressedThisFrame||k.numpadEnterKey.wasPressedThisFrame;
                c.escape=k.escapeKey.wasPressedThisFrame;c.restart=k.rKey.wasPressedThisFrame;
                c.data=k.cKey.wasPressedThisFrame;c.skip=k.tabKey.wasPressedThisFrame;c.mute=k.mKey.wasPressedThisFrame;
            }
            Tick(Mathf.Min(Time.unscaledDeltaTime,.05f),c);RenderFrame();
        }
        public void Tick(float dt,Command c)
        {
            clock+=dt;elapsed+=dt;
            if(c.mute){muted=!muted;music.mute=muted;sfx.mute=muted;}
            if(c.enter||c.select!=0 && page!=Phase.Action)Sound(chime,c.select==0?1:.8f);
            switch(page){
                case Phase.Title:
                    if(c.vertical!=0){menu=(menu+c.vertical+4)%4;Sound(chime,.82f);}
                    if(c.data || c.enter&&menu==1){ledger=false;column=0;Set(Phase.Almanac);}
                    else if(c.escape || c.enter&&menu==3)Application.Quit();
                    else if(c.enter && menu==2){muted=!muted;music.mute=muted;sfx.mute=muted;}
                    else if(c.enter)Begin(day);
                    break;
                case Phase.Almanac:
                    CalendarInput(c);
                    break;
                case Phase.Choose:
                    if(c.select!=0)choice=1-choice;
                    if(c.enter)EnterRoom();break;
                case Phase.Action:
                    if(c.escape){Set(Phase.Pause);break;}
                    Simulate(dt,c);break;
                case Phase.Pause:
                    if(c.escape||c.enter)Set(Phase.Action);
                    else if(c.restart)Retry();else if(c.skip){stage=0;Set(Phase.Title);}
                    break;
                case Phase.Seed:
                    if(c.attack){Sound(chime,1.5f);Set(Phase.End);}
                    break;
                case Phase.Lost:
                    if(c.enter)Begin(day);else if(c.restart)Retry();else if(c.data){ledger=false;Set(Phase.Almanac);}else if(c.escape){stage=0;Set(Phase.Title);}
                    break;
                default:
                    if(c.restart&&page==Phase.End)Retry();
                    else if(c.enter||c.skip)StoryNext(c.skip);
                    break;
            }
        }
    }
}