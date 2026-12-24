using UnityEngine;

namespace Potato
{
    // Short, pooled one-shots. Throttle contacts when several potatoes land together.
    public sealed class Foley
    {
        readonly AudioSource[] channels=new AudioSource[6];
        readonly AudioClip pail,chop,rustle,snap;
        float lastHit=-1,lastRustle=-1;
        int next;
        public Foley(GameObject listener)
        {
            listener.AddComponent<AudioListener>();
            pail=Resources.Load<AudioClip>("Foley/Pail");
            chop=Resources.Load<AudioClip>("Foley/Chop");
            rustle=Resources.Load<AudioClip>("Foley/Rustle");
            snap=Resources.Load<AudioClip>("Foley/Snap");
            for(int i=0;i<channels.Length;i++)
            {
                var source=listener.AddComponent<AudioSource>();
                source.playOnAwake=false;
                source.spatialBlend=0;
                channels[i]=source;
            }
        }
        void Play(AudioClip clip,float volume,float pitch)
        {
            if(!clip) return;
            AudioSource s=channels[next];
            next=(next+1)%channels.Length;
            s.pitch=pitch;
            s.PlayOneShot(clip,volume);
        }
        public void Impact(float speed)
        {
            if(speed<1.1f || Time.time-lastHit<.065f) return;
            lastHit=Time.time;
            Play(pail,Mathf.Min(.32f,.048f*speed),.79f+next*.06f);
        }
        public void Bucket(int count) => Play(pail,.58f,1+.065f*count);
        public void Click() => Play(snap,.34f,1.08f);
        public void Soil()
        {
            if(Time.time-lastRustle<.36f) return;
            lastRustle=Time.time;
            Play(rustle,.24f,1.37f);
        }
        public void Work(int station)
        {
            if(station==2) Play(chop,.54f,1+next*.028f);
            else if(station==1) Play(snap,.34f,1.28f);
            else if(station==5) { Soil(); Click(); }
            else Soil();
        }
    }
}
