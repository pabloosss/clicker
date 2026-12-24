using UnityEngine;

namespace Potato
{
    public sealed partial class Ranch
    {
        readonly Irrigation[] watering = System.Array.ConvertAll(new int[6], _ => new Irrigation());
        Farm wateringOwner;
        int workingBed = -1;
        Soil engagedStage;
        float startPitch, fieldSeconds, lift;
        Vector3 furrow;

        void CancelField()
        {
            workingBed = -1;
            fieldSeconds = lift = 0;
            yard?.HideFieldPose();
            if (wateringOwner == f) return;
            wateringOwner = f;
            foreach (var rows in watering) rows.Clear();
        }

        string FieldLabel(int i)
        {
            var p = f.plots[i];
            bool active = workingBed == i;
            switch (p.soil)
            {
                case Soil.Grass: return "Przekop ziemię";
                case Soil.Dug: return f.cash < 2 ? "Brakuje pieniędzy na sadzeniaki" :
                    active ? "Puść, żeby zasadzić" : "Posadź ziemniaki   −2 zł";
                case Soil.Planted: return active ? "Przesuwaj strumień po grządce" : "Przytrzymaj, żeby podlać";
                case Soil.Wet: return p.enriched ? "Nawożone   •   5 ziemniaków" :
                    f.cash < 1 ? "Ziemniaki rosną" : "Rozsyp nawóz   −1 zł";
                default: return active ? "Puść, żeby wyrwać plon" : "Podważ i puść";
            }
        }

        Vector3 BedAim(int index)
        {
            var cam = eye.transform;
            // Hit the top of the bed even when the reticle is close to its front lip.
            float distance = (cam.position.y - .175f) / Mathf.Max(.05f, -cam.forward.y);
            var point = cam.position + cam.forward * distance - yard.beds[index].transform.position;
            return new Vector3(Mathf.Clamp(point.x,-.82f,.82f), .145f, Mathf.Clamp(point.z,-.55f,.55f));
        }

        bool FieldInput(float dt, bool pressed, bool tap)
        {
            if (wateringOwner != f) CancelField();
            int i = aim && aim.kind == Kind.Plot ? aim.index : -1;
            // Keep the lever planted on the original bed through an upward motion,
            // even if the ray briefly crosses the far edge or the next row.
            if (workingBed >= 0 && engagedStage == Soil.Ripe && workingBed != i &&
                !f.grip.Present && (!aim || aim.kind == Kind.Plot) &&
                f.plots[workingBed].soil == Soil.Ripe &&
                (eye.transform.position-yard.beds[workingBed].transform.position).sqrMagnitude < Reach*Reach)
            {
                if (!pressed) FinishField(workingBed, false);
                else
                {
                    fieldSeconds += dt;
                    lift = HarvestLift.Strength(fieldSeconds,startPitch-f.pitch);
                    yard.FieldPose(workingBed, Soil.Ripe, true, furrow, lift);
                }
                return true;
            }
            if (i < 0 || f.grip.Present)
            {
                CancelField();
                return false;
            }
            progress = 0;
            var p = f.plots[i];
            if (p.soil != Soil.Planted) watering[i].Clear();
            if (workingBed >= 0 && (workingBed != i || engagedStage != p.soil))
            {
                // A worker or a sprinkler may have changed the bed during a gesture.
                CancelField();
                waitRelease = pressed;
            }
            furrow = BedAim(i);
            if (workingBed < 0 && tap && !waitRelease)
            {
                if (p.soil == Soil.Dug && f.cash < 2) Notify("Sadzeniaki kosztują 2 zł. W skupie czeka zlecenie.");
                else if (p.soil != Soil.Wet || (!p.enriched && f.cash >= 1))
                {
                    workingBed = i;
                    engagedStage = p.soil;
                    startPitch = f.pitch;
                    fieldSeconds = lift = 0;
                    if (p.soil == Soil.Planted) sound.Water();
                }
            }

            if (workingBed >= 0)
            {
                fieldSeconds += dt;
                switch (engagedStage)
                {
                    case Soil.Planted:
                        if (!pressed) CancelField();
                        else if (watering[i].Pour(dt,furrow.x)) FinishField(i, true);
                        break;
                    case Soil.Dug:
                        if (!pressed) FinishField(i, false);
                        break;
                    case Soil.Ripe:
                        lift = HarvestLift.Strength(fieldSeconds,startPitch-f.pitch);
                        if (!pressed) FinishField(i, false);
                        break;
                    default: FinishField(i, pressed); break;
                }
            }
            yard.FieldPose(i, p.soil, workingBed==i, furrow, lift, watering[i]);
            return true;
        }

        void FinishField(int i, bool pressed)
        {
            var old = f.plots[i].soil;
            int first = f.loose.Count;
            if (old == engagedStage && game.Field(i))
            {
                if (old == Soil.Ripe)
                {
                    var toward = body.transform.position - yard.beds[i].transform.position;
                    toward.y = 0;
                    toward.Normalize();
                    HarvestLift.Apply(f, first, lift, toward.x, toward.z);
                    Notify(f.carrying ? "Przesuwaj celownik po ziemniakach z wciśniętym E" :
                        "Chwyć ziemniaka i wrzuć go do wiadra");
                }
                if (old == Soil.Ripe || old == Soil.Grass) yard.DirtBurst(i);
                if (old == Soil.Dug) sound.Bucket(1);
                else if (old != Soil.Planted) sound.Soil();
                watering[i].Clear();
                yard.BedImpact(i, old, furrow);
            }
            CancelField();
            waitRelease = pressed;
        }

        void FieldHud(float cx, float cy)
        {
            int i = workingBed>=0?workingBed:aim.index;
            var p = f.plots[i];
            float y = cy + 56;
            bool available = p.soil == Soil.Dug ? f.cash >= 2 :
                p.soil != Soil.Wet || (!p.enriched && f.cash >= 1);
            Fill(cx-196,y,392,73,dark);
            if (available)
            {
                Fill(cx-182,y+11,73,25,yellow);
                Text(cx-182,y+11,73,25,"E / LPM",13,ink,true,TextAnchor.MiddleCenter);
            }
            Text(available?cx-95:cx-176,y+6,available?284:352,34,FieldLabel(i),16,cream,true);
            if (p.soil == Soil.Planted)
            {
                for (int j=0;j<3;j++)
                {
                    float left = cx-182+j*123;
                    Fill(left,y+49,116,8,green);
                    Fill(left,y+49,116*watering[i][j],8,new Color(.42f,.87f,.95f));
                }
                return;
            }
            string hint;
            switch (p.soil)
            {
                case Soil.Grass: hint="Jedno uderzenie łopatką"; break;
                case Soil.Dug: hint=available ? "Wyceluj w bruzdę i zwolnij przycisk" : "Pomóż w skupie za 10 zł"; break;
                case Soil.Wet:
                    hint="Do zbioru   "+Mathf.CeilToInt((1-p.growth)*Farm.Growth)+" s"+
                        (available?"      Nawóz daje dodatkową bulwę":"");
                    Fill(cx-196,y+70,392*p.growth,3,green);
                    break;
                default:
                    hint="Ruch w górę podbije ziemniaki mocniej";
                    if (workingBed == i) Fill(cx-196,y+70,392*lift,3,yellow);
                    break;
            }
            Text(cx-180,y+38,365,25,hint,15,muted);
        }
    }
}
