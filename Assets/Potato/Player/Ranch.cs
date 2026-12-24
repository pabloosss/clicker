using UnityEngine;

namespace Potato
{
    public sealed partial class Ranch : MonoBehaviour
    {
        [SerializeField] Products products = null;
        [SerializeField] Recipes recipes = null;
        [SerializeField] Machines machines = null;
        [SerializeField] Material paint = null;
        [SerializeField] GameObject cratePrefab = null;
        Farm f;
        Rules rules;
        Business game;
        Yard yard;
        Foley sound;
        Camera eye;
        CharacterController body;
        Transform scene;
        Target aim,last;
        float progress,saveClock,noticeLeft;
        string notice="",lastAction="";
        enum Panel { Play, Store, Pause, New }
        Panel panel;
        bool waitRelease, canSave;
        const float Reach=3.35f;

        void Start()
        {
            rules=new Rules(products.items,machines.items,recipes.items);
            var data=SaveGame.Load();
            bool failed=data==null && SaveGame.Exists;
            Enter(data??new Farm());
            if(failed)
            {
                canSave=false;
                Notify("Błąd odczytu. Wybierz nową grę, aby zastąpić zapis.");
            }
        }
        void Enter(Farm state)
        {
            if(scene)
            {
                scene.gameObject.SetActive(false);
                yard.Dispose();
                Destroy(scene.gameObject);
            }
            scene=new GameObject("Gospodarstwo").transform;
            scene.SetParent(transform,false);
            f=state; game=new Business(f,rules);
            yard=new Yard(scene,game,paint,cratePrefab);
            var player=new GameObject("Gracz").transform;
            player.SetParent(scene,false);
            player.position=new Vector3(Mathf.Clamp(f.playerX,-9.4f,9.4f),.09f,Mathf.Clamp(f.playerZ,-9.45f,7));
            player.gameObject.layer=2; // Ignore Raycast. Keep the controller out of interaction probes.
            body=player.gameObject.AddComponent<CharacterController>();
            body.height=1.8f; body.radius=.31f; body.center=Vector3.up*.92f;
            body.stepOffset=.23f; body.minMoveDistance=0;
            eye=new GameObject("Main Camera").AddComponent<Camera>();
            eye.tag="MainCamera";
            eye.transform.SetParent(player,false);
            eye.transform.localPosition=Vector3.up*1.63f;
            eye.nearClipPlane=.034f; eye.farClipPlane=95; eye.fieldOfView=71;
            eye.clearFlags=CameraClearFlags.SolidColor;
            Look();
            yard.Hands(eye.transform);
            yard.InitFieldwork();
            yard.BuildFieldMachines();
            yard.MakeRake();
            courierPickup=yard.CourierDeparture;
            intakeHold=0;
            CancelField();
            sound=new Foley(eye.gameObject);
            yard.StartPhysics(body,sound);
            stroke=null;
            panFocus=scoop=false;
            gainTime=pickDelay=0;
            stockHighlight=-1; showDelivery=0;
            yard.ShowStock(-1,-1);
            yard.FieldMachinesView(0);
            yard.Refresh(eye,0);
            yard.Animate(null,0,false);
            yard.DrawTubers(false,null);
            aim=last=null;
            progress=saveClock=noticeLeft=0;
            canSave=true;
            Open(Panel.Play);
        }
        void Open(Panel p)
        {
            CancelField();
            panel=p;
            progress=0;
            waitRelease=true;
            Cursor.lockState=p==Panel.Play?CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=p!=Panel.Play;
            Time.timeScale=p==Panel.Play?1:0;
            AudioListener.pause=p!=Panel.Play;
        }
        void Notify(string msg) { notice=msg; noticeLeft=3.1f; }
        void Save(bool message)
        {
            if(!canSave || f==null) return;
            yard.Snapshot();
            bool ok=SaveGame.Write(f);
            saveClock=0;
            if(message || !ok) Notify(ok?"Zapisano gospodarstwo":"Błąd zapisu gry");
        }
        void Load()
        {
            var data=SaveGame.Load();
            if(data==null) { Notify("Brak poprawnego zapisu"); return; }
            Enter(data);
            Notify("Wczytano gospodarstwo");
        }
        void OnApplicationQuit() => Save(false);
        void OnApplicationPause(bool paused) { if(paused) Save(false); }
        void OnApplicationFocus(bool focused)
        {
            if(!focused && scene && panel==Panel.Play) Open(Panel.Pause);
        }
        void OnDestroy()
        {
            yard?.Dispose();
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            Time.timeScale=1;
            AudioListener.pause=false;
        }
        void Look()
        {
            body.transform.rotation=Quaternion.Euler(0,f.yaw,0);
            eye.transform.localRotation=Quaternion.Euler(f.pitch,0,0);
        }
        void Update()
        {
            if(!scene) return;
            noticeLeft-=Time.unscaledDeltaTime;
            if(Input.GetKeyDown(KeyCode.Escape))
            {
                if(panFocus && panel==Panel.Play) { CancelPan(); return; }
                if(atBench && panel==Panel.Play) { LeaveWork(); return; }
                Open(panel==Panel.Play?Panel.Pause:panel==Panel.New?Panel.Pause:Panel.Play);
                return;
            }
            if(panel!=Panel.Play) return;
            if(Input.GetKeyDown(KeyCode.F9)) { Load(); return; }
            if(Input.GetKeyDown(KeyCode.F5)) Save(true);
            float dt=Mathf.Min(.1f,Time.deltaTime);
            gainTime-=dt;
            game.Tick(dt);
            yard.Work(dt);
            if(panFocus) WatchPan(dt);
            else if(atBench) Perform(dt);
            else Explore(dt);
            game.TickFieldMachines(dt,workingBed);
            yard.FieldMachinesView(dt);
            StockTick(dt);
            AutomationTick(dt);
            yard.Refresh(eye,dt);
            yard.DrawTubers(atBench,aim);
            bool hot=!f.slots[3].batch.Empty && !f.slots[3].Ready(3);
            sound.Sizzle(hot?Mathf.Clamp01(1-Vector3.Distance(eye.transform.position,yard.stations[3].transform.position)/7):0);
            saveClock+=dt;
            if(saveClock>45) Save(false);
        }

        void Drop()
        {
            // Try the spot under the reticle, then a short arc around it on the player's side.
            Vector3 origin=body.transform.position;
            origin.y=.36f;
            var view=eye.transform;
            float reach=view.forward.y<-.12f
                ?Mathf.Clamp(view.position.y*Vector3.ProjectOnPlane(view.forward,Vector3.up).magnitude/-view.forward.y,.78f,2.2f)
                :1.14f;
            for(int i=0;i<9;i++)
            {
                float distance=i<3?reach:i<6?1.12f:.76f;
                float angle=(i%3==0?0:i%3==1?1:-1)*(i<3?19:i<6?33:57);
                Vector3 dir=Quaternion.AngleAxis(angle,Vector3.up)*body.transform.forward;
                Vector3 point=origin+dir*distance;
                if(Mathf.Abs(point.x)>9.48f || point.z< -9.48f || point.z>7) continue;
                if(Physics.CheckBox(point,new Vector3(.29f,.31f,.29f),Quaternion.identity,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide)) continue;
                if(Physics.SphereCast(origin,.13f,dir,out _,distance,Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore)) continue;
                f.bucketX=point.x; f.bucketZ=point.z; f.carrying=false;
                Notify("E   Podnieś wiadro      •      LPM   Wyjmij ziemniaka");
                return;
            }
            Notify("Wybierz wolne miejsce na ziemi");
        }
        void Use(Target t)
        {
            int i=t.index;
            switch(t.kind)
            {
                case Kind.Bucket: sound.Bucket(f.hand.count); f.carrying=true; break;
                case Kind.Shop: Open(Panel.Store); break;
                case Kind.Sale:
                    int money=f.cash;
                    sound.Click();
                    var sold=f.hand;
                    if(game.Sell()) yard.ShowSale(sold);
                    else game.OddJob();
                    Notify("Wpływ   +"+(f.cash-money)+" zł");
                    break;
                case Kind.Station:
                    bool loading=f.slots[i].batch.Empty;
                    bool fry=i==3&&!f.owns[3]&&!loading;
                    if(!game.UseStation(i)) break;
                    if(f.owns[i] || fry) yard.StationTransfer(i,loading);
                    sound.Click();
                    if(i==3 && !f.owns[3] && !fry) FollowPan();
                    if(fry && f.hand.stage==Stage.Fried) Notify(f.hand.quality>=80?"Złociste chipsy!":
                        f.hand.quality<50?"Przypalone. Cena będzie niższa.":"Niedosmażone. Cena będzie niższa.");
                    break;
            }
        }
        (string label,float duration) Describe(Target t)
        {
            if(!t) return ("",0);
            int i=t.index;
            if(t.kind==Kind.Potato) return ("Chwyć ziemniaka",.01f);
            if(t.kind==Kind.Stock || t.kind==Kind.Cellar) return ("Magazyn",.01f);
            if(t.kind==Kind.Bucket) return (bucketPick>0?"E   Wiadro       LPM   Ziemniak":"Podnieś wiadro",.15f);
            if(t.kind==Kind.Shop) return ("Sprzęt i finanse",.13f);
            if(t.kind==Kind.Sale && f.Quote(rules)==0 && f.cash<2) return ("Pomóż rozładować dostawę   +10 zł",3);
            if(!f.carrying && t.kind!=Kind.Plot) return ("Najpierw podnieś wiadro",0);
            switch(t.kind)
            {
                case Kind.Plot: return (FieldLabel(i),.01f);
                case Kind.Sale:
                    int price=f.Quote(rules);
                    if(price>0) return ((f.hand.stage==Stage.Raw?"Sprzedaj ziemniaki":"Sprzedaj paczki")+"   +"+price+" zł",.48f);
                    return ("Skup ziemniaków i gotowych paczek",0);
                case Kind.Station:
                    var s=f.slots[i];
                    if(game.Reserved(i)||s.belt>0) return ("Transport na taśmie",0);
                    if(!s.batch.Empty)
                    {
                        if(!f.hand.Empty) return ("Zwolnij wiadro w magazynie",0);
                        if(i==3 && !f.owns[i])
                        {
                            if(s.elapsed<2) return ("Smażenie w toku",0);
                            return (s.elapsed<Farm.Perfect?"Wyjmij wcześniej":s.elapsed>Farm.Burn?"Wyjmij przypalone chipsy":"Wyjmij teraz!",.12f);
                        }
                        if(s.Ready(i)) return ("Odbierz produkt",.21f);
                        return ("Praca maszyny  •  "+Mathf.CeilToInt(game.SecondsLeft(i))+" s",0);
                    }
                    if(f.hand.Empty || (int)f.hand.stage!=i) return ("Potrzebne  •  "+rules.products[i].label,0);
                    return f.owns[i]?("Załaduj maszynę",.34f):(rules.recipes[i].verb,rules.recipes[i].seconds);
            }
            return ("",0);
        }
    }
}
