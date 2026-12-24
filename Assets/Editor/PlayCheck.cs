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
                bool side=t.kind==Kind.Shop || t.kind==Kind.Sale;
                Vector3 start=t.transform.position+(side?Vector3.left:Vector3.back)*1.58f;
                start.y=1.65f;
                Require(Physics.Raycast(start,t.transform.position-start,out var hit,3.35f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide)
                    && hit.collider.GetComponent<Target>()==t,"Nie można wskazać "+t.name);
            }
            var path=new NavMeshPath();
            Require(NavMesh.CalculatePath(new Vector3(-2.4f,0,-5.09f),new Vector3(-5.6f,0,3.54f),NavMesh.AllAreas,path)
                && path.status==NavMeshPathStatus.PathComplete,"Brak drogi z pola do garażu");
            var sample=new Farm {cash=37,hand=new Batch(4),workerLoad=new Batch(5)};
            sample.owns[0]=true;
            sample.slots[0].batch=new Batch(5);
            var restored=JsonUtility.FromJson<Farm>(JsonUtility.ToJson(sample));
            Require(restored.Valid() && restored.cash==37 && restored.hand.count==4 &&
                restored.slots[0].batch.count==5 && restored.workerLoad.count==5,"Uszkodzony zapis");
            Debug.Log("Potato Empire • URP, FPP, cele interakcji, NavMesh i zapis JSON działają.");
        }
    }
}
