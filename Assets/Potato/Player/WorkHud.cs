using UnityEngine;

namespace Potato
{
    public sealed partial class Ranch
    {
        static readonly string[] Advice={
            "Trzymaj LPM i szoruj szczotką",
            "Trzymaj LPM i prowadź obieraczkę w górę lub w dół",
            "Klikaj LPM lub przytrzymaj, żeby kroić rytmicznie",
            "",
            "Trzymaj LPM i potrząsaj solniczką na boki",
            "Przytrzymaj LPM, aż zapali się zielona lampka"
        };

        void WorkHud()
        {
            int k=stroke.station;
            float x=width*.5f;
            bool complete=(int)f.hand.stage!=k;
            int done=complete?f.hand.count:f.hand.done;
            string hint=Advice[k];
            if(k==4 && stroke.saltDirection!=0)
                hint=stroke.saltDirection>0?"LPM   Przesuń solniczkę w prawo":"LPM   Przesuń solniczkę w lewo";
            if(stroke.hot) hint="Puść LPM, żeby zamknąć paczkę";
            if(complete) hint=rules.products[(int)f.hand.stage].label+"   × "+f.hand.count;
            else if(exitTime>0) hint="Praca wstrzymana";
            Color accent=stroke.hot||complete?Models.Hex("A3EA88"):yellow;
            Fill(x-201,24,402,69,dark);
            Text(x-183,28,270,45,rules.recipes[k].station,23,cream,true);
            Text(x+72,28,110,45,done+" / "+f.hand.count,21,accent,true,TextAnchor.MiddleRight);
            float step=371f/f.hand.count;
            for(int i=0;i<f.hand.count;i++)
            {
                float start=x-183+step*i;
                Fill(start,75,step-5,6,green);
                Fill(start,75,(step-5)*(i<done?1:i==done?stroke.travel:0),6,accent);
            }
            Fill(x-302,height-108,604,80,dark);
            Fill(x-302,height-108,4,80,accent);
            Text(x-292,height-104,584,41,hint,20,accent,true,TextAnchor.MiddleCenter);
            Text(x-292,height-65,584,25,complete?"Gotowe":exitTime>0?"Ukończone sztuki są zachowane":
                "E    Jeden ruch         PPM / Esc    Przerwij i zachowaj postęp",15,cream,true,TextAnchor.MiddleCenter);
        }

        void GripHud(float cx,float cy)
        {
            bool holding=f.grip.Present;
            string first,second;
            if(holding)
            {
                bool near=aim && aim.kind==Kind.Bucket;
                first=f.carrying||near?game.Fits(f.grip)?"E    Włóż do wiadra":FitError():"Wyceluj w wiadro";
                second=near && !ClearToCatch?"Ziemniak odbije się od brzegu":
                    "LPM    Rzuć            PPM    Upuść";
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
