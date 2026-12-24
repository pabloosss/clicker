using System;
using Potato;

public static class FieldTests
{
    public static void Run(Action<bool,string> check)
    {
        var water = new Irrigation();
        check(!water.Pour(.25f,-.5f) && water[0]==1 && water[1]<1 && water[2]<1,
            "Konewka moczy najpierw celowaną bruzdę");
        check(!water.Pour(.2f,0) && water.Pour(.2f,.5f),
            "Ruch przez grządkę nawadnia wszystkie trzy bruzdy");
        water.Clear();
        check(water[0]==0 && water[1]==0 && water[2]==0 && !water.Pour(.5f,0) && water.Pour(.4f,0),
            "Podlewanie bez ruchu działa i nowy zasiew zaczyna na sucho");
        check(HarvestLift.Strength(.8f,0)==1 && HarvestLift.Strength(.04f,19)==1 &&
            HarvestLift.Strength(.11f,-2)<.3f, "Ruch w górę lub dłuższe podważenie wzmacnia wyrzut");
        var data=new Farm();
        data.loose.Add(new Loose { vy=2 });
        data.loose.Add(new Loose { vy=1, wx=3 });
        HarvestLift.Apply(data,1,1,1,0);
        check(data.loose[0].vy==2 && data.loose[1].vy>2 && data.loose[1].vx>0 &&
            data.loose[1].wx>3, "Podważenie wpływa tylko na nowy plon");
    }
}
