using UnityEngine;
using static Potato.Models;

namespace Potato
{
    public sealed partial class Yard
    {
        readonly Batch[] freight=new Batch[4];
        readonly Cargo.View[] parcels=System.Array.ConvertAll(new int[4],_=>new Cargo.View());
        readonly float[] travelTime=new float[4];
        Vector3 counterOrigin;
        Transform scaleNeedle;
        TextMesh receipt;
        int previousAmount=-1,previousCount=-1;
        float stamp;

        void MarketDetails()
        {
            // Short roller ramp along the back of the A bins, terminating at the scale.
            m.Box(set,7.23f,.914f,3.15f,.34f,.074f,3.27f,Dark);
            for(int j=0;j<21;j++) m.Box(set,7.23f,.964f,1.61f+j*.153f,.34f,.048f,.09f,Tin);
            for(int i=-1;i<=1;i+=2)
            {
                m.Box(set,7.23f+.168f*i,.988f,3.15f,.031f,.092f,3.29f,Gold);
                m.Box(set,7.23f,.45f,3.15f+i*1.52f,.25f,.9f,.096f,Wood);
            }
            m.Box(set,7.69f,.958f,1.58f,.91f,.074f,.35f,Dark);
            for(int j=0;j<6;j++) m.Box(set,7.32f+j*.15f,1.005f,1.58f,.088f,.031f,.33f,Tin);
            Wall(7.23f,.5f,3.15f,.37f,1,3.34f);
            Wall(7.69f,.5f,1.58f,.91f,1,.35f);
            var board=m.Group(set,"Wydanie",new Vector3(8.13f,.408f,1.75f));
            board.localEulerAngles=Vector3.up*90;
            m.Box(board,0,-.224f,-.025f,1.97f,.26f,.052f,Pine);
            receipt=m.Sign(board,"",0,-.224f,-.06f,.132f);
            var gauge=m.Group(root,"Waga",new Vector3(8.35f,1.118f,2.16f));
            gauge.localEulerAngles=Vector3.up*90;
            m.Round(gauge,0,0,0,.24f,.24f,.05f,Milk);
            scaleNeedle=m.Group(gauge,"Wskazówka",new Vector3(0,0,-.033f));
            m.Box(scaleNeedle,0,.048f,0,.013f,.097f,.015f,Red);
        }
        public void ShowShipment()
        {
            for(int i=0;i<3;i++)
            {
                Batch lot=f.Stock(i*2);
                if(lot.Empty || lot.stage!=Stage.Packed || lot.done!=0) continue;
                freight[i]=lot;
                travelTime[i]=.001f;
            }
        }
        public void ShowSale(Batch batch)
        {
            freight[3]=batch;
            counterOrigin=pail.position;
            travelTime[3]=.001f;
        }
        void DeliveryVisual(float dt)
        {
            var end=new Vector3(8.63f,1.24f,2.16f);
            stamp=Mathf.Max(0,stamp-dt);
            int amount=game.DispatchQuote(out int count);
            if(amount!=previousAmount || count!=previousCount)
            {
                previousAmount=amount; previousCount=count;
                receipt.text=count==0?"MAGAZYN A   /   BRAK PACZEK":"A    "+count+" szt.    +"+amount+" zł";
            }
            for(int j=0;j<4;j++)
            {
                if(travelTime[j]<=0) continue;
                travelTime[j]+=dt;
                float t=travelTime[j];
                Vector3 p;
                if(j==3)
                {
                    float u=Mathf.Clamp01(t/.34f);
                    p=Vector3.Lerp(counterOrigin,end,u)+Vector3.up*(Mathf.Sin(Mathf.PI*u)*.27f);
                    t-=.34f;
                }
                else
                {
                    Vector3 start=mouths[2*j],mid=new Vector3(7.23f,1.035f,start.z),edge=new Vector3(7.23f,1.035f,1.58f);
                    float u=Mathf.Clamp01(t/.27f),length=Vector3.Distance(mid,edge)/3.35f;
                    p=Vector3.Lerp(start,mid,u)+Vector3.up*(Mathf.Sin(u*Mathf.PI)*.21f);
                    if(t>.27f) p=Vector3.Lerp(mid,edge,Mathf.Clamp01((t-.27f)/length));
                    t-=length+.27f;
                    if(t>0) p=Vector3.Lerp(edge,end,t/.38f);
                    t-=.38f;
                }
                if(t>=0 && t<dt) stamp=.35f;
                if(t>.34f)
                {
                    travelTime[j]=0;
                    freight[j]=default;
                }
                cargo.Show(parcels[j],freight[j],root,p,.81f);
                if(j==3 && !freight[j].Empty && freight[j].stage==Stage.Raw)
                    DisplayBatch(freight[j],root,p+Vector3.up*.067f);
            }
            scaleNeedle.localEulerAngles=Vector3.forward*(50-100*Mathf.Sin(stamp*8.98f));
        }
    }
}
