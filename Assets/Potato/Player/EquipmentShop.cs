using UnityEngine;

namespace Potato
{
    public sealed partial class Ranch
    {
        static readonly string[] shopTabs={"Pole i zbiór","Produkcja","Rozbudowa","Automatyzacja"};
        static readonly int[][] catalog={
            new[]{Farm.Rake,Farm.Sprinkler,Farm.Land,Farm.Planter,Farm.Feeder,Farm.Worker},
            new[]{0,1,2,3,4,5},
            new[]{Farm.Triple,Farm.SiloII,Farm.SiloIII,Farm.Intake,Farm.Drive,Farm.Courier}
        };
        static readonly int[] controls={Farm.Planter,Farm.Feeder,Farm.Worker,Farm.Intake,0,5,Farm.Courier};
        int shopPage;

        void ShopItems(float x,float y)
        {
            for(int i=0;i<shopTabs.Length;i++)
                if(Button(x+180*i,y,174,42,shopTabs[i],true,shopPage==i)) { shopPage=i; sound.Click(); }
            y+=52;
            if(shopPage==3)
            {
                for(int i=0;i<controls.Length;i++) DeviceSwitch(controls[i],x,y+i*65);
                Text(x,y+456,717,28,"Wyłączone urządzenia zachowują zapasy. Pracę Mai wstrzymasz po prawej.",14,muted);
                return;
            }
            int[] ids=catalog[shopPage];
            for(int row=0;row<ids.Length;row++)
            {
                int i=ids[row];
                var d=rules.machines[i];
                float top=y+row*79;
                bool bought=f.owns[i];
                string need=game.MissingRequirement(i);
                bool busy=i<6&&!f.slots[i].batch.Empty;
                bool buy=!bought && !busy && need=="" && f.cash>=d.cost;
                Fill(x,top,714,73,ink);
                Fill(x,top,4,73,bought?green:buy?yellow:dark);
                Text(x+16,top+5,415,28,d.label,18,cream,true);
                string stats=i<6?(d.seconds/f.Power).ToString("0.#")+" s / partia":
                    i==Farm.Planter || i==Farm.Feeder || i==Farm.Courier?"co "+d.seconds.ToString("0.#")+" s":"";
                Text(x+394,top+6,133,26,stats,14,muted,true,TextAnchor.MiddleRight);
                Text(x+16,top+34,535,32,d.description,14,muted);
                string label=bought?"Kupiono":busy?"Zajęte":d.cost+" zł";
                if(Button(x+553,top+9,148,37,label,buy,true) && game.Purchase(i))
                {
                    sound.Store();
                    yard.Refresh(eye,0);
                    yard.UpdateCellar(-1);
                    yard.FieldMachinesView(0);
                    Notify("Kupiono   •   "+d.label);
                    Save(false);
                }
                string hint=bought?DeviceLabel(i):need!=""?need:f.cash<d.cost?"Brak "+(d.cost-f.cash)+" zł":"";
                Text(x+537,top+45,179,25,hint,13,bought?Models.Hex("ADFF99"):muted,true,TextAnchor.MiddleCenter);
            }
        }
        string DeviceLabel(int i)
        {
            switch(i)
            {
                case Farm.Planter: return !f.autoPlant?"Pauza":game.PlanterReady?"Włączona":"Brak środków lub miejsca";
                case Farm.Feeder: return !f.autoFeed?"Pauza":game.FeederReady?"Włączony":"Brak środków lub miejsca";
                case Farm.Worker: return f.workerToCellar?"Magazyn przy polu":"Skrzynia B1";
                case Farm.Intake: return f.autoIntake?"Włączony":"Pauza";
                case 0: return f.autoWash?"Pobiera z B1":"B1 wyłączona";
                case 5: return f.autoPack?"Odkłada na A":"Odbiór ręczny";
                case Farm.Courier: return !f.autoCourier?"Pauza":f.courierTimer==0?"Czeka na paczki":
                    "Odbiór za "+Mathf.CeilToInt(rules.machines[i].seconds-f.courierTimer)+" s";
                default: return "";
            }
        }
        void DeviceSwitch(int i,float x,float y)
        {
            string label=rules.machines[i].label;
            bool on=false;
            switch(i)
            {
                case Farm.Planter: on=f.autoPlant; break;
                case Farm.Feeder: on=f.autoFeed; break;
                case Farm.Worker: label="Maja   /   miejsce dostawy"; break;
                case Farm.Intake: on=f.autoIntake; break;
                case 0: label="Skrzynia B1 → myjka"; on=f.autoWash; break;
                case 5: label="Pakowarka → regał A"; on=f.autoPack; break;
                case Farm.Courier: label="Regał A → kurier"; on=f.autoCourier; break;
            }
            Fill(x,y,714,59,ink);
            Text(x+15,y+9,270,40,label,17,cream,true);
            Text(x+283,y+9,237,40,f.owns[i]?DeviceLabel(i):"Brak urządzenia",15,muted);
            string action=i==Farm.Worker?"Zmień cel":on?"Wstrzymaj":"Włącz";
            if(Button(x+542,y+10,159,39,f.owns[i]?action:"Kup sprzęt",true,f.owns[i]&&!on))
            {
                if(!f.owns[i]) shopPage=System.Array.FindIndex(catalog,ids=>System.Array.IndexOf(ids,i)>=0);
                else if(game.ToggleDevice(i)) Save(false);
                sound.Click();
            }
        }
    }
}
