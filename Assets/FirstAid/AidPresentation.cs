using UnityEngine;
using System.Collections.Generic;

public partial class FirstAidLab
{
    Transform headPivot,nose,mouth;
    GameObject tourniquet,fitted,legCut;
    GameObject Tool=>round.Severe?tourniquet:round.Scenario==0?band:splint;
    int flashTarget=-1;
    float flashEnd,tilt,pinch;
    string flashColor=mint;
    bool FeedbackActive(int i)=>i>=0 && i==flashTarget && Time.unscaledTime<flashEnd;
    void Feedback(int id,int accepted,int errors)
    {
        if(accepted==round.Accepted && errors==round.Errors.Count)return;
        flashTarget=id;
        flashColor=errors<round.Errors.Count?"E74B43":"26CB80";
        flashEnd=Time.unscaledTime+(id==8?.14f:.55f);
        if(round.Severe && round.Holding)points[7]=new Vector3(.72f,1.02f,-.11f);
    }
    void ResetPractice()
    {
        flashTarget=-1;
        points[7]=round.Severe?new Vector3(.78f,1.02f,-.11f):new Vector3(.68f,1.025f,-.12f);
        tourniquet.SetActive(true);
        fitted.SetActive(false);
        legCut.SetActive(round.Severe);
        tilt=pinch=0;
        AnimateAirway();
    }
    void AddPracticeModels()
    {
        headPivot=new GameObject("Airway").transform;
        headPivot.SetParent(transform,false);
        headPivot.position=new Vector3(-.793f,1.016f,0);
        for(int i=transform.childCount-1;i>=0;i--)
        {
            var t=transform.GetChild(i);
            switch(t.name)
            {
                case "Nose":nose=t;break;
                case "Mouth":mouth=t;break;
                case "Face":case "Ear":case "Eye":case "Brow":case "Hair":break;
                default:continue;
            }
            t.SetParent(headPivot,true);
        }
        legCut=Oval("Leg wound",.78f,1.001f,-.11f,.039f,.013f,.04f,red);
        fitted=Form("Tourniquet",.72f,.943f,-.11f,.039f,.155f,.148f,red,1,1,1,1);
        Attach(fitted,Box("Clip",.72f,1.021f,-.11f,.04f,.016f,.06f,navy));
        Attach(fitted,Box("Handle",.72f,1.034f,-.11f,.012f,.012f,.096f,grey));
    }
    void AnimateAirway()
    {
        bool end=round.Done && resultTime<1f;
        bool ventilating=round.Prepared || (round.Done?end:Inflating);
        bool open=round.Scenario==2 && (ventilating || round.Step==2);
        tilt=Mathf.MoveTowards(tilt,open?1:0,Time.deltaTime*4);
        pinch=Mathf.MoveTowards(pinch,ventilating?1:0,Time.deltaTime*6);
        headPivot.localRotation=Quaternion.Euler(0,0,tilt*13);
        nose.localScale=new Vector3(.049f,.044f,.03f-.014f*pinch);
        mouth.localScale=new Vector3(.009f+.012f*tilt,.009f,.052f);
        points[2]=mouth.position+Vector3.up*.034f;
    }
    GameObject pillow,injuryMark;
    Transform applied;
    Vector3 resting;
    float placementTime;
    void BeginPlacement(GameObject item)
    {
        FinishPlacement();
        applied=item.transform;
        resting=applied.position;
        placementTime=Time.unscaledTime;
    }
    void FinishPlacement()
    {
        if(applied)applied.position=resting;
        applied=null;
    }
    void LateUpdate()
    {
        if(round!=null && headPivot && !settings && !guide && !menu)AnimateAirway();
        if(!applied)return;
        float t=Mathf.Clamp01((Time.unscaledTime-placementTime)/.46f);
        applied.position=resting+Vector3.up*(.15f*(1-t)*(1-t));
        if(t>=1)FinishPlacement();
    }

    bool useGloves;
    readonly Transform[] gloves=new Transform[2];
    readonly Transform[,,] joints=new Transform[2,4,3];
    readonly List<Renderer> models=new List<Renderer>();
    const string gloveColor="41B3CA";
    Transform Piece(Transform parent,Vector3 position,Vector3 size,string tint)
    {
        var g=Shape("Glove",Vector3.zero,size,tint,PrimitiveType.Sphere);
        var t=g.transform;
        t.SetParent(parent,false);
        t.localPosition=position;
        t.localRotation=Quaternion.identity;
        return t;
    }
    void CreateGloves()
    {
        useGloves=PlayerPrefs.GetInt("FirstAid.Gloves",1)!=0;
        for(int i=0;i<2;i++)
        {
            var h=hands[i];
            if(!h)continue;
            foreach(var t in h.GetComponentsInChildren<Transform>(true))
                if(t.name==(i==0?"Left Controller Visual":"Right Controller Visual"))
                    foreach(var r in t.GetComponentsInChildren<Renderer>(true))
                        if(r.enabled && (r is MeshRenderer || r is SkinnedMeshRenderer))models.Add(r);
            float side=i==0?1:-1;
            var palm=gloves[i]=new GameObject("Exam glove").transform;
            palm.SetParent(h,false);
            palm.localPosition=new Vector3(0,-.026f,-.022f);
            palm.localRotation=Quaternion.Euler(9,0,side*12);
            Piece(palm,Vector3.zero,new Vector3(.093f,.046f,.112f),gloveColor);
            Piece(palm,new Vector3(0,0,-.055f),new Vector3(.074f,.052f,.06f),"22869E");
            Piece(palm,new Vector3(0,0,-.074f),new Vector3(.08f,.055f,.022f),mint);
            Piece(palm,new Vector3(side*.044f,-.012f,.018f),new Vector3(.03f,.031f,.076f),gloveColor).localRotation=Quaternion.Euler(20,side*27,0);
            for(int j=0;j<4;j++)
            {
                Transform parent=palm;
                float length=j==3?.068f:j==1?.091f:.082f;
                for(int k=0;k<3;k++)
                {
                    var joint=joints[i,j,k]=new GameObject("Joint").transform;
                    joint.SetParent(parent,false);
                    joint.localPosition=k==0?new Vector3(side*(1.5f-j)*.020f,0,.033f):new Vector3(0,0,length*(k==1?.44f:.30f));
                    float d=length*(k==0?.44f:k==1?.30f:.26f);
                    Piece(joint,new Vector3(0,0,d*.5f),new Vector3(.021f,.021f,d+.013f),gloveColor);
                    parent=joint;
                }
            }
        }
        ApplyGloves();
    }
    void ApplyGloves()
    {
        foreach(var g in gloves)if(g)g.gameObject.SetActive(useGloves);
        foreach(var r in models)if(r)r.enabled=!useGloves;
    }
    void ToggleGloves()
    {
        useGloves=!useGloves;
        ApplyGloves();
        PlayerPrefs.SetInt("FirstAid.Gloves",useGloves?1:0);
        PlayerPrefs.Save();
    }
    void UpdateGloves()
    {
        if(!useGloves)return;
        for(int i=0;i<2;i++)if(gloves[i])
        for(int j=0;j<4;j++)
        for(int k=0;k<3;k++)
        {
            float angle=(j==0?pads[i].TriggerHeld:pads[i].Held)?(k==1?78:54):j==0?3:12+j*4;
            var joint=joints[i,j,k];
            joint.localRotation=Quaternion.RotateTowards(joint.localRotation,Quaternion.Euler(angle,0,0),Time.unscaledDeltaTime*620);
        }
    }
    void ClearGloves()
    {
        foreach(var r in models)if(r)r.enabled=true;
        foreach(var g in gloves)if(g)Destroy(g.gameObject);
    }
}
