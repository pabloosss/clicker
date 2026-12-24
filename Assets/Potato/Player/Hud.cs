using UnityEngine;
using static Potato.Models;

namespace Potato
{
    public sealed partial class Ranch
    {
        readonly Color ink=Hex("162E2C"), cream=Hex("FFF3CD"), yellow=Hex("FFBD39"),
            muted=Hex("A8C6BA"), green=Hex("286858"), dark=Hex("0B211EED");
        GUIStyle style;
        float width,height;
        static void Fill(float x,float y,float w,float h,Color color)
        {
            GUI.color=color;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
            GUI.color=Color.white;
        }
        void Text(float x,float y,float w,float h,string label,int size,Color color,bool bold=false,
            TextAnchor align=TextAnchor.MiddleLeft)
        {
            style.fontSize=size;
            style.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            style.normal.textColor=color;
            style.alignment=align;
            GUI.Label(new Rect(x,y,w,h),label,style);
        }
        bool Button(float x,float y,float w,float h,string label,bool active=true,bool accent=false)
        {
            Rect area=new Rect(x,y,w,h);
            var col=!active?ink:accent?yellow:green;
            if(active && area.Contains(Event.current.mousePosition)) col=Color.Lerp(col,Color.white,.18f);
            Fill(x,y,w,h,col);
            Text(x,y,w,h,label,15,!active?muted:accent?ink:cream,true,TextAnchor.MiddleCenter);
            return active && GUI.Button(area,GUIContent.none,GUIStyle.none);
        }
        void OnGUI()
        {
            if(!scene || !eye) return;
            if(style==null) style=new GUIStyle(GUI.skin.label) {wordWrap=false,clipping=TextClipping.Clip};
            float scale=Mathf.Min(Screen.width/1250f,Screen.height/760f);
            width=Screen.width/scale; height=Screen.height/scale;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            if(panel==Panel.Play)
            {
                if(Event.current.type==EventType.Repaint) Overlay();
            }
            else
            {
                Fill(0,0,width,height,new Color(.025f,.075f,.065f,.74f));
                if(panel==Panel.Store) Store();
                else PauseMenu();
            }
            if(noticeLeft>0)
            {
                Fill(width/2-270,18,540,42,ink);
                Text(width/2-265,18,530,42,notice,16,cream,true,TextAnchor.MiddleCenter);
            }
            GUI.matrix=Matrix4x4.identity;
        }
        (Target focus,string title) Guide()
        {
            if(!f.carrying) return (yard.bucket,f.grip.Present?"Włóż do wiadra":"Podnieś wiadro");
            if(f.grip.Present) return (null,"Ziemniak w dłoni");
            if(aim && aim.kind==Kind.Cellar && !f.hand.Empty && game.PreviewDeposit()>0)
                return (aim,"Rozładuj wiadro   × "+game.PreviewDeposit());
            if(f.hand.Empty && !f.owns[3] && !f.slots[3].batch.Empty) return (yard.stations[3],"Pilnuj czasu smażenia");
            if(f.hand.Empty || f.hand.stage<=Stage.Peeled && f.hand.count<Farm.Capacity)
            {
                var potato=yard.Closest(body.transform.position);
                if(potato && (f.hand.Empty || (potato.transform.position-body.transform.position).sqrMagnitude<9))
                    return (potato,"Zbierz ziemniaki   "+f.hand.count+" / "+Farm.Capacity);
            }
            if(!f.hand.Empty)
            {
                int i=(int)f.hand.stage;
                if(i==6) return (yard.sale,"Sprzedaj paczki w skupie");
                if(!f.slots[i].batch.Empty || game.Reserved(i))
                {
                    if(game.PreviewDeposit()>0) return (yard.cellarDoors[i],"Odłóż do magazynu przy polu");
                    int bin=game.DepositDestination(body.transform.position.x<0?1:0);
                    if(bin<0) bin=game.DepositDestination(body.transform.position.x<0?0:1);
                    return bin<0?(yard.stations[i],"Magazyn zajęty"):(yard.bins[bin],"Odłóż do "+Handling.BinName(bin));
                }
                return (yard.stations[i],(i+1)+" / 6    "+rules.recipes[i].station);
            }
            for(int i=5;i>=0;i--)
            {
                if(!f.slots[i].Ready(i) || f.slots[i].belt>0) continue;
                if(i==5 && f.autoPack)
                {
                    if(!f.autoCourier && game.DispatchQuote(out int queued)>0)
                        return (yard.sale,"Wyślij paczki z A   × "+queued);
                    if(f.autoCourier && f.courierTimer>0)
                        return (null,DeviceLabel(Farm.Courier));
                    return (yard.bins[0],"Zwolnij skrzynię na regale A");
                }
                return (yard.stations[i],"Odbierz  •  "+rules.recipes[i].station);
            }
            int stored=-1;
            for(int i=0;i<Farm.StockCount;i++)
            {
                Batch b=f.Stock(i);
                if(b.Empty || (i%2==0 && f.autoCourier && b.stage==Stage.Packed) || (i==1 && f.autoWash && b.stage==Stage.Raw && b.done==0)) continue;
                if(stored<0 || b.stage>f.Stock(stored).stage) stored=i;
            }
            if(game.DispatchQuote(out int ready)>0 && !f.autoCourier) return (yard.sale,"Wyślij paczki z A   × "+ready);
            for(int lane=1;lane>=0;lane--)
                if(!f.Cellar(lane).Empty && !(f.autoIntake && f.owns[lane]) && f.slots[lane].batch.Empty)
                    return (yard.cellarDoors[lane],"Odbierz z magazynu   × "+game.PreviewWithdrawal(lane));
            if(stored>=0) return (yard.bins[stored],"Odbierz partię z "+Handling.BinName(stored));
            if(f.autoIntake && game.PreviewWithdrawal(0)>0 && !f.owns[0])
                return (yard.cellarDoors[0],"Przenieś surowe do zlewu");
            if(f.sold>0 && !f.owns[6] && !f.owns[0] && f.cash>=rules.machines[6].cost &&
                System.Array.TrueForAll(f.plots,plot=>plot.soil==Soil.Grass))
                return (yard.shop,"Stać Cię na zraszacze");
            int best=0;
            for(int i=1;i<f.Area;i++)
                if(f.plots[i].soil>f.plots[best].soil ||
                   f.plots[i].soil==Soil.Wet && f.plots[best].soil==Soil.Wet &&
                   f.plots[i].growth>f.plots[best].growth) best=i;
            var p=f.plots[best];
            if(p.soil<=Soil.Dug && f.cash<2) return (yard.sale,"Zlecenie ratunkowe w skupie");
            string label=p.soil==Soil.Grass?"Przekop grządkę":p.soil==Soil.Dug?"Posadź ziemniaki":
                p.soil==Soil.Planted?"Podlej pole":p.soil==Soil.Ripe?"Wykop ziemniaki":
                "Do zbioru   "+Mathf.CeilToInt((1-p.growth)*Farm.Growth)+" s";
            return (yard.beds[best],label);
        }
        void Overlay()
        {
            if(panFocus)
            {
                if(!scoop) FryHud(width/2,height-137);
                return;
            }
            if(atBench) { WorkHud(); return; }
            float cx=width/2,cy=height/2;
            var guide=Guide();
            Vector3 destination=guide.focus?guide.focus.transform.position:body.transform.position;
            Vector3 screen=eye.WorldToViewportPoint(destination);
            float distance=Vector3.Distance(body.transform.position,destination);
            Fill(24,22,336,76,dark);
            Fill(24,22,5,76,yellow);
            Text(44,30,290,20,"POTATO  EMPIRE      /      CEL",12,yellow,true);
            Text(44,51,310,36,guide.title,20,cream,true);
            if(aim!=guide.focus && distance>1.3f)
            {
                bool behind=screen.z<0;
                float px=behind?(Vector3.Dot(destination-body.transform.position,body.transform.right)<0?61:width-61):
                    Mathf.Clamp(screen.x*width,61,width-61);
                float py=behind?cy:Mathf.Clamp((1-screen.y)*height,136,height-143);
                if(Mathf.Abs(px-cx)<72 && Mathf.Abs(py-cy)<100) py=cy-84;
                Fill(px-33,py-15,66,29,yellow);
                Text(px-33,py-15,66,29,(px<=61?"< ":"")+Mathf.RoundToInt(distance)+" m"+(px>=width-61?" >":""),14,ink,true,TextAnchor.MiddleCenter);
                Fill(px-2,py+14,4,8,yellow);
            }
            if(Input.GetKey(KeyCode.Tab)) LineMonitor();
            Fill(width-266,22,242,76,dark);
            int minutes=(420+(int)(f.time*1440/Farm.Day))%1440;
            Text(width-248,29,206,23,$"DZIEŃ {f.day}       {minutes/60:00}:{minutes%60:00}",14,muted,true);
            Text(width-248,48,207,42,f.cash+" zł",28,yellow,true);
            Fill(24,height-96,319,72,dark);
            string hand=!f.carrying?"Wiadro na ziemi   "+f.hand.count+" / "+Farm.Capacity:f.hand.Empty?"Wiadro   0 / "+Farm.Capacity:
                rules.products[(int)f.hand.stage].label+"   "+f.hand.count+" / "+Farm.Capacity;
            Text(41,height-91,288,33,hand,19,cream,true);
            string detail=!f.carrying?"E   Podnieś wiadro":f.hand.Empty?"PPM   Odłóż wiadro":
                f.hand.done>0?"Wykonano   "+f.hand.done+" / "+f.hand.count:
                "Jakość   "+f.hand.quality+" / 100"+(f.hand.stage<=Stage.Peeled?"      Q   Wyjmij sztukę":"");
            Text(41,height-60,296,25,detail,14,muted);
            Fill(24,height-139,319,38,dark);
            Text(41,height-138,285,32,"Magazyn przy polu   "+f.CellarCount+" / "+f.CellarLimit,16,
                f.CellarCount==f.CellarLimit?yellow:muted,true);
            Fill(24,height-104,319f*f.CellarCount/f.CellarLimit,3,yellow);
            PickFeedback();
            Fill(width-311,height-96,287,72,dark);
            Text(width-294,height-88,255,24,f.todaySold>=12?"Premia zdobyta   +18 zł":"Zamówienie   •   12 paczek   +18 zł",15,cream,true);
            Fill(width-293,height-49,184,6,green);
            Fill(width-293,height-49,184*Mathf.Min(1,f.todaySold/12f),6,yellow);
            Text(width-100,height-60,66,25,f.todaySold+" / 12",14,cream,true);
            if(f.owns[Farm.Courier])
            {
                Fill(width-311,height-139,287,38,dark);
                Text(width-294,height-137,265,30,"Kurier   •   "+DeviceLabel(Farm.Courier),15,muted,true);
            }
            var action=Describe(aim);
            Fill(cx-4,cy-4,8,8,ink);
            Fill(cx-2.5f,cy-2.5f,5,5,action.duration>0?yellow:cream);
            if(f.grip.Present && AimedThrow) AimArc();
            if(aim && aim.kind==Kind.Cellar) CellarHud(cx,cy);
            else if(aim && aim.kind==Kind.Stock) StockHud(cx,cy);
            else if(f.grip.Present || aim && aim.kind==Kind.Potato) GripHud(cx,cy);
            else if(aim && aim.kind==Kind.Plot) FieldHud(cx,cy);
            else if(aim && aim.kind==Kind.Bucket && bucketPick>0)
            {
                Fill(cx-189,cy+54,378,46,dark);
                Text(cx-188,cy+54,376,46,action.label,17,yellow,true,TextAnchor.MiddleCenter);
            }
            else if(aim)
            {
                float y=cy+52;
                Fill(cx-216,y,432,47,dark);
                if(action.duration>0)
                {
                    Fill(cx-205,y+8,78,31,yellow);
                    Text(cx-205,y+8,78,31,"E / LPM",14,ink,true,TextAnchor.MiddleCenter);
                }
                Text(cx+(action.duration>0?-115:-203),y,action.duration>0?323:406,47,action.label,16,cream,true,
                    action.duration>0?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter);
                if(progress>0) Fill(cx-216,y+44,432*progress,4,yellow);
            }
            if(!f.owns[3] && !f.slots[3].batch.Empty) FryHud(cx,93);
            if(aim && aim.kind==Kind.Sale)
            {
                int revenue=game.DispatchQuote(out int n);
                Fill(cx-216,cy+100,432,39,dark);
                Text(cx-208,cy+100,416,39,n>0?"F    Wyślij z A   •   "+n+" szt.    +"+revenue+" zł":
                    "Wyślij też paczki odłożone na regał A",15,n>0?yellow:muted,true,TextAnchor.MiddleCenter);
            }
            Fill(cx-268,height-64,536,32,dark);
            Text(cx-310,height-63,620,28,"WASD   Ruch      Shift   Bieg      E / LPM   Praca      Tab   Linia      Esc   Menu",14,cream,true,TextAnchor.MiddleCenter);
        }
        void Store()
        {
            float x=width/2-550,y=height/2-327;
            Fill(x,y,1100,654,dark);
            Fill(x,y,1100,5,yellow);
            Text(x+30,y+14,650,55,"Wyposażenie gospodarstwa",30,cream,true);
            Text(x+765,y+14,182,55,f.cash+" zł",26,yellow,true);
            if(Button(x+956,y+21,115,40,"Zamknij")) { Open(Panel.Play); return; }
            ShopItems(x+28,y+75);
            x+=766;
            Text(x,y+81,294,34,"Dzisiaj",23,cream,true);
            void Stat(int i,string title,string value)
            {
                Text(x,y+125+32*i,182,30,title,16,muted);
                Text(x+155,y+125+32*i,140,30,value,16,cream,true,TextAnchor.MiddleRight);
            }
            Stat(0,"Przychody",f.income+" zł");
            Stat(1,"Wydatki",f.expenses+" zł");
            Stat(2,"Wynik dnia",(f.income-f.expenses)+" zł");
            Stat(3,"Produkcja",f.produced+" pacz.");
            Stat(4,"Sprzedaż",f.todaySold+" pacz.");
            Stat(5,"Cena bazowa",(rules.products[6].price+f.Demand)+" zł / szt.");
            Stat(6,"Łącznie sprzedano",f.sold+" pacz.");
            Fill(x,y+366,296,2,green);
            Text(x,y+380,295,36,"Maja   /   rolniczka",21,cream,true);
            if(f.owns[7])
            {
                string state=f.workerPaused?"Wstrzymano":f.rest>0?"Przerwa":game.WorkerTarget()>=0?"Pracuje":
                    f.cash<4?"Za mało gotówki":!f.workerLoad.Empty?"Czeka na miejsce":
                    f.workerToCellar && !game.CanStoreCrop(4)?"Magazyn pełny":
                    !f.workerToCellar && !f.crate.Empty?"Zajęta skrzynia B1":"Czeka na plony";
                Text(x,y+423,300,30,state+"   •   dostawy "+f.xp,16,muted);
                if(Button(x,y+464,296,41,f.workerPaused?"Wznów pracę":"Wstrzymaj pracę")) f.workerPaused=!f.workerPaused;
            }
            else Text(x,y+423,300,30,"Możesz zatrudnić ją w sklepie.",16,muted);
            int slots=0,units=0;
            for(int i=0;i<Farm.StockCount;i++) { var b=f.Stock(i); if(!b.Empty) slots++; units+=b.count; }
            Text(x,y+518,311,28,"Plony   "+f.CellarCount+" / "+f.CellarLimit+"   •   Wiadro "+f.hand.count+" / "+Farm.Capacity,16,yellow,true);
            Text(x,y+545,305,23,"Surowe   "+f.rawStock.count+"       Umyte   "+f.washedStock.count,14,cream);
            Text(x,y+570,305,23,"Regały   "+slots+" / 6 skrzyń   •   "+units+" szt.",14,muted);
            int quote=game.DispatchQuote(out int ready);
            Text(x,y+595,313,26,"Do wysyłki   "+ready+" szt.   •   "+quote+" zł",15,cream,true);
        }
        void PauseMenu()
        {
            float x=width/2-217,y=height/2-234;
            Fill(x,y,434,468,dark);
            Fill(x,y,434,5,yellow);
            Text(x+34,y+19,365,60,panel==Panel.New?"Nowa gra":"Potato Empire",30,cream,true);
            if(panel==Panel.New)
            {
                Text(x+34,y+100,371,45,"Zastąpić bieżący zapis nową grą?",19,cream);
                if(Button(x+34,y+189,366,48,"Wróć",true,true)) Open(Panel.Pause);
                if(Button(x+34,y+247,366,48,"Rozpocznij od nowa")) { Enter(new Farm()); Save(true); }
                return;
            }
            if(Button(x+34,y+90,366,47,"Wróć do gry",true,true)) Open(Panel.Play);
            if(Button(x+34,y+148,366,47,"Zapisz   /   F5",canSave)) Save(true);
            if(Button(x+34,y+206,366,47,"Wczytaj   /   F9",SaveGame.Exists)) { Load(); return; }
            if(Button(x+34,y+264,366,47,"Nowa gra")) Open(Panel.New);
#if !UNITY_EDITOR
            if(Button(x+34,y+322,366,47,"Zapisz i wyjdź",canSave)) { Save(false); Application.Quit(); }
#endif
            Text(x+34,y+390,370,28,"E   Zbieraj       LPM   Chwyć       Q   Wyjmij",15,muted);
            Text(x+34,y+418,370,28,"Autozapis co 45 sekund gry",15,muted);
        }
    }
}
