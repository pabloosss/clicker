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
            yard.Refresh(eye,0);
            yard.Animate(null,0,false);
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
                Open(panel==Panel.Play?Panel.Pause:panel==Panel.New?Panel.Pause:Panel.Play);
                return;
            }
            if(panel!=Panel.Play) return;
            if(Input.GetKeyDown(KeyCode.F9)) { Load(); return; }
            if(Input.GetKeyDown(KeyCode.F5)) Save(true);
            float dt=Mathf.Min(.1f,Time.deltaTime);
            f.yaw+=Input.GetAxisRaw("Mouse X")*2.15f;
            f.pitch=Mathf.Clamp(f.pitch-Input.GetAxisRaw("Mouse Y")*2.15f,-83,85);
            Look();
            Vector3 move=new Vector3((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),0,
                (Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0));
            float speed=Input.GetKey(KeyCode.LeftShift)?6.1f:3.85f;
            body.Move((body.transform.TransformDirection(move.normalized)*speed-Vector3.up*6)*dt);
            f.playerX=body.transform.position.x; f.playerZ=body.transform.position.z;
            game.Tick(dt);
            yard.Work(dt);
            aim=null;
            Ray ray=new Ray(eye.transform.position,eye.transform.forward);
            if(Physics.Raycast(ray,out RaycastHit hit,Reach,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide))
                aim=hit.collider.GetComponent<Target>();
            if(Input.GetMouseButtonDown(1) && f.carrying) Drop();
            bool pressed=Input.GetKey(KeyCode.E)||Input.GetMouseButton(0);
            if(!pressed) waitRelease=false;
            var action=Describe(aim);
            if(last!=aim || !pressed || lastAction!=action.label) progress=0;
            last=aim; lastAction=action.label;
            if(!waitRelease && pressed && action.duration>0)
            {
                progress+=dt/action.duration;
                if(progress>=1)
                {
                    Use(aim);
                    waitRelease=true; progress=0;
                }
            }
            yard.Refresh(eye,dt);
            yard.Animate(aim,progress,move.sqrMagnitude>0);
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
            Notify("Podejdź do wiadra i przytrzymaj E, aby je podnieść");
        }
        void Use(Target t)
        {
            int i=t.index;
            switch(t.kind)
            {
                case Kind.Bucket: f.carrying=true; break;
                case Kind.Plot: game.Field(i); break;
                case Kind.Crate: game.TakeCrate(); break;
                case Kind.Rack: (f.hand,f.rack)=(f.rack,f.hand); break;
                case Kind.Shop: Open(Panel.Store); break;
                case Kind.Sale:
                    int money=f.cash;
                    if(!game.Sell()) game.OddJob();
                    Notify("Wpływ   +"+(f.cash-money)+" zł");
                    break;
                case Kind.Station:
                    bool fry=i==3&&!f.owns[3]&&!f.slots[3].batch.Empty;
                    if(game.UseStation(i) && fry) Notify(f.hand.quality>=80?"Złociste chipsy!":
                        f.hand.quality<50?"Przypalone. Cena będzie niższa.":"Niedosmażone. Cena będzie niższa.");
                    break;
            }
        }
        (string label,float duration) Describe(Target t)
        {
            if(!t) return ("",0);
            int i=t.index;
            if(t.kind==Kind.Bucket) return ("Podnieś wiadro",.15f);
            if(t.kind==Kind.Shop) return ("Sprzęt i finanse",.13f);
            if(t.kind==Kind.Sale && f.Quote(rules)==0 && f.cash<2) return ("Pomóż rozładować dostawę   +10 zł",3);
            if(!f.carrying) return ("Najpierw podnieś wiadro",0);
            switch(t.kind)
            {
                case Kind.Plot:
                    Plot p=f.plots[i];
                    switch(p.soil)
                    {
                        case Soil.Grass: return ("Przekop ziemię",.88f);
                        case Soil.Dug: return f.cash<2?("Brak 2 zł na sadzeniaki",0):("Posadź ziemniaki   −2 zł",.76f);
                        case Soil.Planted: return ("Podlej konewką",.84f);
                        case Soil.Wet:
                            if(p.enriched || f.cash<1) return ("Rośnie  •  "+Mathf.CeilToInt((1-p.growth)*Farm.Growth)+" s",0);
                            return ("Dodaj nawóz   −1 zł   •   większy plon",.59f);
                        case Soil.Ripe: return f.hand.Empty?("Zbierz do wiadra",.82f):("Potrzebujesz pustego wiadra",0);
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
