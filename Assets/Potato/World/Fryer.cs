using UnityEngine;
using static Potato.Models;

namespace Potato
{
    public sealed partial class Yard
    {
        readonly Transform[] foam=new Transform[24];
        readonly MeshRenderer[] oilHeat=new MeshRenderer[5];
        Transform strainer, panGrip;
        readonly Cargo.View scooped=new Cargo.View();
        float shake,basketHeight,panRoll;
        Vector3 FryCenter => new Vector3(1,1.43f,5.96f);

        void BuildFryer(Transform pan)
        {
            m.Box(pan,0,.056f,0,1.06f,.112f,.825f,Dark);
            m.Can(pan,0,.107f,0,.651f,.03f,"F26831");
            m.Can(pan,0,.249f,0,.738f,.253f,Tin);
            m.Can(pan,0,.371f,0,.755f,.027f,Milk);
            m.Can(pan,0,.389f,0,.695f,.017f,"E39727");
            for(int s=-1;s<=1;s+=2)
            {
                m.Box(pan,.423f*s,.299f,0,.15f,.055f,.098f,Dark);
                m.Box(pan,.44f*s,.303f,0,.075f,.068f,.105f,Pine);
            }
            for(int j=0;j<5;j++)
                oilHeat[j]=m.Box(pan,-.19f+.095f*j,.069f,-.421f,.07f,.022f,.016f,Gold).GetComponent<MeshRenderer>();
            strainer=m.Group(pan,"Koszyk",Vector3.zero);
            for(int i=0;i<16;i++)
            {
                var rail=m.Group(strainer,"Obręcz",Vector3.zero);
                rail.localRotation=Quaternion.Euler(0,22.5f*i,0);
                m.Box(rail,0,.037f,.302f,.122f,.016f,.012f,Milk);
                m.Box(rail,0,.014f,.301f,.008f,.051f,.008f,Tin);
            }
            for(int i=-5;i<=5;i++)
            {
                float half=Mathf.Sqrt(.297f*.297f-i*i*.0025f);
                m.Box(strainer,i*.05f,-.008f,0,.009f,.009f,half*2,Tin);
                m.Box(strainer,0,-.013f,i*.05f,half*2,.008f,.008f,Tin);
            }
            var handle=m.Group(strainer,"Rączka",Vector3.zero);
            handle.localRotation=Quaternion.Euler(0,-38,0);
            m.Box(handle,0,.068f,-.355f,.032f,.037f,.187f,Tin).localEulerAngles=Vector3.right*21;
            m.Box(handle,0,.105f,-.531f,.076f,.068f,.235f,Pine);
            m.Box(handle,0,.105f,-.453f,.081f,.073f,.019f,Gold);
            panGrip=m.Group(handle,"Chwyt",new Vector3(0,.115f,-.558f));
            m.Round(panGrip,0,.015f,0,.145f,.117f,.146f,"EEAB77");
            for(int i=0;i<4;i++) m.Round(panGrip,-.042f,.011f,.051f-.03f*i,.069f,.075f,.026f,"F3B77F");
            m.Box(panGrip,.067f,.018f,-.075f,.147f,.145f,.047f,Milk).localRotation=Quaternion.Euler(0,-38,0);
            m.Box(panGrip,.227f,.01f,-.258f,.139f,.139f,.45f,Pine).localRotation=Quaternion.Euler(0,-38,0);
            panGrip.gameObject.SetActive(false);
            for(int i=0;i<foam.Length;i++)
                foam[i]=m.Round(pan,0,0,0,.02f,.02f,.02f,i%3==0?"FFF2AB":"FFCC58");
        }
        public void PanPose(bool focus,float direction,float lift)
        {
            panGrip.gameObject.SetActive(focus);
            arms.gameObject.SetActive(!focus);
            shake=focus?Mathf.Lerp(shake,direction,.32f):0;
            basketHeight=lift*.22f;
            panRoll=-shake*9;
        }
        void FryVisual(float dt)
        {
            if(f.owns[3]) return;
            Slot pan=f.slots[3];
            bool hot=!pan.batch.Empty;
            float t=pan.elapsed;
            float side=shake*.091f;
            strainer.localPosition=new Vector3(side,.392f+basketHeight+Mathf.Abs(side)*.4f,0);
            strainer.localRotation=Quaternion.Euler(0,shake*9,panRoll);
            for(int i=0;i<5;i++)
            {
                string color=!hot || t<i+1?"6C5751":t>Farm.Burn?Red:t>=Farm.Perfect?"87DC76":Gold;
                oilHeat[i].sharedMaterial=m.Paint(color);
            }
            for(int j=0;j<foam.Length;j++)
            {
                var tr=foam[j];
                if(tr.gameObject.activeSelf!=hot) tr.gameObject.SetActive(hot);
                if(!hot) continue;
                float angle=j*2.39f+t*.3f;
                float p=Mathf.Repeat(Time.time*(2+j%3)+j*.17f,1);
                float r=.25f+.065f*Mathf.Sin(j*2.31f);
                tr.localPosition=new Vector3(Mathf.Cos(angle)*r,.4f+.042f*p,Mathf.Sin(angle)*r);
                tr.localScale=Vector3.one*(Mathf.Sin(Mathf.PI*p)*.035f);
            }
            cargo.Show(scooped,panGrip.gameObject.activeSelf && !hot && f.hand.stage==Stage.Fried?f.hand:default,
                root,FryCenter+Vector3.up*basketHeight);
            var view=hot?goods[3]:scooped;
            if(!view.shape) return;
            Transform batch=view.shape;
            float wobble=hot?.012f*Mathf.Sin(16*t):0;
            batch.position=FryCenter+new Vector3(side,wobble+basketHeight+Mathf.Abs(side)*.39f,0);
            batch.rotation=strainer.rotation;
            float pour=hot?Mathf.Clamp01(t/.34f):1;
            if(pour<1)
                batch.position=Vector3.Lerp(pail.position,batch.position,pour)+Vector3.up*(Mathf.Sin(pour*Mathf.PI)*.17f);
            // Concentric rings of 1, 6 and 13 stacks all fit inside the basket.
            bool outer=view.count>7;
            for(int i=0;i<view.count;i++)
            {
                var stack=batch.GetChild(i);
                int ring=i==0?0:i<7?1:2;
                float a=(ring==2?(i-7)*2*Mathf.PI/13f+.23f:(i-1)*Mathf.PI/3)+t*.14f+shake*.45f;
                float r=ring*(outer?.114f:.154f);
                stack.localScale=Vector3.one*(outer?.63f:.86f);
                stack.localPosition=new Vector3(Mathf.Cos(a)*r,.01f+Mathf.Sin(t*8+i)*.009f,Mathf.Sin(a)*r);
                stack.localRotation=Quaternion.Euler(Mathf.Sin(i+t*5)*9,20*i+t*12,shake*16);
            }
        }
        public void EndScoop()
        {
            packOrigin=FryCenter+Vector3.up*.22f;
            intoPail=true;
            passView=inHands;
            passTime=.37f;
        }
    }
}
