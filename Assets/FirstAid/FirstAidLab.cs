using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using T = TrainingRound.Target;

public partial class FirstAidLab : MonoBehaviour
{
    public Camera eye;
    public Transform left, right;
    bool xr;
    TrainingRound round;
    readonly Dictionary<string,Material> palette = new Dictionary<string,Material>();
    const string white="E8F2F1", blue="20697B", mint="42D4BB", navy="173346", skin="F2BE95", red="DA4849", grey="93AEB6";
    readonly Vector3[] points = {
        new Vector3(.06f,1.08f,.1f), new Vector3(-.61f,1.04f,-.04f),
        new Vector3(-.81f,1.15f,0), new Vector3(-.25f,.89f,-.59f),
        new Vector3(0,.89f,-.59f), new Vector3(.25f,.89f,-.59f),
        new Vector3(-.111f,1.03f,-.26f), new Vector3(.68f,1.025f,-.12f),
        new Vector3(-.36f,1.1f,0), new Vector3(.793f,.97f,-.58f)
    };
    GameObject wound, dressing, support, band, splint;
    Transform chest;
    TextMesh panel;
    GameObject statusBoard;
    float dip;
    GameObject Shape(string name, Vector3 pos, Vector3 size, string color, PrimitiveType type=PrimitiveType.Cube)
    {
        var g=GameObject.CreatePrimitive(type);
        g.name=name;
        g.transform.SetParent(transform,false);
        g.transform.position=pos;
        g.transform.localScale=size;
        var col=g.GetComponent<Collider>();
        col.enabled=false;
        Destroy(col);
        if (!palette.TryGetValue(color,out var mat))
        {
            mat=new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            ColorUtility.TryParseHtmlString("#"+color,out Color c);
            mat.color=c;
            if(mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness",.22f);
            palette.Add(color,mat);
        }
        g.GetComponent<Renderer>().sharedMaterial=mat;
        return g;
    }
    GameObject Box(string n,float x,float y,float z,float w,float h,float d,string c)
        => Shape(n,new Vector3(x,y,z),new Vector3(w,h,d),c);
    GameObject Oval(string n,float x,float y,float z,float w,float h,float d,string c)
        => Shape(n,new Vector3(x,y,z),new Vector3(w,h,d),c,PrimitiveType.Sphere);
    FirstAidPreferences prefs;
    FirstAidSounds sounds;
    Light daylight;
    bool settings,confirmErase;
    int tab,row;
    int previousQuality;
    Rect SettingsButton=>new Rect(194,482,286,54);
    Rect OptionTab(int i)=>new Rect(195+i*225,186,217,46);
    Rect Arrow(int i,int dir)=>new Rect(dir<0?667:1030,245+i*46,48,38);
    Rect DefaultButton=>new Rect(194,555,428,51);
    Rect ReturnButton=>new Rect(636,555,450,51);
    Rect EraseButton=>new Rect(666,383,412,38);
    void ApplyPreferences(bool display)
    {
        assist=prefs.Values[3][0]==1;
        var g=prefs.Values[2];
        if(QualitySettings.GetQualityLevel()!=g[2]) QualitySettings.SetQualityLevel(g[2],true);
        daylight.shadows=g[3]==1?LightShadows.Soft:LightShadows.None;
        if(!Application.isEditor && display && !xr)
            Screen.SetResolution(FirstAidPreferences.Width[g[0]],FirstAidPreferences.Height[g[0]],g[1]==1?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed);
        sounds.Apply(prefs);
    }
    void DrawSettings()
    {
        for(int i=0;i<4;i++)ButtonFace(OptionTab(i),FirstAidPreferences.Tabs[i],tab==i);
        var names=FirstAidPreferences.Rows[tab];
        for(int i=0;i<names.Length;i++)
        {
            float y=245+i*46;
            Tile(194,y,884,38,i==row?"245064":"183548");
            Label(207,y,444,38,(xr && tab==1 && i<4?"Клавиша ПК • ":"")+names[i],18);
            if(tab==3 && i==3)
            {
                ButtonFace(EraseButton,confirmErase?"Подтвердить удаление":"Сбросить рекорды");
                continue;
            }
            ButtonFace(Arrow(i,-1),"−");ButtonFace(Arrow(i,1),"+");
            Label(720,y,305,38,prefs.Describe(tab,i),18,mint,true);
            if(tab==0){
                Tile(501,y+16,143,6,navy);
                Tile(501,y+16,14.3f*prefs.Values[0][i],6,mint);
            }
        }
        string note=tab==0?"Проверка громкости при изменении значения":tab==1?"Выбор из свободных клавиш. Поворот рук задаёт XR Simulator.":
            tab==2?"Экран и разрешение действуют в сборке ПК. В редакторе используй Game.":
            confirmErase?"Повтори нажатие для удаления рекордов. Доступ к заданиям сохранится.":"Рекорды и настройки хранятся на этом компьютере.";
        Label(194,512,892,37,note,16,grey,true);
        ButtonFace(DefaultButton,"По умолчанию");
        ButtonFace(ReturnButton,xr?"Сохранить и закрыть":"Сохранить и закрыть    /    F7",true);
        Label(194,607,892,34,xr?"Для выбора нажимай курок. Привязки клавиатуры действуют в симуляторе.":"Tab   Раздел      •      Стрелки   Выбор и изменение      •      F7   Выход",15,grey,true);
    }
    bool Configure(Keyboard k)
    {
        bool click=ClickUI;
        Vector2 p=MenuMouse();
        bool shortcut=k!=null&&k.f7Key.wasPressedThisFrame;
        if(!settings)
        {
            if(!shortcut && !(menu&&!guide&&click&&SettingsButton.Contains(p))) return false;
            settings=true;confirmErase=false;tab=row=0;sounds.Preview(3);return true;
        }
        if(shortcut || (click&&ReturnButton.Contains(p)))
        {
            prefs.Save();ApplyPreferences(true);settings=false;sounds.Preview(3);return true;
        }
        if(click && DefaultButton.Contains(p))
        {
            sounds.EndPreview();prefs.Load(true);ApplyPreferences(false);confirmErase=false;sounds.Preview(3);return true;
        }
        if(k!=null&&k.tabKey.wasPressedThisFrame){tab=(tab+1)%4;row=0;confirmErase=false;}
        for(int j=0;j<4;j++) if(click&&OptionTab(j).Contains(p)){tab=j;row=0;confirmErase=false;}
        int count=FirstAidPreferences.Rows[tab].Length;
        if(k!=null&&k.upArrowKey.wasPressedThisFrame){row=(row+count-1)%count;confirmErase=false;}
        if(k!=null&&k.downArrowKey.wasPressedThisFrame){row=(row+1)%count;confirmErase=false;}
        if(tab==3 && ((click && EraseButton.Contains(p)) || (row==3 && k!=null && k.enterKey.wasPressedThisFrame)))
        {
            row=3;
            if(confirmErase){
                PlayerPrefs.DeleteKey("FirstAid.Strap.Best");
                for(int i=0;i<3;i++)PlayerPrefs.DeleteKey("FirstAid.v3.Best."+i);
                PlayerPrefs.Save();
            }
            confirmErase=!confirmErase;
            return true;
        }
        int dir=k!=null&&k.leftArrowKey.wasPressedThisFrame?-1:k!=null&&k.rightArrowKey.wasPressedThisFrame?1:0;
        for(int i=0;i<count;i++)
        {
            if(click && Arrow(i,-1).Contains(p)){row=i;dir=-1;}
            if(click && Arrow(i,1).Contains(p)){row=i;dir=1;}
        }
        if(dir!=0 && !(tab==3 && row==3))
        {
            confirmErase=false;
            prefs.Change(tab,row,dir);
            ApplyPreferences(false);
            if(tab==0)sounds.Preview(row);
        }
        return true;
    }
    void Start()
    {
        xr=eye!=null;
        if(!xr)
        {
            eye=new GameObject("Camera").AddComponent<Camera>();
            eye.tag="MainCamera";
            eye.gameObject.AddComponent<AudioListener>();
            eye.transform.position=new Vector3(0,2.13f,-1.89f);
            eye.transform.LookAt(new Vector3(0,.98f,-.07f));
            eye.fieldOfView=47;
        }
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.64f,.71f,.78f);
        var sun=new GameObject("Daylight").AddComponent<Light>();
        sun.type=LightType.Directional;
        sun.transform.rotation=Quaternion.Euler(54,-30,0);
        sun.intensity=1.08f;
        sun.shadows=LightShadows.Soft;
        daylight=sun;
        previousQuality=QualitySettings.GetQualityLevel();
        prefs=new FirstAidPreferences(QualitySettings.names,previousQuality);
        sounds=new FirstAidSounds(gameObject,prefs);
        ApplyPreferences(true);
        Room();
        Patient();
        AddPracticeModels();
        Detail();
        Box("Training phone",.793f,.97f,-.58f,.192f,.026f,.113f,navy);
        Box("Screen 112",.793f,.985f,-.58f,.168f,.006f,.095f,blue);
        var number=new GameObject("112").AddComponent<TextMesh>();
        number.transform.SetParent(transform,false);
        number.transform.position=points[9]+Vector3.up*.02f;
        number.transform.rotation=Quaternion.Euler(90,0,0);
        number.anchor=TextAnchor.MiddleCenter;
        number.fontSize=56;
        number.characterSize=.008f;
        number.text="112";
        if(xr)
        {
            Markers();InitVR();
            if(headsetScene && !eye.stereoEnabled)
                Debug.LogWarning("Нет активного XR-дисплея. Проверь OpenXR и профиль устройства или выбери 2 - XR Simulator.");
        }
        Next(0);
        menu=true;
        started=false;
    }
    void Room()
    {
        var floor=Box("Floor",0,-.055f,0,9,.1f,8,grey);
        var ground=new GameObject("Ground collider");
        ground.transform.position=floor.transform.position;
        ground.AddComponent<BoxCollider>().size=floor.transform.localScale;
        for(int i=-4;i<=4;i++)
        {
            Box("Tile",i,0,0,.009f,.01f,8,white);
            Box("Tile",0,0,i,9,.01f,.009f,white);
        }
        Box("Wall",0,1.8f,2.7f,9,3.6f,.12f,white);
        Box("Wall",0,1.8f,-3.9f,9,3.6f,.12f,white);
        Box("Ceiling",0,3.6f,0,9,.09f,8,white).GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        Box("Panels",0,.66f,2.61f,9,1.32f,.09f,blue);
        Box("Trim",0,1.34f,2.59f,9,.04f,.1f,mint);
        foreach(int s in new[]{-1,1})
        {
            Box("Side",s*4.4f,1.8f,0,.15f,3.6f,8,white);
            Box("Cupboard",s*2.15f,.47f,2,1.6f,.94f,.7f,blue);
            Box("Counter",s*2.15f,.97f,2,1.7f,.08f,.8f,white);
            for(int j=-1;j<=1;j++)
            {
                float x=s*2.15f+j*.52f;
                Box("Door",x,.5f,1.63f,.50f,.8f,.05f,white);
                Box("Handle",x,.79f,1.59f,.18f,.035f,.04f,grey);
                Box("Supplies",x,1.145f,2,.29f,.27f,.32f,j==0?mint:white);
                Box("Label",x,1.145f,1.835f,.18f,.07f,.01f,blue);
            }
            Box("Cabinet",s*2.15f,1.99f,2.36f,1.61f,.84f,.45f,grey);
            foreach(float dx in new[]{-.4f,.4f}) Box("Door",s*2.15f+dx,2,2.11f,.77f,.8f,.06f,white);
            foreach(int k in new[]{-1,1}) Box("Leg",s*.86f,.4f,k*.29f,.07f,.8f,.07f,grey);
        }
        Box("Wall sign",0,2.27f,2.53f,1.65f,.7f,.08f,navy);
        Box("Plus",0,2.27f,2.46f,.43f,.12f,.05f,mint);
        Box("Plus",0,2.27f,2.46f,.12f,.43f,.05f,mint);
        Box("Bed",0,.71f,0,2.23f,.14f,.87f,blue);
        Box("Mattress",0,.81f,0,2.18f,.1f,.84f,white);
        Box("Tray",0,.78f,-.59f,.81f,.045f,.32f,navy);
        Box("Tray liner",0,.81f,-.59f,.78f,.02f,.29f,grey);
        band=Shape("Bandage",points[3],new Vector3(.145f,.065f,.145f),white,PrimitiveType.Cylinder);
        splint=Box("Splint",0,.86f,-.59f,.11f,.068f,.28f,"F5A644");
        tourniquet=Box("Strap",.25f,.855f,-.59f,.1f,.06f,.23f,red);
        Box("Kit",.79f,.84f,-.58f,.39f,.21f,.27f,blue);
        Box("Cross",.643f,.936f,-.58f,.067f,.01f,.024f,white);
        Box("Cross",.643f,.936f,-.58f,.024f,.012f,.067f,white);
        if(xr)
        {
            statusBoard=new GameObject("Training status");
            statusBoard.transform.SetParent(transform,false);
            Attach(statusBoard,Box("Board",0,1.36f,.81f,1.68f,.44f,.04f,navy));
            Attach(statusBoard,Box("Header line",0,1.57f,.783f,1.68f,.013f,.009f,mint));
            panel=new GameObject("Status").AddComponent<TextMesh>();
            panel.anchor=TextAnchor.MiddleCenter;
            panel.alignment=TextAlignment.Center;
            panel.fontSize=64;
            panel.characterSize=.0072f;
            panel.transform.position=new Vector3(0,1.36f,.78f);
        }
    }
    // Cross-sections along the bed axis. Each pair is height and width at a joint.
    readonly List<Mesh> shaped=new List<Mesh>();
    GameObject Form(string name,float x,float y,float z,float length,float height,float width,string paint,params float[] profile)
    {
        var g=Box(name,x,y,z,length,height,width,paint);
        const int steps=24;
        int n=profile.Length/2;
        var vertices=new Vector3[steps*n+2];
        var triangles=new List<int>();
        for(int i=0;i<n;i++) for(int j=0;j<steps;j++)
        {
            float a=2*Mathf.PI*j/steps;
            int k=i*steps+j, l=i*steps+(j+1)%steps;
            vertices[k]=new Vector3(i/(n-1f)-.5f,.5f*Mathf.Cos(a)*profile[i*2],.5f*Mathf.Sin(a)*profile[i*2+1]);
            if(i<n-1) triangles.AddRange(new[]{k,l,k+steps,l,l+steps,k+steps});
            if(i==0) triangles.AddRange(new[]{steps*n,l,k});
            if(i==n-1) triangles.AddRange(new[]{steps*n+1,k,l});
        }
        vertices[n*steps]=Vector3.left*.5f;
        vertices[n*steps+1]=Vector3.right*.5f;
        var mesh=new Mesh{name=name};
        mesh.vertices=vertices;
        mesh.triangles=triangles.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        g.GetComponent<MeshFilter>().sharedMesh=mesh;
        shaped.Add(mesh);
        return g;
    }
    void Attach(GameObject root, GameObject item) => item.transform.SetParent(root.transform,true);
    void Patient()
    {
        pillow=Oval("Pillow",-.815f,.889f,0,.44f,.09f,.48f,"B2D7DE");
        Form("Face",-.793f,1.016f,0,.263f,.221f,.195f,skin,.18f,.22f,.8f,.8f,1,1,1,1,.96f,.9f,.83f,.81f,.65f,.56f,.3f,.33f);
        Oval("Nose",-.787f,1.119f,0,.049f,.044f,.03f,skin);
        Oval("Mouth",-.742f,1.107f,0,.009f,.009f,.052f,"A46151");
        Oval("Neck",-.614f,.976f,0,.215f,.147f,.145f,skin);
        Form("Collar",-.55f,.974f,0,.048f,.195f,.198f,blue,.92f,.93f,1,1,1,1);
        chest=Form("Scrubs",-.321f,.969f,0,.601f,.265f,.43f,"328F9B",
            .43f,.38f,.86f,.91f,.98f,1,1,.97f,.92f,.88f,.86f,.8f,.87f,.78f,.8f,.78f,.71f,.72f).transform;
        Form("Waist",.049f,.959f,0,.238f,.216f,.389f,navy,.88f,.85f,1,.97f,1,1,.9f,.97f,.77f,.9f);
        Form("Waistband",-.017f,.963f,0,.041f,.224f,.37f,"244F61",1,1,1,1);
        foreach(int s in new[]{-1,1})
        {
            Oval("Eye",-.827f,1.117f,s*.038f,.008f,.009f,.033f,"674B42");
            Oval("Brow",-.852f,1.11f,s*.039f,.009f,.009f,.04f,"986752");
            Oval("Ear",-.824f,1.002f,s*.093f,.055f,.035f,.023f,skin);
            float a=s*.26f, b=s*.11f;
            Form("Sleeve",-.438f,.955f,s*.228f,.23f,.175f,.17f,blue,.32f,.33f,.92f,1,1,1,.93f,.96f,.84f,.88f);
            Form("Upper arm",-.254f,.942f,s*.247f,.217f,.127f,.128f,skin,.91f,.97f,1,1,.93f,.88f,.78f,.76f);
            Oval("Elbow",-.163f,.934f,a,.111f,.108f,.109f,"C48764");
            Form("Forearm",-.027f,.935f,a,.273f,.116f,.116f,skin,.87f,.85f,1,1,.96f,.93f,.81f,.8f,.63f,.7f,.58f,.66f);
            Oval("Palm",.141f,.927f,a,.129f,.068f,.107f,skin);
            Oval("Thumb",.154f,.938f,a-s*.047f,.082f,.034f,.037f,skin);
            for(int j=0;j<4;j++) Oval("Finger",.213f,.921f,a+(j-1.5f)*.023f,.093f-.009f*Mathf.Abs(j-1),.027f,.021f,skin);
            Form("Shorts",.312f,.963f,b,.45f,.202f,.204f,navy,1,1,.99f,1,.94f,.95f,.89f,.92f,.8f,.84f);
            Form("Hem",.508f,.963f,b,.022f,.174f,.181f,"356279",1,1,1,1);
            Oval("Knee",.554f,.952f,b,.15f,.155f,.148f,skin);
            Form("Lower leg",.757f,.943f,b,.393f,.146f,.136f,skin,.92f,.93f,.99f,1,1,1,.86f,.86f,.68f,.7f,.57f,.62f,.6f,.63f);
            Form("Sock",.915f,.944f,b,.1f,.112f,.11f,white,1,1,.96f,.92f,1,1);
            Oval("Shoe",.97f,.992f,b,.125f,.248f,.131f,blue);
            Oval("Sole",1.022f,.993f,b,.041f,.251f,.135f,"D4E9E7");
            for(int j=0;j<3;j++) Oval("Lace",.918f,1.011f+j*.018f,b,.022f,.009f,.098f,white);
        }
        wound=Oval("Injury",-.111f,.994f,-.26f,.071f,.011f,.039f,red);
        dressing=Form("Dressing",-.111f,.935f,-.26f,.14f,.145f,.145f,white,.9f,.92f,1,1,1,1,.94f,.96f);
        for(int j=-2;j<=2;j++)
            Attach(dressing,Form("Gauze",-.111f+.023f*j,.935f,-.26f,.006f,.147f,.147f,"C5DEDE",1,1,1,1));
        injuryMark=Oval("Bruise",.68f,1.013f,-.126f,.079f,.013f,.058f,"A67072");
        support=Box("Padded side splint",.695f,.951f,-.201f,.71f,.14f,.03f,"F5A644");
        Attach(support,Box("Lining",.695f,.951f,-.181f,.706f,.124f,.012f,white));
        foreach(float x in new[]{.42f,.605f,.826f,.986f})
        {
            float h=x<.5f?.21f:x>.95f?.268f:x>.8f?.133f:.168f;
            float y=x>.95f?.992f:.95f;
            Attach(support,Form("Strap",x,y,-.119f,.035f,h,.223f,navy,1,1,1,1));
            Attach(support,Box("Lock",x,.956f,-.22f,.041f,.037f,.012f,blue));
        }
        Attach(wound,Oval("Cut",-.111f,.999f,-.26f,.053f,.006f,.012f,"982931"));
        Attach(dressing,Box("Gauze pad",-.111f,1.003f,-.26f,.075f,.016f,.075f,white));
        foreach(int sign in new[]{-1,1})
        {
            Oval("Hair",-.866f,.992f,sign*.066f,.108f,.117f,.052f,"594237");
        }
    }
    void Detail()
    {
        Attach(band,Shape("Core",new Vector3(-.25f,.955f,-.59f),new Vector3(.063f,.002f,.063f),navy,PrimitiveType.Cylinder));
        Attach(band,Shape("Wrap",new Vector3(-.25f,.89f,-.59f),new Vector3(.147f,.012f,.147f),mint,PrimitiveType.Cylinder));
        foreach(float z in new[]{-.67f,-.51f})
        {
            Attach(splint,Box("Buckle",0,.868f,z,.114f,.065f,.036f,navy));
            Attach(splint,Box("Tab",.026f,.904f,z,.042f,.008f,.029f,grey));
        }
        Attach(tourniquet,Box("Clasp",.25f,.896f,-.63f,.111f,.035f,.061f,navy));
        Attach(tourniquet,Box("Windlass",.25f,.92f,-.63f,.167f,.018f,.018f,grey));
        Box("Lid",.79f,.91f,-.58f,.405f,.045f,.28f,"329896");
        foreach(int s in new[]{-1,1})
        {
            Box("Lock",.79f+s*.117f,.89f,-.724f,.04f,.063f,.012f,grey);
            Box("Mount",.79f+s*.066f,.826f,-.721f,.014f,.04f,.024f,navy);
            Box("Guard",s*1.1f,.86f,0,.034f,.18f,.845f,blue);
            Box("Rail",s*1.1f,.96f,0,.048f,.034f,.86f,grey);
            Box("Base trim",s*2.15f,.091f,1.605f,1.61f,.07f,.035f,navy);
            for(int j=0;j<3;j++)
            {
                float x=s*(1.43f+.125f*j);
                Shape("Bottle",new Vector3(x,1.122f,1.714f),new Vector3(.088f,.112f,.088f),j==2?blue:white,PrimitiveType.Cylinder);
                Shape("Bottle top",new Vector3(x,1.254f,1.714f),new Vector3(.057f,.02f,.057f),j==1?mint:blue,PrimitiveType.Cylinder);
            }
        }
        Box("Grip",.79f,.826f,-.74f,.143f,.015f,.018f,navy);
        Box("Instrument rail",0,.751f,-.44f,2.1f,.043f,.037f,"426579");
        Box("Monitor stand",-1.26f,.727f,.52f,.062f,1.45f,.062f,grey);
        Box("Monitor",-1.26f,1.31f,.48f,.57f,.382f,.069f,navy);
        Box("Display",-1.26f,1.31f,.44f,.513f,.329f,.012f,"082331");
        for(int j=0;j<5;j++) Box("Grid",-1.26f,1.19f+j*.058f,.43f,.49f,.002f,.004f,"285069");
        for(int j=0;j<9;j++) Box("Grid",-1.49f+j*.058f,1.31f,.43f,.002f,.30f,.004f,"285069");
        trace=new GameObject("Illustrative signal").AddComponent<LineRenderer>();
        trace.transform.SetParent(transform,false);
        trace.sharedMaterial=Glow(mint);
        trace.positionCount=80;
        trace.startWidth=trace.endWidth=.006f;
        trace.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    LineRenderer trace;
    void Monitor()
    {
        for(int j=0;j<80;j++)
        {
            float t=Mathf.Repeat(j/40f+Time.time*.85f,1);
            float y=round.Scenario==2 && !(DemoResult && DemoTime>=0)?0:.092f*Mathf.Max(0,1-Mathf.Abs(t-.42f)*19)-.049f*Mathf.Max(0,1-Mathf.Abs(t-.5f)*18)+.017f*Mathf.Max(0,1-Mathf.Abs(t-.72f)*7);
            trace.SetPosition(j,new Vector3(-1.5f+j*.006f,1.314f+y,.421f));
        }
    }
    bool menu, guide, assist;
    int guidePage;
    bool Guided => series==null && (round.Hint || assist);
    AidSeries series;
    readonly System.Random random=new System.Random();
    float elapsed;
    string Summary => series!=null?series.Summary:"Время   "+AidSeries.Duration(elapsed)+"    •    Ошибок   "+round.Errors.Count;
    string AdvanceTitle => round.Severe?"В меню":series!=null?(series.Finished?"В меню":"Следующее задание"):round.Scenario==2?"К первому сценарию":"Дальше";
    void Advance()
    {
        if(round.Severe){Next(0);started=false;menu=true;return;}
        if(series==null){Next((round.Scenario+1)%3);return;}
        if(series.Finished){Next(0);started=false;menu=true;return;}
        StartTask(series.Current);
    }
    void StartSeries(){series=new AidSeries(random);StartTask(series.Current);}
    void Restart(){if(round.Severe)StartTask(0,true);else if(series==null)Next(round.Scenario);else StartSeries();}
    readonly string[] instructions={
        "Осмотри манекен", "Коснись шеи контроллером", "Приблизь голову к лицу",
        "Возьми белый бинт", "Возьми оранжевую шину", "Жгут",
        "Поднеси бинт к ране", "Поднеси шину к ближней голени", "Коснись груди и отведи руку", "112 • учебный вызов (F8)"
    };
    static readonly string[] chapters={"Управление","Начало","Травмы","СЛР • 30 к 2","Ритм и вдохи","Баллы и повтор"};
    string[] GuideLines()
    {
        if(xr)return VRGuide();
        switch(guidePage)
        {
            case 0: return xr ? new[]{
                "Y    Панель симулятора     •     H    Голова     •     [  и  ]    Контроллеры",
                "W A S D    Движение     •     Q / E    Высота     •     Стрелки    Поворот",
                "Выбери правую руку клавишей ]. Направь луч на маркер.",
                "Проверь название на табло. Пробел подтверждает выбор.",
                "Можно касаться зон руками без пробела. Задержись до срабатывания."}
                : new[]{"Щёлкай левой кнопкой мыши по подписям на манекене и лотке.",
                "Бирюзовая подпись показывает следующий шаг в режиме подсказок.",
                "Для применения предмета сначала выбери его, затем зону на теле.",
                "Перетаскивать предметы мышью не нужно.",
                "В меню можно включить подсказки для всех сценариев."};
            case 1:return new[]{
                "Осмотр • место безопасно, перчатки надеты. Оцени реакцию.",
                "В XR посмотри на туловище и нажми пробел. На ПК нажми «Осмотр».",
                "112 на аптечке или F8 — имитация вызова. Назови место и состояние.",
                "Первый сценарий ведёт по шагам. Для подсказок везде нажми F6.",
                "Пульс — дополнительная зона. Проверка не должна задерживать СЛР."};
            case 2:return new[]{
                "01    Осмотр → прижми рану → 112 → бинт → рука.",
                "Помощник удерживает давление, пока ты готовишь повязку.",
                "02    Осмотр → 112 → нога → шина → нога. В задании нужен перенос.",
                "Обычно дождись бригады. Не выпрямляй травмированную ногу.",
                "Практика жгута: осмотр → прижать ногу → 112 → жгут → метка на ноге."};
            case 3:return new[]{
                "03    Взрослый без реакции. Открой дыхательные пути, оцени дыхание",
                "до 10 с. В игре выбери «Дыхание» или приблизь голову к лицу.",
                "Нормального дыхания нет → 112 → попроси принести АНД → СЛР.",
                "30 нажатий (F9). F10 у лица — подготовка, затем F10 на каждый вдох.",
                "Цель 100–120/мин. Вдох около 1 с, пауза на оба вдоха до 10 с."};
            case 4:return new[]{
                "Световой индикатор задаёт 110 ударов/мин. Следи за ритмом.",
                "Голову назад, подбородок вверх, нос зажать. Между вдохами дай воздуху выйти.",
                "Две серии — объём упражнения. В реальности продолжай помощь",
                "до появления признаков жизни или передачи бригаде. Следуй АНД.",
                "Глубина нажатий и качество вдохов не измеряются."};
            default:return new[]{
                "Этап +10, неверный выбор −5. Случайные касания в XR без штрафа.",
                "Штраф за цикл −5, если менее 15 из 29 интервалов в темпе",
                "или пауза на вдохи свыше 10 с. Это условная игровая оценка.",
                "F1 – F3    Сценарий     •     F5    Заново     •     Enter    Дальше",
                "M    Меню     •     F4    Справка     •     F6    Подсказки"};
        }
    }
    string[] VRGuide()
    {
        switch(guidePage)
        {
            case 0:return new[]{
                "Меню • наведи луч любой руки на кнопку и нажми курок.",
                "A или X — пауза. B или Y — открыть или закрыть обучение.",
                "Для смены руки нажми её курок, направив в свободное место.",
                "Белые метки — зоны. Бирюзовая — подсказка. Жёлтая — цель.",
                headsetScene?"Можно открыть паузу кнопкой «Меню» на табло.":"Симулятор: ] или [ — рука, T — курок, G — захват, 1 — меню."};
            case 1:return new[]{
                "Условия упражнения: место безопасно, перчатки надеты.",
                "Посмотри на туловище и нажми курок для осмотра.",
                "Приблизь голову для оценки дыхания или выбери зону лучом.",
                "Для учебного вызова наведи луч на телефон и нажми курок.",
                "Действия упрощены. Устройство не совершает звонков."};
            case 2:return new[]{
                "Кровотечение: осмотр → прижать рану → 112 → бинт → рука.",
                "Перелом: осмотр → 112 → нога → шина → нога. Нужен перенос.",
                "Направь луч на предмет или коснись его и зажми Grip.",
                "Удерживая Grip, поднеси предмет к травме или наведи луч",
                "той же руки и нажми курок. Отпусти Grip для возврата."};
            case 3:return new[]{
                "Нет реакции. Открой дыхательные пути и оцени дыхание до 10 с.",
                "Нет нормального дыхания → 112 → попроси принести АНД → СЛР.",
                "30 нажатий в центре груди, после каждого отводи руку.",
                "У лица курок 1 раз для подготовки, затем ещё 2 раза для вдохов.",
                "Цель 100–120/мин, вдох около 1 с, пауза на оба вдоха до 10 с."};
            case 4:return new[]{
                "Метроном задаёт 110 ударов в минуту. Его громкость настраивается.",
                "Два цикла ограничивают только игровое упражнение.",
                "В реальности следуй указаниям диспетчера и АНД.",
                "Глубина нажатий и качество вдохов не измеряются.",
                "Голову назад, подбородок вверх, нос зажать. Между вдохами дай воздуху выйти."};
            default:return new[]{
                "Этап +10, неверный выбор −5. Случайные касания без штрафа.",
                "За цикл −5 при менее 15 из 29 интервалов в нужном темпе",
                "или при паузе дольше 10 с. Оценка условная.",
                "После завершения выбери повтор, следующий сценарий или меню.",
                "Включить подсказки для всех заданий можно в меню."};
        }
    }
    Vector2 MenuMouse()
    {
        if(xr)return world.Pointer;
        var m=Mouse.current;
        if(m==null) return new Vector2(-1,-1);
        Vector2 p=m.position.ReadValue();
        return new Vector2(640+(p.x-Screen.width*.5f)/Scale,360+(Screen.height*.5f-p.y)/Scale);
    }
    Rect StrapButton=>new Rect(194,181,353,49);
    Rect SeriesButton=>new Rect(771,181,315,49);
    Rect HandsButton=>new Rect(562,181,198,49);
    Rect Card(int i)=>new Rect(194,242+i*75,892,65);
    Rect GuideButton=>new Rect(490,482,278,54);
    Rect AssistButton=>new Rect(778,482,308,54);
    Rect CloseButton=>new Rect(194,554,892,55);
    Rect BackPage=>new Rect(194,502,422,56);
    Rect NextPage=>new Rect(634,502,452,56);
    void ButtonFace(Rect r,string title,bool primary=false)
    {
        bool hit=r.Contains(MenuMouse());
        Tile(r.x,r.y,r.width,r.height,hit?white:primary?mint:blue);
        Label(r.x,r.y,r.width,r.height,title,19,hit||primary?navy:white,true);
    }
    void DrawMenu()
    {
        float w=Screen.width/Scale,h=Screen.height/Scale;
        if(!xr)Tile(640-w/2,360-h/2,w,h,"071F32AB");
        Tile(162,77,956,569,"102738");
        Tile(162,77,956,6,mint);
        Tile(198,126,40,12,mint); Tile(212,112,12,40,mint);
        Label(252,103,450,54,"FIRST AID  /  VR",33);
        Label(805,113,282,30,xr?(headsetScene?"VR    /    0.7.1":"XR SIMULATOR    /    0.7.1"):"DESKTOP    /    0.7.1",18,mint,true);
        Tile(194,171,892,2,blue);
        if(settings){DrawSettings();return;}
        if(guide)
        {
            Label(194,185,886,47,"0"+(guidePage+1)+"   /   "+chapters[guidePage],26,mint);
            var lines=GuideLines();
            for(int i=0;i<lines.Length;i++) Label(194,241+47*i,899,43,lines[i].Replace("F8", "@0").Replace("F9","@1").Replace("F10","@2").Replace("без пробела","без клавиши").Replace("пробел","Пробел").Replace("Пробел",prefs.KeyName(3)).Replace("@0",prefs.KeyName(0)).Replace("@1",prefs.KeyName(1)).Replace("@2",prefs.KeyName(2)),18);
            ButtonFace(BackPage,guidePage==0?"Вернуться":"Назад");
            ButtonFace(NextPage,guidePage==chapters.Length-1?"Готово":xr?"Дальше":"Дальше    /    Enter",true);
            Label(194,571,892,47,(xr?"B / Y    Закрыть     •     Страница ":"F4    Закрыть инструкцию     •     Страница ")+(guidePage+1)+" из "+chapters.Length,17,grey,true);
            return;
        }
        ButtonFace(StrapButton,"Жгут на ногу  •  Практика",true);
        if(xr)ButtonFace(HandsButton,useGloves?"Перчатки":"Контроллеры");
        ButtonFace(SeriesButton,series!=null?"Начать серию заново":"Самопроверка  /  3 задания");
        for(int i=0;i<3;i++)
        {
            var r=Card(i);
            bool open=i<=unlocked, hot=open && r.Contains(MenuMouse());
            string ink=open?white:grey;
            Tile(r.x,r.y,r.width,r.height,hot?blue:"1C3B50");
            Tile(r.x,r.y,5,r.height,open?mint:grey);
            Label(214,r.y,65,65,(xr?"0":"F")+(i+1),20,open?mint:grey);
            Label(284,r.y,350,65,i==0?"Рана руки  •  Бинт":i==1?"Перелом ноги  •  Шина":TrainingRound.Names[i],22,ink);
            Label(645,r.y,235,65,assist||i==0?"С подсказками":i==1?"После ошибки":"Без подсказок",16,ink);
            Label(878,r.y,192,65,open?"Рекорд  "+PlayerPrefs.GetInt("FirstAid.v3.Best."+i)+" / 40":"Закрыто",17,ink,true);
        }
        ButtonFace(SettingsButton,xr?"Настройки":"F7    Настройки");
        ButtonFace(GuideButton,xr?"Обучение":"F4    Обучение");
        ButtonFace(AssistButton,(xr?"Подсказки   /   ":"F6   Подсказки   /   ")+(assist?"Вкл":"Выкл"));
        ButtonFace(CloseButton,xr?(started?"Продолжить":"Начать первый сценарий"):started?"Продолжить    /    Enter":"Начать первый сценарий    /    Enter",true);
        Label(194,612,892,30,xr?"Наведи любой луч и нажми курок    •    A / X   Меню    •    B / Y   Обучение":"Учебный прототип. Игровые действия упрощены.",15,grey,true);
    }
    bool started;
    bool Overlay(Keyboard kb)
    {
        bool enter=kb!=null && kb.enterKey.wasPressedThisFrame;
        if(kb!=null && kb.f4Key.wasPressedThisFrame){ guide=!guide; guidePage=0; return true; }
        if(!xr && kb!=null && kb.mKey.wasPressedThisFrame)
        {
            menu=!menu; guide=false; started=true; return true;
        }
        var p=MenuMouse();
        bool click=ClickUI;
        if(guide)
        {
            if(enter || (click && NextPage.Contains(p))) { if(++guidePage>=chapters.Length){guide=false;guidePage=0;} }
            else if(click && BackPage.Contains(p)){if(guidePage==0) guide=false; else guidePage--;}
            return true;
        }
        if((kb!=null && kb.f6Key.wasPressedThisFrame)||(menu&&click&&AssistButton.Contains(p))) {assist=!assist;prefs.Values[3][0]=assist?1:0;prefs.Save();}
        if(menu && click && StrapButton.Contains(p)){series=null;StartTask(0,true);return true;}
        if(menu && click && SeriesButton.Contains(p)){StartSeries();return true;}
        if(menu && click && xr && HandsButton.Contains(p)){ToggleGloves();return true;}
        if(menu && click && GuideButton.Contains(p)){guide=true; guidePage=0; return true;}
        for(int i=0;i<3;i++)
        {
            bool key=kb!=null && (i==0?kb.f1Key:i==1?kb.f2Key:kb.f3Key).wasPressedThisFrame;
            if(key || (menu && click && Card(i).Contains(p))) { Next(i);return true; }
        }
        if(menu)
        {
            if(enter || (click&&CloseButton.Contains(p))) {if(!started)Next(0);else menu=false;}
            return true;
        }
        if(kb!=null && kb.f5Key.wasPressedThisFrame){Restart();return true;}
        if(enter && round.Done){Advance();return true;}
        return false;
    }
    float clock,cycleStart;
    float PauseTime => round.Ventilate?clock-lastCompression:0;
    float lastCompression;
    bool Inflating => clock-round.LastBreath<1;
    int unlocked;
    string Key => round.Severe?"FirstAid.Strap.Best":"FirstAid.v3.Best."+round.Scenario;
    string Status => round.Done ? "Завершено" : Guided ? round.Label(round.Expected) : "Выбери действие";
    void Next(int id)
    {
        unlocked=Mathf.Clamp(PlayerPrefs.GetInt("FirstAid.Level",0),0,2);
        if(id>unlocked) return;
        series=null;
        StartTask(id);
    }
    void StartTask(int id,bool severe=false)
    {
        elapsed=0;
        FinishPlacement();
        started=true;
        menu=guide=false;
        readyForTouch=false;
        carrying=-1;noticeEnd=0;
        resultTime=0;
        sounds.Reset();
        clock=cycleStart=lastCompression=0;
        dip=0;
        errorUntil=0;
        round=new TrainingRound(id,severe);
        ResetPractice();
        chest.localScale=new Vector3(.601f,.265f,.43f);
        injuryMark.SetActive(id==1);
        pillow.SetActive(id!=2);
        wound.SetActive(id==0 && !severe);
        dressing.SetActive(false);
        support.SetActive(false);
        band.SetActive(true);
        splint.SetActive(true);
        carrier=null;
        ResetTools();
        latched=true;
        dwell=0;
        contact=-1;
    }
    void ResetTools()
    {
        tourniquet.transform.SetPositionAndRotation(new Vector3(.25f,.855f,-.59f),Quaternion.identity);
        band.transform.rotation=splint.transform.rotation=Quaternion.identity;
        band.transform.position=points[3];
        splint.transform.position=new Vector3(0,.86f,-.59f);
    }
    Transform carrier;
    void Choose(int id, Transform hand=null)
    {
        if(round.Done || id<0) return;
        bool held=round.Holding;
        if(Inflating) return;
        int previous=round.Presses;
        bool wasCpr=round.Cpr;
        int cycle=round.Completed;
        int accepted=round.Accepted;
        int errors=round.Errors.Count;
        round.Act((T)id,clock);
        Feedback(id,accepted,errors);
        sounds.Action(id,round);
        if(round.Cpr && (!wasCpr || round.Completed!=cycle)) cycleStart=clock+(wasCpr?1:0);
        if(id==8 && round.Presses>previous){lastCompression=clock;dip=.068f;}
        if(round.LastError) errorUntil=Time.time+2.5f;
        if(xr && round.LastError)
            Debug.Log("First Aid | Выбор → ожидалось: "+round.Errors[round.Errors.Count-1]);
        if(!held && round.Holding) carrier=hand;

        if(round.Done)
        {
            elapsed=clock+(round.Scenario==2?1f:0f);
            series?.Record(round,elapsed);
            if(series==null && !round.Severe)unlocked=Mathf.Max(unlocked,Mathf.Min(2,round.Scenario+1));
            PlayerPrefs.SetInt("FirstAid.Level",unlocked);
            if(series==null)PlayerPrefs.SetInt(Key,Mathf.Max(round.Score,PlayerPrefs.GetInt(Key)));
            PlayerPrefs.Save();
            wound.SetActive(false);
            dressing.SetActive(round.Scenario==0 && !round.Severe);
            support.SetActive(round.Scenario==1);
            injuryMark.SetActive(false);
            if(round.Severe){legCut.SetActive(false);fitted.SetActive(true);BeginPlacement(fitted);}
            else if(round.Scenario!=2)BeginPlacement(round.Scenario==0?dressing:support);
        }
        if(round.Holding && (!carrier || round.Done))
        {
            Tool.SetActive(false);
        }
    }

    Vector2 ScreenPoint(int i)
    {
        Vector3 p=eye.WorldToScreenPoint(points[i]);
        if(i==6) p.y+=36*Scale;
        return new Vector2(p.x,Screen.height-p.y);
    }
    float Scale => Mathf.Min(Screen.width/1280f,Screen.height/720f)*(prefs==null?1:.8f+prefs.Values[3][2]*.1f);
    int hover=-1;
    int contact=-1;
    float dwell;
    bool latched;
    // A separate example on the results screen, independent of the CPR score.
    float resultTime;
    bool DemoResult => round.Done && round.Scenario==2;
    float DemoTime => resultTime-1f;
    string DemoLabel => DemoTime<0?"Завершение упражнения":
        DemoTime<2*FirstAidSounds.Period?"Пример: дыхание восстановилось":"Пример восстановления завершён";
    void PlayResult()
    {
        resultTime+=Time.deltaTime;
        float t=DemoTime;
        sounds.Demo(t);
        float lift=t<0?.048f*Mathf.Sin(Mathf.PI*resultTime):
            t<2*FirstAidSounds.Period?.026f*(1-Mathf.Cos(t*2*Mathf.PI/FirstAidSounds.Period)):0f;
        chest.localScale=new Vector3(.601f,.265f+lift,.43f);

    }
    void Update()
    {
        var kb=Keyboard.current;
        Monitor();
        bool inSettings=settings;
        bool blocked=xr ? VRNavigation(kb) : (Configure(kb) || Overlay(kb));
        if(inSettings && !settings)sounds.EndPreview();
        bool demo=DemoResult && !settings && !guide && !menu;
        if(demo)PlayResult();
        if(blocked)
        {
            if(!demo)sounds.PauseBreath();
            if(xr) HideMarkers();
            return;
        }
        if(!round.Done)clock+=Time.deltaTime;
        if(!demo)sounds.Update(round,clock,cycleStart,Inflating,xr?Vector3.Distance(eye.transform.position,points[2]):.68f);
        dip=Mathf.MoveTowards(dip,0,.26f*Time.deltaTime);
        float lift=Inflating?.048f*Mathf.Sin(Mathf.PI*(clock-round.LastBreath)):0;
        if(kb!=null && !round.Done)
        {
            if(prefs.Press(kb,0)){Choose(9);return;}
            if(round.Cpr && prefs.Press(kb,1)){Choose(8);return;}
            if(round.Cpr && prefs.Press(kb,2)){Choose(2);return;}
        }
        if(!demo && !round.Done)chest.localScale=new Vector3(.601f,.265f+(round.Scenario==2?0:.012f*Mathf.Sin(clock*2*Mathf.PI/FirstAidSounds.Period-.95f))-dip+lift,.43f);
        if(xr) { Track(); return; }
        eye.fieldOfView=Mathf.Max(47,2*Mathf.Rad2Deg*Mathf.Atan(.66f/eye.aspect));
        hover=-1;
        var mouse=Mouse.current;
        if(mouse==null) return;
        Vector2 cursor=mouse.position.ReadValue();
        cursor.y=Screen.height-cursor.y;
        bool clicked=mouse.leftButton.wasPressedThisFrame;
        float u=Scale;
        float x=(cursor.x-Screen.width*.5f)/u+640;
        float y=(cursor.y-Screen.height)/u+720;
        if(clicked && y>=642 && y<=698 && x>=40 && x<1240)
        {
            Next((int)((x-40)/400)); return;
        }
        if(round.Done)
        {
            if(clicked && y>=532 && y<=590 && x>=410 && x<=870) Advance();
            return;
        }
        float best=53*u;
        for(int i=0;i<points.Length;i++)
        {
            float d=Vector2.Distance(cursor,ScreenPoint(i));
            var delta=cursor-ScreenPoint(i);
            if(Mathf.Abs(delta.x)<(i==2 || i==6 || i==7?56:41)*u && Mathf.Abs(delta.y)<20*u && d<best){ best=d; hover=i; }
        }
        if(clicked && hover>=0) Choose(hover);
    }
    readonly Transform[] dots=new Transform[10];
    Transform laser;
    Renderer beam;
    Material Glow(string c)
    {
        if(palette.TryGetValue("light"+c,out var m)) return m;
        m=new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Universal Render Pipeline/Lit"));
        m.color=Ink(c);
        palette["light"+c]=m;
        return m;
    }
    void Markers()
    {
        laser=Box("Pointer",0,0,0,.005f,.005f,1,mint).transform;
        beam=laser.GetComponent<Renderer>();
        beam.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        for(int i=0;i<points.Length;i++)
        {
            dots[i]=Oval(TrainingRound.Labels[i],0,0,0,.025f,.025f,.025f,white).transform;
            dots[i].GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        HideMarkers();
    }
    void HideMarkers()
    {
        laser.gameObject.SetActive(false);
        foreach(var dot in dots) dot.gameObject.SetActive(false);
    }
    Vector3 Marker(int i) => points[i]+Vector3.up*(i==3?.09f:i==2?.045f:.062f);
    int Aim()
    {
        Transform pointer=pads[activeHand].Hand;
        if(!pointer)pointer=eye.transform;
        pointerPause=PauseHit(pointer);
        int id=pointerPause?-1:RayTarget(pointer);
        if(round.Step==0 && !pointerPause && Vector3.Angle(eye.transform.forward,points[0]-eye.transform.position)<40f)id=0;
        pausePlate.GetComponent<Renderer>().sharedMaterial=Glow(pointerPause?"C06B16":blue);
        for(int i=0;i<points.Length;i++)
        {
            var dot=dots[i];
            bool show=prefs.Values[3][1]==1 && !(round.Holding && i>=3 && i<=5);
            dot.gameObject.SetActive(show);
            if(!show) continue;
            bool next=Guided && (int)round.Expected==i;
            dot.position=Marker(i);
            dot.localScale=Vector3.one*(next?.046f+.006f*Mathf.Sin(Time.time*5):id==i?.038f:.022f);
            dot.GetComponent<Renderer>().sharedMaterial=Glow(FeedbackActive(i)?flashColor:id==i?"FFC15D":next?mint:"D1E6FF");
        }
        Vector3 start=pointer.position;
        Vector3 delta=pointerPause?pausePoint-start:id<0?pointer.forward*1.3f:Marker(id)-start;
        laser.gameObject.SetActive(prefs.Values[1][5]==1 && delta.sqrMagnitude>.0001f);
        if(laser.gameObject.activeSelf)
        {
            laser.position=start+delta*.5f;
            laser.rotation=Quaternion.LookRotation(delta);
            laser.localScale=new Vector3(.003f,.003f,delta.magnitude);
            beam.sharedMaterial=Glow(id<0&&!pointerPause?"86BCDE":"FFC15D");
        }
        return id;
    }
    bool readyForTouch;
    float errorUntil;
    public bool headsetScene;
    AidWorldMenu world;
    AidController[] pads;
    int activeHand=1;
    int carrying=-1;
    float lastPauseTime=-10;
    int settle=4;
    float noticeEnd;
    string notice="";
    Transform pausePlate;
    Renderer tickLight;
    TextMesh pauseLabel;
    readonly Vector3 pausePoint=new Vector3(-.69f,1.485f,.774f);
    bool pointerPause;
    bool ClickUI=>xr?world.Click:Mouse.current!=null&&Mouse.current.leftButton.wasPressedThisFrame;
    void InitVR()
    {
        pads=new[]{new AidController(left,true),new AidController(right,false)};
        CreateGloves();
        world=new AidWorldMenu(transform,Glow);
        tickLight=Box("Tempo",.751f,1.36f,.776f,.023f,.29f,.01f,blue).GetComponent<Renderer>();
        pausePlate=Box("Pause",pausePoint.x,pausePoint.y,pausePoint.z,.244f,.107f,.014f,blue).transform;
        pauseLabel=new GameObject("Pause label").AddComponent<TextMesh>();
        pauseLabel.transform.SetParent(transform,false);
        pauseLabel.transform.position=pausePoint-Vector3.forward*.012f;
        pauseLabel.anchor=TextAnchor.MiddleCenter;
        pauseLabel.fontSize=56;pauseLabel.characterSize=.0054f;
        pauseLabel.text="II  МЕНЮ";
        panel.transform.position+=Vector3.right*.092f;
        panel.characterSize=.0061f;
        Attach(statusBoard,panel.gameObject);
        Attach(statusBoard,tickLight.gameObject);
        Attach(statusBoard,pausePlate.gameObject);
        Attach(statusBoard,pauseLabel.gameObject);
        statusBoard.SetActive(false);
        if(!left || !right)Debug.LogWarning("First Aid: проверь привязки Left и Right в TrainingXR.");
    }
    void Notice(string value){notice=value;noticeEnd=clock+1.6f;}
    void PauseVR()
    {
        if(settings){prefs.Save();ApplyPreferences(false);settings=false;}
        else if(guide)guide=false;
        else if(menu && started)menu=false;
        else {menu=true;world.Place(eye.transform);}
        sounds.Preview(3);
    }
    void ResultUI()
    {
        Tile(162,77,956,569,"102738");Tile(162,77,956,6,FeedbackActive(flashTarget)?flashColor:mint);
        Label(194,109,892,46,round.Title+"    /    Итог",28,mint,true);
        Label(194,158,892,67,round.Score+" из 40     •     Ошибок: "+round.Errors.Count,35,white,true);
        Label(194,233,892,39,round.Scenario==2?round.Rhythm:"Рекорд   "+PlayerPrefs.GetInt(Key)+" / 40",21,grey,true);
        if(round.Errors.Count==0) Label(194,315,892,43,"Без ошибок",23,mint,true);
        else for(int i=0;i<Mathf.Min(4,round.Errors.Count);i++)
            Label(194,282+40*i,892,39,round.Errors[round.Errors.Count-1-i],19,white,true);
        if(round.Severe)Label(194,445,892,31,"Жгут • время "+round.AppliedAt+" записано. Кровотечение остановлено",18,mint,true);
        if(DemoResult)Label(194,445,892,31,DemoLabel,20,mint,true);
        ButtonFace(GuideButton,series==null?"Повтор":"Заново все три");
        ButtonFace(SettingsButton,"Меню");
        ButtonFace(AssistButton,"Настройки");
        ButtonFace(CloseButton,AdvanceTitle,true);
        Label(194,609,892,30,Summary,18,mint,true);
    }
    bool VRNavigation(Keyboard kb)
    {
        foreach(var p in pads)p.Read();
        UpdateGloves();
        for(int i=0;i<2;i++)if(pads[i].Click||pads[i].Grab)activeHand=i;
        bool pause=pads[0].Pause||pads[1].Pause||(kb!=null&&kb.mKey.wasPressedThisFrame);
        bool help=pads[0].Help||pads[1].Help;
        bool hadPanel=settings||menu||guide||round.Done;
        bool consumed=false;
        if(pause && Time.unscaledTime-lastPauseTime>.23f){PauseVR();consumed=true;lastPauseTime=Time.unscaledTime;}
        else if(help && !settings){guide=!guide;guidePage=0;consumed=true;}

        if(settings||menu||guide||round.Done)
        {
            if(settle>0){world.Place(eye.transform);settle--;}
            world.Begin(eye.transform,pads,.8f+prefs.Values[3][2]*.1f,activeHand);
        }
        if(!consumed)
        {
            // Simulator arrows and Tab move the XR rig, so never reuse them in VR settings.
            if(settings && kb!=null && kb.f7Key.wasPressedThisFrame)
            {prefs.Save();ApplyPreferences(false);settings=false;consumed=true;}
            else if(Configure(settings?null:kb))consumed=true;
            else if(round.Done && !guide && !menu && world.Click)
            {
                var p=world.Pointer;
                if(SettingsButton.Contains(p))menu=true;
                else if(GuideButton.Contains(p))Restart();
                else if(AssistButton.Contains(p)){settings=true;tab=row=0;confirmErase=false;}
                else if(CloseButton.Contains(p))Advance();
                consumed=true;
            }
            else consumed=Overlay(kb);
        }
        if(settings||menu||guide||round.Done)
        {
            HideMarkers();
            statusBoard.SetActive(false);
            if(!world.Visible)world.Begin(eye.transform,pads,.8f+prefs.Values[3][2]*.1f,activeHand);
            if(menu||guide||settings)DrawMenu();else ResultUI();
            world.End();
            return true;
        }
        if(world.Visible)world.Hide();
        if(hadPanel)panel.text="";
        statusBoard.SetActive(true);
        if(hadPanel || consumed){dwell=0;contact=-1;readyForTouch=false;return true;}
        return false;
    }
    int RayTarget(Transform h)
    {
        if(!h)return -1;
        float limit=6f+4f*prefs.Values[1][4];
        int hit=-1;
        for(int i=0;i<points.Length;i++)
        {
            if(round.Holding && i>=3 && i<=5)continue;
            float a=Vector3.Angle(h.forward,Marker(i)-h.position);
            if(a<limit){limit=a;hit=i;}
        }
        return hit;
    }
    bool PauseHit(Transform h)
    {
        if(!h||h.forward.z<.02f)return false;
        float d=(pausePoint.z-h.position.z)/h.forward.z;
        var offset=h.position+h.forward*d-pausePoint;
        return d>0 && Mathf.Abs(offset.x)<.14f && Mathf.Abs(offset.y)<.075f;
    }
    void ReturnTool()
    {
        if(!round.Done && round.Holding)
        {
            round.ReturnTool();
            if(round.Severe)points[7]=new Vector3(.78f,1.02f,-.11f);
            ResetTools();
            Notice("Предмет возвращён на лоток");
        }
        carrier=null;carrying=-1;
    }
    bool HandleGrip(int aim)
    {
        if(round.Done)return false;
        if(carrying>=0 && !round.Holding)carrying=-1;
        if(carrying>=0)
        {
            var pad=pads[carrying];
            var tool=Tool.transform;
            if(!pad.Hand){ReturnTool();return true;}
            tool.position=pad.Hand.position+pad.Hand.forward*.065f;
            tool.rotation=pad.Hand.rotation;
            float distance=Vector3.Distance(tool.position,points[(int)round.Expected]);
            if(round.Severe ? distance<.052f : (distance<.135f || (!pad.Held && distance<.17f)))
            {
                Choose((int)round.Expected,pad.Hand);
                carrying=-1;
                return true;
            }
            if(!pad.Held){ReturnTool();return true;}
            return false;
        }
        if(round.Holding)return false;
        for(int n=0;n<2;n++)
        {
            var pad=pads[n];
            if(!pad.Grab||!pad.Hand)continue;
            int item=-1;
            float nearest=.155f;
            for(int j=3;j<=5;j++)
            {
                float distance=Vector3.Distance(pad.Hand.position,points[j]);
                if(distance<nearest){nearest=distance;item=j;}
            }
            if(item<0 && aim>=3 && aim<=5)item=aim;
            if(item<0){Notice("Направь луч на инструмент и зажми Grip");return true;}
            Choose(item,pad.Hand);
            if(round.Holding){carrying=n;Notice("Удерживай Grip и поднеси к травме");}
            return true;
        }
        return false;
    }
    void Track()
    {
        if(round.Done)return;
        bool flash=round.Cpr && !round.Ventilate && !Inflating && Mathf.Repeat((clock-cycleStart)*110f/60f,1)<.27f;

        int aim=Aim();
        var pad=pads[activeHand];
        bool inspect=round.Step==0;
        string action=inspect?"Курок • осмотреть манекен":
            round.Cpr?round.Progress:Guided?(round.Expected==T.Call?"112 • телефон на аптечке":round.Step==1 && round.Scenario==0?"Прижми рану на руке":instructions[(int)round.Expected]):"Выбери действие";
        if(round.Expected==T.Bandage||round.Expected==T.Splint||round.Expected==T.Strap)
            action=Guided?"Grip • "+round.Label(round.Expected):action;
        if(round.Severe && Guided && round.Expected==T.Leg)action=round.Holding?"Жгут • метка выше раны":"Прижми рану на ноге";
        if(round.Ventilate)action+="   /   Курок у лица";
        string info=pointerPause?"Курок • меню":aim>=0?
            (aim>=3&&aim<=5?"Grip":"Курок")+"   /   "+round.Label((T)aim):
            "A / X   Меню     •     B / Y   Обучение";
        if(clock<noticeEnd)info=notice;
        if(round.LastError && Time.time<errorUntil)info="Ошибка: "+round.Errors[round.Errors.Count-1];
        string feedback=round.NeedsPrep?"Голову назад • подбородок вверх • зажми нос":round.Ventilate?"Пауза  "+PauseTime.ToString("0.0")+" из 10 с":round.Message;
        panel.text=(series==null?"":(series.Count+1)+"/3  ")+round.Title+"  "+round.Score+"/40  Ошибки "+round.Errors.Count+"  Осталось "+(4-round.Step)+"\n"+action+"\n"+feedback+"\n"+info;
        tickLight.sharedMaterial=Glow(FeedbackActive(flashTarget) && !round.Cpr?flashColor:flash?"FFE066":blue);
        if(pad.Click && pointerPause){PauseVR();return;}
        if(HandleGrip(aim))return;
        if(carrier && carrying<0) Tool.transform.position=carrier.position+Vector3.up*.053f;
        bool key=prefs.Press(Keyboard.current,3);
        if(pad.Click||key)
        {
            if(aim<0){Notice("Наведи луч на метку");return;}
            if(!key && aim>=3 && aim<=5){Notice("Возьми инструмент боковой кнопкой Grip");return;}
            if(carrying>=0 && activeHand!=carrying){Notice("Применяй предмет той же рукой");return;}
            Choose(aim,pad.Hand);
            latched=true;readyForTouch=false;
            return;
        }
        if(inspect||Inflating||carrying>=0)return;
        int i=(int)round.Expected;
        if(i>=3 && i<=5)return;
        int target=-1;
        Transform hand=null;
        float best=i==8?.11f:.135f;
        if(i==2 && round.Ventilate)return;
        if(i==2 && !round.Ventilate)
        {
            if(Vector3.Distance(eye.transform.position,points[2])<.395f)target=i;
        }
        else foreach(var h in hands)
        {
            if(!h || (carrier && carrier!=h))continue;
            float d=Vector3.Distance(h.position,points[i]);
            if(d<best){target=i;hand=h;best=d;}
        }
        if(target<0){readyForTouch=true;latched=false;contact=-1;dwell=0;return;}
        if(!readyForTouch)return;
        if(contact!=target){contact=target;dwell=0;latched=false;}
        if(latched)return;
        dwell+=Time.deltaTime;
        if(dwell>(target==8?.05f:.36f))
        {
            Choose(target,hand);
            latched=true;readyForTouch=false;
        }
    }
    Transform[] hands;
    void Awake() { hands=new[]{left,right}; }

    static Color Ink(string hex)
    {
        ColorUtility.TryParseHtmlString("#"+hex,out Color c);
        return c;
    }
    void Tile(float x,float y,float w,float h,string hex)
    {
        if(xr){world.Block(x,y,w,h,hex);return;}
        GUI.color=Ink(hex);
        GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
        GUI.color=Color.white;
    }
    GUIStyle style;
    void Label(float x,float y,float w,float h,string text,int size,string color=white, bool center=false)
    {
        if(xr){world.Text(x,y,w,h,text,size,color,center);return;}
        style.fontSize=size;
        style.normal.textColor=Ink(color);
        style.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
        GUI.Label(new Rect(x,y,w,h),text,style);
    }
    void OnGUI()
    {
        if(xr || round==null || Event.current.type!=EventType.Repaint) return;
        if(style==null) style=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold};
        float u=Scale;
        Matrix4x4 old=GUI.matrix;
        float ox=(Screen.width-1280*u)/2, oy=Screen.height-720*u;
        GUI.matrix=Matrix4x4.TRS(new Vector3(ox,oy,0),Quaternion.identity,Vector3.one*u);
        if(menu || guide || settings)
        {
            GUI.matrix=Matrix4x4.TRS(new Vector3(ox,oy*.5f,0),Quaternion.identity,Vector3.one*u);
            DrawMenu();
            GUI.matrix=old;
            return;
        }
        float top=-oy/u;
        if(round.Cpr && !round.Done)
        {
            float y=top+(xr?60:135);
            Tile(280,y,720,62,navy);
            bool blink=!round.Ventilate && !Inflating && Mathf.Repeat((clock-cycleStart)*110f/60f,1)<.27f;
            Tile(290,y+9,13,44,blink?mint:blue);
            Label(316,y+3,695,29,round.Progress+"    /    "+(round.Ventilate?prefs.KeyName(2)+(round.NeedsPrep?"   Подготовка":"   Вдох"):prefs.KeyName(1)+"   Нажатие"),18,white,true);
            string rate=round.Rate==0?"Цель 100–120/мин":round.Rate+" / мин   •   "+(round.Rate<100?"Быстрее":round.Rate>120?"Медленнее":"В темпе");
            string beat=round.Ventilate?"Пауза  "+PauseTime.ToString("0.0")+" / 10 с":"Пульсация 110/мин    •    "+rate;
            Label(316,y+31,695,27,Inflating?"Вдох…":beat,17,round.Ventilate && PauseTime>10?"FFAC94":mint,true);
        }
        Tile(40,top+22,1200,95,navy);
        Tile(40,top+22,6,95,FeedbackActive(flashTarget)?flashColor:mint);
        Label(66,top+31,430,28,"M Меню   F4 Гайд   F6 Помощь   F7 Настройки",16,mint);
        Label(66,top+55,430,48,round.Title,30);
        Label(530,top+34,385,29,(series==null?"ЭТАПЫ    "+round.Step+" / 4":"СЕРИЯ   "+Mathf.Min(3,series.Count+1)+" / 3")+"      "+AidSeries.Duration(round.Done?elapsed:clock),17,grey);
        Label(530,top+60,385,42,Status,24);
        Label(953,top+34,265,30,"БАЛЛЫ     "+round.Score+" / 40",19,mint);
        Label(953,top+65,265,30,"ОШИБКИ    "+round.Errors.Count,18);
        for(int i=0;i<4;i++) Tile(40+i*301,top+117,297,5,i<round.Step?mint:blue);
        if(!round.Done)
        {
            for(int i=0;i<points.Length;i++)
            {
                var p=(ScreenPoint(i)-new Vector2(ox,oy))/u;
                bool active=Guided && (int)round.Expected==i;
                float width=i==2 || i==6 || i==7?111:80;
                Tile(p.x-width/2,p.y-17,width,34,FeedbackActive(i)?flashColor:i==hover?white:active?mint:navy);
                Label(p.x-width/2,p.y-17,width,34,round.Label((T)i),16,active||hover==i?navy:white,true);
            }
            Tile(220,574,840,49,navy);
            Label(220,574,840,49,round.Message,20,round.LastError?"FFAC94":mint,true);
        }
        else
        {
            Tile(320,148,640,456,navy);
            Tile(320,148,640,6,FeedbackActive(flashTarget)?flashColor:mint);
            Label(320,161,640,48,"Сценарий пройден",31,mint,true);
            Label(320,211,640,40,"Результат   "+round.Score+" / 40"+(series==null?"     •     Рекорд   "+PlayerPrefs.GetInt(Key):"     •     Самопроверка"),22,white,true);
            Label(320,260,640,34,round.Scenario==2?round.Rhythm:round.Errors.Count==0?"Без ошибок":"Твой выбор   →   нужное действие",18,grey,true);
            for(int i=0;i<Mathf.Min(5,round.Errors.Count);i++)
                Label(320,300+i*31,640,30,round.Errors[i],18,white,true);
            Label(320,481,640,25,Summary,17,mint,true);
            if(round.Severe)Label(320,506,640,25,"Жгут • время "+round.AppliedAt+" записано. Кровотечение остановлено",16,mint,true);
            if(DemoResult)Label(320,506,640,25,DemoLabel,16,mint,true);
            Tile(410,532,460,58,mint);
            Label(410,532,460,58,AdvanceTitle,21,navy,true);
        }
        for(int i=0;i<3;i++)
        {
            int x=40+i*400;
            Tile(x,642,394,56,i==round.Scenario?blue:navy);
            Label(x,642,394,56,"0"+(i+1)+"    "+TrainingRound.Names[i]+(i>unlocked?"   / закрыто":""),18,i>unlocked?grey:white,true);
        }
        GUI.matrix=old;
    }
    void OnDestroy() { ClearGloves(); if(pads!=null)foreach(var p in pads)p?.Dispose(); sounds?.Dispose(); if(prefs!=null && Application.isEditor && QualitySettings.GetQualityLevel()!=previousQuality) QualitySettings.SetQualityLevel(previousQuality,true); foreach(var mesh in shaped) if(mesh) Destroy(mesh); foreach(var m in palette.Values) if(m) Destroy(m); }
}
