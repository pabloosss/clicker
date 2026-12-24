using UnityEngine;
using static Potato.Models;

namespace Potato
{
    public sealed partial class Yard
    {
        readonly MeshRenderer[,] fieldRows=new MeshRenderer[6,3];
        readonly Transform[] readyBlooms=new Transform[6], soilSpecks=new Transform[6];
        readonly Transform[] plantingSeeds=new Transform[6], feedGrains=new Transform[18];
        readonly Transform[] plantingMarks=new Transform[3], droplets=new Transform[9];
        readonly Irrigation[] fieldWater=new Irrigation[6];
        readonly Transform[,] mist=new Transform[6,9];
        readonly Material[,] rowPaint=new Material[6,3];
        Transform seedInHand, feedBag;
        int focusBed=-1;
        Soil toolStage, hitStage;
        Vector3 flowAt, hitAt, handOrigin, hitCenter;
        bool working;
        float leverage, follow;

        public void InitFieldwork()
        {
            for(int i=0;i<droplets.Length;i++)
            {
                droplets[i]=m.Round(root,0,0,0,.025f,.055f,.025f,"6FDBF8");
                droplets[i].gameObject.SetActive(false);
            }
            seedInHand=m.Group(right,"Sadzeniak",new Vector3(-.02f,.06f,.074f));
            m.Round(seedInHand,0,0,0,.142f,.107f,.118f,"D59244");
            m.Box(seedInHand,-.018f,.06f,0,.018f,.054f,.014f,Leaf,23);
            m.Round(seedInHand,.026f,.047f,.006f,.049f,.035f,.023f,"99BA54");
            seedInHand.gameObject.SetActive(false);

            feedBag=m.Group(right,"Nawóz",new Vector3(.012f,.056f,.09f));
            m.Box(feedBag,0,0,0,.146f,.218f,.115f,Milk);
            m.Box(feedBag,0,-.038f,0,.152f,.095f,.119f,Pine);
            m.Box(feedBag,0,.106f,0,.16f,.018f,.127f,Oak);
            m.Box(feedBag,0,.117f,0,.13f,.01f,.097f,"6C5033");
            m.Round(feedBag,0,-.035f,-.062f,.059f,.074f,.013f,Gold);
            feedBag.gameObject.SetActive(false);

            for(int i=0;i<6;i++)
            {
                var t=beds[i].transform;
                readyBlooms[i]=m.Group(t,"Dojrzałe kwiaty",Vector3.zero);
                soilSpecks[i]=m.Group(t,"Nawożona ziemia",Vector3.zero);
                for(int j=0;j<6;j++)
                {
                    float x=(j%3-1)*.61f,z=j<3?-.32f:.32f;
                    m.Round(readyBlooms[i],x+.04f,.59f,z,.084f,.064f,.078f,Gold);
                    m.Round(readyBlooms[i],x+.123f,.54f,z+.059f,.092f,.084f,.091f,Milk);
                    m.Round(soilSpecks[i],x-.102f,.122f,z+.187f,.039f,.028f,.037f,"E5C982");
                    m.Round(soilSpecks[i],x+.106f,.129f,z-.153f,.031f,.029f,.034f,"E5C982");
                }
                for(int j=0;j<9;j++)
                {
                    var drop=mist[i,j]=m.Round(t,0,0,0,.026f,.044f,.026f,"83DBF4");
                    drop.gameObject.SetActive(false);
                }
                readyBlooms[i].gameObject.SetActive(false);
                soilSpecks[i].gameObject.SetActive(false);
                plantingSeeds[i]=m.Round(root,0,0,0,.155f,.106f,.123f,"CD8B42");
                plantingSeeds[i].gameObject.SetActive(false);
            }
            for(int i=0;i<3;i++)
            {
                plantingMarks[i]=m.Round(root,0,0,0,.166f,.028f,.14f,Gold);
                plantingMarks[i].gameObject.SetActive(false);
            }
            for(int i=0;i<feedGrains.Length;i++)
            {
                feedGrains[i]=m.Round(root,0,0,0,.032f,.029f,.031f,i%2==0?Oak:Milk);
                feedGrains[i].gameObject.SetActive(false);
            }
        }

        public void HideFieldPose()
        {
            focusBed=-1;
            working=false;
            leverage=0;
        }

        public void FieldPose(int i, Soil stage, bool engaged, Vector3 point,float tension,Irrigation water=null)
        {
            focusBed=i;
            working=engaged;
            toolStage=stage;
            flowAt=point;
            leverage=tension;
            if(water!=null) fieldWater[i]=water;
        }

        void PaintRow(int i,int j,string paint)
        {
            var row=fieldRows[i,j];
            if(!row) return;
            var next=m.Paint(paint);
            if(rowPaint[i,j]==next) return;
            row.sharedMaterial=next;
            rowPaint[i,j]=next;
        }

        public void BedImpact(int i,Soil stage,Vector3 contact)
        {
            hitStage=stage;
            hitCenter=beds[i].transform.position;
            hitAt=contact;
            handOrigin=right.TransformPoint(-.01f,.066f,.108f);
            follow=.46f;
        }

        public void FieldMotion(float dt)
        {
            follow=Mathf.Max(0,follow-dt);
            float phase=1-follow/.46f;
            float bounce=Mathf.Sin(phase*Mathf.PI);
            bool playing=follow>0;
            bool pointed=focusBed>=0 && !f.grip.Present;
            bool finishing=playing && phase<.76f && !working;
            Soil tool=finishing?hitStage:toolStage;
            bool spray=pointed && working && toolStage==Soil.Planted;

            for(int i=0;i<f.Area;i++)
            {
                var plot=f.plots[i];
                bool ripe=plot.soil==Soil.Ripe;
                readyBlooms[i].gameObject.SetActive(ripe);
                soilSpecks[i].gameObject.SetActive(plot.enriched);
                if(ripe)
                {
                    float wobble=Time.time*3f+i;
                    readyBlooms[i].localPosition=Vector3.up*(Mathf.Sin(wobble)*.018f);
                    readyBlooms[i].localScale=Vector3.one*(1+.024f*Mathf.Cos(wobble));
                }
                if(plot.soil!=Soil.Planted && fieldWater[i]!=null)
                {
                    fieldWater[i].Clear();
                    fieldWater[i]=null;
                }
                for(int j=0;j<3;j++)
                {
                    float wet=plot.soil>=Soil.Wet?1:fieldWater[i]?[j]??0;
                    PaintRow(i,j,plot.soil==Soil.Grass?"94A843":
                        wet>.8f?"493029":wet>.32f?"674231":"966141");
                }
                bool irrigation=f.owns[Farm.Sprinkler] && plot.soil==Soil.Wet && plot.growth<.08f;
                if(irrigation) sprinklers[i].Rotate(0,dt*320,0);
                for(int j=0;j<9;j++)
                {
                    var drop=mist[i,j];
                    if(drop.gameObject.activeSelf!=irrigation) drop.gameObject.SetActive(irrigation);
                    if(!irrigation) continue;
                    float t=Mathf.Repeat(Time.time*1.72f+j*.225f,1);
                    var destination=new Vector3((j%3-1)*.612f,.136f,(j/3-1)*.454f);
                    drop.localPosition=Vector3.Lerp(new Vector3(.9f,.594f,.6f),destination,t)+Vector3.up*(1.41f*t*(1-t));
                }
            }

            feedBag.gameObject.SetActive(pointed && tool==Soil.Wet &&
                (finishing || !f.plots[focusBed].enriched && f.cash>=1));
            seedInHand.gameObject.SetActive(pointed && tool==Soil.Dug && !finishing);
            if(pointed)
            {
                spade.gameObject.SetActive(tool==Soil.Grass || tool==Soil.Ripe);
                can.gameObject.SetActive(tool==Soil.Planted);
                if(tool==Soil.Planted)
                {
                    if(spray)
                    {
                        right.localPosition=new Vector3(.205f,-.143f,.475f);
                        right.localRotation=Quaternion.Euler(37,-16,13);
                    }
                }
                else if(tool==Soil.Dug || tool==Soil.Wet)
                {
                    float cast=finishing?bounce:working?-.38f:0;
                    right.localPosition=new Vector3(.234f-.125f*cast,-.185f+.065f*cast,.442f+.125f*cast);
                    right.localRotation=Quaternion.Euler(tool==Soil.Wet?cast*84:-14+cast*34,-21,14+cast*35);
                }
                else
                {
                    bool lift=tool==Soil.Ripe;
                    float strike=finishing?bounce:0;
                    float pressure=lift && !finishing?leverage:0;
                    right.localPosition=new Vector3(.239f-.123f*strike,-.21f-.06f*pressure+
                        (lift?.125f:-.068f)*strike,.435f+.087f*pressure+.127f*strike);
                    right.localRotation=Quaternion.Euler(5+pressure*24+(lift?-37:28)*strike,-17,8-strike*25);
                }
            }

            for(int j=0;j<plantingMarks.Length;j++)
            {
                var marker=plantingMarks[j];
                bool show=pointed && working && toolStage==Soil.Dug;
                marker.gameObject.SetActive(show);
                if(show) marker.position=beds[focusBed].transform.position+
                    new Vector3((j-1)*.61f,.151f,flowAt.z*.5f);
            }
            for(int i=0;i<droplets.Length;i++)
            {
                var drop=droplets[i];
                if(drop.gameObject.activeSelf!=spray) drop.gameObject.SetActive(spray);
                if(!spray) continue;
                float t=Mathf.Repeat(Time.time*3.1f+i/(float)droplets.Length,1);
                Vector3 source=can.TransformPoint(-.07f,.1f,.51f);
                Vector3 target=beds[focusBed].transform.position+flowAt+
                    new Vector3(.13f*Mathf.Sin(7*i),0,.147f*Mathf.Cos(5*i));
                Vector3 p=Vector3.Lerp(source,target,t);
                p.y=Mathf.Lerp(source.y,target.y,t*t);
                drop.position=p;
            }

            for(int j=0;j<plantingSeeds.Length;j++)
            {
                float t=Mathf.Clamp01(phase*1.52f-j*.087f);
                var seed=plantingSeeds[j];
                bool sow=playing && hitStage==Soil.Dug && t>0 && t<1;
                seed.gameObject.SetActive(sow);
                if(!sow) continue;
                float row=j%3-1;
                Vector3 target=hitCenter+new Vector3(row*.61f,.128f,(j<3?-.29f:.29f)+hitAt.z*.38f);
                seed.position=Vector3.Lerp(handOrigin,target,t)+Vector3.up*(1.38f*t*(1-t));
                seed.rotation=Quaternion.Euler(t*280,51*j,29*j);
            }
            for(int j=0;j<feedGrains.Length;j++)
            {
                var grain=feedGrains[j];
                float t=Mathf.Clamp01(phase*1.36f-j*.019f);
                bool scatter=playing && hitStage==Soil.Wet && t>0 && t<1;
                grain.gameObject.SetActive(scatter);
                if(!scatter) continue;
                Vector3 target=hitCenter+new Vector3(.82f*Mathf.Sin(4.1f*j),.132f,.55f*Mathf.Cos(3.62f*j));
                grain.position=Vector3.Lerp(handOrigin,target,t)+Vector3.up*(.95f*t*(1-t));
            }
        }
    }
}
