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
                Vector3 start=t.transform.position+(side?Vector3.left:Vector3.back)*1.58f;
                start.y=1.65f;
                var hits=Physics.RaycastAll(start,t.transform.position-start,3.35f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide);
                Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
                var first=Array.Find(hits,h=>!h.collider.TryGetComponent<Target>(out var item) || item.kind!=Kind.Potato);
                Require(first.collider && first.collider.GetComponent<Target>()==t,"Nie można wskazać "+t.name);
            }
            var path=new NavMeshPath();
            Require(NavMesh.CalculatePath(new Vector3(-2.4f,0,-5.09f),new Vector3(-5.6f,0,3.54f),NavMesh.AllAreas,path)
                && path.status==NavMeshPathStatus.PathComplete,"Brak drogi z pola do garażu");
            foreach(string clip in new[]{"Pail","Chop","Rustle","Snap"})
                Require(Resources.Load<AudioClip>("Foley/"+clip),"Brak dźwięku "+clip);
            var sample=new Farm {version=1,cash=37,hand=new Batch(4),workerLoad=new Batch(5)};
            sample.owns[0]=true;
            sample.slots[0].batch=new Batch(5);
            Require(sample.Upgrade(),"Błąd migracji poprzedniego zapisu");
            sample.hand.done=2;
            sample.grip=new Tuber {id=sample.nextId++,grade=90};
            sample.loose.Add(new Loose {item=new Tuber {id=sample.nextId++,grade=100},y=1.1f,vz=3});
            var restored=JsonUtility.FromJson<Farm>(JsonUtility.ToJson(sample));
            Require(restored.Valid() && restored.cash==37 && restored.hand.count==4 && restored.hand.done==2 &&
                restored.grip.id==sample.grip.id && restored.loose.Count==1 && restored.loose[0].vz==3 &&
                restored.slots[0].batch.count==5 && restored.workerLoad.count==5,"Uszkodzony zapis");
            Debug.Log("Potato Empire • URP, FPP, cele interakcji, NavMesh i zapis JSON działają.");
        }
    }
}
