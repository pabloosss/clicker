using UnityEngine;

namespace Potato
{
    public sealed partial class Ranch
    {
        readonly RaycastHit[] nearAim=new RaycastHit[24];
        Stroke stroke;
        float benchTime,exitTime,pickDelay;
        int collected,bucketPick;
        float gainTime,gainX,gainY;
        Vector3 homePosition;
        Quaternion homeRotation;
        bool atBench => stroke!=null;

        void FixedUpdate()
        {
            if(scene && panel==Panel.Play) yard.Snapshot();
        }
        Target PointAt()
        {
            Ray ray=new Ray(eye.transform.position,eye.transform.forward);
            Target normal=null;
            float radius=.14f,limit=Reach;
            if(Physics.Raycast(ray,out RaycastHit hit,Reach,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide))
            {
                normal=hit.collider.GetComponent<Target>();
                if(normal && (normal.kind==Kind.Potato || normal.kind==Kind.Bucket)) return normal;
                if(hit.collider.isTrigger && Physics.Raycast(ray,out var solid,Reach,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                {
                    var item=solid.collider.GetComponent<Target>();
                    if(item && item.kind==Kind.Potato) return item;
                    limit=solid.distance;
                }
                else limit=hit.distance;
            }
            if(f.grip.Present || f.hand.count>=Farm.Capacity && Input.GetKey(KeyCode.E)) return normal;
            // Small aim assist for loose potatoes. A solid surface always wins over a hidden item.
            int n=Physics.SphereCastNonAlloc(ray,radius,nearAim,limit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            float best=radius+.08f;
            for(int i=0;i<n;i++)
            {
                Target t=nearAim[i].collider.GetComponent<Target>();
                if(!t || t.kind!=Kind.Potato || game.Find(t.index)==null) continue;
                Vector3 v=t.transform.position-ray.origin;
                float miss=Vector3.Cross(v,ray.direction).magnitude;
                if(miss>=best || v.magnitude>Reach) continue;
                if(Physics.Raycast(ray.origin,v,out var blocker,v.magnitude,Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) && blocker.collider!=nearAim[i].collider) continue;
                normal=t; best=miss;
            }
            return normal;
        }
        void Pop()
        {
            sound.Bucket(f.hand.count);
            collected=gainTime>0?collected+1:1;
            gainTime=.67f;
            gainX=.5f; gainY=.5f;
            if(!aim) return;
            Vector3 p=eye.WorldToViewportPoint(aim.transform.position);
            gainX=p.x; gainY=1-p.y;
        }
        string FitError() => f.hand.count>=Farm.Capacity?"Wiadro jest pełne":"W wiadrze jest inny produkt";
        void Throw(bool toss)
        {
            Transform cam=eye.transform;
            Vector3 dir=cam.forward;
            float distance=.52f;
            if(Physics.SphereCast(cam.position,.09f,dir,out var hit,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                distance=Mathf.Max(.014f,hit.distance-.025f);
            Vector3 pos=cam.position+dir*distance;
            Vector3 vel=toss?dir*6.6f+Vector3.up*1.35f:dir*.6f;
            if(toss && aim && aim.kind==Kind.Bucket && !f.carrying)
            {
                Vector3 delta=new Vector3(f.bucketX,.422f,f.bucketZ)-pos;
                float time=Mathf.Clamp(delta.magnitude/4.5f,.5f,.95f);
                vel=delta/time-Physics.gravity*(.5f*time);
                vel.x*=1+.11f*time; vel.z*=1+.11f*time;
            }
            game.Release(new Loose {x=pos.x,y=pos.y,z=pos.z,vx=vel.x,vy=vel.y,vz=vel.z,wx=4,wy=2,wz=-5});
        }
        void Explore(float dt)
        {
            f.yaw+=Input.GetAxisRaw("Mouse X")*2.15f;
            f.pitch=Mathf.Clamp(f.pitch-Input.GetAxisRaw("Mouse Y")*2.15f,-83,85);
            Look();
            Vector3 move=new Vector3((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),0,
                (Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0));
            float speed=Input.GetKey(KeyCode.LeftShift)?6.1f:3.85f;
            body.Move((body.transform.TransformDirection(move.normalized)*speed-Vector3.up*6)*dt);
            f.playerX=body.transform.position.x; f.playerZ=body.transform.position.z;
            aim=PointAt();
            yard.ClearSelection();
            bucketPick=aim && aim.kind==Kind.Bucket?
                yard.SelectFromPail(new Ray(eye.transform.position,eye.transform.forward)):0;
            Interact(dt);
            yard.Animate(aim,progress,move.sqrMagnitude>0);
        }
        void Interact(float dt)
        {
            bool key=Input.GetKeyDown(KeyCode.E), tap=Input.GetMouseButtonDown(0);
            bool pressed=Input.GetKey(KeyCode.E)||Input.GetMouseButton(0);
            bool secondary=Input.GetMouseButtonDown(1);
            if(!pressed) waitRelease=false;
            pickDelay-=dt;
            if(f.grip.Present)
            {
                progress=0;
                if(key)
                {
                    bool close=aim && aim.kind==Kind.Bucket;
                    if(game.Pocket(close)) Pop();
                    else Notify(!f.carrying && !close?"Wyceluj w wiadro":FitError());
                }
                else if(tap || secondary) Throw(tap);
                waitRelease=true;
                return;
            }
            if(tap && bucketPick>0)
            {
                if(game.Withdraw(bucketPick)) sound.Click();
                progress=0; waitRelease=true;
                return;
            }
            if(Input.GetKeyDown(KeyCode.Q))
            {
                if(!game.Withdraw()) Notify(f.hand.done>0?"Dokończ pracę przy stanowisku":"Potrzebujesz wiadra z całymi ziemniakami");
                progress=0; waitRelease=true;
                return;
            }
            if(secondary && f.carrying) { Drop(); progress=0; waitRelease=true; return; }
            if(aim && aim.kind==Kind.Potato)
            {
                progress=0;
                if(tap || key && !f.carrying)
                {
                    if(game.Pick(aim.index,false)) sound.Click();
                    waitRelease=true;
                }
                else if(f.carrying && Input.GetKey(KeyCode.E) && (key || pickDelay<=0))
                {
                    if(game.Pick(aim.index,true)) Pop();
                    else if(key) Notify(FitError());
                    pickDelay=.115f;
                    waitRelease=true;
                }
                return;
            }
            var action=Describe(aim);
            if(last!=aim || !pressed || lastAction!=action.label) progress=0;
            last=aim; lastAction=action.label;
            if(waitRelease || !pressed || action.duration<=0) return;
            if(aim.kind==Kind.Station && aim.index!=3 && !f.owns[aim.index])
            {
                BeginWork(aim.index);
                waitRelease=true;
                return;
            }
            bool quick=aim.kind==Kind.Bucket || aim.kind==Kind.Shop ||
                aim.kind==Kind.Station && aim.index==3 && !f.slots[3].batch.Empty;
            progress+=quick?1:dt/action.duration;
            if(progress>=1)
            {
                Use(aim);
                waitRelease=true; progress=0;
            }
        }

        void BeginWork(int i)
        {
            stroke=new Stroke(i);
            homePosition=eye.transform.position;
            homeRotation=eye.transform.rotation;
            benchTime=exitTime=0;
            progress=0;
            yard.OpenBench(i);
        }
        void LeaveWork()
        {
            stroke=null;
            exitTime=benchTime=progress=0;
            yard.CloseBench();
            eye.transform.localPosition=Vector3.up*1.63f;
            Look();
            waitRelease=true;
            aim=last=null;
        }
        void Perform(float dt)
        {
            benchTime+=dt;
            Vector3 center=yard.BenchPosition;
            Vector3 end=center+new Vector3(0,.84f,-.64f);
            float mix=Mathf.SmoothStep(0,1,Mathf.Clamp01(benchTime/.24f));
            if(exitTime>0) mix=Mathf.SmoothStep(0,1,Mathf.Clamp01(exitTime/.19f));
            eye.transform.position=Vector3.Lerp(homePosition,end,mix);
            eye.transform.rotation=Quaternion.Slerp(homeRotation,Quaternion.LookRotation(center-end),mix);
            if(Input.GetMouseButtonDown(1)) { LeaveWork(); return; }
            if(exitTime>0)
            {
                yard.MoveTool(0,0,false,dt);
                exitTime-=dt;
                if(exitTime<=0) LeaveWork();
                return;
            }
            float dx=Input.GetAxisRaw("Mouse X"),dy=Input.GetAxisRaw("Mouse Y");
            bool held=Input.GetMouseButton(0);
            bool strike=benchTime>.14f && stroke.Step(dt,dx,dy,held,Input.GetMouseButtonDown(0),Input.GetKeyDown(KeyCode.E));
            yard.MoveTool(held?dx:0,held?dy:0,strike,dt);
            if(!strike) return;
            if(!game.UseStation(stroke.station)) { LeaveWork(); return; }
            sound.Work(stroke.station);
            if((int)f.hand.stage!=stroke.station) exitTime=.43f;
        }
    }
}
