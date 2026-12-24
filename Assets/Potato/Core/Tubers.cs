using System;
using System.Collections.Generic;

namespace Potato
{
    [Serializable] public struct Tuber
    {
        public int id, grade;
        public Stage stage;
        public bool Present => id>0;
        public bool Valid => Present && grade>0 && grade<=100 && stage>=Stage.Raw && stage<=Stage.Peeled;
    }

    [Serializable] public sealed class Loose
    {
        public Tuber item;
        public float x,y,z,vx,vy,vz,rx,ry,rz,wx,wy,wz;
    }

    public static class FieldLayout
    {
        public static float X(int i) => -4.8f+2.4f*(i%3);
        public static float Z(int i) => i<3?-3.65f:-.55f;
    }

    public sealed partial class Farm
    {
        public const int Capacity=20;
        public int nextId=1;
        public Tuber grip;
        public List<Loose> loose=new List<Loose>();

        internal void Identify(ref Batch b)
        {
            if(b.Empty || b.stage>Stage.Peeled || b.items?.Length==b.count) return;
            b.items=new Tuber[b.count];
            for(int i=0;i<b.count;i++)
                b.items[i]=new Tuber { id=nextId++,grade=b.quality,stage=b.stage };
        }

        public bool Upgrade()
        {
            if(version==SaveVersion) return Valid();
            if(version<1 || version>3 || owns==null || (owns.Length!=9 && owns.Length!=EquipmentCount)) return false;
            if(!rawStock.Empty || !washedStock.Empty) return false;
            if(version<3 && shelves!=null && Array.Exists(shelves,b=>!b.Empty)) return false;
            if(owns.Length==9) Array.Resize(ref owns,EquipmentCount);
            // Existing workers keep their B1 route until the player changes it.
            workerToCellar=false;
            if(!BaseValid()) return false;
            // Old saves may have left the player, pail or loose crop under the new store.
            bool InStore(float x,float z) => x>Handling.CellarX-1.11f && x<Handling.CellarX+1.02f &&
                z>Handling.CellarZ(0)-1.12f && z<Handling.CellarZ(1)+1.12f;
            if(InStore(playerX,playerZ)) playerX=-6.55f;
            if(!carrying && InStore(bucketX,bucketZ)) bucketX=-6.55f;
            if(InStore(workerX,workerZ)) workerX=-6.55f;
            if(loose!=null)
                foreach(var p in loose) if(p!=null && p.y<1.08f && InStore(p.x,p.z)) p.x=-6.55f;
            if(version==1)
            {
                nextId=1;
                loose=new List<Loose>();
                grip=default;
                Identify(ref hand); Identify(ref rack); Identify(ref crate); Identify(ref workerLoad);
                foreach(var s in slots) Identify(ref s.batch);
            }
            // v2 preserves each ID in flight. v3 also preserves the four added shelves.
            if(version<3) shelves=new Batch[StockCount-2];
            version=SaveVersion;
            return Valid();
        }
        public bool Valid()
        {
            if(version!=SaveVersion || !BaseValid() || loose==null || nextId<=0 ||
                shelves?.Length!=StockCount-2 || !EquipmentValid()) return false;
            var ids=new HashSet<int>();
            bool Unique(Tuber t) => t.Valid && t.id<nextId && ids.Add(t.id);
            bool Inspect(Batch b)
            {
                if(b.done<0 || (b.done!=0 && b.done>=b.count)) return false;
                if(b.Empty || b.stage>Stage.Peeled) return (b.items?.Length??0)==0;
                if(b.items?.Length!=b.count) return false;
                int total=0;
                foreach(var t in b.items)
                {
                    if(!Unique(t) || t.stage!=b.stage) return false;
                    total+=t.grade;
                }
                return b.quality==total/b.count;
            }
            if(grip.id!=0 && !Unique(grip)) return false;
            foreach(var p in loose)
            {
                if(p==null || !Unique(p.item) || !(Math.Abs(p.x)<=12 && Math.Abs(p.z)<=12 &&
                    p.y>=-1 && p.y<=12 && Math.Abs(p.vx)+Math.Abs(p.vy)+Math.Abs(p.vz)<100 &&
                    Math.Abs(p.rx)+Math.Abs(p.ry)+Math.Abs(p.rz)<1200 &&
                    Math.Abs(p.wx)+Math.Abs(p.wy)+Math.Abs(p.wz)<200)) return false;
            }
            foreach(var s in slots) if(!Inspect(s.batch)) return false;
            foreach(var b in shelves) if(!ValidBatch(b) || !Inspect(b)) return false;
            return CellarValid(Inspect) && Inspect(hand) && Inspect(rack) && Inspect(crate) && Inspect(workerLoad);
        }
    }

    public sealed partial class Business
    {
        void Unearth(Batch crop,int plot)
        {
            for(int i=0;i<crop.count;i++)
            {
                Tuber t=crop.items[i];
                float side=(i%2==0?-1:1);
                f.loose.Add(new Loose {
                    item=t, x=FieldLayout.X(plot)+(i==4?0:side*.39f),
                    z=FieldLayout.Z(plot)+(i==4?0:(i<2?-.23f:.23f)),y=.33f+.027f*i,
                    vx=side*.19f,vy=1.47f+(t.id%3)*.14f,vz=((t.id%5)-2)*.10f,
                    wx=side*4, wy=i, wz=side*2
                });
            }
        }
        public Loose Find(int id)
        {
            for(int i=0;i<f.loose.Count;i++) if(f.loose[i].item.id==id) return f.loose[i];
            return null;
        }
        public bool Fits(Tuber item) => Accepts(f.hand,item);

        // Every transfer checks the destination before releasing its source.
        public bool Pick(int id,bool toBucket)
        {
            var p=Find(id);
            if(p==null || f.grip.Present) return false;
            if(toBucket)
            {
                if(!f.carrying || !Fits(p.item)) return false;
                Append(ref f.hand,p.item);
            }
            else f.grip=p.item;
            f.loose.Remove(p);
            return true;
        }
        public bool Pocket(bool atBucket=false)
        {
            if((!f.carrying && !atBucket) || !Fits(f.grip)) return false;
            Append(ref f.hand,f.grip);
            f.grip=default;
            return true;
        }
        public bool Withdraw(int selectedId=0)
        {
            Batch b=f.hand;
            if(f.grip.Present || b.Empty || b.stage>Stage.Peeled || b.done!=0) return false;
            int index=b.count-1;
            if(selectedId==0 && !f.carrying) return false;
            if(selectedId!=0)
            {
                index=Array.FindIndex(b.items,t=>t.id==selectedId);
                if(index<0) return false;
            }
            f.grip=Extract(ref f.hand,index);
            return true;
        }
        public bool Release(Loose motion)
        {
            if(!f.grip.Present || motion==null || motion.item.Present) return false;
            motion.item=f.grip;
            f.loose.Add(motion);
            f.grip=default;
            return true;
        }
        public bool Catch(int id)
        {
            var p=Find(id);
            if(f.carrying || p==null || !Fits(p.item)) return false;
            Append(ref f.hand,p.item);
            f.loose.Remove(p);
            return true;
        }
        // Segment-plane intersection catches even a fast throw between two physics steps.
        public static bool ThroughRim(float x0,float y0,float z0,float x1,float y1,float z1)
        {
            if(y0<=0 || y1>0) return false;
            float t=y0/(y0-y1);
            float x=x0+(x1-x0)*t, z=z0+(z1-z0)*t;
            return x*x+z*z<=.215f*.215f;
        }
    }
}
