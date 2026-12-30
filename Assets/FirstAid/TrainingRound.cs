using System;
using System.Collections.Generic;

// Unity-independent state and scoring. Times are seconds of active play.
public sealed class TrainingRound
{
    public enum Target { Inspect, Pulse, Breath, Bandage, Splint, Strap, Arm, Leg, Chest, Call }
    public static readonly string[] Names = { "Кровотечение", "Перелом", "Остановка сердца" };
    public static readonly string[] Labels = { "Осмотр", "Пульс", "Дыхание", "Бинт", "Шина", "Жгут", "Рука", "Нога", "Грудь", "112" };
    public readonly int Scenario;
    public readonly bool Severe;
    public string Title=>Severe?"Жгут на ногу":Names[Scenario];
    public string AppliedAt {get;private set;}
    public bool Prepared {get;private set;}
    public bool NeedsPrep=>Ventilate && !Prepared;
    public int Accepted {get;private set;}
    public const int Cycles = 2;
    public int Step { get; private set; }
    public int Presses { get; private set; }
    public int Breaths { get; private set; }
    public int Completed { get; private set; }
    public int InRange { get; private set; }
    public int Intervals { get; private set; }
    public int Rate { get; private set; }
    public int SlowPauses { get; private set; }
    public float LastBreath { get; private set; } = -10;
    public bool Holding { get; private set; }
    public bool Done => Step == 4;
    public bool Cpr => Scenario==2 && Step==3;
    public bool Ventilate => Cpr && Presses==30;
    public readonly List<string> Errors = new List<string>();
    public string Message { get; private set; } = "Место безопасно. Перчатки надеты.";
    public int Score => Math.Max(0, Step * 10 - Errors.Count * 5);
    public bool Hint => Scenario == 0 || (Scenario == 1 && LastError);
    public bool LastError { get; private set; }
    public TrainingRound(int scenario,bool severe=false) { Scenario = scenario; Severe=scenario==0 && severe; }
    float lastPress=-10;
    int goodThisCycle;
    readonly Queue<float> recent=new Queue<float>();
    public Target Expected
    {
        get
        {
            if(Step==0 || Done) return Target.Inspect;
            if(Scenario==0)
            {
                if(Step==1) return Severe?Target.Leg:Target.Arm;
                if(Step==2) return Target.Call;
                if(Severe)return Holding?Target.Leg:Target.Strap;
                return Holding?Target.Arm:Target.Bandage;
            }
            if(Scenario==1)
            {
                if(Step==1) return Target.Call;
                if(Step==2) return Target.Leg;
                return Holding?Target.Leg:Target.Splint;
            }
            if(Step==1) return Target.Breath;
            if(Step==2) return Target.Call;
            return Ventilate?Target.Breath:Target.Chest;
        }
    }
    public string Label(Target t)
    {
        if(t==Target.Breath && Ventilate) return NeedsPrep?"Подготовка":"Вдох";
        if(t==Target.Leg && Severe)return Holding?"Жгут сюда":Step==1?"Прижать":"Нога";
        if(t==Target.Arm && Scenario==0 && Step==1) return "Прижать";
        return Labels[(int)t];
    }
    public string Rhythm => "В темпе 100–120/мин: "+InRange+" из "+Intervals;
    public string Progress => "Цикл "+(Completed+1)+"/2   •   "+(NeedsPrep?"Подготовка":Ventilate?"Вдохи "+Breaths+"/2":"Нажатия "+Presses+"/30");
    public void ReturnTool()
    {
        if(!Holding || Done)return;
        Holding=false;
        LastError=false;
        Message="Предмет на лотке";
    }
    public void Act(Target t,float now)
    {
        if(Done || now-LastBreath<1f) return;
        LastError=false;
        if(t==Target.Pulse && Step>0 && !Cpr)
        {
            Message=Scenario==2?"Оцени нормальное дыхание без задержки":"Пульс есть. Наблюдай за состоянием";
            return;
        }
        if(t==Target.Breath && Step>0 && Scenario!=2)
        {
            Message="В сознании. Дыхание есть";
            return;
        }
        if(t!=Expected)
        {
            LastError=true;
            Errors.Add(Label(t)+" → "+Label(Expected));
            Message=Hint?"Сначала выбери «"+Label(Expected)+"»":"Неверный выбор";
            return;
        }
        if(t==Target.Chest && now-lastPress<.18f)return;
        Accepted++;
        switch(t)
        {
            case Target.Inspect:
                Message=Severe?"Сильное кровотечение из ноги":new[]{"В сознании. Кровотечение из руки","В сознании. Травма ноги, предстоит перенос","Нет реакции. Открой дыхательные пути"}[Scenario];
                break;
            case Target.Call:
                Message=Severe?"112 вызван. Давление не помогает":new[]{"112 • помощник удерживает давление","112 • помощь вызвана. Ногу не выпрямляй","112 • вызов принят. Попроси принести АНД"}[Scenario];
                break;
            case Target.Arm:
                Message=Step==1?"Давление удерживается. Помощник рядом":"Давящая повязка наложена";
                break;
            case Target.Leg:
                if(Severe)
                {
                    if(Holding)
                    {
                        AppliedAt=DateTime.Now.ToString("HH:mm");
                        Message="Кровотечение остановлено • "+AppliedAt;
                    }
                    else Message="Помощник прижимает рану. Кровь идёт";
                    break;
                }
                Message=Holding?"Голень зафиксирована":"Закрытая травма. Нужна фиксация";
                break;
            case Target.Bandage: case Target.Splint: case Target.Strap:
                Holding=true;
                Message=Severe?"На 5–7 см выше раны, вне сустава":"В руке • "+Label(t);
                return;
            case Target.Chest:

                if(Presses>0)
                {
                    float dt=now-lastPress;
                    Intervals++;
                    if(dt>=.49999f && dt<=.60001f){ InRange++;goodThisCycle++; }
                }
                recent.Enqueue(now);
                if(recent.Count>6) recent.Dequeue();
                if(recent.Count>=2) Rate=(int)Math.Round(60.0*(recent.Count-1)/(now-recent.Peek()));
                Presses++;
                lastPress=now;
                Message=Presses==30?"Запрокинь голову, подними подбородок и зажми нос":Rate==0?"Цель • 100–120 в минуту":
                    Rate+" / мин   •   "+(Rate<100?"Чуть быстрее":Rate>120?"Чуть медленнее":"В темпе");
                return;
            case Target.Breath:
                if(!Ventilate) {Message="Нормального дыхания нет";break;}
                if(!Prepared)
                {
                    Prepared=true;
                    Message="Нос зажат. Плотно обхвати рот губами";
                    return;
                }
                LastBreath=now;
                Breaths++;
                Message="Вдох "+Breaths+" из 2";
                if(Breaths<2) return;
                Prepared=false;
                Completed++;
                bool slow=now+1-lastPress>10.001f;
                if(slow) SlowPauses++;
                if(goodThisCycle<15 || slow)
                    Errors.Add("Цикл "+Completed+" • "+(slow?"пауза более 10 с":"темп вне диапазона"));
                if(Completed<Cycles)
                {
                    Breaths=Presses=Rate=goodThisCycle=0;
                    recent.Clear();
                    Message="Продолжай нажатия";
                    return;
                }
                Message="Учебная серия окончена";
                break;
        }
        Step++;
    }
}
