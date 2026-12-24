using System;

namespace Potato
{
    // Geometry common to targeting, physical deliveries and the scene.
    public static class Handling
    {
        public const float Lip=.94f, BucketLip=.37f, Drag=.21f, Radius=.079f;
        public const float CellarX=-7.93f, CellarLip=1.08f;
        public static float CellarZ(int lane) => -2.72f+1.62f*lane;
        public static int CellarCrossing(float x0,float y0,float z0,float x1,float y1,float z1)
        {
            if(y0<=CellarLip || y1>CellarLip) return -1;
            float t=(CellarLip-y0)/(y1-y0);
            float x=x0+(x1-x0)*t,z=z0+(z1-z0)*t;
            if(Math.Abs(x-CellarX)>.57f) return -1;
            for(int i=0;i<2;i++) if(Math.Abs(z-CellarZ(i))<.645f) return i;
            return -1;
        }
        public static int FlightSteps(float distance,float step) =>
            (int)Math.Ceiling(Math.Max(.50f,Math.Min(.84f,distance/4.4f))/step);
        public static float X(int i) => i%2==0?6.55f:-6.55f;
        public static float Z(int i) => 4.52f-(i/2)*1.23f;
        public static string BinName(int i) => Names[i];
        static readonly string[] Names={"A1","B1","A2","B2","A3","B3"};

        public static int Crossing(float x0,float y0,float z0,float x1,float y1,float z1)
        {
            if(y0<=Lip || y1>Lip) return -1;
            float t=(y0-Lip)/(y0-y1);
            float x=x0+(x1-x0)*t,z=z0+(z1-z0)*t;
            for(int i=0;i<Farm.StockCount;i++)
                if(Math.Abs(x-X(i))<=.435f && Math.Abs(z-Z(i))<=.46f) return i;
            return -1;
        }

        // Semi-implicit Euler with linear damping, identical step count on all frame rates.
        public static float LaunchSpeed(float distance,float acceleration,float drag,float step,int steps)
        {
            float decay=Math.Max(0,1-step*drag);
            float displacement=0,gravitySpeed=0,multiplier=1,contribution=0;
            for(int i=0;i<steps;i++)
            {
                multiplier*=decay;
                contribution+=multiplier*step;
                gravitySpeed=(gravitySpeed+acceleration*step)*decay;
                displacement+=gravitySpeed*step;
            }
            return (distance-displacement)/Math.Max(.0001f,contribution);
        }
    }

    public sealed partial class Business
    {
        // Only redirect within the bank the player is actually looking at.
        public int DepositDestination(int aim,bool one=false)
        {
            if(!f.IsBin(aim)) return -1;
            if(CanDeposit(aim,one)) return aim;
            for(int offset=2;offset<=4;offset+=2)
            {
                int i=(aim+offset)%Farm.StockCount;
                if(CanDeposit(i,one)) return i;
            }
            return -1;
        }
    }
}
