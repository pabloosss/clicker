using UnityEngine;
using static Potato.Models;

namespace Potato
{
    public sealed partial class Yard
    {
        public readonly Target[] bins=new Target[Farm.StockCount];
        readonly Cargo.View[] stockViews=System.Array.ConvertAll(new int[Farm.StockCount],_=>new Cargo.View());
        readonly TextMesh[] tags=new TextMesh[Farm.StockCount], switches=new TextMesh[2];
        readonly MeshRenderer[,] marks=new MeshRenderer[Farm.StockCount,5];
        readonly MeshRenderer[] strips=new MeshRenderer[Farm.StockCount];
        readonly Transform[] dockRails=new Transform[2];
        readonly MeshRenderer[] dockLamps=new MeshRenderer[2];
        readonly int[] binKeys=new int[Farm.StockCount];
        readonly Vector3[] mouths=new Vector3[Farm.StockCount];
        readonly string[] shortLabel={"Surowe","Umyte","Obrane","Plastry","Chipsy","Solone","Paczki"};
        float flash,passTime;
        int flashBin=-1;
        Vector3 packOrigin;
        Cargo.View passView;
        bool intoPail;
        public Vector3 Mouth(int i) => mouths[i];

        void Storage(GameObject prefab)
        {
            for(int i=0;i<bins.Length;i++)
            {
                int side=i%2==0?1:-1;
                Vector3 foot=new Vector3(Handling.X(i),0,Handling.Z(i));
                mouths[i]=foot+Vector3.up*Handling.Lip;
                var t=bins[i]=Hit(Kind.Stock,i,foot+Vector3.up*.535f,new Vector3(1.11f,1.1f,1.19f),true);
                // Inner floor and four walls leave an opening at the top for thrown potatoes.
                void Solid(float x,float y,float z,float w,float h,float d)
                {
                    var c=t.gameObject.AddComponent<BoxCollider>();
                    c.size=new Vector3(w,h,d);
                    c.center=new Vector3(x,y-.535f,z);
                }
                Solid(0,.35f,0,1,.7f,1.09f);
                for(int s=-1;s<=1;s+=2)
                {
                    Solid(s*.48f,.78f,0,.065f,.2f,1.09f);
                    Solid(0,.78f,s*.51f,1,.2f,.068f);
                }
                var facing=Quaternion.Euler(0,side*90,0);
                var frame=m.Group(set,"Skrzynia "+Handling.BinName(i),foot);
                frame.localRotation=facing;
                var bin=Object.Instantiate(prefab,frame).transform;
                bin.localPosition=Vector3.up*.105f;
                bin.localScale=new Vector3(1,.86f,1);
                string color=side==1?Pine:Blue;
                m.Box(frame,0,.07f,0,1.13f,.12f,1.06f,"5A4135");
                m.Box(frame,0,.69f,0,1,.047f,.92f,"71472E");
                m.Box(frame,0,.49f,-.524f,1,.435f,.053f,color);
                m.Box(frame,0,.484f,-.56f,.92f,.33f,.027f,Dark);
                for(int s=-1;s<=1;s+=2)
                {
                    m.Box(frame,s*.505f,.467f,-.53f,.051f,.78f,.044f,Tin);
                    m.Box(frame,s*.526f,.88f,0,.057f,.055f,1.05f,Oak);
                    m.Box(frame,0,.88f,s*.48f,1.065f,.055f,.065f,Oak);
                    m.Round(frame,s*.505f,.75f,-.56f,.03f,.03f,.023f,Milk);
                }
                m.Sign(frame,Handling.BinName(i),-.296f,.5f,-.585f,.18f,Gold);
                tags[i]=m.Sign(frame,"",.14f,.51f,-.585f,.094f);
                // Keep both the capacity marks and the rim out of the static mesh merge.
                var accent=m.Group(root,"Krawędź",foot);
                accent.localRotation=facing;
                for(int j=0;j<5;j++)
                    marks[i,j]=m.Box(accent,-.328f+j*.164f,.216f,-.533f,.137f,.043f,.025f,Dark).GetComponent<MeshRenderer>();
                strips[i]=m.Box(accent,0,.892f,-.49f,1.08f,.045f,.058f,Milk).GetComponent<MeshRenderer>();
                binKeys[i]=-1;
            }
            crate=bins[1];
            for(int i=0;i<2;i++)
            {
                int side=i==0?1:-1;
                var t=m.Group(set,"Magazyn",new Vector3(side*6.55f,0,3.29f));
                t.localRotation=Quaternion.Euler(0,side*90f,0);
                string accent=i==0?Pine:Blue;
                m.Box(t,0,.04f,0,3.83f,.077f,1.24f,"805236");
                for(int sign=-1;sign<=1;sign+=2)
                    m.Box(t,1.83f*sign,1.13f,.51f,.12f,2.26f,.12f,Wood);
                m.Box(t,0,2.05f,.51f,3.74f,.43f,.12f,accent);
                m.Box(t,0,2.31f,.51f,3.87f,.095f,.2f,Gold);
                m.Sign(t,"MAGAZYN   /   "+(side>0?"A":"B"),0,2.05f,.434f,.273f);
                // End cap faces the field, visible from spawn.
                var badge=m.Group(t,"Sekcja",new Vector3(side*1.82f,1.22f,.24f));
                badge.localRotation=Quaternion.Euler(0,-side*90,0);
                m.Box(badge,0,0,0,.95f,.49f,.07f,accent);
                m.Sign(badge,"MAGAZYN",0,0,-.045f,.148f);
                m.Box(t,-side*1.23f,1.42f,.5f,1.14f,.3f,.097f,Dark);
                switches[i]=m.Sign(t,"",-side*1.23f,1.42f,.433f,.104f,Gold);
                var rail=dockRails[i]=m.Group(root,"Podajnik",mouths[i]+Vector3.up*.09f);
                rail.LookAt(new Vector3(side*5,1.69f,5.92f));
                m.Box(rail,0,-.13f,1.08f,.51f,.058f,1.85f,Dark);
                for(int j=0;j<11;j++) m.Box(rail,0,-.08f,.27f+j*.157f,.48f,.043f,.078f,Tin);
                for(int s=-1;s<=1;s+=2) m.Box(rail,s*.26f,-.06f,1.08f,.04f,.134f,1.87f,Gold);
                dockLamps[i]=m.Box(rail,0,-.062f,.21f,.54f,.11f,.07f,Gold).GetComponent<MeshRenderer>();
            }
        }

        public void ShowStock(int hover,int chosen)
        {
            for(int i=0;i<bins.Length;i++)
            {
                Batch stock=f.Stock(i);
                int key=stock.count*10000+(int)stock.stage*1000+stock.quality;
                if(key!=binKeys[i])
                {
                    binKeys[i]=key;
                    tags[i].text=stock.Empty?"Wolne":shortLabel[(int)stock.stage]+"\n"+stock.count+" / 5";
                    for(int j=0;j<5;j++) marks[i,j].sharedMaterial=m.Paint(j<stock.count?Gold:Dark);
                }
                string color=flashBin==i && flash>0?"ADFF99":chosen==i?Gold:hover==i?Milk:Oak;
                strips[i].sharedMaterial=m.Paint(color);
            }
        }

        void StockVisuals(float dt)
        {
            flash-=dt;
            passTime=Mathf.Max(0,passTime-dt);
            for(int i=0;i<2;i++)
            {
                bool active=i==0?f.autoPack:f.autoWash;
                bool bought=f.owns[i==0?5:0];
                dockRails[i].gameObject.SetActive(bought);
                dockLamps[i].sharedMaterial=m.Paint(active?"85E78F":Red);
                string text=!bought?(i==0?"PACZKI":"DOSTAWY MAI"):active?"AUTO   WŁ.":"AUTO   WYŁ.";
                if(switches[i].text!=text) switches[i].text=text;
            }
            for(int i=0;i<bins.Length;i++)
            {
                Vector3 end=mouths[i]-Vector3.up*.184f;
                if(passView==stockViews[i] && passTime>0) end=Travel(end);
                cargo.Show(stockViews[i],f.Stock(i),root,end,1.32f);
            }
        }

        Vector3 Travel(Vector3 end)
        {
            float p=Mathf.SmoothStep(0,1,1-passTime/.37f);
            return Vector3.Lerp(packOrigin,end,p)+Vector3.up*(Mathf.Sin(Mathf.PI*p)*.34f);
        }
        // Ownership has already transferred. Animate the same objects into the new container.
        public void Handoff(int index,Batch moved,bool deposit,bool automatic=false)
        {
            flash=.52f;
            flashBin=index;
            Vector3 from=automatic && deposit?new Vector3(5,1.74f,5.96f):
                deposit?pail.position:mouths[index];
            TransferEffect(moved,automatic,from,deposit?stockViews[index]:automatic?goods[0]:inHands);
        }
        public void StationTransfer(int i,bool loading)
        {
            Vector3 from=loading?pail.position:new Vector3(-5+2*i,f.owns[i]?1.7f:1.425f,5.92f);
            TransferEffect(loading?f.slots[i].batch:f.hand,false,from,loading?goods[i]:inHands);
        }
        public void MoveOne(Tuber item)
        {
            if(!bodies.TryGetValue(item.id,out var v)) return;
            v.start=v.target.transform.position;
            v.flight=v.duration=.175f;
            v.arc=.12f;
        }
        void TransferEffect(Batch moved,bool automatic,Vector3 from,Cargo.View target)
        {
            if(moved.items!=null)
                for(int i=0;i<moved.items.Length;i++)
                    if(bodies.TryGetValue(moved.items[i].id,out var v))
                    {
                        v.start=v.target.transform.position;
                        v.flight=v.duration=(automatic?.48f:.25f)+i*.032f;
                        v.arc=automatic?.16f:.29f;
                    }
            if(moved.stage<=Stage.Peeled && moved.done==0) return;
            packOrigin=from;
            passTime=.37f;
            intoPail=target==inHands;
            passView=target;
        }

        void RestingStock()
        {
            for(int i=0;i<bins.Length;i++)
            {
                var b=f.Stock(i);
                if(b.Empty || b.stage>Stage.Peeled) continue;
                for(int j=0;j<b.count;j++)
                {
                    Tuber t=b.items[j];
                    if(j<b.done) t.stage++;
                    if(t.stage>Stage.Peeled) continue;
                    float a=j*1.57f+.74f;
                    Vector3 pos=new Vector3(Mathf.Cos(a)*.235f,-.148f,Mathf.Sin(a)*.235f);
                    if(j==4) pos=new Vector3(.012f,-.143f,.012f);
                    Place(t,mouths[i]+pos,Quaternion.Euler(7,t.id*61%360,j*5));
                }
            }
        }
        bool CatchStock(Loose p,Bulb v,ref Vector3 position)
        {
            int bin=Handling.Crossing(p.x,p.y,p.z,position.x,position.y,position.z);
            if(bin<0) return false;
            if(game.StoreLoose(bin,p.item.id))
            {
                Park(v);
                v.start=position; v.flight=v.duration=.156f; v.arc=.035f;
                flashBin=bin; flash=.52f;
                sound.Store();
                return true;
            }
            position.y=Handling.Lip+.02f;
            v.body.position=position;
            v.body.velocity=new Vector3(bin%2==0?-2.1f:2.1f,1.67f,.14f);
            sound.Impact(3);
            return false;
        }
    }
}
