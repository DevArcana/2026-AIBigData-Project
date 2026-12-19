using UnityEngine;
namespace Nightfall
{
    public sealed partial class NightGame
    {
        // Guided practice uses the live controller, reward picker and inventory. Nothing carries over.
        bool training,firstFlight=true,showGrowth;
        bool PracticeDuel=>training&&lesson==7;
        int lesson;
        float practiceChest;
        bool AtTrainingChest=>lesson==6&&Mathf.Abs(hero.x-practiceChest)<44&&hero.y<36;
        void StartFlight()
        {
            training=true;firstFlight=false;lesson=0;
            health=5;ResetRoom();Set(Phase.Action);
        }
        void EndFlight()
        {
            training=false;
            wards=fragments=defeated=blooms=wounds=0;health=5;played=freeze=0;
            ResetScore();StartRun();LearnRoute((int)first);
            ResetRoom();Set(Phase.Action);Notice("첫 원정    /    오른쪽 숲으로",1.8f);
        }
        void NextLesson()
        {
            lesson++;Sound(chime,1.06f+lesson*.055f);
            Flash(hero+V(0,18),Teal,.8f);
        }
        void FlightTick(float dt)
        {
            switch(lesson){
                case 0:if(hero.x>=87)NextLesson();break;
                case 1:if(!grounded&&vy>0&&hero.y>=10)NextLesson();break;
                case 2:if(rush>0)NextLesson();break;
                case 3:if(slash>0&&applied){NextLesson();ForgetTrail();paths=0;chartWait=freeWait=0;}break;
                case 4:if(paths>0){
                    energy=3;NextLesson();noticeTime=0;
                }break;
                case 5:if(finisherTime>0&&energy==0){
                    practiceChest=BoundX(hero.x+(hero.x<Width-112?75:-75),15);
                    NextLesson();noticeTime=0;
                }break;
                case 8:if(RouteAvailable(Gift.Cygnus)){NextLesson();CancelPendingInputs();}break;
            }
        }
        void OpenTrainingChest()
        {
            OpenReward(5);
            lesson=7;proofs=PatternCost;
            ForgetTrail();chartWait=freeWait=0;
            arenaX=Mathf.Clamp(scroll+240,240,Width-240);
            hero.x=BoundX(hero.x);
            SpawnGuardian(arenaX+(hero.x>arenaX?-128:128),(int)Gift.Cygnus);
            keeperHost.hp=keeperHost.max=6;keeperHost.noDrops=true;
        }
        void TrainingGround()
        {
            if(lesson==6){
                Shine(practiceChest,210,1.45f,Tint(Gold,.52f));
                ChestIcon(practiceChest,211,Gold,1);
                Icon("Mark",practiceChest,182-Beat*4,.82f,Gold);
            }else if(lesson==4&&!Riding&&!HasPair){
                float dx=hero.x<scroll+283?1:-1;
                for(int j=HasTrail?1:0;j<=1;j++){
                    float x=HasTrail?points[0].x+dx*92:hero.x+dx*(79+j*92),y=151-j*40;
                    if(x<scroll+10||x>scroll+470)continue;
                    Shine(x,y,.72f,Tint(Gold,.41f));
                    Icon("Diamond",x,y,1.18f,Tint(Gold,.79f+Beat*.21f));
                    LitLabel((j+1).ToString(),x,y-15,Gold,.5f);
                }
            }
        }
        static readonly string[] lessonLabels={"이동","점프","대시","검격","별길 잇기","별빛 기술","상자","수호자 계승","도안 개방","준비 완료"};
        void FlightHud()
        {
            if(lesson==9){GrowthGuide(true);return;}
            string hint=lesson switch{
                0=>"D 또는 오른쪽 방향키로 앞으로 걸어가세요",
                1=>"SPACE를 길게 눌러 뛰어오르세요",
                2=>"이동하면서 SHIFT 또는 K로 대시하세요",
                3=>"J 또는 왼쪽 클릭으로 검을 휘두르세요",
                4=>HasPair?(CanFinish?"빛나는 끝별을 우클릭해 문양을 완성하세요":"두 점이 너무 멀어요    가까운 곳에 다시 우클릭"):
                    HasTrail?"첫 별에서 조금 떨어진 곳을 다시 우클릭하세요":"금빛 점을 우클릭하거나 방향키와 L을 눌러 첫 별을 놓으세요",
                5=>"별빛이 가득 찼어요    F로 별자리 기술을 쓰세요",
                6=>AtTrainingChest?"E로 상자를 열고 연습 장비 하나를 고르세요":
                    (practiceChest<hero.x?"<   왼쪽":"오른쪽   >")+"    금빛 상자로 다가가세요",
                7=>KeeperDying?"수호자의 빛을 따라 밝은 별부터 이으세요":"연습 수호자   "+keeperHost.hp+" / 6    붉은 파동은 점프로 넘고 J로 공격하세요",
                8=>"도안을 얻으면 연습 증표 4개로 백조자리가 자동 해금돼요",
                _=>"연습 완료    /    축복만 가지고 원정을 시작합니다"
            };
            Veil(240,23,192,34,.88f);
            LitLabel("고래등   "+Mathf.Min(9,lesson+1)+" / 9    "+lessonLabels[lesson],240,19,Gold,.62f);
            for(int i=0;i<9;i++)Rect(177+14*i,32,11,1.5f,i<lesson?Teal:i==lesson?Gold:Blue);
            Veil(421,18,100,23,.8f);LitLabel("T   연습 종료",421,18,Text,.51f);
            Veil(240,250,366,30,.93f);LitLabel(hint,240,250,Text,.58f);
            if(lesson==5)for(int i=0;i<3;i++)Spark(224+i*16,218,1,Gold);
            if(lesson==8) LitLabel("연습 보상은 원정에 남지 않아요",240,47,Gold,.48f);
        }
        static readonly string[] growthNames={"계승","개방","복원","각성"};
        static readonly string[] growthRules={
            "수호자를 꺾고 밝은 순서로 별 3개를 이으면 도안을 얻어요",
            "증표 4개로 자동 해금돼요. 가방 3번 탭에서 E로 순서를 바꿔요",
            "전투에서 같은 별길을 완성해 별 3개를 복원하고 주성을 고르세요",
            "개방한 별자리를 다시 계승해 각성하면 완전 복원과 화살 한 발을 얻어요"
        };
        void GrowthGuide(bool finish)
        {
            Rect(0,0,480,270,Tint(Ink,.92f));
            LitLabel(finish?"연습 증표 4개로 백조자리 자동 해금":"별자리의 성장",240,26,Gold,.87f);
            Label("첫 별자리는 바로 사용 가능    /    동시에 최대 3개 활성화",240,48,Teal,.54f);
            for(int i=0;i<4;i++){
                float y=82+34*i;
                if(i<3)Rect(41,y+6,1,22,Tint(Teal,.42f));
                Icon("Diamond",41,y,.91f,i<2&&finish?Gold:Teal);
                Label(growthNames[i],72,y,Gold,.62f);
                Label(growthRules[i],100,y,Text,.49f,false);
            }
            Thread(240,203,376,Gold);
            Label("첫 별자리만 있어도 계승 가능    /    전투 중 별길을 완성해 증표 획득",240,218,Sky,.5f);
            LitLabel(finish?"ENTER   연습 보상을 두고 원정 시작":"G   가방으로 돌아가기",240,248,Gold,.63f);
        }
    }
}
