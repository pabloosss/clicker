using System;

namespace Potato
{
    public sealed partial class Farm
    {
        public bool autoPlant, autoFeed;
        // A fraction of the working cycle. Pausing an upgrade doesn't lose elapsed time.
        public float plantCycle, feedCycle;

        public bool FieldMachinesValid() =>
            plantCycle >= 0 && plantCycle < 1 && feedCycle >= 0 && feedCycle < 1 &&
            (!autoPlant || owns[Planter]) && (!autoFeed || owns[Feeder]);
    }

    public sealed partial class Business
    {
        // Animation events are only valid for the current tick. The completed action
        // lives on the plot, so loading a game never replays a payment.
        internal int plantedBed = -1, fedBed = -1;
        internal bool tilling;
        const int HarvestReserve = 6;
        internal bool PlanterReady => f.cash >= HarvestReserve + 2 && f.CellarLimit - f.CellarCount >= 4;
        internal bool FeederReady => f.cash >= HarvestReserve + 1 && f.CellarLimit - f.CellarCount >= 5;

        public void TickFieldMachines(float dt, int workingBed)
        {
            plantedBed = fedBed = -1;
            if (!(dt > 0) || float.IsInfinity(dt)) return;

            // Fertilize the crop closest to harvest first, without racing a manual gesture.
            if (f.autoFeed && f.owns[Farm.Feeder] && FeederReady)
            {
                int next = -1;
                for (int i = 0; i < f.Area; i++)
                {
                    Plot p = f.plots[i];
                    if (i == workingBed || p.soil != Soil.Wet || p.enriched) continue;
                    if (next < 0 || p.growth > f.plots[next].growth) next = i;
                }
                if (next >= 0 && Cycle(ref f.feedCycle, dt, Farm.Feeder) && Field(next))
                    fedBed = next;
            }

            // Check the budget again after the feeder's payment. Finish dug beds before
            // opening a new row and leave watering to the player, worker or sprinklers.
            if (!f.autoPlant || !f.owns[Farm.Planter] || !PlanterReady) return;
            int bed = -1;
            for (int i = 0; i < f.Area; i++)
            {
                if (i == workingBed) continue;
                Soil soil = f.plots[i].soil;
                if (soil == Soil.Dug) { bed = i; break; }
                if (bed < 0 && soil == Soil.Grass) bed = i;
            }
            if (bed < 0 || !Cycle(ref f.plantCycle, dt, Farm.Planter)) return;
            tilling = f.plots[bed].soil == Soil.Grass;
            if (Field(bed)) plantedBed = bed;
        }

        bool Cycle(ref float progress, float dt, int machine)
        {
            // Complete at most one action per frame, even after a long interruption.
            progress += Math.Min(1, dt / rules.machines[machine].seconds);
            if (progress < .999999f) return false;
            progress = Math.Max(0, progress - 1);
            return true;
        }
    }
}
