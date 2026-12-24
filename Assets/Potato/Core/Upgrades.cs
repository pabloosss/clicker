using System;

namespace Potato
{
    public sealed partial class Farm
    {
        // IDs are append-only. The first nine belong to the original catalog.
        public const int Planter=9, Feeder=10, SiloII=11, SiloIII=12, Rake=13,
            Triple=14, Intake=15, Drive=16, Courier=17, EquipmentCount=18;
        public bool autoIntake, autoCourier, workerToCellar=true;
        public float intakeTimer, courierTimer;
        public int StrokeSize => owns[Triple]?3:1;
        public float Power => owns[Drive]?1.5f:1;
        public float BeltTime => owns[Drive]?.575f:1.15f;

        bool EquipmentValid() =>
            (!owns[SiloIII] || owns[SiloII]) && (!autoIntake || owns[Intake]) &&
            (!autoCourier || owns[Courier]) && (!autoPack || owns[5]) && (!autoWash || owns[0]) &&
            intakeTimer>=0 && intakeTimer<3600 && courierTimer>=0 && courierTimer<3600 &&
            FieldMachinesValid();
    }

    public sealed partial class Business
    {
        public string MissingRequirement(int id)
        {
            switch(id)
            {
                case Farm.SiloIII: if(!f.owns[Farm.SiloII]) return "Magazyn II"; break;
                case Farm.Intake: if(!f.owns[0] && !f.owns[1]) return "Myjka lub obieraczka"; break;
                case Farm.Drive: if(Array.IndexOf(f.owns,true,0,6)<0) return "Kup automat"; break;
            }
            return "";
        }

        public bool ToggleDevice(int id)
        {
            if(id<0 || id>=Farm.EquipmentCount || !f.owns[id]) return false;
            switch(id)
            {
                case Farm.Planter: f.autoPlant=!f.autoPlant; break;
                case Farm.Feeder: f.autoFeed=!f.autoFeed; break;
                case Farm.Intake: f.autoIntake=!f.autoIntake; break;
                case Farm.Courier: f.autoCourier=!f.autoCourier; break;
                case Farm.Worker: f.workerToCellar=!f.workerToCellar; break;
                case 0: return ToggleDock(1);
                case 5: return ToggleDock(0);
                default: return false;
            }
            return true;
        }

        // A belt entering the peeler has priority over loose washed stock.
        public int TickIntake(float dt)
        {
            if(!(dt>0) || !f.autoIntake || !f.owns[Farm.Intake]) return -1;
            f.intakeTimer=Math.Max(0,f.intakeTimer-dt);
            if(f.intakeTimer>0) return -1;
            for(int lane=0;lane<2;lane++)
            {
                if(FeedCellar(lane)<=0) continue;
                f.intakeTimer=rules.machines[Farm.Intake].seconds;
                return lane;
            }
            return -1;
        }

        // Start a collection window with the first package. Manual pickup cancels it.
        public int TickCourier(float dt,Action beforePickup=null)
        {
            if(!(dt>0) || !f.autoCourier || !f.owns[Farm.Courier]) return 0;
            if(DispatchQuote(out _)==0) { f.courierTimer=0; return 0; }
            f.courierTimer+=dt;
            if(f.courierTimer<rules.machines[Farm.Courier].seconds) return 0;
            beforePickup?.Invoke();
            return Dispatch();
        }

        public float SecondsLeft(int i) => Math.Max(0,rules.machines[i].seconds-f.slots[i].elapsed)/f.Power;
    }
}
