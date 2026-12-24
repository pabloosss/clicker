using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Potato.Editor
{
    public static class PlayCheck
    {
        static void Require(bool condition,string problem)
        {
            if(!condition) throw new InvalidOperationException("Potato Empire • "+problem);
        }

        [MenuItem("Potato Empire/Sprawdź scenę podczas gry",true)]
        static bool CanRun() => EditorApplication.isPlaying;

        [MenuItem("Potato Empire/Sprawdź scenę podczas gry")]
        static void Run()
        {
            Require(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset,"Brak URP");
            Require(Camera.main && Camera.main.GetComponentInParent<CharacterController>(),"Brak postaci FPP");
            var actors=UnityEngine.Object.FindObjectsOfType<Target>(true);
            Require(Array.FindAll(actors,t=>t.kind==Kind.Station).Length==6,"Niepoprawna liczba stanowisk");
            Require(Array.FindAll(actors,t=>t.kind==Kind.Plot).Length==6,"Niepoprawna liczba grządek");
            Require(Array.FindAll(actors,t=>t.kind==Kind.Stock).Length==Farm.StockCount,"Brak skrzyń magazynu");
            Require(Array.FindAll(actors,t=>t.kind==Kind.Cellar).Length==2,"Brak komór magazynu przy polu");
            Physics.SyncTransforms();
            foreach(var t in actors)
            {
                if(!t.isActiveAndEnabled || t.kind==Kind.Bucket) continue;
                if(t.kind==Kind.Potato)
                {
                    Require(t.TryGetComponent<Rigidbody>(out var rigid) && t.TryGetComponent<SphereCollider>(out var hull)
                        && hull.enabled!=rigid.isKinematic && t.index>0,"Błędna fizyka ziemniaka");
                    continue;
                }
                bool side=t.kind==Kind.Shop || t.kind==Kind.Sale;
                Vector3 approach=side?Vector3.left:Vector3.back;
                if(t.kind==Kind.Stock) approach=t.index%2==0?Vector3.left:Vector3.right;
                if(t.kind==Kind.Cellar) approach=Vector3.right;
                Vector3 start=t.transform.position+approach*1.58f;
                start.y=1.65f;
                var hits=Physics.RaycastAll(start,t.transform.position-start,3.35f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide);
                Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
                var first=Array.Find(hits,h=>!h.collider.TryGetComponent<Target>(out var item) || item.kind!=Kind.Potato);
                Require(first.collider && first.collider.GetComponent<Target>()==t,"Nie można wskazać "+t.name);
            }
            var path=new NavMeshPath();
            Require(NavMesh.CalculatePath(new Vector3(-2.4f,0,-5.09f),new Vector3(-5.6f,0,3.54f),NavMesh.AllAreas,path)
                && path.status==NavMeshPathStatus.PathComplete,"Brak drogi z pola do garażu");
            Require(NavMesh.CalculatePath(new Vector3(-2.4f,0,-5.09f),new Vector3(-6.55f,0,Handling.CellarZ(0)),
                NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete,"Brak drogi do magazynu przy polu");
            foreach(string clip in new[]{"Pail","Chop","Rustle","Snap","Wood","Oil","Water"})
                Require(Resources.Load<AudioClip>("Foley/"+clip),"Brak dźwięku "+clip);
            var sample=new Farm {version=1,cash=37,hand=new Batch(4),workerLoad=new Batch(5)};
            sample.owns[0]=true;
            sample.slots[0].batch=new Batch(5);
            Require(sample.Upgrade(),"Błąd migracji poprzedniego zapisu");
            sample.shelves[3]=new Batch(5,90,Stage.Packed);
            sample.autoWash=true;
            sample.hand.done=2;
            sample.rawStock=new Batch(100){items=new Tuber[100]};
            for(int j=0;j<100;j++)
                sample.rawStock.items[j]=new Tuber {id=sample.nextId++,grade=90};
            sample.grip=new Tuber {id=sample.nextId++,grade=90};
            sample.loose.Add(new Loose {item=new Tuber {id=sample.nextId++,grade=100},y=1.1f,vz=3});
            var restored=JsonUtility.FromJson<Farm>(JsonUtility.ToJson(sample));
            Require(restored.Valid() && restored.version==Farm.SaveVersion && restored.autoWash &&
                restored.CellarCount==100 && restored.CellarLimit==100 && restored.Stock(5).stage==Stage.Packed && restored.Stock(5).count==5 && restored.cash==37 && restored.hand.count==4 && restored.hand.done==2 &&
                restored.grip.id==sample.grip.id && restored.loose.Count==1 && restored.loose[0].vz==3 &&
                restored.slots[0].batch.count==5 && restored.workerLoad.count==5,"Uszkodzony zapis");
            int flightCount=ThrowCheck.Run(actors);
            Debug.Log("Potato Empire • URP, FPP, interakcje, NavMesh, zapis JSON i rzuty do skrzyń i magazynu ("+flightCount+") działają.");
        }
    }
}
