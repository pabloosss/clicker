using UnityEngine;
using static Potato.Models;

namespace Potato
{
    public sealed partial class Yard
    {
        readonly Transform[] utensils=new Transform[6], portions=new Transform[5], wraps=new Transform[5];
        readonly Transform[] flecks=new Transform[14];
        readonly MeshRenderer[] chipColors=new MeshRenderer[5], fleckColors=new MeshRenderer[14];
        readonly Transform[] groundBits=new Transform[16];
        readonly Vector3[] spray=new Vector3[16];
        readonly Transform[] surfaces=new Transform[6], cues=new Transform[5], saltDots=new Transform[5];
        readonly Transform[,] slices=new Transform[5,5];
        readonly Transform[] grime=new Transform[21], sleeves=new Transform[5];
        readonly Transform[] benchAttachments=new Transform[6];
        int rowStart,rowCount;
        float incoming;
        Transform bench,toolHand,stream;
        MeshRenderer heater;
        Stroke gesture;
        int workIndex=-1;
        float pulse;
        public float BenchFocus { private get; set; }
        Vector3 burstOrigin;
        float burstTime;
        public void DirtBurst(int i)
        {
            burstOrigin=beds[i].transform.position+Vector3.up*.16f;
            burstTime=.6f;
            for(int j=0;j<groundBits.Length;j++)
            {
                float angle=j*2.39f, speed=.55f+(j%4)*.36f;
                spray[j]=new Vector3(Mathf.Cos(angle)*speed,1.25f+(j%5)*.32f,Mathf.Sin(angle)*speed);
            }
        }
        void AnimateDirt(float dt)
        {
            if(burstTime<=0) return;
            burstTime-=dt;
            float t=.6f-burstTime;
            for(int i=0;i<groundBits.Length;i++)
            {
                var tr=groundBits[i];
                Vector3 p=burstOrigin+spray[i]*t-Vector3.up*(4.9f*t*t);
                tr.gameObject.SetActive(p.y>.2f && burstTime>0);
                tr.position=p;
                tr.Rotate(9,11,0);
            }
        }
        void BuildBench()
        {
            for(int i=0;i<groundBits.Length;i++)
            {
                var tr=groundBits[i]=m.Round(root,0,0,0,.074f,.048f,.066f,i%2==0?"755135":"503122");
                tr.gameObject.SetActive(false);
            }
            bench=m.Group(root,"Praca ręczna",Vector3.zero);
            toolHand=m.Group(bench,"Uchwyt",Vector3.zero);
            BuildTools();
            BuildSurfaces();
            BuildFood();
            for(int j=0;j<flecks.Length;j++)
            {
                var tr=flecks[j]=m.Box(bench,0,0,0,.012f,.011f,.013f,Milk);
                fleckColors[j]=tr.GetComponent<MeshRenderer>();
            }
            bench.gameObject.SetActive(false);
        }

        void BuildTools()
        {
            // Each tool meets the hand at the same grip point. The origin is its contact edge.
            var grip=m.Group(toolHand,"Prawa dłoń",new Vector3(.134f,.064f,0));
            m.Round(grip,0,.023f,0,.146f,.11f,.141f,"E9A270");
            m.Box(grip,.269f,.055f,-.062f,.475f,.136f,.147f,Pine).localEulerAngles=Vector3.up*15;
            m.Box(grip,.083f,.043f,-.016f,.054f,.142f,.154f,Milk).localEulerAngles=Vector3.up*15;
            for(int i=0;i<4;i++) m.Round(grip,-.048f+i*.03f,0,.051f,.035f,.084f,.048f,"F5BA86");
            m.Round(grip,-.044f,.054f,-.025f,.075f,.058f,.077f,"F7B889");
            for(int i=0;i<6;i++) utensils[i]=m.Group(toolHand,"Narzędzie",Vector3.zero);
            var brush=utensils[0];
            m.Box(brush,0,.048f,0,.148f,.041f,.097f,Oak);
            m.Box(brush,.108f,.055f,0,.15f,.031f,.048f,Wood);
            for(int j=-3;j<=3;j++) m.Box(brush,j*.019f,.014f,0,.014f,.033f,.085f,Milk);
            var peeler=utensils[1];
            m.Box(peeler,0,.008f,0,.023f,.015f,.123f,"CAE4EA");
            for(int s=-1;s<=1;s+=2)
                m.Box(peeler,.044f,.032f,.037f*s,.123f,.019f,.016f,Blue).localRotation=
                    Quaternion.Euler(0,22*s,22);
            m.Box(peeler,.137f,.061f,0,.128f,.042f,.048f,Blue);
            var knife=utensils[2];
            m.Box(knife,-.033f,.038f,0,.238f,.071f,.015f,"A5CBD3");
            m.Box(knife,-.033f,.004f,0,.236f,.009f,.016f,Milk);
            m.Box(knife,.134f,.064f,0,.133f,.045f,.041f,Wood);
            m.Box(knife,.074f,.046f,0,.015f,.086f,.05f,Dark);
            var salt=utensils[4];
            m.Can(salt,0,.08f,0,.101f,.154f,Milk);
            m.Can(salt,0,.008f,0,.104f,.024f,Blue);
            m.Can(salt,0,.128f,0,.105f,.02f,Red);
            m.Box(salt,.073f,.069f,0,.091f,.035f,.052f,Blue);
            var seal=utensils[5];
            m.Box(seal,0,.025f,0,.18f,.049f,.052f,Pine);
            m.Box(seal,0,.003f,0,.162f,.009f,.049f,"DF8343");
            m.Box(seal,.116f,.047f,0,.13f,.043f,.041f,Dark);
            heater=m.Box(seal,0,.052f,0,.127f,.007f,.021f,Gold).GetComponent<MeshRenderer>();
            // An attachment for each tool spans the three working positions.
            for(int i=0;i<utensils.Length;i++)
            {
                if(i==3) continue;
                var rail=benchAttachments[i]=m.Group(utensils[i],"Głowica potrójna",Vector3.zero);
                m.Box(rail,0,.048f,0,.414f,.022f,.027f,Tin);
                for(int side=-1;side<=1;side+=2)
                {
                    float x=side*.194f;
                    if(i==0)
                    {
                        m.Box(rail,x,.046f,0,.144f,.038f,.092f,Oak);
                        for(int j=-2;j<=2;j++) m.Box(rail,x+j*.027f,.013f,0,.02f,.032f,.085f,Milk);
                    }
                    else if(i==1)
                    {
                        m.Box(rail,x,.034f,0,.022f,.042f,.025f,Blue);
                        m.Box(rail,x,.01f,0,.029f,.014f,.12f,Milk);
                    }
                    else if(i==2)
                    {
                        m.Box(rail,x,.04f,0,.189f,.072f,.016f,Tin);
                        m.Box(rail,x,.005f,0,.189f,.01f,.018f,Milk);
                    }
                    else if(i==4)
                    {
                        m.Can(rail,x,.058f,0,.08f,.106f,Milk);
                        m.Can(rail,x,.012f,0,.082f,.025f,Blue);
                    }
                    else
                    {
                        m.Box(rail,x,.026f,0,.175f,.048f,.05f,Pine);
                        m.Box(rail,x,.004f,0,.167f,.008f,.045f,Gold);
                    }
                }
            }
        }

        void BuildSurfaces()
        {
            for(int i=0;i<6;i++) surfaces[i]=m.Group(bench,"Podłoże",Vector3.zero);
            stream=m.Can(surfaces[0],-.42f,.245f,.043f,.027f,.505f,"81DBE4");
            for(int s=-1;s<=1;s+=2)
            {
                m.Box(surfaces[0],s*.555f,0,0,.034f,.064f,.72f,"D5E4E2");
                m.Box(surfaces[0],0,0,s*.341f,1.10f,.064f,.034f,"D5E4E2");
            }
            for(int i=1;i<=2;i++)
            {
                var board=surfaces[i];
                m.Box(board,0,-.045f,0,1.23f,.089f,.69f,Wood);
                for(int j=-3;j<=3;j++) m.Box(board,0,-.007f,j*.095f,1.215f,.014f,.0945f,
                    j%2==0?"E5AD6A":"EDBA7D");
                for(int s=-1;s<=1;s+=2) m.Box(board,.56f*s,.002f,0,.009f,.004f,.656f,"BD7746");
                m.Box(board,0,.002f,.273f,1.12f,.004f,.008f,"BD7746");
                m.Box(board,0,.002f,-.273f,1.12f,.004f,.008f,"BD7746");
            }
            var tray=surfaces[4];
            m.Box(tray,0,-.016f,0,1.064f,.032f,.48f,"3A5A63");
            m.Box(tray,0,-.004f,0,1.03f,.012f,.46f,"EBCC95");
            for(int s=-1;s<=1;s+=2) m.Box(tray,0,.017f,s*.233f,1.067f,.044f,.022f,"648992");
            var deck=surfaces[5];
            m.Box(deck,0,-.046f,0,1.255f,.089f,.57f,Blue);
            m.Box(deck,0,-.008f,0,1.212f,.016f,.525f,"304849");
            m.Box(deck,0,.006f,.1f,1.11f,.012f,.05f,"97ADB5");
            for(int i=0;i<5;i++)
            {
                var mark=cues[i]=m.Group(bench,"Pozycja",Vector3.zero);
                m.Box(mark,0,0,0,.116f,.009f,.014f,Gold);
                m.Box(mark,-.058f,0,.012f,.012f,.009f,.038f,Gold);
                m.Box(mark,.058f,0,.012f,.012f,.009f,.038f,Gold);
            }
        }

        void BuildFood()
        {
            for(int j=0;j<grime.Length;j++)
                grime[j]=m.Round(bench,0,0,0,.031f,.014f,.023f,"80442C");
            for(int i=0;i<5;i++)
            {
                var pile=portions[i]=m.Group(bench,"Plastry",Vector3.zero);
                for(int j=0;j<5;j++)
                {
                    var slice=slices[i,j]=m.Round(pile,0,.012f*j,0,.137f,.017f,.123f,Gold);
                    if(j==4) chipColors[i]=slice.GetComponent<MeshRenderer>();
                }
                var dots=saltDots[i]=m.Group(pile,"Sól",Vector3.zero);
                for(int j=0;j<9;j++)
                    m.Box(dots,.045f*Mathf.Cos(j*2.39f),.083f,.064f*Mathf.Sin(j*2.39f),
                          .008f,.009f,.008f,Milk);
                var foil=sleeves[i]=m.Group(bench,"Folia",Vector3.zero);
                m.Box(foil,0,.005f,0,.171f,.01f,.23f,Red);
                m.Box(foil,0,.011f,0,.151f,.005f,.2f,"DAE3DD");
                m.Box(foil,0,.014f,-.11f,.173f,.01f,.016f,Gold);
                var bag=wraps[i]=m.Group(bench,"Torebka",Vector3.zero);
                m.Round(bag,0,.034f,0,.18f,.087f,.255f,Red);
                m.Box(bag,0,.016f,0,.156f,.026f,.224f,Red);
                for(int side=-1;side<=1;side+=2)
                    m.Box(bag,0,.016f,.11f*side,.167f,.013f,.024f,Gold);
                m.Round(bag,0,.074f,0,.113f,.018f,.119f,Gold);
                m.Sign(bag,"PYRA",0,.086f,0,.037f,Dark).transform.localEulerAngles=Vector3.right*90;
            }
        }

        public void CloseBench()
        {
            workIndex=-1;
            gesture=null;
            bench.gameObject.SetActive(false);
            arms.gameObject.SetActive(true);
        }
        public void OpenBench(int i)
        {
            workIndex=i;
            BenchFocus=0;
            pulse=0;
            gesture=null;
            arms.gameObject.SetActive(false);
            bench.gameObject.SetActive(true);
            bench.position=new Vector3(-5+2*i,i==0?1.137f:i==4?1.267f:i==5?1.397f:1.20f,5.92f);
            for(int j=0;j<6;j++)
            {
                utensils[j].gameObject.SetActive(j==i);
                surfaces[j].gameObject.SetActive(j==i);
            }
            for(int j=0;j<5;j++)
            {
                var paint=m.Paint(i==2?"FFE5A4":Gold);
                for(int n=0;n<5;n++) slices[j,n].GetComponent<MeshRenderer>().sharedMaterial=paint;
            }
            SetRow(f.hand.done);
            incoming=0;
            toolHand.localPosition=new Vector3(f.StrokeSize>1?0:RowX(f.hand.done-rowStart),.18f,0);
        }

        // All counters in the simulation refer to the full batch. The five tray
        // positions are a moving window, including after loading a partial save.
        void SetRow(int first)
        {
            bool triple=f.StrokeSize>1;
            rowStart=triple?first:first/portions.Length*portions.Length;
            rowCount=Mathf.Min(triple?f.StrokeSize:portions.Length,f.hand.count-rowStart);
            var extension=benchAttachments[workIndex];
            extension.gameObject.SetActive(triple && rowCount>1);
            extension.localScale=new Vector3(rowCount==2?.59f:1,1,1);
            incoming=1;
        }
        float RowX(int i) => (i-(rowCount-1)*.5f)*.194f;
        public void MoveTool(Stroke input,bool hit,float dt)
        {
            gesture=input;
            if(hit && f.hand.done>=rowStart+rowCount) SetRow(f.hand.done);
            pulse=hit?1:Mathf.Max(0,pulse-dt*5.8f);
        }
        public Vector3 BenchPosition => bench.position;

        Vector3 FeedPoint(int i, Vector3 onBoard)
        {
            float t=Mathf.Clamp01(BenchFocus*1.17f-i*.04f);
            onBoard+=new Vector3(0,.034f*Mathf.Sin(incoming*Mathf.PI),.085f*incoming);
            if(t>=1) return onBoard;
            Vector3 from=bench.InverseTransformPoint(pail.TransformPoint(Cargo.PailPoint(rowStart+i)));
            return Vector3.Lerp(from,onBoard,t)+Vector3.up*(.15f*Mathf.Sin(Mathf.PI*t));
        }

        void DrawBench()
        {
            Batch b=f.hand;
            int k=workIndex;
            bool complete=(int)b.stage!=k;
            int totalDone=complete?b.count:b.done;
            if(!complete && totalDone>=rowStart+rowCount && pulse<=.42f) SetRow(totalDone);
            incoming=Mathf.Max(0,incoming-Time.deltaTime*9);
            int done=Mathf.Clamp(totalDone-rowStart,0,rowCount);
            int index=Mathf.Clamp(done-(pulse>.42f?1:0),0,rowCount-1);
            float progress=gesture?.travel??0;
            float kick=Mathf.Sin(pulse*Mathf.PI);
            toolHand.gameObject.SetActive(BenchFocus>.23f);
            MoveUtensil(index,progress,kick);

            // Preserve each object's identity until slicing, including the rows
            // outside the current close-up. The pail itself is hidden in this view.
            if(b.stage<=Stage.Peeled)
            {
                for(int n=0;n<b.count;n++)
                {
                    if(n>=rowStart && n<rowStart+rowCount) continue;
                    Tuber t=b.items[n];
                    if(n<b.done) t.stage++;
                    if(t.stage>Stage.Peeled) continue;
                    var bulb=Resolve(t);
                    if(bulb.free) Park(bulb);
                    bulb.flight=0;
                    if(bulb.model.gameObject.activeSelf) bulb.model.gameObject.SetActive(false);
                }
            }
            for(int i=0;i<portions.Length;i++)
            {
                bool active=i<rowCount;
                bool chips=active&&(k==2 && i<done || k==4 || k==5 && i>=done);
                bool packed=active && k==5 && i<done;
                float fly=i>=done-f.StrokeSize && i<done?kick:0;
                portions[i].gameObject.SetActive(chips);
                wraps[i].gameObject.SetActive(packed);
                sleeves[i].gameObject.SetActive(k==5 && active && !packed);
                sleeves[i].localPosition=new Vector3(RowX(i),.006f,0);
                cues[i].gameObject.SetActive(active && i>=done && i<done+f.StrokeSize);
                cues[i].localPosition=new Vector3(RowX(i),.012f,-.179f);
                if(chips) ArrangeSlices(i,done,fly);
                if(packed)
                {
                    wraps[i].localPosition=FeedPoint(i,new Vector3(RowX(i),.006f+.026f*fly,0));
                    wraps[i].localScale=new Vector3(1,1+.24f*fly,1);
                }
                if(active && !packed && !chips && b.stage<=Stage.Peeled)
                {
                    Tuber t=b.items[rowStart+i];
                    if(!complete && i<done) t.stage++;
                    Vector3 center=new Vector3(RowX(i),.077f+.016f*fly,0);
                    float roll=i>=done && i<done+f.StrokeSize?progress*(k==0?140:32):0;
                    Place(t,bench.TransformPoint(FeedPoint(i,center)),Quaternion.Euler(roll,15*(t.id%3-1),5*fly),
                        Mathf.Lerp(PailScale,1,BenchFocus));
                }
            }
            for(int j=0;j<grime.Length;j++)
            {
                int slot=done+j/7;
                bool show=k==0 && BenchFocus>.97f && slot<rowCount && j/7<f.StrokeSize && (j%7+1)>7*progress;
                grime[j].gameObject.SetActive(show);
                if(!show) continue;
                float angle=j*2.39f;
                grime[j].localPosition=new Vector3(RowX(slot)+.051f*Mathf.Sin(angle),.133f,.043f*Mathf.Cos(angle));
            }
            Scatter(k,done,kick);
        }

        void MoveUtensil(int i,float progress,float kick)
        {
            float x=f.StrokeSize>1?0:RowX(i), z=0, h, roll=0, yaw=28;
            bool active=gesture!=null && gesture.pressed;
            switch(workIndex)
            {
                case 0:
                    x+=(gesture?.x??0)*.051f;
                    z=(gesture?.y??0)*.045f;
                    h=active?.129f:.161f;
                    roll=kick*11;
                    break;
                case 1:
                    float direction=gesture==null || gesture.y==0?1:gesture.y;
                    z=(progress-.5f)*.132f*direction;
                    if(pulse>.42f) z=.07f*direction;
                    yaw=0;
                    h=.146f-z*z*6f+kick*.027f;
                    break;
                case 2:
                    yaw=38;
                    h=.201f-.193f*Mathf.SmoothStep(0,1,pulse*1.52f);
                    roll=7*(1-pulse);
                    break;
                case 4:
                    h=.235f+.038f*kick;
                    roll=-24*(gesture?.x??0);
                    x+=(gesture?.x??0)*.034f;
                    break;
                default:
                    yaw=0;
                    h=.155f-.123f*Mathf.Clamp01(2*progress+pulse*1.5f);
                    heater.sharedMaterial=m.Paint(progress>=1 || pulse>0?"8DF486":Gold);
                    z=.10f;
                    break;
            }
            // The cutting edge touches the board on the same frame the potato turns to slices.
            if(f.StrokeSize>1) { yaw=0; roll*=.14f; }
            Vector3 target=new Vector3(x,h,z);
            float follow=1-Mathf.Exp(-32*Time.deltaTime);
            toolHand.localPosition=pulse>=1?target:Vector3.Lerp(toolHand.localPosition,target,follow);
            toolHand.localRotation=Quaternion.Euler(0,yaw,roll);
        }

        void ArrangeSlices(int i,int done,float fly)
        {
            float compress=workIndex==5 && i>=done && i<done+f.StrokeSize?(gesture?.travel??0):0;
            portions[i].localPosition=FeedPoint(i,new Vector3(RowX(i),workIndex==5?.029f:.014f,0));
            portions[i].localScale=new Vector3(1,1-compress*.5f,1);
            for(int j=0;j<5;j++)
            {
                float spread=(j-2)*.027f;
                slices[i,j].localPosition=new Vector3(spread*.23f,.012f*j+fly*(j+1)*.011f,spread*(1+fly));
                slices[i,j].localRotation=Quaternion.Euler(9+fly*27,31*j,fly*(j-2)*12);
            }
            bool salted=workIndex==4 && i<done || workIndex==5;
            saltDots[i].gameObject.SetActive(salted);
            chipColors[i].sharedMaterial=m.Paint(workIndex==2?"FFE5A4":salted?"FFD772":Gold);
        }

        void Scatter(int k,int done,float kick)
        {
            for(int j=0;j<flecks.Length;j++)
            {
                var tr=flecks[j];
                tr.gameObject.SetActive(pulse>0 && k!=5);
                if(pulse<=0 || k==5) continue;
                float t=1-pulse,a=j*2.39f;
                float height=k==4?.083f+.15f*pulse:.018f+.085f*pulse+.097f*kick;
                float radius=(k==4?.074f:.152f)*t;
                tr.localPosition=new Vector3(RowX(f.StrokeSize>1?j%rowCount:Mathf.Max(0,done-1))+Mathf.Sin(a)*radius,height,Mathf.Cos(a)*radius);
                tr.localScale=k==1?new Vector3(.017f,.005f,.06f):Vector3.one*(k==0?.015f:.009f);
                tr.localRotation=Quaternion.Euler(t*270,j*28,0);
                fleckColors[j].sharedMaterial=m.Paint(k==0?"81DFE6":k==1?"BD6A2B":k==4?Milk:"FFE5A4");
            }
        }
    }
}
