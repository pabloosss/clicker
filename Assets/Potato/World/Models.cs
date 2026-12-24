using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Potato
{
    // Dimensions are metres. Static scenery is merged by paint colour after construction.
    public sealed class Models
    {
        public const string Wood="AC6741", Oak="E4A75D", Dark="332F38", Milk="FFF0CD",
            Tin="668595", Pine="197566", Red="B84332", Gold="FFB52D", Blue="277689", Leaf="78A33D";
        readonly Dictionary<string,Material> palette = new Dictionary<string,Material>();
        readonly List<Mesh> customMeshes = new List<Mesh>();
        readonly Material paint;
        readonly Mesh stone, cube, drum;
        readonly Font font;
        public readonly Transform scenery;
        public Models(Transform root, Material paint)
        {
            this.paint=paint;
            scenery=Group(root,"Otoczenie",Vector3.zero);
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            cube=Primitive(PrimitiveType.Cube);
            drum=Primitive(PrimitiveType.Cylinder);
            stone=Faceted();
        }
        Mesh Primitive(PrimitiveType kind)
        {
            var obj=GameObject.CreatePrimitive(kind);
            var mesh=obj.GetComponent<MeshFilter>().sharedMesh;
            obj.SetActive(false);
            Object.Destroy(obj);
            return mesh;
        }
        Mesh Faceted()
        {
            var v=new List<Vector3>();
            var t=new List<int>();
            Vector3 Ring(int row,int i)
            {
                float a=(i+row*.5f)*Mathf.PI/4;
                float r=row==0||row==4?0:row==2?.5f:.39f;
                return new Vector3(Mathf.Cos(a)*r, (row-2)*(row==2?0:r==0?.25f:.31f), Mathf.Sin(a)*r);
            }
            void Tri(Vector3 a,Vector3 b,Vector3 c)
            {
                if (Vector3.Dot(Vector3.Cross(b-a,c-a),a)<0) (b,c)=(c,b);
                t.Add(v.Count); t.Add(v.Count+1); t.Add(v.Count+2);
                v.Add(a);v.Add(b);v.Add(c);
            }
            for(int j=0;j<4;j++) for(int i=0;i<8;i++)
            {
                var a=Ring(j,i); var b=Ring(j,i+1); var c=Ring(j+1,i); var d=Ring(j+1,i+1);
                if (j!=0) Tri(a,b,c);
                if (j!=3) Tri(c,b,d);
            }
            Mesh m=new Mesh {name="Bryła",vertices=v.ToArray(),triangles=t.ToArray()};
            m.RecalculateNormals();
            customMeshes.Add(m);
            return m;
        }
        public static Color Hex(string hex)
        {
            uint rgba=System.Convert.ToUInt32(hex,16);
            if(hex.Length==6) rgba=(rgba<<8)|255;
            return new Color32((byte)(rgba>>24),(byte)(rgba>>16),(byte)(rgba>>8),(byte)rgba);
        }
        public Material Paint(string color)
        {
            if (palette.TryGetValue(color,out var mat)) return mat;
            mat=new Material(paint){name=color};
            mat.SetColor("_BaseColor",Hex(color));
            mat.SetFloat("_Smoothness",.13f);
            palette.Add(color,mat);
            return mat;
        }
        public Transform Group(Transform parent,string title,Vector3 at)
        {
            var tr=new GameObject(title).transform;
            tr.SetParent(parent,false);
            tr.localPosition=at;
            return tr;
        }
        Transform Shape(Transform p,Mesh mesh,Vector3 pos, Vector3 size,string color)
        {
            var tr=Group(p,mesh.name,pos);
            tr.localScale=size;
            tr.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            tr.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Paint(color);
            return tr;
        }
        public Transform Box(Transform p,float x,float y,float z,float w,float h,float d,string color,float roll=0)
        {
            var tr=Shape(p,cube,new Vector3(x,y,z),new Vector3(w,h,d),color);
            if(roll!=0) tr.localRotation=Quaternion.Euler(0,0,roll);
            return tr;
        }
        public Transform Round(Transform p,float x,float y,float z,float w,float h,float d,string color)
            => Shape(p,stone,new Vector3(x,y,z),new Vector3(w,h,d),color);
        public Transform Can(Transform p,float x,float y,float z,float w,float h,string color)
            => Shape(p,drum,new Vector3(x,y,z),new Vector3(w,h*.5f,w),color);
        public TextMesh Sign(Transform p,string label,float x,float y,float z,float size,string color=Milk)
        {
            var root=Group(p,label,new Vector3(x,y,z));
            var text=root.gameObject.AddComponent<TextMesh>();
            text.font=font;
            text.fontSize=64;
            text.characterSize=size*.18f;
            text.alignment=TextAlignment.Center;
            text.anchor=TextAnchor.MiddleCenter;
            text.fontStyle=FontStyle.Bold;
            text.color=Hex(color);
            text.text=label;
            var render=root.GetComponent<MeshRenderer>();
            render.sharedMaterial=font.material;
            render.shadowCastingMode=ShadowCastingMode.Off;
            render.receiveShadows=false;
            return text;
        }
        public void Merge()
        {
            var groups=new Dictionary<Material,List<CombineInstance>>();
            foreach(var mf in scenery.GetComponentsInChildren<MeshFilter>())
            {
                var mr=mf.GetComponent<MeshRenderer>();
                if (!mr || !mf.sharedMesh || !mr.sharedMaterial || mf.GetComponent<TextMesh>()) continue;
                if(!groups.TryGetValue(mr.sharedMaterial,out var items))
                    groups[mr.sharedMaterial]=items=new List<CombineInstance>();
                items.Add(new CombineInstance {mesh=mf.sharedMesh,transform=scenery.worldToLocalMatrix*mf.transform.localToWorldMatrix});
                mr.enabled=false;
                Object.Destroy(mr); Object.Destroy(mf);
            }
            foreach(var pair in groups)
            {
                var m=new Mesh {indexFormat=IndexFormat.UInt32, name="Otoczenie "+pair.Key.name};
                m.CombineMeshes(pair.Value.ToArray());
                customMeshes.Add(m);
                Shape(scenery,m,Vector3.zero,Vector3.one,pair.Key==paint?"A75A32":pair.Key.name);
            }
        }
        public void Dispose()
        {
            foreach(var m in palette.Values) Object.Destroy(m);
            foreach(var m in customMeshes) Object.Destroy(m);
        }
    }
}
