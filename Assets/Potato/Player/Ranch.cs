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
            sound=new Foley(eye.gameObject);
            yard.StartPhysics(body,sound);
            stroke=null;
            gainTime=pickDelay=0;
            yard.Refresh(eye,0);
            yard.Animate(null,0,false);
            yard.DrawTubers(null,false,0);
            aim=last=null;
            progress=saveClock=noticeLeft=0;
            canSave=true;
            Open(Panel.Play);
        }
        void Open(Panel p)
        {
            panel=p;
            progress=0;
            waitRelease=true;
            Cursor.lockState=p==Panel.Play?CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=p!=Panel.Play;
            Time.timeScale=p==Panel.Play?1:0;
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
            if(atBench) Perform(dt);
            else Explore(dt);
            yard.Refresh(eye,dt);
            yard.DrawTubers(aim,atBench,progress);
            saveClock+=dt;
            if(saveClock>45) Save(false);
        }

        void Drop()
        {
            Vector3 point=body.transform.position+body.transform.forward*1.14f;
            point.y=.36f;
            if(Physics.CheckBox(point,new Vector3(.3f,.32f,.3f),Quaternion.identity,~0,QueryTriggerInteraction.Collide))
            { Notify("Wybierz wolne miejsce na ziemi"); return; }
            f.bucketX=point.x; f.bucketZ=point.z; f.carrying=false;
            Notify("E   Podnieś wiadro      •      LPM   Wyjmij ziemniak");
        }
        void Use(Target t)
        {
            int i=t.index;
            switch(t.kind)
            {
                case Kind.Bucket: sound.Bucket(f.hand.count); f.carrying=true; break;
                case Kind.Plot:
                    Soil before=f.plots[i].soil;
                    if(game.Field(i) && (before==Soil.Ripe || before==Soil.Grass))
                    {
                        yard.DirtBurst(i);
                        sound.Soil();
                        if(before==Soil.Ripe) Notify(f.carrying?"Przesuwaj celownik po ziemniakach z wciśniętym E":"Chwyć ziemniak i wrzuć go do wiadra");
                    }
                    break;
                case Kind.Crate: game.TakeCrate(); break;
                case Kind.Rack: (f.hand,f.rack)=(f.rack,f.hand); break;
                case Kind.Shop: Open(Panel.Store); break;
                case Kind.Sale:
                    int money=f.cash;
                    sound.Click();
                    if(!game.Sell()) game.OddJob();
                    Notify("Wpływ   +"+(f.cash-money)+" zł");
                    break;
                case Kind.Station:
                    bool fry=i==3&&!f.owns[3]&&!f.slots[3].batch.Empty;
                    if(game.UseStation(i)) sound.Click();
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
            if(t.kind==Kind.Bucket) return (bucketPick>0?"E   Wiadro       LPM   Ziemniak":"Podnieś wiadro",.15f);
            if(t.kind==Kind.Shop) return ("Sprzęt i finanse",.13f);
            if(t.kind==Kind.Sale && f.Quote(rules)==0 && f.cash<2) return ("Pomóż rozładować dostawę   +10 zł",3);
            if(!f.carrying && t.kind!=Kind.Plot) return ("Najpierw podnieś wiadro",0);
            switch(t.kind)
            {
                case Kind.Plot:
                    Plot p=f.plots[i];
                    switch(p.soil)
                    {
                        case Soil.Grass: return ("Przekop ziemię",.45f);
                        case Soil.Dug: return f.cash<2?("Brak 2 zł na sadzeniaki",0):("Posadź ziemniaki   −2 zł",.39f);
                        case Soil.Planted: return ("Podlej konewką",.6f);
                        case Soil.Wet:
                            if(p.enriched || f.cash<1) return ("Rośnie  •  "+Mathf.CeilToInt((1-p.growth)*Farm.Growth)+" s",0);
                            return ("Dodaj nawóz   −1 zł   •   większy plon",.32f);
                        case Soil.Ripe: return ("Wykop ziemniaki",.46f);
                    }
                    break;
                case Kind.Rack:
                    if(f.hand.Empty && f.rack.Empty) return ("Miejsce na zapasową partię",0);
                    return (f.hand.Empty?"Zabierz partię":f.rack.Empty?"Odłóż partię":"Zamień partie",.27f);
                case Kind.Crate:
                    if(f.crate.Empty) return ("Skrzynia na zbiory Mai",0);
                    return f.hand.Empty?("Odbierz ziemniaki ze skrzyni",.35f):("Potrzebujesz pustego wiadra",0);
                case Kind.Sale:
                    int price=f.Quote(rules);
                    if(price>0) return ((f.hand.stage==Stage.Raw?"Sprzedaj ziemniaki":"Sprzedaj paczki")+"   +"+price+" zł",.48f);
                    return ("Skup ziemniaków i gotowych paczek",0);
                case Kind.Station:
                    var s=f.slots[i];
                    if(game.Reserved(i)||s.belt>0) return ("Transport na taśmie",0);
                    if(!s.batch.Empty)
                    {
                        if(!f.hand.Empty) return ("Odłóż partię do skrzyni po prawej",0);
                        if(i==3 && !f.owns[i])
                        {
                            if(s.elapsed<2) return ("Smażenie w toku",0);
                            return (s.elapsed<Farm.Perfect?"Wyjmij wcześniej":s.elapsed>Farm.Burn?"Wyjmij przypalone chipsy":"Wyjmij teraz!",.12f);
                        }
                        if(s.Ready(i)) return ("Odbierz produkt",.21f);
                        return ("Praca maszyny  •  "+Mathf.CeilToInt(rules.machines[i].seconds-s.elapsed)+" s",0);
                    }
                    if(f.hand.Empty || (int)f.hand.stage!=i) return ("Potrzebne  •  "+rules.products[i].label,0);
                    return f.owns[i]?("Załaduj maszynę",.34f):(rules.recipes[i].verb,rules.recipes[i].seconds);
            }
            return ("",0);
        }
    }
}
