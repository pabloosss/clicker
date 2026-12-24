using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;
using static Potato.Models;

namespace Potato
{
    public sealed partial class Yard
    {
        readonly Models m;
        readonly Transform root, set;
        readonly Business game;
        readonly Farm f;
        readonly Cargo cargo;
        readonly List<NavMeshBuildSource> ground = new List<NavMeshBuildSource>();
        NavMeshData navigation;
        NavMeshDataInstance instance;
        Transform blades;
        Light sun;
        public readonly Target[] beds=new Target[6], stations=new Target[6];
        public Target shop,sale,crate,rack,bucket;

        public Yard(Transform parent,Business business,Material paint,GameObject cratePrefab)
        {
            root=parent; game=business; f=game.f;
            m=new Models(root,paint);
            set=m.scenery;
            cargo=new Cargo(m,root);
            Landscape();
            Garage();
            Field();
            Trade(cratePrefab);
            Worktops();
            m.Merge();
            BuildPaths();
            MakeWorker();
        }

        Target Hit(Kind kind,int i,Vector3 position,Vector3 size,bool trigger=false)
        {
            var tr=m.Group(root,kind+" "+i,position);
            var col=tr.gameObject.AddComponent<BoxCollider>();
            col.size=size;
            col.isTrigger=trigger;
            var target=tr.gameObject.AddComponent<Target>();
            target.kind=kind; target.index=i;
            return target;
        }
        void Ground(Vector3 center,Vector3 size,int area)
        {
            ground.Add(new NavMeshBuildSource {shape=NavMeshBuildSourceShape.Box,
                transform=Matrix4x4.TRS(center,Quaternion.identity,Vector3.one),size=size,area=area});
        }
        void Wall(float x,float y,float z,float w,float h,float d)
        {
            var tr=m.Group(root,"Kolizja",new Vector3(x,y,z));
            tr.gameObject.AddComponent<BoxCollider>().size=new Vector3(w,h,d);
        }
        void BuildPaths()
        {
            var settings=NavMesh.GetSettingsByIndex(0);
            settings.overrideVoxelSize=true;
            settings.voxelSize=.08f;
            navigation=NavMeshBuilder.BuildNavMeshData(settings,ground,
                new Bounds(Vector3.zero,new Vector3(24,6,20)),Vector3.zero,Quaternion.identity);
            if(navigation) instance=NavMesh.AddNavMeshData(navigation);
        }
        public void Dispose()
        {
            if(instance.valid) instance.Remove();
            if(navigation) Object.Destroy(navigation);
            if(dirt) Object.Destroy(dirt);
            m.Dispose();
        }
        void Landscape()
        {
            Random.InitState(385);
            var lamp=m.Group(root,"Słońce",Vector3.zero);
            sun=lamp.gameObject.AddComponent<Light>();
            sun.type=LightType.Directional;
            sun.shadows=LightShadows.Soft;
            sun.shadowStrength=.72f;
            RenderSettings.sun=sun;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.fog=true;
            RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.fogStartDistance=20;
            RenderSettings.fogEndDistance=77;
            m.Box(set,0,-.17f,0,180,.32f,180,"9CB84C");
            Wall(0,-.15f,0,26,.3f,22);
            Ground(new Vector3(-1,-.12f,-1.7f),new Vector3(16,.24f,13.4f),0);
            m.Box(set,0,-.032f,1,18,.06f,4.3f,"D7AC70");
            m.Box(set,5,-.029f,-4,4,.06f,11,"D7AC70");
            for(int j=0;j<90;j++)
            {
                float x=Random.Range(-8f,8f), z=Random.Range(-1f,3f);
                m.Round(set,x,.003f,z,.13f,.012f,.065f,j%2==0?"BD9053":"E6C387");
            }
            for(int side=-1;side<=1;side+=2)
            {
                Wall(10*side,1,-1, .2f,2,20);
                Wall(0,1,-1+side*9,20,2,.2f);
                for(int j=-10;j<=10;j+=2)
                {
                    m.Box(set,j,.62f,side*9-1,.16f,1.24f,.16f,Wood);
                    m.Box(set,10*side,.62f,j-1,.16f,1.24f,.16f,Wood);
                }
                for(int h=0;h<2;h++)
                {
                    m.Box(set,0,.4f+h*.48f,side*9-1,20,.14f,.09f,Oak);
                    m.Box(set,10*side,.4f+h*.48f,-1,.09f,.14f,20,Oak);
                }
            }
            for(int j=0;j<85;j++)
            {
                float a=j*2.4f,r=Random.Range(15f,40f);
                float x=Mathf.Cos(a)*r,z=Mathf.Sin(a)*r;
                if(j%3==0)
                {
                    m.Round(set,x*2,0,z*2,32,Random.Range(8f,25f),30,j%2==0?"658D65":"608377");
                    m.Round(set,x*1.6f,Random.Range(9f,16f),z*1.6f,14,2,5,"FFFAE3");
                }
                float s=Random.Range(.75f,1.6f);
                m.Can(set,x,1.3f*s,z,.45f*s,2.6f*s,Wood);
                m.Round(set,x,3.8f*s,z,3.8f*s,4.5f*s,3.6f*s,j%2==0?"39794C":"578C37");
                m.Round(set,x+.7f*s,4.5f*s,z-.3f,2.7f*s,2.8f*s,2.5f*s,Leaf);
            }
            for(int j=0;j<170;j++)
            {
                float x=Random.Range(-9.8f,9.8f),z=Random.Range(-9.8f,7.8f);
                if(Mathf.Abs(x)<8 && z>-6.7f || x>2.8f && x<7.2f) continue;
                m.Box(set,x,.105f,z,.042f,.22f,.04f,Leaf,18);
                m.Box(set,x+.04f,.084f,z,.042f,.18f,.04f,"678933",-29);
                if(j%3==0) m.Round(set,x-.03f,.23f,z,.11f,.07f,.11f,j%2==0?Milk:Gold);
            }
            m.Can(set,-13,3,14,3.7f,6,Milk);
            m.Round(set,-13,6.1f,14,4.4f,3,4.4f,Red);
            blades=m.Group(root,"Wiatrak",new Vector3(-13,5.6f,11.9f));
            m.Round(blades,0,0,-.16f,.6f,.6f,.6f,Gold);
            for(int i=0;i<4;i++)
            {
                var arm=m.Group(blades,"Skrzydło",Vector3.zero);
                arm.localEulerAngles=Vector3.forward*i*90;
                m.Box(arm,0,1.9f,0,.13f,3.8f,.14f,Dark);
                m.Box(arm,.29f,2.7f,0,.5f,2.2f,.09f,Milk);
            }
        }
        void Garage()
        {
            m.Box(set,0,.015f,5.3f,14.8f,.05f,5.2f,"BAA080");
            m.Box(set,0,1.85f,7.6f,14.8f,3.7f,.2f,Red);
            Wall(0,2,7.55f,15,4,.3f);
            for(int i=-18;i<=18;i++)
                m.Box(set,i*.4f,1.85f,7.47f,.055f,3.7f,.06f,"962F25");
            for(int side=-1;side<=1;side+=2)
            {
                m.Box(set,7.35f*side,1.85f,5.35f,.2f,3.7f,4.6f,Red);
                Wall(7.35f*side,2,5.35f,.23f,4,4.6f);
                m.Box(set,7.26f*side,1.89f,3,.32f,3.78f,.32f,Milk);
                m.Box(set,6.77f*side,3.12f,3,.18f,1.6f,.21f,Milk,-side*45);
                m.Box(set,3.93f*side,4.57f,5.26f,8.2f,.21f,5.92f,"354E59",-side*13);
                m.Box(set,3.93f*side,4.57f,2.26f,8.2f,.22f,.18f,Milk,-side*13);
                for(int j=0;j<18;j++)
                    m.Box(set,side*(j+.5f)*.4f,3.42f+.5f*(1.9f-j*.092f),2.82f,.41f,1.9f-j*.092f,.14f,Red);
                for(int j=0;j<3;j++)
                {
                    float x=side*(1+j*2);
                    m.Box(set,x,2.48f,7.3f,1.48f,1.09f,.08f,"70ACBA");
                    for(int t=-1;t<=1;t++)
                    {
                        m.Box(set,x+t*.73f,2.48f,7.21f,.065f,1.13f,.08f,Milk);
                        m.Box(set,x,2.48f+t*.54f,7.21f,1.5f,.07f,.08f,Milk);
                    }
                }
            }
            m.Box(set,0,3.51f,2.72f,14.9f,.22f,.36f,Milk);
            m.Box(set,0,4.14f,2.51f,5.62f,.98f,.18f,Pine);
            m.Box(set,0,4.64f,2.51f,5.66f,.07f,.21f,Gold);
            m.Sign(set,"POTATO  EMPIRE",0,4.14f,2.40f,.48f);
            for(int i=-1;i<=1;i++)
            {
                m.Can(set,i*4,3.4f,5.19f,.04f,1.4f,Dark);
                m.Can(set,i*4,2.74f,5.19f,.58f,.16f,Pine);
                m.Can(set,i*4,2.63f,5.19f,.4f,.1f,"FFFFBA");
                var light=m.Group(root,"Lampa",new Vector3(i*4,2.52f,5.1f)).gameObject.AddComponent<Light>();
                light.type=LightType.Point; light.color=Hex("FFEBC8"); light.range=5; light.intensity=3.5f;
            }
        }
        void Trade(GameObject cratePrefab)
        {
            shop=Hit(Kind.Shop,0,new Vector3(7.95f,.89f,-1.9f),new Vector3(2.1f,1.78f,1.38f));
            sale=Hit(Kind.Sale,0,new Vector3(8.67f,.83f,1.7f),new Vector3(1.7f,1.66f,2.7f));
            for(int i=0;i<2;i++)
            {
                var t=m.Group(set,"Stragan",i==0?new Vector3(7.95f,0,-1.9f):new Vector3(8.67f,0,1.7f));
                t.localRotation=Quaternion.Euler(0,90,0);
                string color=i==0?Blue:Red;
                m.Box(t,0,.46f,0,i==0?1.35f:2.6f,.92f,1.1f,color);
                m.Box(t,0,.95f,0,i==0?1.56f:2.79f,.12f,1.34f,Oak);
                for(int s=-1;s<=1;s+=2) m.Box(t,s*(i==0?.62f:1.2f),1.68f,.36f,.09f,1.4f,.12f,Wood);
                for(int j=-4;j<=4;j++) m.Box(t,j*.33f,2.46f,0,.331f,.16f,1.85f,j%2==0?color:Milk);
                m.Box(t,0,2.16f,-.79f,2.61f,.48f,.1f,color);
                m.Sign(t,i==0?"SPRZĘT":"SKUP",0,2.16f,-.86f,.36f);
                m.Sign(t,i==0?"SKLEP":"SPRZEDAŻ",0,.48f,-.56f,.23f);
                if(i==0)
                {
                    m.Box(t,0,1.29f,.19f,.85f,.57f,.14f,Dark);
                    m.Box(t,0,1.29f,.105f,.76f,.47f,.02f,"8BDBBC");
                    m.Box(t,0,1.04f,-.19f,.76f,.06f,.3f,Tin);
                }
                else
                {
                    m.Can(t,.66f,1.25f,0,.5f,.48f,Blue);
                    m.Round(t,.66f,1.55f,0,.42f,.44f,.42f,"F2B282");
                    m.Can(t,.66f,1.76f,0,.57f,.09f,Gold);
                    for(int s=-1;s<=1;s+=2) m.Round(t,.66f+s*.083f,1.56f,-.195f,.033f,.052f,.04f,Dark);
                    m.Box(t,-.46f,1.08f,0,.68f,.17f,.49f,Tin);
                    m.Can(t,-.46f,1.2f,0,.54f,.07f,Milk);
                }
            }
            crate=Hit(Kind.Crate,0,new Vector3(-6.48f,.48f,4.59f),new Vector3(1.14f,.96f,1.04f));
            rack=Hit(Kind.Rack,0,new Vector3(6.48f,.48f,4.59f),new Vector3(1.14f,.96f,1.04f));
            foreach(var target in new[]{crate,rack})
            {
                var obj=Object.Instantiate(cratePrefab,set);
                obj.transform.localPosition=target.transform.position-Vector3.up*.48f;
                m.Sign(set,target==crate?"ZBIORY":"ODŁÓŻ",target.transform.position.x,.49f,4.04f,.19f);
            }
        }
    }
}
