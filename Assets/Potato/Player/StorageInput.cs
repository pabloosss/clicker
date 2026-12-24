using UnityEngine;

namespace Potato
{
    public sealed partial class Ranch
    {
        bool Offering => f.grip.Present || (f.carrying && !f.hand.Empty);
        int stockHighlight=-1;
        string ProductName(Batch batch) => batch.Empty?"Pusta":rules.products[(int)batch.stage].label;

        void StockInput(bool tap,bool key)
        {
            int bin=aim.index;
            progress=0;
            if(Input.GetKeyDown(KeyCode.F))
            {
                bool pack=bin%2==0;
                if(game.ToggleDock(bin%2))
                {
                    bool active=pack?f.autoPack:f.autoWash;
                    sound.Click();
                    Notify((pack?"Pakowarka → magazyn A":"B1 → myjka")+(active?"   Włączono":"   Wyłączono"));
                }
                else Notify(pack?"Najpierw kup pakowarkę":"Najpierw kup myjkę");
                return;
            }
            bool one=Input.GetKeyDown(KeyCode.Q), take=Input.GetKeyDown(KeyCode.R);
            if(!tap && !key && !one && !take) return;
            waitRelease=true;
            if(tap && f.grip.Present) { Throw(true); return; }
            bool send=Offering && !take;
            if(send)
            {
                int target=game.DepositDestination(bin,one);
                if(target<0)
                {
                    if(one && !f.grip.Present && (f.hand.stage>Stage.Peeled || f.hand.done>0))
                        Notify("Ten produkt odłóż w całości klawiszem E");
                    else Notify(game.DepositDestination(bin^1)>=0?"Brak miejsca. Podejdź do drugiego regału":"Brak miejsca na tę partię. Opróżnij skrzynię.");
                    return;
                }
                var before=f.hand;
                if(f.grip.Present)
                    before=new Batch(1,f.grip.grade,f.grip.stage){items=new[]{f.grip}};
                else if(one) before=new Batch(1, before.items[before.count-1].grade,before.stage)
                    {items=new[]{before.items[before.count-1]}};
                if(game.Deposit(target,one))
                {
                    if(target==1) showDelivery=.42f;
                    yard.Handoff(target,before,true);
                    sound.Store();
                    Notify(Handling.BinName(target)+"   +"+before.count+"   "+ProductName(before));
                }
            }
            else
            {
                Batch before=f.Stock(bin);
                if(!game.Retrieve(bin,one))
                {
                    Notify(before.Empty?"Skrzynia jest pusta":f.grip.Present?"Zwolnij prawą dłoń":
                        one?"Tę partię odbierz w całości":"Potrzebujesz wolnego miejsca w wiadrze");
                    return;
                }
                if(one) before=new Batch(1,f.grip.grade,f.grip.stage){items=new[]{f.grip}};
                yard.Handoff(bin,before,false);
                sound.Bucket(before.count);
                Notify(Handling.BinName(bin)+"   Odebrano "+before.count+" szt.");
            }
        }

        float showDelivery;
        void StockTick(float dt)
        {
            showDelivery=Mathf.Max(0,showDelivery-dt);
            int moved=showDelivery>0?-1:game.TickDocks(dt);
            if(moved>=0)
            {
                bool packs=moved!=1;
                yard.Handoff(moved,packs?f.Stock(moved):f.slots[0].batch,packs,true);
                if((body.transform.position-yard.Mouth(moved)).sqrMagnitude<25) sound.Store();
            }
            int bin=aim && aim.kind==Kind.Stock?aim.index:-1;
            stockHighlight=bin>=0 && Offering?game.DepositDestination(bin):bin;
            yard.ShowStock(bin,stockHighlight);
        }

        void StockHud(float cx,float cy)
        {
            int i=aim.index;
            Batch b=f.Stock(i);
            float x=cx-236, y=cy+48;
            Fill(x,y,472,131,dark);
            Fill(x,y,5,131,stockHighlight>=0?yellow:Models.Hex("F98765"));
            Text(x+21,y+6,334,30,Handling.BinName(i)+"   /   "+ProductName(b),18,cream,true);
            Text(x+345,y+6,103,30,b.count+" / "+Farm.Capacity,18,muted,true,TextAnchor.MiddleRight);
            float step=430f/Farm.Capacity;
            for(int n=0;n<Farm.Capacity;n++) Fill(x+22+n*step,y+40,step-3,4,n<b.count?yellow:green);
            string prompt;
            if(Offering)
                prompt=stockHighlight>=0?"E   Odłóż "+(f.grip.Present?"ziemniaka":"partię")+" do "+Handling.BinName(stockHighlight):
                    "Brak miejsca na tę partię";
            else prompt=b.Empty?"Przynieś ziemniaki lub gotową partię":game.CanRetrieve(i)?
                "E   Zabierz do wiadra":"Podnieś wiadro, żeby zabrać partię";
            Text(x+21,y+48,441,30,prompt,17,yellow,true);
            int one=game.DepositDestination(i,true);
            string next=f.grip.Present?ClearToCatch?"LPM   Rzuć do "+Handling.BinName(i):
                "LPM   Odbije się od "+Handling.BinName(i):
                Offering && one>=0?"Q   Odłóż 1 do "+Handling.BinName(one):
                !Offering && game.CanRetrieve(i,true)?"Q   Weź jedną do ręki":"";
            if(Offering && game.CanRetrieve(i)) next+="      R   Dobierz z "+Handling.BinName(i);
            if(!b.Empty) next+="      Jakość "+b.quality;
            Text(x+21,y+77,436,24,next,14,cream);
            bool pack=i%2==0;
            string mode=pack?"Pakowarka → A1, A2, A3":"B1 → myjka";
            bool enabled=pack?f.autoPack:f.autoWash;
            string detail=f.owns[pack?5:0]?"F   "+(enabled?"Wyłącz":"Włącz")+" automat   •   "+mode:
                pack?"Podajnik dostępny po zakupie pakowarki":f.workerToCellar?
                    "Duży magazyn na nieobrane stoi przy polu":"Maja dostarcza zbiory do B1 lub do myjki";
            Text(x+21,y+99,442,26,detail,14,muted);
        }
    }
}
