using System.Collections.Generic;
using UnityEngine;
using static Potato.Models;

namespace Potato
{
    // Geometry grows with actual demand; a lone chip does not allocate twenty stacks.
    public sealed class Cargo
    {
        readonly Models m;
        readonly Transform root,world;
        readonly Stack<Transform>[] pools = new Stack<Transform>[7];
        public Cargo(Models models,Transform parent)
        {
            m=models;
            world=parent;
            root=m.Group(parent,"Pula produktów",Vector3.zero);
            for(int i=0;i<pools.Length;i++) pools[i]=new Stack<Transform>();
        }
        public sealed class View
        {
            public Transform shape;
            public Stage stage;
            public string tint;
            internal int count,first,total;
            internal View finished;
        }

        // Three layers of up to seven pieces. The middle layer turns half a sector.
        public static Vector3 PailPoint(int i)
        {
            int layer=i/7, slot=i%7;
            float a=(slot+(layer%2)*.5f)*Mathf.PI/3;
            float r=slot==0?0:.137f;
            return new Vector3(Mathf.Cos(a)*r,-.24f+.112f*layer,Mathf.Sin(a)*r);
        }
        public static Vector3 TrayPoint(int i,int count)
        {
            const int columns=4;
            int row=i/columns;
            int width=Mathf.Min(columns,count-row*columns);
            return new Vector3((i%columns-(width-1)*.5f)*.157f,0,(row-(count-1)/columns*.5f)*.145f);
        }

        public void Show(View view,Batch b,Transform holder,Vector3 pos,float scale=1)
        {
            // Keep the entire footprint when a partially cut batch is put away. Shells
            // and chips use the same positions, so no intact potato gets covered up.
            int done=b.done>0 && b.stage>=Stage.Peeled?b.done:0;
            if(done>0 && view.finished==null) view.finished=new View();
            if(view.finished!=null)
                Display(view.finished,b.stage+1,done,0,b.count,holder,pos,scale);
            int visible=b.stage>Stage.Peeled?b.count-done:0;
            Display(view,b.stage,visible,done,b.count,holder,pos,scale);
        }

        void Display(View view,Stage stage,int count,int first,int total,Transform holder,Vector3 pos,float scale)
        {
            if(view.shape && (count==0 || stage!=view.stage))
            {
                view.shape.gameObject.SetActive(false);
                view.shape.SetParent(root,false);
                pools[(int)view.stage].Push(view.shape);
                view.shape=null;
            }
            if(count==0) return;
            if(!view.shape)
            {
                var pool=pools[(int)stage];
                view.shape=pool.Count>0?pool.Pop():m.Group(root,stage.ToString(),Vector3.zero);
                view.shape.SetParent(holder,false);
                view.shape.gameObject.SetActive(true);
                view.stage=stage;
                view.tint=null;
                view.count=0;
                view.shape.localScale=Vector3.one*scale;
                view.shape.localRotation=Quaternion.identity;
            }
            view.shape.localPosition=pos;
            if(view.count==count && view.first==first && view.total==total) return;
            view.count=count;
            view.first=first;
            view.total=total;
            var group=view.shape;
            while(group.childCount<count) AddPortion(group,stage);
            bool inPail=holder!=world;
            for(int i=0;i<group.childCount;i++)
            {
                var portion=group.GetChild(i);
                if(portion.gameObject.activeSelf!=(i<count)) portion.gameObject.SetActive(i<count);
                if(i>=count) continue;
                int index=i+first;
                bool pack=stage==Stage.Packed;
                Vector3 p;
                if(inPail)
                {
                    p=PailPoint(index);
                    // The hand-off animation targets a point just above the bucket.
                    p.y-=.063f;
                    portion.localPosition=p/scale;
                    portion.localScale=Vector3.one*((pack?.46f:.76f)/scale);
                }
                else
                {
                    p=TrayPoint(index,total);
                    p.y=pack?.098f:.014f;
                    portion.localPosition=p;
                    portion.localScale=Vector3.one*(pack?.83f:.8f);
                }
                portion.localRotation=pack?Quaternion.Euler(-5,0,(index%3-1)*3):Quaternion.identity;
            }
            // The fryer changes slice colour while cooking. Reset reused stacks too.
            if(stage==Stage.Sliced)
            {
                view.tint=null;
                Tint(view,"FFE39D");
            }
        }

        public void Tint(View view,string color)
        {
            if(!view.shape || view.tint==color) return;
            var paint=m.Paint(color);
            view.tint=color;
            for(int i=0;i<view.count;i++)
            {
                var portion=view.shape.GetChild(i);
                for(int j=0;j<portion.childCount;j++)
                    portion.GetChild(j).GetComponent<MeshRenderer>().sharedMaterial=paint;
            }
        }
        void AddPortion(Transform tr,Stage stage)
        {
            if(stage==Stage.Packed)
            {
                var pack=m.Group(tr,"Paczka",Vector3.zero);
                m.Box(pack,0,0,0,.165f,.23f,.078f,Red);
                m.Box(pack,0,.076f,0,.17f,.015f,.082f,Gold);
                m.Box(pack,0,-.076f,0,.17f,.015f,.082f,Gold);
                m.Round(pack,0,0,-.039f,.126f,.123f,.019f,Gold);
                m.Sign(pack,"PYRA",0,0,-.054f,.041f,Dark);
                return;
            }
            int i=tr.childCount;
            var portion=m.Group(tr,"Porcja",Vector3.zero);
            for(int j=0;j<4;j++)
            {
                var chip=m.Round(portion,0,.023f*j,0,.167f,.025f,.14f,stage==Stage.Sliced?"FFE39D":Gold);
                chip.localRotation=Quaternion.Euler(7*j,40*i,12*j);
            }
            if(stage==Stage.Salted) m.Box(portion,0,.102f,0,.015f,.015f,.015f,Milk);
        }
    }
}
