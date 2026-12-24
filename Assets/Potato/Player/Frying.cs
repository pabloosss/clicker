using UnityEngine;

namespace Potato
{
    public sealed partial class Ranch
    {
        bool panFocus;
        float panZoom,panLeave,panDrag,panFov;
        bool scoop;
        void FollowPan()
        {
            homePosition=eye.transform.position; homeRotation=eye.transform.rotation;
            panFov=eye.fieldOfView;
            panFocus=true;
            panZoom=panLeave=panDrag=0;
            scoop=false;
            yard.PanPose(true,0,0);
        }
        void CancelPan()
        {
            if(!scoop) panLeave=.2f;
        }
        void WatchPan(float dt)
        {
            if(Input.GetMouseButtonDown(1) && panLeave<=0) CancelPan();
            panZoom+=dt;
            var slot=f.slots[3];
            if(panLeave<=0 && panZoom>.24f)
            {
                if((Input.GetKeyDown(KeyCode.E)||Input.GetMouseButtonDown(0)) && slot.elapsed>=2)
                {
                    if(game.UseStation(3))
                    {
                        panLeave=.49f;
                        scoop=true;
                        sound.Click();
                        Notify(f.hand.quality>=80?"Złociste chipsy!":f.hand.quality<50?"Przypalone chipsy":"Wyjęte zbyt wcześnie");
                    }
                }
                else
                {
                    panDrag=Mathf.Clamp(Input.GetAxisRaw("Mouse X")/(Mathf.Max(.001f,dt)*66f),-1,1);
                    // Agitation warms the batch faster, without narrowing the green window.
                    if(slot.elapsed<Farm.Perfect)
                        slot.elapsed=Mathf.Min(Farm.Perfect,slot.elapsed+Mathf.Abs(panDrag)*1.6f*dt);
                }
            }
            float blend=Mathf.SmoothStep(0,1,Mathf.Min(panZoom/.32f,panLeave>0?panLeave/.2f:1));
            Vector3 center=new Vector3(1,1.435f,5.94f);
            Vector3 end=center+new Vector3(0,.74f,-.59f);
            eye.transform.position=Vector3.Lerp(homePosition,end,blend);
            eye.transform.rotation=Quaternion.Slerp(homeRotation,Quaternion.LookRotation(center-end),blend);
            eye.fieldOfView=Mathf.Lerp(panFov,55,blend);
            float lift=scoop?Mathf.SmoothStep(0,1,(.49f-panLeave)/.18f):0;
            yard.PanPose(true,panDrag,lift);
            if(panLeave<=0) return;
            panLeave-=dt;
            if(panLeave>0) return;
            eye.transform.localPosition=Vector3.up*1.63f;
            eye.fieldOfView=panFov;
            Look();
            yard.PanPose(false,0,0);
            if(scoop) yard.EndScoop();
            yard.Animate(null,0,false);
            panFocus=scoop=false;
            aim=last=null;
            waitRelease=true;
        }

        void FryHud(float cx,float y)
        {
            float t=f.slots[3].elapsed;
            Color good=Models.Hex("8BDB71");
            bool ready=t>=Farm.Perfect && t<=Farm.Burn;
            string title=t<Farm.Perfect?"Jeszcze "+(Farm.Perfect-t).ToString("0.0")+" s":
                ready?"Złociste!   E / LPM   Wyjmij":"Przypalone   •   wyjmij z oleju";
            if(!panFocus && ready) title="Wróć do garnka i wyjmij chipsy!";
            Fill(cx-205,y,410,panFocus?100:67,dark);
            Text(cx-190,y+4,380,32,title,19,ready?good:cream,true,TextAnchor.MiddleCenter);
            Fill(cx-181,y+43,362,9,Models.Hex("C44832"));
            Fill(cx-181,y+43,181,9,yellow);
            Fill(cx,y+43,144.8f,9,good);
            Fill(cx-183+Mathf.Clamp(t,0,10)*36.2f,y+38,4,19,cream);
            if(panFocus)
                Text(cx-200,y+60,400,32,t<Farm.Perfect?"Poruszaj myszą na boki, żeby przyspieszyć":
                    "PPM / Esc    Odejdź od garnka",15,muted,true,TextAnchor.MiddleCenter);
        }
    }
}
