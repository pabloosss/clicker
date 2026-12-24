using System;

namespace Potato
{
    // One gesture finishes one portion. A key press is an alternative to mouse travel.
    public sealed class Stroke
    {
        public readonly int station;
        public float travel;
        public float cooldown;
        public Stroke(int index) { station=index; }
        public bool Step(float dt,float dx,float dy,bool held,bool tap,bool key)
        {
            cooldown=Math.Max(0,cooldown-dt);
            if(cooldown>0) return false;
            if(held)
            {
                float distance=station==0?Math.Abs(dx)+Math.Abs(dy):
                    station==1?Math.Abs(dy):station==4 || station==5?Math.Abs(dx):0;
                travel=Math.Min(1,travel+distance/(station==5?7f:station==1?4f:5f));
            }
            if(!key && !(station==2 && tap) && travel<1) return false;
            travel=0;
            cooldown=station==2?.115f:.145f;
            return true;
        }
    }
}
