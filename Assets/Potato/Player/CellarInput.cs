using UnityEngine;

namespace Potato
{
    public sealed partial class Ranch
    {
        static string LaneName(int lane) => lane==0?"Surowe":"Umyte";
        string CellarBlocked()
        {
            if(f.CellarCount>=f.CellarLimit) return "Magazyn pełny";
            if(!f.grip.Present && f.hand.done>0) return "Odłóż rozpoczętą partię na regał A lub B";
            return "Tutaj trafiają surowe i umyte ziemniaki";
        }
        void CellarInput(bool tap,bool key)
        {
            progress=0;
            if(Input.GetKeyDown(KeyCode.F))
            {
                if(game.ToggleDevice(Farm.Intake))
                {
                    sound.Click();
                    Notify(f.autoIntake?"Włączono podajnik z magazynu":"Wstrzymano podajnik z magazynu");
                }
                else Notify("Podajnik kupisz w sklepie w zakładce Rozbudowa");
                return;
            }
            bool one=Input.GetKeyDown(KeyCode.Q), take=Input.GetKeyDown(KeyCode.R);
            if(!tap && !key && !one && !take) return;
            waitRelease=true;
            if(tap && f.grip.Present) { Throw(true); return; }
            if(Offering && !take)
            {
                if(game.PreviewDeposit(one)==0) { Notify(CellarBlocked()); return; }
                bool held=f.grip.Present;
                Tuber grip=f.grip;
                Batch before=f.hand;
                int moved=game.ToCellar(one);
                if(held) yard.MoveOne(grip);
                else yard.PourEffect(before,moved);
                sound.Store();
                Notify("Odłożono "+moved+" szt.    •    Magazyn "+f.CellarCount+" / "+f.CellarLimit);
            }
            else
            {
                int lane=aim.index;
                Batch before=f.Cellar(lane);
                int moved=game.FromCellar(lane,one);
                if(moved<=0)
                {
                    Notify(before.Empty?"Pusta komora":f.grip.Present?"Zwolnij prawą dłoń":
                        !f.carrying?"Podnieś wiadro lub wyjmij jedną sztukę klawiszem Q":FitError());
                    return;
                }
                yard.PourEffect(before,moved);
                sound.Bucket(moved);
                Notify(LaneName(lane)+"    •    Odebrano "+moved+" szt.");
            }
            intakeHold=.55f;
        }
        float intakeHold;
        void AutomationTick(float dt)
        {
            intakeHold=Mathf.Max(0,intakeHold-dt);
            int lane=intakeHold<=0?game.TickIntake(dt):-1;
            if(lane>=0)
            {
                var batch=f.slots[lane].batch;
                yard.PourEffect(batch,batch.count,true);
                if((body.transform.position-yard.CellarMouth(lane)).sqrMagnitude<20) sound.Store();
            }
            int income=game.TickCourier(dt,courierPickup);
            if(income>0)
            {
                sound.Click();
                Notify("Kurier odebrał paczki z A    +"+income+" zł");
            }
            int hover=aim && aim.kind==Kind.Cellar?aim.index:-1;
            if(hover>=0 && Offering && game.PreviewDeposit()>0)
                hover=(int)(f.grip.Present?f.grip.stage:f.hand.stage);
            yard.UpdateCellar(hover);
        }
        System.Action courierPickup;

        void CellarHud(float cx,float cy)
        {
            int lane=aim.index, put=game.PreviewDeposit(), take=game.PreviewWithdrawal(lane);
            int dest=(int)(f.grip.Present?f.grip.stage:f.hand.stage);
            float x=cx-245,y=cy+46;
            float amount=(float)f.CellarCount/f.CellarLimit;
            Fill(x,y,490,163,dark);
            Fill(x,y,5,163,amount>=1?Models.Hex("FF8050"):yellow);
            Text(x+21,y+6,275,28,"Magazyn ziemniaków",19,cream,true);
            Text(x+290,y+6,180,28,f.CellarCount+" / "+f.CellarLimit,19,yellow,true,TextAnchor.MiddleRight);
            Fill(x+21,y+39,448,6,green);
            Fill(x+21,y+39,448*amount,6,yellow);
            for(int i=0;i<2;i++)
            {
                var batch=f.Cellar(i);
                Text(x+21+i*222,y+46,218,27,(lane==i?"›  ":"")+LaneName(i)+"   "+batch.count+
                    (batch.Empty?"":"   •   jakość "+batch.quality),14,i==lane?cream:muted,true);
            }
            string prompt=Offering?put>0?"E   Odłóż "+put+" szt.   →   "+LaneName(dest):CellarBlocked():
                take>0?"E   Nabierz "+take+" do wiadra":f.Cellar(lane).Empty?"Wyceluj w komorę z zapasem":"Podnieś wiadro";
            Text(x+21,y+74,455,28,prompt,17,yellow,true);
            string other=f.grip.Present?ClearToCatch?"LPM   Rzuć do komory":"LPM   Ziemniak się odbije":
                put>0?"Q   Odłóż jedną sztukę":game.PreviewWithdrawal(lane,true)>0 && !Offering?"Q   Wyjmij jedną sztukę":"";
            if(take>0 && Offering) other+="      R   Dobierz "+take;
            if(!f.grip.Present && put>0 && put<f.hand.count) other+="      W wiadrze zostanie "+(f.hand.count-put);
            Text(x+21,y+101,452,26,other,15,cream);
            string info=!f.owns[Farm.Intake]?"Podajnik do maszyn kupisz w sklepie":
                f.autoIntake?"F   Wyłącz podajnik do maszyn":"F   Włącz podajnik do maszyn";
            Text(x+21,y+129,455,26,info,14,muted);
        }
    }
}
