using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Potato.Editor
{
    // Use a private PhysX scene so the test doesn't advance time, sell stock or move the player.
    internal static class ThrowCheck
    {
        public static int Run(Target[] actors)
        {
            Scene test=SceneManager.CreateScene("Rzuty "+Guid.NewGuid(),new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            try
            {
                foreach(var bin in actors)
                {
                    if(bin.kind!=Kind.Stock && bin.kind!=Kind.Cellar) continue;
                    var model=new GameObject(bin.name);
                    SceneManager.MoveGameObjectToScene(model,test);
                    model.transform.SetPositionAndRotation(bin.transform.position,bin.transform.rotation);
                    foreach(var wall in bin.GetComponents<BoxCollider>())
                    {
                        if(wall.isTrigger) continue;
                        var copy=model.AddComponent<BoxCollider>();
                        copy.center=wall.center;
                        copy.size=wall.size;
                    }
                }
                var ball=new GameObject("Ziemniak testowy");
                SceneManager.MoveGameObjectToScene(ball,test);
                ball.AddComponent<SphereCollider>().radius=Handling.Radius;
                var body=ball.AddComponent<Rigidbody>();
                body.mass=.18f;
                body.drag=Handling.Drag;
                body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
                Physics.SyncTransforms();
                var physics=test.GetPhysicsScene();
                int count=0;
                for(int target=0;target<Farm.StockCount+2;target++)
                {
                    bool bulk=target>=Farm.StockCount;
                    int bin=bulk?target-Farm.StockCount:target;
                    var end=bulk?new Vector3(Handling.CellarX,Handling.CellarLip,Handling.CellarZ(bin)):
                        new Vector3(Handling.X(bin),Handling.Lip,Handling.Z(bin));
                    foreach(float distance in new[]{.65f,1.35f,2.4f,3.1f})
                    foreach(float offset in new[]{-.36f,.36f})
                    {
                        var start=end+new Vector3(!bulk && bin%2==0?-distance:distance,.48f,offset);
                        TestFlight(physics,body,bin,start,end,bulk);
                        count++;
                    }
                }
                return count;
            }
            finally { SceneManager.UnloadSceneAsync(test); }
        }
        static void TestFlight(PhysicsScene physics,Rigidbody body,int bin,Vector3 start,Vector3 end,bool bulk)
        {
            float dt=Time.fixedDeltaTime;
            var delta=end-start;
            int n=Handling.FlightSteps(delta.magnitude,dt);
            body.position=start;
            body.velocity=new Vector3(Handling.LaunchSpeed(delta.x,0,Handling.Drag,dt,n),
                Handling.LaunchSpeed(delta.y,Physics.gravity.y,Handling.Drag,dt,n),
                Handling.LaunchSpeed(delta.z,0,Handling.Drag,dt,n));
            body.angularVelocity=new Vector3(4,2,-5);
            body.WakeUp();
            for(int j=0;j<n+3;j++)
            {
                Vector3 a=body.position;
                physics.Simulate(dt);
                Vector3 b=body.position;
                int landed=bulk?Handling.CellarCrossing(a.x,a.y,a.z,b.x,b.y,b.z):Handling.Crossing(a.x,a.y,a.z,b.x,b.y,b.z);
                if(landed==bin) return;
                if(landed>=0) break;
            }
            throw new InvalidOperationException("Chybiony rzut z "+start+" do "+(bulk?"magazynu "+bin:Handling.BinName(bin)));
        }
    }
}
