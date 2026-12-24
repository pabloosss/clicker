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
            bool sweeping=f.owns[Farm.Rake] && Input.GetKey(KeyCode.E) && f.carrying && !f.grip.Present;
            float radius=sweeping?.65f:.14f,limit=Reach;
            if(Physics.Raycast(ray,out RaycastHit hit,Reach,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide))
            {
                normal=hit.collider.GetComponent<Target>();
                if(normal && (normal.kind==Kind.Potato || normal.kind==Kind.Bucket)) return normal;
                if(normal && (normal.kind==Kind.Stock || normal.kind==Kind.Cellar))
                {
                    if(!f.grip.Present && Physics.Raycast(ray,out var front,Reach,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                        && front.collider.TryGetComponent<Target>(out var loose) && loose.kind==Kind.Potato) return loose;
                    return normal;
                }
                if(hit.collider.isTrigger && Physics.Raycast(ray,out var solid,Reach,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                {
                    var item=solid.collider.GetComponent<Target>();
                    if(item && item.kind==Kind.Potato) return item;
                    limit=solid.distance;
                }
                else limit=hit.distance;
            }
            if(f.grip.Present || f.hand.count>=Farm.Capacity && Input.GetKey(KeyCode.E)) return normal;
            if(sweeping && normal && normal.kind!=Kind.Plot) return normal;
            if(workingBed>=0) return normal;
            // Small aim assist for loose potatoes. A solid surface always wins over a hidden item.
            int n=Physics.SphereCastNonAlloc(ray,radius,nearAim,limit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            float best=radius+.08f;
            for(int i=0;i<n;i++)
            {
                Target t=nearAim[i].collider.GetComponent<Target>();
                if(!t || t.kind!=Kind.Potato) continue;
                var loose=game.Find(t.index);
                if(loose==null || sweeping && !game.Fits(loose.item)) continue;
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
        string FitError() => f.hand.done>0?"Dokończ rozpoczętą partię":
            f.hand.count>=Farm.Capacity?"Wiadro jest pełne":"W wiadrze jest inny produkt";
        bool AimedThrow => aim && (aim.kind==Kind.Stock || aim.kind==Kind.Cellar || aim.kind==Kind.Bucket && !f.carrying);
        bool ClearToCatch => aim.kind==Kind.Cellar?(int)f.grip.stage==aim.index && game.PreviewDeposit()>0:
            aim.kind==Kind.Stock?game.CanDeposit(aim.index):game.Fits(f.grip);
        int Launch(bool toss,out Vector3 pos,out Vector3 vel)
        {
            Transform cam=eye.transform;
            Vector3 dir=cam.forward;
            Vector3 offset=yard.GripPosition-cam.position;
            pos=cam.position+offset;
            if(Physics.SphereCast(cam.position,.09f,offset.normalized,out var hit,offset.magnitude,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                pos=cam.position+offset.normalized*Mathf.Max(.014f,hit.distance-.025f);
            vel=toss?dir*6.6f+Vector3.up*1.35f:dir*.6f;
            if(toss && AimedThrow)
            {
                Vector3 target=aim.kind==Kind.Cellar?yard.CellarMouth(aim.index):
                    aim.kind==Kind.Stock?yard.Mouth(aim.index):new Vector3(f.bucketX,Handling.BucketLip,f.bucketZ);
                Vector3 delta=target-pos;
                float step=Time.fixedDeltaTime;
                int steps=Handling.FlightSteps(delta.magnitude,step);
                vel=new Vector3(Handling.LaunchSpeed(delta.x,0,Handling.Drag,step,steps),
                    Handling.LaunchSpeed(delta.y,Physics.gravity.y,Handling.Drag,step,steps),
                    Handling.LaunchSpeed(delta.z,0,Handling.Drag,step,steps));
                return steps;
            }
            return 0;
        }
        void Throw(bool toss)
        {
            Launch(toss,out var pos,out var vel);
            game.Release(new Loose {x=pos.x,y=pos.y,z=pos.z,vx=vel.x,vy=vel.y,vz=vel.z,wx=4,wy=2,wz=-5});
        }
        // Preview the same damped arc as the throw, clipped by solid obstacles.
        void AimArc()
        {
            int steps=Launch(true,out Vector3 pos,out Vector3 vel);
            float dt=Time.fixedDeltaTime;
            int samples=Mathf.Min(10,steps);
            Vector3 last=pos;
            int mark=1;
            Color dot=ClearToCatch?Models.Hex("B3FF89"):Models.Hex("FF7951");
            for(int i=1;i<=steps;i++)
            {
                vel=(vel+Physics.gravity*dt)*(1-Handling.Drag*dt);
                pos+=vel*dt;
                if(i*samples<mark*steps) continue;
                if(Physics.Linecast(last,pos,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) break;
                last=pos;
                Vector3 p=eye.WorldToViewportPoint(pos);
                if(p.z<=0) break;
                float size=mark==samples?10:4;
                float x=p.x*width-size*.5f,y=(1-p.y)*height-size*.5f;
                Fill(x-1,y-1,size+2,size+2,ink);
                Fill(x,y,size,size,dot);
                mark++;
            }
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
            yard.FieldMotion(dt);
        }
        void Interact(float dt)
        {
            bool key=Input.GetKeyDown(KeyCode.E), tap=Input.GetMouseButtonDown(0);
            bool pressed=Input.GetKey(KeyCode.E)||Input.GetMouseButton(0);
            bool secondary=Input.GetMouseButtonDown(1);
            if(!pressed) waitRelease=false;
            pickDelay-=dt;
            if(f.grip.Present || secondary || Input.GetKeyDown(KeyCode.Q) || (aim && aim.kind!=Kind.Plot)) CancelField();
            if(aim && aim.kind==Kind.Sale && Input.GetKeyDown(KeyCode.F))
            {
                int payout=game.DispatchQuote(out int count);
                if(payout>0)
                {
                    yard.ShowShipment();
                    int money=game.Dispatch();
                    sound.Store();
                    Notify("Wysłano "+count+" paczek   +"+money+" zł");
                }
                else Notify("Brak gotowych paczek w magazynie A");
                waitRelease=true;
                return;
            }
            if(aim && aim.kind==Kind.Cellar && !secondary)
            {
                CellarInput(tap,key);
                return;
            }
            if(aim && aim.kind==Kind.Stock && !secondary)
            {
                StockInput(tap,key);
                return;
            }
            if(f.grip.Present)
            {
                progress=0;
                if(key)
                {
                    bool close=aim && aim.kind==Kind.Bucket;
                    var picked=f.grip;
                    if(game.Pocket(close)) { yard.MoveOne(picked); Pop(); }
                    else Notify(!f.carrying && !close?"Wyceluj w wiadro":FitError());
                }
                else if(tap || secondary) Throw(tap);
                waitRelease=true;
                return;
            }
            if(tap && bucketPick>0)
            {
                if(game.Withdraw(bucketPick)) { yard.MoveOne(f.grip); sound.Click(); }
                progress=0; waitRelease=true;
                return;
            }
            if(Input.GetKeyDown(KeyCode.Q))
            {
                if(game.Withdraw()) { yard.MoveOne(f.grip); sound.Click(); }
                else Notify(f.hand.done>0?"Dokończ pracę przy stanowisku":"Potrzebujesz wiadra z całymi ziemniakami");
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
                    pickDelay=f.owns[Farm.Rake]?.052f:.103f;
                    waitRelease=true;
                }
                return;
            }
            if(FieldInput(dt,pressed,key || tap)) return;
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
            bool quick=aim.kind!=Kind.Sale || f.Quote(rules)>0;
            progress+=quick?1:dt/action.duration;
            if(progress>=1)
            {
                Use(aim);
                waitRelease=true; progress=0;
            }
        }

        float benchFov,approach,repeatDelay;
        void BeginWork(int i)
        {
            stroke=new Stroke(i);
            // Holding E can carry through the approach, never into another station.
            repeatDelay=.47f;
            homePosition=eye.transform.position;
            homeRotation=eye.transform.rotation;
            benchFov=eye.fieldOfView;
            benchTime=exitTime=progress=0;
            approach=Mathf.Clamp(Vector3.Distance(homePosition,aim.transform.position)*.105f,.24f,.37f);
            yard.OpenBench(i);
        }
        void LeaveWork()
        {
            // Reverse the same camera path even when cancelling halfway through a zoom.
            exitTime=Mathf.Min(.21f,Mathf.Max(.01f,.21f*benchTime/approach));
        }
        void EndWork()
        {
            stroke=null;
            exitTime=benchTime=progress=0;
            yard.CloseBench();
            eye.fieldOfView=benchFov;
            eye.transform.localPosition=Vector3.up*1.63f;
            Look();
            waitRelease=true;
            aim=last=null;
        }
        void Perform(float dt)
        {
            if(Input.GetMouseButtonDown(1) && exitTime<=0) LeaveWork();
            benchTime+=dt;
            if(exitTime>0)
            {
                exitTime-=dt;
                if(exitTime<=0) { EndWork(); return; }
            }
            Vector3 center=yard.BenchPosition+Vector3.up*.067f;
            Vector3 end=center+new Vector3(0,.68f,-.53f);
            float mix=Mathf.SmoothStep(0,1,Mathf.Min(benchTime/approach,exitTime>0?exitTime/.21f:1));
            // Ease over the lip of the table and keep the full row visible on narrow monitors.
            eye.transform.position=Vector3.Lerp(homePosition,end,mix)+Vector3.up*(mix*(1-mix)*.36f);
            eye.transform.rotation=Quaternion.Slerp(homeRotation,Quaternion.LookRotation(center-end),mix);
            float fov=Mathf.Max(52,2*Mathf.Atan(.74f/(eye.aspect*.86f))*Mathf.Rad2Deg);
            eye.fieldOfView=Mathf.Lerp(benchFov,fov,mix);
            yard.BenchFocus=mix;
            if(exitTime>0)
            {
                yard.MoveTool(stroke,false,dt);
                return;
            }
            bool held=Input.GetMouseButton(0);
            bool tap=Input.GetMouseButtonDown(0);
            bool key=Input.GetKeyDown(KeyCode.E);
            if(!Input.GetKey(KeyCode.E) || key || held) repeatDelay=.47f;
            else if((repeatDelay-=dt)<=0)
            {
                key=true;
                repeatDelay=stroke.station==2?.25f:stroke.station==5?.39f:.34f;
            }
            float dx=Input.GetAxisRaw("Mouse X"),dy=Input.GetAxisRaw("Mouse Y");
            bool strike=stroke.Step(dt,dx,dy,held,tap,key);
            yard.MoveTool(stroke,strike,dt);
            if(!strike) return;
            if(!game.UseStation(stroke.station)) { EndWork(); return; }
            sound.Work(stroke.station);
            if((int)f.hand.stage!=stroke.station)
            {
                // Leave enough time to see the last action, including a one-potato batch.
                exitTime=.43f+Mathf.Max(0,approach-benchTime);
            }
        }
    }
}
