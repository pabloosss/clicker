using UnityEngine;

namespace Potato
{
    public sealed partial class Ranch
    {
        static readonly string[] Advice={
            "Trzymaj LPM i szoruj myszą",
            "Trzymaj LPM i przesuwaj nóż w górę i w dół",
            "Klikaj LPM, żeby kroić kolejne ziemniaki",
            "",
            "Trzymaj LPM i potrząsaj solniczką na boki",
            "Trzymaj LPM i przesuwaj zgrzewarkę na boki"
        };

        void WorkHud()
        {
            int k=stroke.station;
            float x=width*.5f;
            int done=exitTime>0?f.hand.count:f.hand.done;
            Fill(x-210,28,420,65,dark);
            Text(x-186,36,266,46,rules.recipes[k].station,24,cream,true);
            Text(x+70,36,113,46,done+" / "+f.hand.count,24,yellow,true,TextAnchor.MiddleRight);
            float step=386f/f.hand.count;
            for(int i=0;i<f.hand.count;i++)
            {
                float start=x-193+step*i;
                Fill(start,82,step-4,5,green);
                Fill(start,82,(step-4)*(i<done?1:i==done?stroke.travel:0),5,yellow);
            }
            Fill(x-305,height-118,610,85,dark);
            Text(x-300,height-113,600,43,exitTime>0?"Gotowe!":Advice[k],21,cream,true,TextAnchor.MiddleCenter);
            Text(x-290,height-73,580,27,exitTime>0?rules.products[(int)f.hand.stage].label:
                "E    Jeden ruch         PPM / Esc    Przerwij i zachowaj postęp",15,muted,true,TextAnchor.MiddleCenter);
        }

        void GripHud(float cx,float cy)
        {
            bool holding=f.grip.Present;
            string first,second;
            if(holding)
            {
                bool near=aim && aim.kind==Kind.Bucket;
                first=f.carrying||near?game.Fits(f.grip)?"E    Włóż do wiadra":FitError():"Wyceluj w wiadro";
                second="LPM    Rzuć            PPM    Upuść";
            }
            else
            {
                Loose p=game.Find(aim.index);
                if(p==null) return;
                first="Ziemniak   •   jakość "+p.item.grade;
                second=!f.carrying?"LPM / E    Chwyć do ręki":game.Fits(p.item)?
                    "E    Do wiadra            LPM    Do ręki":FitError()+"   •   LPM    Do ręki";
            }
            Fill(cx-207,cy+56,414,73,dark);
            Text(cx-204,cy+60,408,32,first,19,yellow,true,TextAnchor.MiddleCenter);
            Text(cx-204,cy+92,408,27,second,16,cream,true,TextAnchor.MiddleCenter);
        }
        void PickFeedback()
        {
            if(gainTime<=0) return;
            float x=gainX*width,y=gainY*height-76-39*(1-gainTime/.67f);
            Fill(x-54,y,108,32,dark);
            Text(x-52,y,104,32,"+"+collected+"   •   "+f.hand.count+" / 5",16,yellow,true,TextAnchor.MiddleCenter);
        }
    }
}
