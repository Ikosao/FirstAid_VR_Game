using System;

// A practice run has three distinct tasks. Results are indexed by scenario.
public sealed class AidSeries
{
    readonly int[] order={0,1,2};
    readonly int[] scores=new int[3];
    public int Count {get;private set;}
    public int Total {get;private set;}
    public float Seconds {get;private set;}
    public bool Finished => Count==order.Length;
    public int Current => order[Count];
    public AidSeries(Random rng)
    {
        for(int i=2;i>0;i--)
        {
            int j=rng.Next(i+1);
            int swap=order[i];order[i]=order[j];order[j]=swap;
        }
    }
    public void Record(TrainingRound round,float seconds)
    {
        if(Finished || round.Scenario!=Current || !round.Done)return;
        scores[Current]=round.Score;
        Total+=round.Score;
        Seconds+=seconds;
        Count++;
    }
    public static string Duration(float seconds)
    {
        int n=(int)seconds;
        return (n/60).ToString("00")+":"+(n%60).ToString("00");
    }
    public string Summary => Finished ?
        "Итог  "+Total+"/120    •    01: "+scores[0]+"    02: "+scores[1]+"    03: "+scores[2]+"    •    "+Duration(Seconds) :
        "Пройдено "+Count+" из 3     •     "+Total+" из "+(40*Count)+"     •     "+Duration(Seconds);
}
