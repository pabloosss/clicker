using System;

namespace Potato
{
    public sealed partial class Farm
    {
        public bool autoWash, autoPack;
    }

    public sealed partial class Business
    {
        const float DockInterval = .7f;
        float dockDelay;
        bool preferWash;

        // B1 feeds the washer. A1 controls the finished-goods side of the line.
        public bool ToggleDock(int i)
        {
            if (i == 1 && f.owns[0]) f.autoWash = !f.autoWash;
            else if (i == 0 && f.owns[5]) f.autoPack = !f.autoPack;
            else return false;
            return true;
        }

        // At most one hand-off per frame, even when resuming after a long pause.
        // Return the bin that moved so that the world can show the correct transfer.
        public int TickDocks(float dt)
        {
            if (!(dt > 0)) return -1;
            dockDelay = Math.Max(0, dockDelay - dt);
            if (dockDelay > 0 || (!f.autoWash && !f.autoPack)) return -1;

            int moved = preferWash ? FeedWasher() : StorePacks();
            if (moved < 0) moved = preferWash ? StorePacks() : FeedWasher();
            if (moved >= 0)
            {
                dockDelay = DockInterval;
                preferWash = moved != 1;
            }
            return moved;
        }

        int FeedWasher()
        {
            if (!f.autoWash || !f.owns[0] || f.crate.stage != Stage.Raw || !Intact(f.crate)) return -1;
            Slot washer = f.slots[0];
            if (!washer.batch.Empty || washer.belt > 0) return -1;
            Move(ref f.crate, ref washer.batch, false);
            washer.elapsed = washer.belt = 0;
            return 1;
        }

        int StorePacks()
        {
            if (!f.autoPack || !f.owns[5]) return -1;
            Slot packer = f.slots[5];
            if (!packer.Ready(5) || packer.batch.done != 0 || packer.belt > 0) return -1;
            for (int i = 0; i < Farm.StockCount; i += 2)
            {
                if (!f.Stock(i).Empty) continue;
                Move(ref packer.batch, ref f.Bin(i), false);
                packer.elapsed = packer.belt = 0;
                return i;
            }
            return -1;
        }
    }
}
