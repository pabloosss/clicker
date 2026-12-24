using UnityEngine;
using static Potato.Models;

namespace Potato
{
    public sealed partial class Yard
    {
        public readonly Target[] cellarDoors=new Target[2];
        readonly TextMesh[] cellarSigns=new TextMesh[2];
        readonly MeshRenderer[] cellarRims=new MeshRenderer[2];
        readonly Transform[] extensions=new Transform[2];
        TextMesh cellarCount;
        int previousRaw=-1,previousWashed=-1,previousLimit=-1;
        Transform gauge;
        public Vector3 CellarMouth(int lane) =>
            new Vector3(Handling.CellarX,Handling.CellarLip,Handling.CellarZ(lane));

        void BuildCellar()
        {
            const float x=Handling.CellarX;
            float mid=(Handling.CellarZ(0)+Handling.CellarZ(1))*.5f;
            var wall=m.Group(set,"Magazyn ziemniaków",new Vector3(x,0,mid));
            wall.localRotation=Quaternion.Euler(0,-90,0);
            Ground(new Vector3(x,.6f,mid),new Vector3(1.38f,1.2f,3.22f),1);
            m.Box(wall,0,.065f,0,3.32f,.13f,1.48f,Wood);
            for(int s=-1;s<=1;s+=2)
            {
                m.Box(wall,s*1.57f,1.2f,.636f,.133f,2.4f,.154f,Wood);
                m.Box(wall,s*1.57f,2.23f,.31f,.142f,.132f,.91f,Oak);
            }
            var sideSign=m.Group(wall,"Magazyn przy polu",new Vector3(-1.616f,1.69f,.337f));
            sideSign.localRotation=Quaternion.Euler(0,90,0);
            m.Box(sideSign,0,0,0,1.16f,.392f,.055f,Pine);
            m.Sign(sideSign,"MAGAZYN",0,0,-.037f,.166f);
            m.Box(wall,0,2.38f,.38f,3.51f,.126f,1.02f,Pine);
            m.Box(wall,0,2.33f,-.124f,3.55f,.109f,.062f,Gold);
            m.Box(wall,0,1.905f,.58f,3.14f,.647f,.128f,Dark);
            m.Sign(wall,"MAGAZYN   /   PLONY",0,2.025f,.51f,.209f,Milk);
            cellarCount=m.Sign(wall,"",0,1.785f,.505f,.159f,Gold);
            m.Box(wall,0,1.473f,.601f,2.97f,.105f,.07f,Tin);
            var indicator=m.Group(root,"Wypełnienie",wall.TransformPoint(-1.455f,1.473f,.55f));
            indicator.rotation=wall.rotation;
            gauge=m.Box(indicator,1.455f,0,0,2.91f,.079f,.036f,Gold);
            for(int i=0;i<2;i++)
            {
                var stage=i==0?Oak:Blue;
                Vector3 foot=CellarMouth(i)-Vector3.up*Handling.CellarLip;
                var t=cellarDoors[i]=Hit(Kind.Cellar,i,foot+Vector3.up*.63f,new Vector3(1.5f,1.26f,1.60f),true);
                void Side(float cx,float y,float z,float w,float h,float d)
                {
                    var c=t.gameObject.AddComponent<BoxCollider>();
                    c.size=new Vector3(w,h,d);
                    c.center=new Vector3(cx,y-.63f,z);
                }
                Side(0,.35f,0,1.37f,.70f,1.54f);
                for(int s=-1;s<=1;s+=2)
                {
                    Side(.655f*s,.845f,0,.069f,.31f,1.51f);
                    Side(0,.845f,.749f*s,1.33f,.31f,.075f);
                }
                var tub=m.Group(wall,"Komora",new Vector3(Handling.CellarZ(i)-mid,0,0));
                m.Box(tub,0,.38f,0,1.47f,.59f,1.31f,"684430");
                m.Box(tub,0,.697f,0,1.45f,.035f,1.29f,"714933");
                for(int s=-1;s<=1;s+=2)
                {
                    for(int j=0;j<4;j++)
                    {
                        m.Box(tub,0,.238f+.216f*j,s*.654f,1.528f,.208f,.069f,j%2==0?Wood:"BB7546");
                        m.Box(tub,s*.747f,.238f+.216f*j,0,.066f,.208f,1.3f,Wood);
                    }
                    m.Box(tub,s*.669f,.56f,-.707f,.085f,.86f,.061f,Tin);
                    m.Box(tub,s*.747f,.986f,0,.099f,.064f,1.403f,Oak);
                    for(int j=0;j<4;j++) m.Round(tub,s*.669f,.238f+.216f*j,-.74f,.042f,.041f,.029f,Milk);
                }
                m.Box(tub,0,.52f,-.709f,1.226f,.52f,.065f,i==0?Pine:Blue);
                m.Sign(tub,i==0?"SUROWE":"UMYTE",0,.613f,-.75f,.169f);
                cellarSigns[i]=m.Sign(tub,"",0,.397f,-.752f,.153f,Gold);
                cellarRims[i]=m.Box(root,foot.x+.658f,.987f,foot.z,.088f,.063f,1.52f,stage).GetComponent<MeshRenderer>();
                var extra=extensions[i]=m.Group(root,"Nadstawka",new Vector3(x-1.11f,.07f+i*1.05f,mid));
                var hull=extra.gameObject.AddComponent<BoxCollider>();
                hull.center=Vector3.up*.51f;
                hull.size=new Vector3(.82f,1.02f,3.14f);
                m.Box(extra,0,.507f,0,.81f,1,3.13f,i==0?Pine:Blue);
                for(int n=-1;n<=1;n++)
                    m.Box(extra,0,.51f,n*1.436f,.824f,1.04f,.092f,Tin);
                m.Box(extra,0,1.005f,0,.842f,.094f,3.21f,Gold);
            }
            // The back wall is solid even before buying an extension.
            Wall(x-.75f,1.15f,mid,.13f,2.3f,3.16f);
            UpdateCellar(-1);
        }

        public void UpdateCellar(int hover)
        {
            if(previousRaw!=f.rawStock.count || previousWashed!=f.washedStock.count || previousLimit!=f.CellarLimit)
            {
                previousRaw=f.rawStock.count;
                previousWashed=f.washedStock.count;
                previousLimit=f.CellarLimit;
                cellarCount.text=f.CellarCount+" / "+previousLimit+"  szt.";
                for(int i=0;i<2;i++)
                {
                    cellarSigns[i].text=f.Cellar(i).count+" szt.";
                    extensions[i].gameObject.SetActive(f.owns[Farm.SiloII+i]);
                }
                float ratio=(float)f.CellarCount/previousLimit;
                gauge.localPosition=Vector3.right*(1.455f*ratio);
                gauge.localScale=new Vector3(2.91f*ratio,.079f,.036f);
            }
            for(int i=0;i<2;i++)
                cellarRims[i].sharedMaterial=m.Paint(i==hover?Gold:f.CellarCount==f.CellarLimit?Red:Milk);
        }

        // Only the top layer is exposed. Lower layers remain identified in the save.
        void RestingCellar()
        {
            for(int lane=0;lane<2;lane++)
            {
                var batch=f.Cellar(lane);
                int start=Mathf.Max(0,batch.count-42);
                for(int j=start;j<batch.count;j++)
                {
                    var item=batch.items[j];
                    int id=j%42;
                    float x=(id%6-2.5f)*.187f,z=(id/6-3)*.19f;
                    float y=.80f+.157f*Mathf.Min(1,batch.count/65f)+.019f*Mathf.Sin(item.id*7f);
                    var pos=new Vector3(Handling.CellarX+x,y,Handling.CellarZ(lane)+z);
                    Place(item,pos,Quaternion.Euler(5,item.id*59%360,4),.94f);
                }
            }
        }
        public void PourEffect(Batch source,int count,bool machine=false)
        {
            if(source.items==null) return;
            for(int i=source.count-count;i<source.count;i++)
            {
                if(!bodies.TryGetValue(source.items[i].id,out var v)) continue;
                v.start=v.target.transform.position;
                v.flight=v.duration=(machine?.89f:.23f)+(source.count-1-i)*.012f;
                v.arc=machine?1.26f:.34f;
            }
        }
        bool CatchCellar(Loose p,Bulb v,ref Vector3 position)
        {
            int lane=Handling.CellarCrossing(p.x,p.y,p.z,position.x,position.y,position.z);
            if(lane<0) return false;
            if((int)p.item.stage==lane && game.CatchInCellar(p.item.id))
            {
                Park(v);
                v.start=position;
                v.flight=v.duration=.19f;
                v.arc=.06f;
                sound.Store();
                return true;
            }
            position.y=Handling.CellarLip+.04f;
            v.body.position=position;
            v.body.velocity=new Vector3(2.68f,1.77f,0);
            sound.Impact(3);
            return false;
        }
    }
}
