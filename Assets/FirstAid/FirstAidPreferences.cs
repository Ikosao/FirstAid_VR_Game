using UnityEngine;
using UnityEngine.InputSystem;

public sealed class FirstAidPreferences
{
    const string Prefix="FirstAid.Settings4.";
    public static readonly string[] Tabs={"Звук","Управление","Графика","Игра"};
    public static readonly string[][] Rows={
        new[]{"Общая громкость","Фон кабинета","Пульс и монитор","Интерфейс и ошибки","Метроном СЛР","Дыхание манекена"},
        new[]{"Учебный вызов 112","Нажатие на грудь","Искусственный вдох","Подтвердить выбор в XR","Захват цели лучом","Показывать луч"},
        new[]{"Разрешение окна ПК","Режим экрана ПК","Качество графики","Тени"},
        new[]{"Подсказки во всех сценариях","Метки зон в XR","Размер интерфейса","Стереть все рекорды"}
    };
    public static readonly Key[] Keys={Key.F8,Key.F9,Key.F10,Key.Space,Key.J,Key.K,Key.L,Key.U,Key.I,Key.O,Key.P,Key.N};
    public static readonly int[] Width={1280,1600,1920,2560};
    public static readonly int[] Height={720,900,1080,1440};
    static readonly int[][] Defaults={new[]{8,2,6,6,5,3},new[]{0,1,2,3,1,1},new[]{2,0,-1,1},new[]{0,1,2}};
    static readonly int[][] Maxima={new[]{10,10,10,10,10,10},new[]{11,11,11,11,2,1},new[]{3,1,-1,1},new[]{1,1,2}};
    public readonly int[][] Values={new int[6],new int[6],new int[4],new int[3]};
    public readonly string[] Profiles;
    readonly int defaultQuality;
    public FirstAidPreferences(string[] profiles,int quality)
    {
        Profiles=profiles.Length>0?profiles:new[]{"Стандарт"};
        defaultQuality=Mathf.Clamp(quality,0,Profiles.Length-1);
        Load(false);
    }
    int Max(int t,int i)=>Maxima[t][i]<0?Profiles.Length-1:Maxima[t][i];
    static string Id(int t,int i)=>Prefix+t+"."+i;
    public void Load(bool reset)
    {
        for(int t=0;t<Values.Length;t++)
        for(int i=0;i<Values[t].Length;i++){
            int d=Defaults[t][i]<0?defaultQuality:Defaults[t][i];
            Values[t][i]=reset?d:Mathf.Clamp(PlayerPrefs.GetInt(Id(t,i),d),0,Max(t,i));
        }
        for(int i=1;i<4;i++) for(int j=0;j<i;j++)
            if(Values[1][i]==Values[1][j]){System.Array.Copy(Defaults[1],Values[1],4);return;}
    }
    public void Save()
    {
        for(int t=0;t<Values.Length;t++) for(int i=0;i<Values[t].Length;i++)
            PlayerPrefs.SetInt(Id(t,i),Values[t][i]);
        PlayerPrefs.Save();
    }
    public void Change(int t,int i,int dir)
    {
        int max=Max(t,i);
        int next=Values[t][i];
        if(t==0) next=Mathf.Clamp(next+dir,0,max);
        else do {next=(next+dir+max+1)%(max+1);}
        while(t==1&&i<4&&System.Array.IndexOf(Values[1],next,0,4)>=0);
        Values[t][i]=next;
    }
    public string KeyName(int slot)=>Keys[Values[1][slot]]==Key.Space?"Пробел":Keys[Values[1][slot]].ToString();
    public bool Press(Keyboard kb,int slot)=>kb!=null && kb[Keys[Values[1][slot]]].wasPressedThisFrame;
    public float Volume(int bus)=>Values[0][0]*Values[0][bus]*.01f;
    public string Describe(int t,int i)
    {
        int v=Values[t][i];
        if(t==0) return (v*10)+" %";
        if(t==1 && i<4) return KeyName(i);
        if(t==1 && i==4) return v==0?"Точный":v==1?"Обычный":"Широкий";
        if(t==2 && i==0) return Width[v]+" × "+Height[v];
        if(t==2 && i==1) return v==0?"Оконный":"На весь экран";
        if(t==2 && i==2) return Profiles[v];
        if(t==3 && i==2) return (80+10*v)+" %";
        return v==0?"Выкл":"Вкл";
    }
}
