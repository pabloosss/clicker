using System.Collections.Generic;
using UnityEngine;
using static Potato.Models;

namespace Potato
{
    // Only the visible lots need geometry. Recycle a model whenever a lot changes stage.
    public sealed class Cargo
    {
        readonly Models m;
        readonly Transform root;
        readonly Stack<Transform>[] pools = new Stack<Transform>[7];
        public Cargo(Models models,Transform parent)
        {
            m=models;
            root=m.Group(parent,"Pula produktów",Vector3.zero);
            for(int i=0;i<7;i++) pools[i]=new Stack<Transform>();
        }
        public sealed class View
        {
            public Transform shape;
            public Stage stage;
            public string tint;
        }
        public void Show(View view,Batch b,Transform holder,Vector3 pos,float scale=1)
        {
            if(b.stage==Stage.Peeled && b.done>0) b=new Batch(b.done,b.quality,Stage.Sliced);
            if(b.stage<=Stage.Peeled) b=default; // Individual bodies are tracked by Yard.
            if(view.shape && (b.Empty||b.stage!=view.stage))
            {
                view.shape.gameObject.SetActive(false);
                view.shape.SetParent(root,false);
                pools[(int)view.stage].Push(view.shape);
                view.shape=null;
            }
            if(b.Empty) return;
            if(!view.shape)
            {
                var pool=pools[(int)b.stage];
                view.shape=pool.Count>0?pool.Pop():Create(b.stage);
                view.shape.SetParent(holder,false);
                view.shape.gameObject.SetActive(true);
                view.stage=b.stage;
                view.tint=null;
                view.shape.localScale=Vector3.one*scale;
                view.shape.localRotation=Quaternion.identity;
                if(b.stage==Stage.Sliced)
                    for(int i=0;i<view.shape.childCount;i++)
                    {
                        var stack=view.shape.GetChild(i);
                        stack.localRotation=Quaternion.identity;
                        stack.localPosition=new Vector3(.112f*Mathf.Cos(i*2.4f),.018f,.112f*Mathf.Sin(i*2.4f));
                    }
            }
            for(int i=0;i<view.shape.childCount;i++)
            {
                var portion=view.shape.GetChild(i);
                bool visible=i<b.count;
                if(portion.gameObject.activeSelf!=visible) portion.gameObject.SetActive(visible);
            }
            view.shape.localPosition=pos;
            if(b.stage==Stage.Sliced && view.tint==null) Tint(view,"FFE39D");
        }
        public void Tint(View view,string color)
        {
            if(!view.shape || view.tint==color) return;
            var paint=m.Paint(color);
            view.tint=color;
            foreach(Transform portion in view.shape)
                foreach(Transform chip in portion)
                    chip.GetComponent<MeshRenderer>().sharedMaterial=paint;
        }
        Transform Create(Stage stage)
        {
            var tr=m.Group(root,stage.ToString(),Vector3.zero);
            if(stage==Stage.Packed)
            {
                for(int j=0;j<5;j++)
                {
                    int i=j==0?0:j%2==1?-1:1;
                    var pack=m.Group(tr,"Paczka",new Vector3(i*.142f,.117f,j==0?-.115f:j<=2?0:.106f));
                    pack.localRotation=Quaternion.Euler(-7,0,-12*i);
                    m.Box(pack,0,0,0,.165f,.23f,.078f,Red);
                    m.Box(pack,0,.076f,0,.17f,.015f,.082f,Gold);
                    m.Box(pack,0,-.076f,0,.17f,.015f,.082f,Gold);
                    m.Round(pack,0,0,-.039f,.126f,.123f,.019f,Gold);
                    m.Sign(pack,"PYRA",0,0,-.054f,.041f,Dark);
                }
                return tr;
            }
            for(int i=0;i<5;i++)
            {
                float a=i*2.4f;
                var portion=m.Group(tr,"Porcja",new Vector3(.112f*Mathf.Cos(a),.018f,.112f*Mathf.Sin(a)));
                for(int j=0;j<4;j++)
                {
                    var shape=m.Round(portion,0,.023f*j,0,.167f,.025f,.14f,stage==Stage.Sliced?"FFE39D":Gold);
                    shape.localRotation=Quaternion.Euler(7*j,40*i,12*j);
                }
                if(stage==Stage.Salted) m.Box(portion,0,.102f,0,.015f,.015f,.015f,Milk);
            }
            return tr;
        }
    }
}
