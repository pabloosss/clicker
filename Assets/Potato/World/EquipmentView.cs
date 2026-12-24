using UnityEngine;
using static Potato.Models;

namespace Potato
{
    public sealed partial class Yard
    {
        Transform rake,dispatchCart,sorter;
        readonly Transform[] guides=new Transform[6],driveWheels=new Transform[6],intakeLines=new Transform[2];
        readonly MeshRenderer[] gateLights=new MeshRenderer[2];
        MeshRenderer pickupBeacon;
        TextMesh dispatchText;
        int previousPickup=-2;
        float cartTime;

        void BuildExtras()
        {
            for(int i=0;i<6;i++)
            {
                if(i!=3)
                {
                    var jig=guides[i]=m.Group(tools[i],"Uchwyt potrójny",new Vector3(0,-.17f,-.661f));
                    m.Box(jig,0,0,0,.686f,.105f,.056f,Dark);
                    for(int j=-1;j<=1;j++)
                    {
                        m.Box(jig,j*.21f,.031f,-.028f,.131f,.09f,.055f,Gold);
                        m.Round(jig,j*.21f,.019f,-.061f,.037f,.037f,.023f,Tin);
                    }
                }
                var wheel=driveWheels[i]=m.Group(motors[i],"Napęd",new Vector3(.162f,.32f,-.61f));
                m.Round(wheel,0,0,0,.288f,.288f,.067f,Pine);
                for(int j=0;j<3;j++) m.Box(wheel,0,0,-.04f,.254f,.034f,.028f,Gold,j*60);
                m.Round(wheel,0,0,-.064f,.084f,.084f,.04f,Milk);
            }
            // Two suspended channels return the sorted crop to separate machines.
            sorter=m.Group(root,"Sortownik",Vector3.zero);
            for(int lane=0;lane<2;lane++)
            {
                var tr=intakeLines[lane]=m.Group(sorter,"Podajnik",Vector3.zero);
                Vector3 inlet=CellarMouth(lane);
                var exit=new Vector3(-5+lane*2,1.74f,5.92f);
                string color=lane==0?Gold:Blue;
                Vector3 Rail(float t) => Vector3.Lerp(inlet,exit,t)+Vector3.up*(Mathf.Sin(Mathf.PI*t)*1.24f-.156f);
                // Open rails let the player see the product move overhead.
                for(int j=0;j<12;j++)
                {
                    var a=Rail(j/12f);
                    var b=Rail((j+1)/12f);
                    var rail=m.Group(tr,"Rolki",(a+b)*.5f);
                    rail.rotation=Quaternion.LookRotation(b-a);
                    m.Box(rail,0,0,0,.382f,.048f,(b-a).magnitude+.023f,Tin);
                    for(int s=-1;s<=1;s+=2)
                        m.Box(rail,.197f*s,.049f,0,.039f,.088f,(b-a).magnitude+.04f,color);
                    m.Box(rail,0,.025f,0,.354f,.036f,.098f,Dark);
                }
                gateLights[lane]=m.Box(tr,exit.x,1.8f,5.57f,.36f,.061f,.044f,Gold).GetComponent<MeshRenderer>();
            }
            // A loading cart at the scales moves out along the dispatch lane.
            var van=dispatchCart=m.Group(root,"Wózek kuriera",Vector3.zero);
            m.Box(van,0,.34f,0,1.14f,.146f,1.178f,Dark);
            m.Box(van,0,.62f,.077f,1.116f,.524f,1.126f,Blue);
            m.Box(van,0,.906f,.077f,1.149f,.077f,1.149f,Gold);
            m.Box(van,0,.558f,-.508f,.955f,.251f,.046f,Pine);
            m.Sign(van,"KURIER",0,.558f,-.542f,.154f);
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=-1;j<=1;j+=2) m.Round(van,s*.55f,.192f,j*.393f,.146f,.377f,.377f,Dark);
                m.Box(van,s*.248f,1.12f,0,.458f,.365f,.727f,Oak);
                m.Box(van,s*.248f,1.128f,0,.075f,.374f,.734f,Milk);
                m.Box(van,s*.486f,1.147f,-.457f,.033f,.631f,.048f,Tin);
            }
            m.Box(van,0,1.476f,-.457f,1.11f,.304f,.077f,Dark);
            dispatchText=m.Sign(van,"",0,1.476f,-.508f,.132f,Gold);
            pickupBeacon=m.Can(van,0,1.698f,-.457f,.14f,.126f,Gold).GetComponent<MeshRenderer>();
        }

        public void MakeRake()
        {
            rake=m.Group(pail,"Zbierak",new Vector3(0,-.14f,.241f));
            m.Box(rake,0,0,0,.386f,.076f,.048f,Pine);
            for(int j=-3;j<=3;j++)
            {
                m.Box(rake,j*.053f,.013f,.069f,.019f,.019f,.15f,Tin);
                m.Box(rake,j*.053f,.031f,.147f,.019f,.055f,.025f,Gold);
            }
        }
        public void CourierDeparture()
        {
            ShowShipment();
            cartTime=4.8f;
        }
        void ExtrasView(float dt)
        {
            rake.gameObject.SetActive(f.owns[Farm.Rake]);
            sorter.gameObject.SetActive(f.owns[Farm.Intake]);
            for(int i=0;i<6;i++)
            {
                if(i!=3) guides[i].gameObject.SetActive(f.owns[Farm.Triple]);
                var drive=driveWheels[i];
                drive.gameObject.SetActive(f.owns[Farm.Drive]);
                if(!f.slots[i].batch.Empty && !f.slots[i].Ready(i)) drive.Rotate(0,0,dt*310);
                if(i>=2) continue;
                intakeLines[i].gameObject.SetActive(f.owns[i]);
                gateLights[i].sharedMaterial=m.Paint(!f.autoIntake?Red:f.intakeTimer>0?"90ED7D":Gold);
            }
            dispatchCart.gameObject.SetActive(f.owns[Farm.Courier]);
            if(!f.owns[Farm.Courier]) return;
            cartTime=Mathf.Max(0,cartTime-dt);
            float run=Mathf.SmoothStep(0,1,1-Mathf.Abs(cartTime-1.6f)/1.6f);
            dispatchCart.position=new Vector3(8.63f,0,3.83f+run*2.7f);
            pickupBeacon.sharedMaterial=m.Paint(cartTime>0 && Mathf.Sin(Time.time*16)>0?Milk:f.autoCourier?Gold:Red);
            int seconds=!f.autoCourier?-1:f.courierTimer==0?0:
                Mathf.CeilToInt(game.rules.machines[Farm.Courier].seconds-f.courierTimer);
            if(seconds==previousPickup) return;
            previousPickup=seconds;
            dispatchText.text=seconds<0?"PAUZA":seconds==0?"CZEKA":seconds+" s";
        }
    }
}
