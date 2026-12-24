using System;
using System.IO;
using UnityEngine;

namespace Potato
{
    internal static class SaveGame
    {
        static string PathName => Path.Combine(Application.persistentDataPath,"farma-v1.json");
        internal static bool Exists => File.Exists(PathName)||File.Exists(PathName+".bak");
        internal static bool Write(Farm f)
        {
            if(!f.Valid()) return false;
            try
            {
                string path=PathName;
                File.WriteAllText(path+".tmp",JsonUtility.ToJson(f,true));
                if(Read(path+".tmp")==null) return false;
                if(File.Exists(path))
                {
                    if(Read(path)!=null) File.Copy(path,path+".bak",true);
                    File.Replace(path+".tmp",path,null);
                }
                else File.Move(path+".tmp",path);
                return true;
            }
            catch(Exception e) { Debug.LogWarning(e.Message); return false; }
        }
        static Farm Read(string path)
        {
            try
            {
                if(!File.Exists(path)) return null;
                var data=JsonUtility.FromJson<Farm>(File.ReadAllText(path));
                return data!=null && data.Upgrade()?data:null;
            }
            catch(Exception e) { Debug.LogWarning(e.Message); return null; }
        }
        internal static Farm Load() => Read(PathName)??Read(PathName+".bak");
    }
}
