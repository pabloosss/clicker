using System;

namespace Potato
{
    // Gestures use relative mouse travel. One action advances one item in Business.
    // Keep motion and short taps during tool recovery rather than swallowing fast input.
    public sealed class Stroke
    {
        public readonly int station;
        public float travel { get; private set; }
        public float x { get; private set; }
        public float y { get; private set; }
        public int saltDirection { get; private set; }
        public bool pressed { get; private set; }
        public bool hot => station==5 && travel>=1;
        public bool hit { get; private set; }
        float recovery, distance, knifeDelay=.35f;
        int pending;
        bool wasHeld;
        const float HeatTime=.22f;

        public Stroke(int index) { station=index; }

        public bool Step(float dt,float dx,float dy,bool held,bool tap,bool key)
        {
            recovery=Math.Max(0,recovery-dt);
            hit=false;
            pressed=held;
            if(key) Queue();
            switch(station)
            {
                case 0:
                    // Scrub along any line or circle. Small changes of direction count.
                    if(held)
                    {
                        x=Clamp(x+dx*.3f,-1,1);
                        y=Clamp(y+dy*.3f,-1,1);
                        distance+=(float)Math.Sqrt(dx*dx+dy*dy);
                    }
                    Advance(5f);
                    break;
                case 1:
                    // Pull with the grain. A lift of the mouse doesn't undo a completed strip.
                    if(held)
                    {
                        if(Math.Abs(dy)>.02f) y=Math.Sign(dy);
                        distance+=Math.Abs(dy);
                    }
                    Advance(3.8f);
                    break;
                case 2:
                    // A tap cuts once. Keeping the knife down starts a slower, regular cadence.
                    if(tap) Queue();
                    if(tap || !held) knifeDelay=.35f;
                    else
                    {
                        knifeDelay-=dt;
                        if(knifeDelay<=0) { Queue(); knifeDelay=.265f; }
                    }
                    break;
                case 4:
                    // A full shake knocks out one dose, then the shaker must change direction.
                    if(held && dx!=0)
                    {
                        if(saltDirection==0 && Math.Abs(dx)>.03f) saltDirection=Math.Sign(dx);
                        distance=Clamp(distance+dx*saltDirection,0,3.2f);
                        travel=distance/3.2f;
                        x=saltDirection*(travel*2-1);
                        if(travel>=1)
                        {
                            Queue();
                            distance=travel=0;
                            saltDirection=-saltDirection;
                        }
                    }
                    break;
                case 5:
                    // Close the jaws, wait for the lamp, release. No penalty for holding too long.
                    if(held) travel=Clamp(travel+dt/HeatTime,0,1);
                    if(wasHeld && !held && hot) { Queue(); travel=0; }
                    break;
            }
            wasHeld=held;
            if(pending==0 || recovery>0) return false;
            pending--;
            hit=true;
            recovery=station==2?.128f:.16f;
            if(key) { travel=distance=0; }
            return true;
        }

        void Queue() { pending=Math.Min(2,pending+1); }
        void Advance(float goal)
        {
            // Cap overshoot to avoid processing a whole row on one high-DPI flick.
            if(distance>=goal)
            {
                Queue();
                distance=Math.Min(distance-goal,goal*.55f);
            }
            travel=distance/goal;
        }
        static float Clamp(float v,float min,float max) => Math.Max(min,Math.Min(max,v));
    }
}
