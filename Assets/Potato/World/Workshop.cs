using UnityEngine;
using UnityEngine.AI;
using static Potato.Models;

namespace Potato
{
    public sealed partial class Yard
    {
        readonly Transform[] plants=new Transform[6], sprinklers=new Transform[6],
            tools=new Transform[6], motors=new Transform[6], belts=new Transform[5], rotors=new Transform[6];
        readonly MeshRenderer[] soils=new MeshRenderer[6], indicators=new MeshRenderer[6];
        readonly Cargo.View[] goods=System.Array.ConvertAll(new int[6],i=>new Cargo.View());
        readonly Cargo.View onRack=new Cargo.View(), inCrate=new Cargo.View(), inHands=new Cargo.View(), inTransit=new Cargo.View();
        readonly Transform[] droplets=new Transform[9], steam=new Transform[6];
        readonly Cargo.View lifted=new Cargo.View();
        Transform arms, pail, right, left, spade, knife, can, shaker, worker, workerPail, legL, legR, unit;
        NavMeshAgent agent;
        int goal=-1;
        float task, stride;

        void Field()
        {
            for(int i=0;i<6;i++)
            {
                float x=FieldLayout.X(i),z=FieldLayout.Z(i);
                beds[i]=Hit(Kind.Plot,i,new Vector3(x,.08f,z),new Vector3(2.06f,.19f,1.53f));
                var t=beds[i].transform;
                Ground(new Vector3(x,.18f,z),new Vector3(2,.42f,1.4f),1);
                soils[i]=m.Box(t,0,.01f,0,2,.14f,1.45f,Wood).GetComponent<MeshRenderer>();
                for(int s=-1;s<=1;s+=2)
                {
                    m.Box(t,0,.047f,s*.753f,2.1f,.155f,.068f,Oak);
                    m.Box(t,s*1.022f,.047f,0,.068f,.155f,1.45f,Wood);
                }
                plants[i]=m.Group(t,"Ziemniaki",Vector3.up*.085f);
                for(int j=-1;j<=1;j++)
                {
                    m.Round(t,j*.61f,.07f,0,.43f,.12f,1.3f,"845132");
                    for(int s=-1;s<=1;s+=2)
                    {
                        m.Round(plants[i],j*.61f,.1f,s*.32f,.46f,.49f,.52f,"488536");
                        m.Round(plants[i],j*.61f+.1f,.26f,s*.32f,.34f,.36f,.42f,Leaf);
                        m.Round(plants[i],j*.61f,.39f,s*.32f,.11f,.12f,.1f,Milk);
                    }
                }
                sprinklers[i]=m.Group(t,"Zraszacz",new Vector3(.9f,.12f,.6f));
                m.Can(sprinklers[i],0,.23f,0,.049f,.46f,Blue);
                m.Box(sprinklers[i],0,.47f,0,.23f,.053f,.06f,Gold);
            }
        }
        void Worktops()
        {
            for(int i=0;i<6;i++)
            {
                float x=-5+i*2;
                stations[i]=Hit(Kind.Station,i,new Vector3(x,.79f,5.96f),new Vector3(1.82f,1.58f,1.38f));
                // Keep the entire station easy to target, but let a thrown potato land on its top.
                var solid=stations[i].GetComponent<BoxCollider>();
                solid.isTrigger=true;
                solid.size=new Vector3(1.82f,1.8f,1.38f);
                solid.center=Vector3.up*.11f;
                var surface=stations[i].gameObject.AddComponent<BoxCollider>();
                surface.size=new Vector3(1.76f,1.03f,1.29f);
                surface.center=new Vector3(0,-.275f,0);
                var t=m.Group(set,"Stół",new Vector3(x,0,5.96f));
                m.Box(t,0,.5f,0,1.64f,.9f,1.17f,i%2==0?Pine:"236458");
                m.Box(t,0,.98f,0,1.76f,.096f,1.32f,Oak);
                m.Box(t,0,.69f,-.591f,1.54f,.042f,.04f,Milk);
                m.Sign(t,"0"+(i+1),0,.41f,-.61f,.3f);
                m.Box(t,0,1.76f,.53f,1.78f,.36f,.11f,Dark);
                m.Sign(t,game.rules.recipes[i].station.ToUpperInvariant(),0,1.76f,.46f,.196f);
                var basePos=new Vector3(x,1.03f,5.96f);
                var a=tools[i]=m.Group(root,"Ręcznie",basePos);
                switch(i)
                {
                    case 0:
                        m.Box(a,0,.04f,0,1.19f,.1f,.76f,Tin);
                        m.Box(a,0,.094f,0,1.04f,.02f,.62f,"71CAD0");
                        m.Can(a,-.42f,.31f,.39f,.08f,.62f,Tin);
                        m.Box(a,-.42f,.61f,.19f,.08f,.08f,.4f,Tin);
                        break;
                    case 1: case 2:
                        m.Box(a,0,.04f,0,1.18f,.08f,.77f,"F5CF81");
                        m.Box(a,.33f,.12f,-.25f,.31f,.062f,.068f,Dark);
                        m.Box(a,.032f,.12f,-.25f,.31f,.035f,.138f,Tin);
                        break;
                    case 3:
                        m.Box(a,0,.053f,0,1.07f,.106f,.78f,Dark);
                        m.Can(a,0,.23f,0,.71f,.29f,Tin);
                        m.Can(a,0,.377f,0,.65f,.015f,Gold);
                        m.Box(a,0,.29f,0,1,.08f,.1f,Dark);
                        break;
                    case 4:
                        m.Can(a,0,.094f,0,.65f,.19f,Tin);
                        m.Can(a,0,.19f,0,.57f,.017f,Gold);
                        m.Can(a,-.54f,.195f,0,.22f,.39f,Milk);
                        m.Can(a,-.54f,.4f,0,.23f,.065f,Blue);
                        break;
                    case 5:
                        for(int j=0;j<5;j++) m.Box(a,-.51f,.025f+j*.044f,0,.4f,.04f,.51f,j%2==0?Red:Gold);
                        m.Box(a,.28f,.135f,0,.68f,.27f,.53f,Wood);
                        m.Box(a,.28f,.273f,0,.655f,.015f,.51f,Dark);
                        break;
                }
                var machine=motors[i]=m.Group(root,"Automat",basePos);
                var casing=machine.gameObject.AddComponent<BoxCollider>();
                casing.size=new Vector3(1.59f,.62f,1.065f);
                casing.center=Vector3.up*.31f;
                m.Box(machine,0,.31f,0,1.59f,.62f,1.06f,Tin);
                m.Box(machine,0,.59f,0,1.63f,.065f,1.1f,Gold);
                m.Box(machine,0,.33f,-.55f,1.46f,.44f,.055f,Dark);
                rotors[i]=m.Group(machine,"Napęd",new Vector3(-.26f,.33f,-.603f));
                for(int n=0;n<3;n++) m.Box(rotors[i],0,0,0,.36f,.046f,.06f,Milk,n*60);
                indicators[i]=m.Box(machine,.48f,.33f,-.597f,.18f,.18f,.028f,Leaf).GetComponent<MeshRenderer>();
                if(i==5) continue;
                belts[i]=m.Group(root,"Przenośnik",basePos+new Vector3(1,.57f,0));
                m.Box(belts[i],0,0,0,.52f,.105f,.76f,Dark);
                for(int j=-2;j<=2;j++) m.Box(belts[i],j*.098f,.055f,0,.049f,.034f,.72f,Tin);
            }
        }
        Transform Pail(Transform parent,Vector3 position)
        {
            var tr=m.Group(parent,"Wiadro",position);
            m.Can(tr,0,-.326f,0,.471f,.026f,Blue);
            m.Can(tr,0,-.313f,0,.435f,.008f,"16465C");
            for(int i=0;i<14;i++)
            {
                var wall=m.Group(tr,"Ścianka",Vector3.zero);
                wall.localRotation=Quaternion.Euler(0,i*360f/14,0);
                m.Box(wall,0,-.17f,.232f,.11f,.34f,.018f,i%2==0?Blue:"2F8194");
                m.Box(wall,0,0,.232f,.114f,.029f,.031f,Milk);
            }
            for(int s=-1;s<=1;s+=2) m.Box(tr,s*.233f,.082f,0,.026f,.26f,.03f,Tin);
            m.Box(tr,0,.217f,0,.5f,.03f,.032f,Wood);
            return tr;
        }
        public void Hands(Transform camera)
        {
            arms=m.Group(camera,"Ręce",Vector3.zero);
            for(int i=0;i<droplets.Length;i++) droplets[i]=m.Round(root,0,0,0,.025f,.055f,.025f,"6FDBF8");
            for(int i=0;i<steam.Length;i++) steam[i]=m.Round(root,0,0,0,.06f,.06f,.06f,Milk);
            left=m.Group(arms,"Lewa",new Vector3(-.29f,-.17f,.64f));
            right=m.Group(arms,"Prawa",new Vector3(.32f,-.24f,.5f));
            foreach(var tr in new[]{left,right})
            {
                m.Box(tr,0,-.055f,-.2f,.126f,.13f,.38f,Pine).localEulerAngles=new Vector3(-16,0,0);
                m.Box(tr,0,-.009f,-.075f,.14f,.13f,.07f,Milk);
                m.Round(tr,0,0,0,.152f,.149f,.198f,"EBAB76");
                m.Round(tr,tr==left?.044f:-.044f,.054f,.01f,.061f,.063f,.12f,"F4B886");
            }
            pail=Pail(left,new Vector3(0,-.218f,.01f));
            bucket=Hit(Kind.Bucket,0,Vector3.zero,new Vector3(.54f,.58f,.54f),true);
            spade=m.Group(right,"Łopatka",Vector3.zero);
            m.Box(spade,0,.028f,.12f,.052f,.055f,.39f,Wood);
            m.Box(spade,0,.024f,.4f,.19f,.045f,.24f,Tin);
            knife=m.Group(right,"Nóż",Vector3.zero);
            m.Box(knife,0,0,.06f,.043f,.049f,.27f,Wood);
            m.Box(knife,0,.03f,.29f,.025f,.096f,.28f,Milk);
            can=m.Group(right,"Konewka",Vector3.zero);
            m.Can(can,0,-.02f,.2f,.27f,.24f,Pine);
            m.Box(can,-.07f,.032f,.42f,.069f,.066f,.32f,Pine).localEulerAngles=Vector3.left*28;
            shaker=m.Group(right,"Sól",Vector3.up*.05f);
            m.Can(shaker,0,0,0,.077f,.21f,Milk);
            m.Can(shaker,0,.117f,0,.081f,.04f,Blue);
        }
        public void Animate(Target aim,float progress,bool moving)
        {
            float wave=Mathf.Sin(progress*Mathf.PI);
            float chop=wave*Mathf.Sin(6*progress*Mathf.PI);
            arms.localPosition=Vector3.up*(moving?.012f*Mathf.Sin(Time.time*11):0);
            right.localPosition=new Vector3(.31f-wave*.18f,-.24f+wave*.09f+chop*.06f,.48f+wave*.18f);
            right.localRotation=Quaternion.Euler(13+chop*33,-23,wave*48);
            left.localPosition=new Vector3(-.3f+wave*.09f,-.167f+wave*.07f,.64f+wave*.13f);
            left.localRotation=Quaternion.Euler(wave*28,0,-wave*23);
            bool field=aim && aim.kind==Kind.Plot && !f.grip.Present;
            if(f.grip.Present)
            {
                right.localPosition=new Vector3(.226f,-.163f,.425f);
                right.localRotation=Quaternion.Euler(-13,-12,28);
            }
            bool water=field && f.plots[aim.index].soil==Soil.Planted;
            can.gameObject.SetActive(water);
            spade.gameObject.SetActive(field&&!water);
            knife.gameObject.SetActive(!f.grip.Present && aim && aim.kind==Kind.Station && (aim.index==1||aim.index==2) && !f.owns[aim.index]);
            shaker.gameObject.SetActive(!f.grip.Present && aim && aim.kind==Kind.Station && aim.index==4&&!f.owns[4]);
            bucket.gameObject.SetActive(!f.carrying);
            bucket.transform.position=new Vector3(f.bucketX,.29f,f.bucketZ);
            Transform carrier=f.carrying?left:bucket.transform;
            if(pail.parent!=carrier)
            {
                pail.SetParent(carrier,false);
                pail.localPosition=f.carrying?new Vector3(0,-.218f,.01f):Vector3.up*.065f;
            }
            bool processing=progress>0 && aim && aim.kind==Kind.Station && !f.hand.Empty;
            cargo.Show(inHands,processing?default:f.hand,pail,Vector3.up*.063f,.87f);
            Vector3 from=pail.position+Vector3.up*.065f, pos=from;
            if(processing)
            {
                bool feed=f.owns[aim.index] || aim.index==3;
                float mix=feed?progress:Mathf.Min(1,Mathf.Min(progress,1-progress)*4);
                Vector3 to=aim.transform.position;
                to.y=f.owns[aim.index]?1.7f:aim.index==3?1.44f:1.23f;
                pos=Vector3.Lerp(from,to,mix)+Vector3.up*(Mathf.Sin(mix*Mathf.PI)*.22f+.035f*chop);
            }
            cargo.Show(lifted,processing?f.hand:default,root,pos,.92f);
            for(int i=0;i<droplets.Length;i++)
            {
                bool pouring=water && progress>0;
                droplets[i].gameObject.SetActive(pouring);
                if(!pouring) continue;
                float t=Mathf.Repeat(i*.112f+progress*2.7f,1);
                Vector3 target=aim.transform.position+new Vector3(Mathf.Sin(i)*.27f,.14f,Mathf.Cos(i)*.31f);
                droplets[i].position=Vector3.Lerp(can.TransformPoint(-.07f,.10f,.51f),target,t*t);
            }
            for(int i=0;i<steam.Length;i++)
            {
                Slot pan=f.slots[3];
                bool hot=!pan.batch.Empty && !pan.Ready(3);
                steam[i].gameObject.SetActive(hot);
                if(!hot) continue;
                float t=Mathf.Repeat(pan.elapsed*1.35f+i*.167f,1);
                steam[i].position=new Vector3(1+.22f*Mathf.Cos(i), (f.owns[3]?1.8f:1.45f)+.53f*t,5.92f+Mathf.Sin(i)*.24f);
                steam[i].localScale=Vector3.one*(.07f*(1-t));
            }
        }
        void MakeWorker()
        {
            worker=m.Group(root,"Maja",new Vector3(f.workerX,0,f.workerZ));
            unit=m.Group(worker,"Rolniczka",Vector3.zero);
            legL=m.Group(unit,"L",new Vector3(-.115f,.73f,0));
            legR=m.Group(unit,"P",new Vector3(.115f,.73f,0));
            foreach(var leg in new[]{legL,legR})
            {
                m.Box(leg,0,-.31f,0,.19f,.63f,.21f,Blue);
                m.Box(leg,0,-.63f,.043f,.196f,.18f,.31f,Dark);
            }
            m.Box(unit,0,1,0,.48f,.59f,.32f,Gold);
            m.Box(unit,0,.89f,0,.49f,.38f,.34f,Blue);
            m.Round(unit,0,1.48f,0,.445f,.51f,.43f,"E8A175");
            m.Round(unit,0,1.5f,-.121f,.48f,.53f,.36f,"643723");
            m.Can(unit,0,1.69f,0,.73f,.071f,Oak);
            m.Can(unit,0,1.78f,0,.46f,.185f,Gold);
            for(int s=-1;s<=1;s+=2)
            {
                m.Round(unit,s*.084f,1.5f,.189f,.039f,.058f,.044f,Dark);
                m.Box(unit,s*.157f,1.178f,.165f,.056f,.23f,.025f,Blue);
                m.Box(unit,s*.306f,1,.1f,.14f,.49f,.17f,Gold).localEulerAngles=Vector3.left*27;
                m.Round(unit,s*.305f,.797f,.225f,.162f,.2f,.178f,"E8A175");
            }
            workerPail=Pail(unit,new Vector3(.31f,.59f,.33f));
            if(instance.valid && NavMesh.SamplePosition(worker.position,out var pt,3,NavMesh.AllAreas))
            {
                worker.position=pt.position;
                agent=worker.gameObject.AddComponent<NavMeshAgent>();
                agent.radius=.28f; agent.height=1.84f; agent.acceleration=12; agent.angularSpeed=420;
            }
            worker.gameObject.SetActive(f.owns[Farm.Worker]);
        }
        public void Work(float delta)
        {
            if(!f.owns[Farm.Worker]) return;
            if(!worker.gameObject.activeSelf) worker.gameObject.SetActive(true);
            int next=game.WorkerTarget();
            Vector3 dest=next==6?new Vector3(-5.6f,0,3.54f):next<0?worker.position:
                beds[next].transform.position+Vector3.back*1.44f;
            dest.y=0;
            float speed=1+Mathf.Min(.6f,f.xp*.045f);
            bool nav=agent && agent.isOnNavMesh;
            if(next!=goal)
            {
                goal=next; task=0;
                if(nav)
                {
                    if(next<0) agent.ResetPath();
                    else agent.SetDestination(dest);
                }
            }
            bool walking=next>=0 && Vector3.Distance(worker.position,dest)>.39f;
            if(nav) agent.speed=2.35f*speed;
            if(walking)
            {
                if(!nav || (!agent.pathPending && agent.pathStatus!=NavMeshPathStatus.PathComplete))
                {
                    var p=Vector3.MoveTowards(worker.position,dest,delta*speed*2.35f);
                    worker.LookAt(dest);
                    if(nav) agent.Warp(p); else worker.position=p;
                }
                stride+=delta*10;
            }
            else if(next>=0)
            {
                var point=next==6?crate.transform.position:beds[next].transform.position;
                point.y=worker.position.y;
                worker.LookAt(point);
                task+=delta*speed;
                if(task>=game.rules.machines[Farm.Worker].seconds)
                {
                    game.WorkerAction(next);
                    task=0;
                }
            }
            unit.localEulerAngles=Vector3.right*(task>0?18+Mathf.Sin(task*9)*13:0);
            legL.localEulerAngles=Vector3.right*(walking?Mathf.Sin(stride)*28:0);
            legR.localEulerAngles=-legL.localEulerAngles;
            workerPail.gameObject.SetActive(!f.workerLoad.Empty);
            cargo.Show(inTransit,f.workerLoad,workerPail,Vector3.up*.06f);
            f.workerX=worker.position.x; f.workerZ=worker.position.z;
        }
        public void Refresh(Camera cam,float delta)
        {
            AnimateDirt(delta);
            float phase=(f.time/Farm.Day+.14f)*Mathf.PI*2;
            float daylight=Mathf.Clamp01(.48f+.75f*Mathf.Sin(phase));
            sun.transform.rotation=Quaternion.Euler(22+daylight*31, -42+f.time*.23f,0);
            sun.intensity=.28f+daylight*1.04f;
            sun.color=Color.Lerp(Hex("8BB6FF"),Hex("FFE7BB"),daylight);
            cam.backgroundColor=RenderSettings.fogColor=Color.Lerp(Hex("203255"),Hex("91D2E8"),daylight);
            RenderSettings.ambientSkyColor=Color.Lerp(Hex("7183AC"),Hex("E4F6FF"),daylight);
            RenderSettings.ambientEquatorColor=Color.Lerp(Hex("5B6181"),Hex("FFEAC7"),daylight);
            RenderSettings.ambientGroundColor=Hex("977155");
            blades.Rotate(0,0,delta*16);
            for(int i=0;i<6;i++)
            {
                Plot p=f.plots[i];
                beds[i].gameObject.SetActive(i<f.Area);
                soils[i].sharedMaterial=m.Paint(p.soil==Soil.Grass?"94A843":p.soil==Soil.Dug?"A16843":p.soil==Soil.Planted?"965434":"5F3927");
                plants[i].gameObject.SetActive(p.soil>=Soil.Planted);
                plants[i].localScale=Vector3.one*(.15f+.92f*p.growth);
                sprinklers[i].gameObject.SetActive(f.owns[Farm.Sprinkler]);
                tools[i].gameObject.SetActive(!f.owns[i]);
                motors[i].gameObject.SetActive(f.owns[i]);
                if(i<5) belts[i].gameObject.SetActive(f.owns[i]&&f.owns[i+1]);
                var slot=f.slots[i];
                bool busy=!slot.batch.Empty && !slot.Ready(i);
                if(busy) rotors[i].Rotate(0,0,220*delta);
                indicators[i].sharedMaterial=m.Paint(busy?Gold:slot.batch.Empty?Pine:"9BEC6C");
                float h=f.owns[i]?1.7f:1.425f;
                float bob=busy?.028f*Mathf.Sin(Time.time*12):0;
                cargo.Show(goods[i],slot.batch,root,new Vector3(-5+2*i+slot.belt*2,h+bob,5.92f));
                if(i==3 && busy)
                    cargo.Tint(goods[i],slot.elapsed<Farm.Perfect?"FFE39D":
                        slot.elapsed<=Farm.Burn || f.owns[i]?Gold:"934326");
            }
            cargo.Show(onRack,f.rack,root,new Vector3(6.48f,.98f,4.59f));
            cargo.Show(inCrate,f.crate,root,new Vector3(-6.48f,.98f,4.59f));
        }
    }
}
