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
        Transform bench,toolHand,stream;
        int workIndex=-1;
        float pulse,strokeX,strokeY;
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
            var grip=m.Group(toolHand,"Prawa dłoń",new Vector3(.112f,.09f,-.076f));
            m.Round(grip,0,0,0,.151f,.118f,.147f,"EBAB76");
            m.Box(grip,.135f,.008f,-.16f,.144f,.137f,.39f,Pine).localEulerAngles=Vector3.up*-39;
            m.Box(grip,.047f,0,-.055f,.151f,.145f,.052f,Milk).localEulerAngles=Vector3.up*-39;
            for(int i=0;i<4;i++) m.Round(grip,-.048f,.01f,-.042f+.027f*i,.075f,.074f,.032f,"F5BA86");
            for(int i=0;i<6;i++) utensils[i]=m.Group(toolHand,"Narzędzie",Vector3.zero);
            m.Box(utensils[0],0,.049f,0,.18f,.064f,.142f,Oak);
            m.Box(utensils[0],0,.008f,0,.174f,.039f,.135f,Milk);
            m.Box(utensils[1],0,.01f,0,.164f,.025f,.049f,"BDDEE0");
            m.Box(utensils[1],.085f,.046f,-.05f,.043f,.044f,.2f,Blue);
            m.Box(utensils[2],0,.058f,0,.02f,.127f,.31f,"BED9DA");
            m.Box(utensils[2],0,.103f,-.212f,.042f,.044f,.173f,Wood);
            m.Can(utensils[4],0,.072f,0,.091f,.135f,Milk);
            m.Can(utensils[4],0,0,0,.094f,.033f,Blue);
            m.Box(utensils[5],0,.027f,0,.098f,.065f,.083f,Pine);
            m.Box(utensils[5],0,0,0,.105f,.017f,.089f,Gold);
            stream=m.Can(bench,-.42f,.255f,.04f,.031f,.51f,"81DBE4");
            for(int i=0;i<5;i++)
            {
                var pile=portions[i]=m.Group(bench,"Plastry",Vector3.zero);
                for(int j=0;j<4;j++)
                {
                    var slice=m.Round(pile,.01f*j,.017f*j,0,.144f,.021f,.139f,j==3?Gold:"FFDD89");
                    slice.localRotation=Quaternion.Euler(4*j,21*j,8*j);
                    if(j==3) chipColors[i]=slice.GetComponent<MeshRenderer>();
                }
                var bag=wraps[i]=m.Group(bench,"Torebka",Vector3.zero);
                m.Box(bag,0,0,0,.156f,.068f,.228f,Red);
                m.Box(bag,0,.037f,.086f,.158f,.012f,.026f,Gold);
                m.Round(bag,0,.036f,0,.12f,.012f,.119f,Gold);
                m.Sign(bag,"PYRA",0,.048f,0,.041f,Dark).transform.localEulerAngles=Vector3.right*90;
            }
            for(int j=0;j<flecks.Length;j++)
            {
                var tr=flecks[j]=m.Box(bench,0,0,0,.012f,.011f,.013f,Milk);
                fleckColors[j]=tr.GetComponent<MeshRenderer>();
            }
            bench.gameObject.SetActive(false);
        }

        public void CloseBench()
        {
            workIndex=-1;
            bench.gameObject.SetActive(false);
            arms.gameObject.SetActive(true);
        }
        public void OpenBench(int i)
        {
            workIndex=i;
            pulse=strokeX=strokeY=0;
            arms.gameObject.SetActive(false);
            bench.gameObject.SetActive(true);
            bench.position=new Vector3(-5+2*i,i==0?1.13f:i==4?1.24f:i==5?1.34f:1.115f,5.92f);
            stream.gameObject.SetActive(i==0);
            for(int j=0;j<6;j++) utensils[j].gameObject.SetActive(j==i);
        }
        public void MoveTool(float dx,float dy,bool hit,float dt)
        {
            strokeX=Mathf.Clamp(strokeX+dx*.027f,-.085f,.085f);
            strokeY=Mathf.Clamp(strokeY+dy*.028f,-.095f,.095f);
            pulse=hit?1:Mathf.Max(0,pulse-dt*5);
        }
        public Vector3 BenchPosition => bench.position;
        void DrawBench()
        {
            Batch b=f.hand;
            int k=workIndex;
            bool complete=(int)b.stage!=k;
            int done=complete?b.count:b.done;
            int index=Mathf.Clamp(done-(pulse>.48f?1:0),0,b.count-1);
            float X(int n) => (n-(b.count-1)*.5f)*.196f;
            float kick=Mathf.Sin(pulse*Mathf.PI);
            float x=X(index)+(k==2?0:strokeX);
            float z=k==1 || k==0?strokeY:0;
            float h=k==2?.19f-.17f*kick:k==4?.24f+.03f*kick:k==5?.084f:.15f-.03f*kick;
            toolHand.localPosition=Vector3.Lerp(toolHand.localPosition,new Vector3(x,h,z),1-Mathf.Exp(-26*Time.deltaTime));
            toolHand.localRotation=Quaternion.Euler(k==2?kick*19:0,0,k==4?Mathf.Sin(Time.time*26)*17:0);
            for(int i=0;i<5;i++)
            {
                bool active=i<b.count;
                bool chips=active&&(k==2 && i<done || k==4 || k==5 && i>=done);
                bool packed=active && k==5 && i<done;
                portions[i].gameObject.SetActive(chips);
                wraps[i].gameObject.SetActive(packed);
                var center=new Vector3(X(i),.025f,0);
                if(chips)
                {
                    portions[i].localPosition=center;
                    chipColors[i].sharedMaterial=m.Paint(k==2?"FFE5A4":k==4 && i<done?"FFF0C3":Gold);
                }
                if(packed) wraps[i].localPosition=center;
                if(active && !packed && !chips && b.stage<=Stage.Peeled)
                {
                    Tuber t=b.items[i];
                    if(!complete && i<done) t.stage++;
                    Place(t,bench.TransformPoint(center+Vector3.up*.054f),
                        Quaternion.Euler(i==index?strokeY*410:0,t.id*57,12));
                }
            }
            for(int j=0;j<flecks.Length;j++)
            {
                var tr=flecks[j];
                tr.gameObject.SetActive(pulse>0);
                if(pulse<=0) continue;
                float t=1-pulse,a=j*2.39f;
                float height=k==4?.226f*(1-t):.05f+.13f*kick;
                tr.localPosition=new Vector3(X(Mathf.Max(0,done-1))+Mathf.Sin(a)*.15f*t,height,Mathf.Cos(a)*.17f*t);
                tr.localScale=k==1?new Vector3(.018f,.007f,.066f):Vector3.one*.013f;
                tr.localRotation=Quaternion.Euler(t*270,j*28,0);
                fleckColors[j].sharedMaterial=m.Paint(k==0?"81DFE6":k==1?"BD6A2B":k==4?Milk:Gold);
            }
        }
    }
}
