using System.Collections.Generic;
using UnityEngine;
using static Potato.Models;

namespace Potato
{
    // One rigidbody per intact potato, keyed by its save ID from harvest until slicing.
    public sealed partial class Yard
    {
        sealed class Bulb
        {
            public Target target;
            public Rigidbody body;
            public SphereCollider hull;
            public MeshRenderer skin;
            public Transform marks,model;
            public bool free,sleeping;
            public string paint;
            public int frame;
            public Vector3 start;
            public float flight,duration,arc;
        }
        readonly Dictionary<int,Bulb> bodies=new Dictionary<int,Bulb>();
        readonly List<int> retired=new List<int>();
        readonly Stack<Bulb> pool=new Stack<Bulb>();
        CharacterController player;
        Foley sound;
        int frame;
        PhysicMaterial dirt;

        public void StartPhysics(CharacterController controller,Foley effects)
        {
            player=controller;
            sound=effects;
            dirt=new PhysicMaterial("Ziemniak") {dynamicFriction=.72f,staticFriction=.77f,
                bounciness=.23f,bounceCombine=PhysicMaterialCombine.Maximum};
            BuildBench();
        }
        Bulb CreateBulb()
        {
            var tr=m.Group(root,"Ziemniak",Vector3.zero);
            var view=new Bulb();
            view.target=tr.gameObject.AddComponent<Target>();
            view.target.kind=Kind.Potato;
            view.model=m.Group(tr,"Bulwa",Vector3.zero);
            view.skin=m.Round(view.model,0,0,0,.191f,.145f,.156f,Oak).GetComponent<MeshRenderer>();
            view.marks=m.Group(view.model,"Oczka",Vector3.zero);
            for(int i=0;i<5;i++)
            {
                float a=i*2.39f, h=i*.31f-.6f, r=Mathf.Sqrt(1-h*h);
                m.Round(view.marks,r*.089f*Mathf.Cos(a),h*.071f,r*.073f*Mathf.Sin(a),
                        .019f,.014f,.019f,"784521");
            }
            view.hull=tr.gameObject.AddComponent<SphereCollider>();
            view.hull.radius=Handling.Radius;
            view.hull.sharedMaterial=dirt;
            view.hull.enabled=false;
            tr.gameObject.AddComponent<PotatoImpact>().sound=sound;
            view.body=tr.gameObject.AddComponent<Rigidbody>();
            view.body.mass=.18f;
            view.body.drag=Handling.Drag;
            view.body.angularDrag=1.48f;
            view.body.isKinematic=true;
            return view;
        }
        Bulb Resolve(Tuber t,bool highlight=false)
        {
            if(!bodies.TryGetValue(t.id,out var v))
            {
                v=pool.Count>0?pool.Pop():CreateBulb();
                v.target.index=t.id;
                v.target.gameObject.SetActive(true);
                v.flight=0;
                bodies.Add(t.id,v);
            }
            v.frame=frame;
            string tint=highlight?"FFCF5C":t.stage==Stage.Raw?
                (t.id%2==0?"B66B32":"C4803A"):t.stage==Stage.Washed?"E8AF59":"FFE8A1";
            if(v.paint!=tint)
            {
                v.skin.sharedMaterial=m.Paint(tint);
                v.paint=tint;
            }
            if(v.marks.gameObject.activeSelf!=(t.stage!=Stage.Peeled))
                v.marks.gameObject.SetActive(t.stage!=Stage.Peeled);
            return v;
        }
        void Free(Loose p,Target aim)
        {
            Bulb v=Resolve(p.item,aim && aim.kind==Kind.Potato && aim.index==p.item.id);
            if(v.free) return;
            v.model.gameObject.SetActive(true);
            v.model.localScale=Vector3.one;
            v.free=true;
            v.sleeping=false;
            v.body.position=new Vector3(p.x,p.y,p.z);
            v.body.rotation=Quaternion.Euler(p.rx,p.ry,p.rz);
            v.hull.enabled=true;
            Physics.IgnoreCollision(v.hull,player);
            v.body.isKinematic=false;
            v.body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            v.body.interpolation=RigidbodyInterpolation.Interpolate;
            v.body.velocity=new Vector3(p.vx,p.vy,p.vz);
            v.body.angularVelocity=new Vector3(p.wx,p.wy,p.wz);
            v.body.WakeUp();
        }

        static void Park(Bulb v)
        {
            v.free=false;
            v.hull.enabled=false;
            v.body.collisionDetectionMode=CollisionDetectionMode.Discrete;
            v.body.interpolation=RigidbodyInterpolation.None;
            v.body.isKinematic=true;
        }
        void Place(Tuber t,Vector3 position,Quaternion rotation,float scale=1)
        {
            var v=Resolve(t,selected==t.id);
            if(v.free)
            {
                v.start=v.body.position;
                v.flight=v.duration=.19f; v.arc=.16f;
                Park(v);
            }
            if(v.flight>0)
            {
                v.flight=Mathf.Max(0,v.flight-Time.deltaTime);
                float blend=1-v.flight/v.duration;
                position=Vector3.Lerp(v.start,position,Mathf.SmoothStep(0,1,blend))+
                    Vector3.up*(Mathf.Sin(Mathf.PI*blend)*v.arc);
            }
            if(!v.model.gameObject.activeSelf) v.model.gameObject.SetActive(true);
            if(v.model.localScale.x!=scale) v.model.localScale=Vector3.one*scale;
            v.target.transform.SetPositionAndRotation(position,rotation);
        }
        // A batch on a machine occupies a broad tray. In a bucket the same bodies occupy
        // staggered layers; only the child mesh is resized, never a live collision hull.
        const float PailScale=.7f;
        void DisplayBatch(Batch b,Transform holder,Vector3 offset,bool inPail=false)
        {
            if(b.Empty || b.stage>Stage.Peeled) return;
            for(int i=0;i<b.count;i++)
            {
                var t=b.items[i];
                if(i<b.done) t.stage++;
                if(t.stage>Stage.Peeled) continue;
                Vector3 p=inPail?Cargo.PailPoint(i):Cargo.TrayPoint(i,b.count);
                Quaternion spin=Quaternion.Euler(3,t.id*71%360,2);
                Place(t,holder.TransformPoint(offset+p),holder.rotation*spin,inPail?PailScale:.75f);
            }
        }
        int selected;
        public int SelectFromPail(Ray ray)
        {
            selected=0;
            if(f.carrying || f.hand.Empty || f.hand.stage>Stage.Peeled || f.hand.done!=0 || f.grip.Present) return 0;
            // Keep the side of the bucket available for picking up the whole container.
            if(ray.direction.y>=-.01f) return 0;
            Vector3 rim=ray.GetPoint((Handling.BucketLip-ray.origin.y)/ray.direction.y);
            float x=rim.x-f.bucketX,z=rim.z-f.bucketZ;
            if(x*x+z*z>.221f*.221f) return 0;
            const float radius=.063f;
            float best=float.PositiveInfinity;
            foreach(Tuber t in f.hand.items)
            {
                if(!bodies.TryGetValue(t.id,out var v)) continue;
                Vector3 d=v.target.transform.position-ray.origin;
                float depth=Vector3.Dot(d,ray.direction);
                float missSq=d.sqrMagnitude-depth*depth;
                if(depth<=0 || missSq>radius*radius) continue;
                // The first surface hit wins even if a buried tuber lines up exactly.
                float entry=depth-Mathf.Sqrt(radius*radius-missSq);
                if(entry>=best) continue;
                best=entry;
                selected=t.id;
            }
            return selected;
        }
        public void ClearSelection() => selected=0;
        public Target Closest(Vector3 at)
        {
            Target best=null;
            float bestD=float.PositiveInfinity;
            foreach(var p in f.loose)
                if(game.Fits(p.item) && bodies.TryGetValue(p.item.id,out var v))
                {
                    float d=(v.body.position-at).sqrMagnitude;
                    if(d<bestD) { bestD=d; best=v.target; }
                }
            return best;
        }

        // Called before each simulation step and before a save. Also update on sleeping bodies
        // after their last step so restoring the save won't replay the bounce.
        public void Snapshot()
        {
            for(int i=f.loose.Count-1;i>=0;i--)
            {
                Loose p=f.loose[i];
                if(!bodies.TryGetValue(p.item.id,out var v) || !v.free) continue;
                bool asleep=v.body.IsSleeping();
                if(asleep && v.sleeping) continue;
                v.sleeping=asleep;
                Vector3 a=v.body.position;
                if(CatchCellar(p,v,ref a)) continue;
                if(CatchStock(p,v,ref a)) continue;
                if(!f.carrying && Business.ThroughRim(p.x-f.bucketX,p.y-Handling.BucketLip,p.z-f.bucketZ,
                    a.x-f.bucketX,a.y-Handling.BucketLip,a.z-f.bucketZ))
                {
                    if(game.Catch(p.item.id))
                    {
                        sound.Bucket(f.hand.count);
                        Park(v);
                        v.start=a;
                        v.flight=v.duration=.11f;
                        v.arc=.03f;
                        continue;
                    }
                    // A full or incompatible pail deflects the potato off the rim.
                    a.y=Handling.BucketLip+.04f;
                    v.body.position=a;
                    v.body.velocity=new Vector3(a.x>=f.bucketX?1.38f:-1.38f,1.41f,.42f);
                    sound.Impact(3);
                }
                if(Mathf.Abs(a.x)>9.86f || a.z>7.72f || a.z< -9.86f || a.y<-.3f || a.y>7f)
                {
                    // A throw over the fence returns to the accessible path.
                    a=new Vector3(Mathf.Clamp(a.x,-6,6),.48f,Mathf.Clamp(a.z,-8,2));
                    v.body.position=a;
                    v.body.velocity=Vector3.zero;
                    v.body.angularVelocity=Vector3.zero;
                }
                Vector3 vel=v.body.velocity,spin=v.body.angularVelocity,rot=v.body.rotation.eulerAngles;
                p.x=a.x; p.y=a.y; p.z=a.z;
                p.vx=vel.x; p.vy=vel.y; p.vz=vel.z;
                p.rx=rot.x; p.ry=rot.y; p.rz=rot.z;
                p.wx=spin.x; p.wy=spin.y; p.wz=spin.z;
            }
        }
        public Vector3 GripPosition => right.TransformPoint(-.035f,.055f,.095f);
        public void DrawTubers(bool onBench,Target aim)
        {
            ++frame;
            if(onBench) DrawBench();
            DeliveryVisual(Time.deltaTime);
            foreach(var p in f.loose) Free(p,aim);
            if(f.grip.Present)
                Place(f.grip,GripPosition,right.rotation);
            if(!onBench) DisplayBatch(f.hand,pail,Vector3.zero,true);
            DisplayBatch(f.workerLoad,workerPail,Vector3.zero,true);
            RestingStock();
            RestingCellar();
            for(int i=0;i<3;i++)
            {
                Slot s=f.slots[i];
                DisplayBatch(s.batch,root,new Vector3(-5+2*i+2*s.belt,1.74f,5.92f));
            }
            retired.Clear();
            foreach(var pair in bodies) if(pair.Value.frame!=frame) retired.Add(pair.Key);
            foreach(int id in retired)
            {
                var v=bodies[id];
                if(v.free) Park(v);
                v.target.gameObject.SetActive(false);
                pool.Push(v);
                bodies.Remove(id);
            }
        }
    }
}
