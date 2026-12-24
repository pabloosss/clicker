using UnityEngine;
using static Potato.Models;

namespace Potato
{
    public sealed partial class Yard
    {
        readonly Transform[] planters=new Transform[6], carriages=new Transform[6], tines=new Transform[6];
        readonly Transform[] feeders=new Transform[6], spreaders=new Transform[6];
        readonly MeshRenderer[] planterLeds=new MeshRenderer[6], feederLeds=new MeshRenderer[6];
        readonly Transform[] seedDrops=new Transform[6], soilDrops=new Transform[6], pellets=new Transform[18];
        int seedBed=-1, doseBed=-1;
        bool cultivating;
        float seedTime, doseTime;

        public void BuildFieldMachines()
        {
            for(int i=0;i<beds.Length;i++)
            {
                Transform ground=beds[i].transform;
                var frame=planters[i]=m.Group(ground,"Sadzarka",Vector3.zero);
                for(int s=-1;s<=1;s+=2)
                {
                    m.Box(frame,s*.82f,.16f,0,.046f,.06f,1.42f,Tin);
                    m.Box(frame,s*.82f,.194f,0,.029f,.014f,1.42f,Milk);
                }
                var head=carriages[i]=m.Group(frame,"Wózek sadzarki",new Vector3(0,0,.66f));
                m.Box(head,0,.245f,0,1.72f,.113f,.119f,Pine);
                m.Box(head,0,.293f,-.062f,1.7f,.016f,.013f,Gold);
                planterLeds[i]=m.Box(head,0,.242f,-.065f,.092f,.032f,.018f,Dark).GetComponent<MeshRenderer>();
                tines[i]=m.Group(head,"Redlice",Vector3.zero);
                for(int j=-1;j<=1;j++)
                {
                    m.Box(tines[i],j*.61f,.188f,-.032f,.087f,.135f,.055f,Tin).localEulerAngles=Vector3.right*23;
                    m.Box(head,j*.61f,.345f,0,.19f,.104f,.132f,Gold);
                    m.Box(head,j*.61f,.393f,0,.208f,.022f,.152f,Wood);
                    m.Round(head,j*.61f,.41f,0,.112f,.063f,.095f,Oak);
                }
                frame.gameObject.SetActive(false);

                var silo=feeders[i]=m.Group(ground,"Dozownik nawozu",new Vector3(-.953f,0,.5f));
                m.Can(silo,0,.304f,0,.072f,.466f,Tin);
                m.Can(silo,0,.63f,0,.214f,.238f,Milk);
                m.Can(silo,0,.638f,0,.22f,.093f,Pine);
                m.Can(silo,0,.765f,0,.236f,.039f,Gold);
                feederLeds[i]=m.Round(silo,0,.64f,-.111f,.047f,.047f,.024f,Dark).GetComponent<MeshRenderer>();
                spreaders[i]=m.Group(silo,"Rozsiewacz",Vector3.up*.468f);
                m.Can(spreaders[i],0,0,0,.187f,.032f,Dark);
                m.Box(spreaders[i],0,.018f,0,.231f,.023f,.047f,Gold);
                silo.gameObject.SetActive(false);
            }
            // Only one machine of each type cycles at once. All beds share these effects.
            for(int i=0;i<seedDrops.Length;i++)
            {
                seedDrops[i]=m.Round(root,0,0,0,.116f,.083f,.097f,"CB8537");
                soilDrops[i]=m.Round(root,0,0,0,.086f,.061f,.081f,"74482B");
                seedDrops[i].gameObject.SetActive(false);
                soilDrops[i].gameObject.SetActive(false);
            }
            for(int i=0;i<pellets.Length;i++)
            {
                pellets[i]=m.Round(root,0,0,0,.034f,.029f,.031f,i%2==0?Gold:Milk);
                pellets[i].gameObject.SetActive(false);
            }
        }

        public void FieldMachinesView(float dt)
        {
            if(game.plantedBed>=0)
            {
                seedBed=game.plantedBed;
                cultivating=game.tilling;
                seedTime=0;
            }
            if(game.fedBed>=0)
            {
                doseBed=game.fedBed;
                doseTime=0;
            }
            for(int i=0;i<f.Area;i++)
            {
                SetFieldLamp(planters[i],planterLeds[i],f.owns[Farm.Planter],f.autoPlant,game.PlanterReady);
                SetFieldLamp(feeders[i],feederLeds[i],f.owns[Farm.Feeder],f.autoFeed,game.FeederReady);
            }
            if(seedBed>=0) PlanterMotion(dt);
            if(doseBed>=0) FeederMotion(dt);
        }

        void SetFieldLamp(Transform unit,MeshRenderer lamp,bool bought,bool enabled,bool available)
        {
            if(unit.gameObject.activeSelf!=bought) unit.gameObject.SetActive(bought);
            if(!bought) return;
            var paint=m.Paint(!enabled?Dark:available?"ADFF99":Gold);
            if(lamp.sharedMaterial!=paint) lamp.sharedMaterial=paint;
        }

        void PlanterMotion(float dt)
        {
            seedTime=Mathf.Clamp01(seedTime+dt/1.26f);
            float travel=seedTime<.68f?seedTime/.68f:(1-seedTime)/.32f;
            float z=.66f-1.32f*travel;
            carriages[seedBed].localPosition=new Vector3(0,0,z);
            tines[seedBed].localPosition=Vector3.down*(cultivating?.076f:0)*Mathf.Sin(Mathf.PI*travel);
            Transform bed=beds[seedBed].transform;
            for(int j=0;j<seedDrops.Length;j++)
            {
                float t=(seedTime-(j<3?.163f:.48f))/.215f;
                var drop=cultivating?soilDrops[j]:seedDrops[j];
                bool visible=t>=0 && t<1;
                if(drop.gameObject.activeSelf!=visible) drop.gameObject.SetActive(visible);
                if(!visible) continue;
                float y=cultivating?.136f+.196f*Mathf.Sin(t*Mathf.PI):.304f-.205f*t*t;
                drop.position=bed.TransformPoint((j%3-1)*.61f,y,(j<3?.337f:-.28f)-.061f*t);
                drop.rotation=Quaternion.Euler(230*t,27*j,0);
            }
            if(seedTime>=1) seedBed=-1;
        }

        void FeederMotion(float dt)
        {
            doseTime=Mathf.Clamp01(doseTime+dt/.84f);
            spreaders[doseBed].localRotation=Quaternion.Euler(0,1080*doseTime,0);
            Transform bed=beds[doseBed].transform;
            for(int i=0;i<pellets.Length;i++)
            {
                var grain=pellets[i];
                float t=(doseTime-.017f*i)/.66f;
                bool visible=t>=0 && t<1;
                if(grain.gameObject.activeSelf!=visible) grain.gameObject.SetActive(visible);
                if(!visible) continue;
                Vector3 end=bed.TransformPoint((i%3-1)*.61f+.135f*Mathf.Sin(i*2),.128f,(i/3-2.5f)*.211f);
                grain.position=Vector3.Lerp(spreaders[doseBed].position,end,t)+Vector3.up*(1.39f*t*(1-t));
            }
            if(doseTime>=1) doseBed=-1;
        }
    }
}
