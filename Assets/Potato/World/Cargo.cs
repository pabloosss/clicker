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
        }
        public void Show(View view,Batch b,Transform holder,Vector3 pos,float scale=1)
        {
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
                view.shape.localScale=Vector3.one*scale;
            }
            view.shape.localPosition=pos;
        }
        Transform Create(Stage stage)
        {
            var tr=m.Group(root,stage.ToString(),Vector3.zero);
            if(stage==Stage.Packed)
            {
                for(int i=-1;i<=1;i++)
                {
                    var pack=m.Group(tr,"Paczka",new Vector3(i*.153f,.117f,i==0?-.065f:.07f));
                    pack.localRotation=Quaternion.Euler(-7,0,-12*i);
                    m.Box(pack,0,0,0,.165f,.23f,.078f,Red);
                    m.Box(pack,0,.076f,0,.17f,.015f,.082f,Gold);
                    m.Box(pack,0,-.076f,0,.17f,.015f,.082f,Gold);
                    m.Round(pack,0,0,-.039f,.126f,.123f,.019f,Gold);
                    m.Sign(pack,"PYRA",0,0,-.054f,.041f,Dark);
                }
                return tr;
            }
            for(int j=0;j<8;j++)
            {
                float a=j*2.4f, r=j<5?.138f:.067f;
                bool sliced=stage>=Stage.Sliced;
                var shape=m.Round(tr,r*Mathf.Cos(a),j<5?.024f:.107f,r*Mathf.Sin(a),
                    .175f,sliced?.024f:.125f,.13f,stage==Stage.Raw?"90542D":stage==Stage.Washed?Oak:
                    stage<=Stage.Sliced?"FFE39D":Gold);
                shape.localRotation=Quaternion.Euler(15*j,40*j,20*j);
                if(stage==Stage.Salted) m.Box(tr,r*Mathf.Cos(a),.143f,r*Mathf.Sin(a),.012f,.012f,.012f,Milk);
            }
            return tr;
        }
    }
}
