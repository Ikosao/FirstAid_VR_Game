using UnityEngine;
using System.Collections.Generic;

// Pixel coordinates match the 1280 x 720 desktop layout. No overlay canvas or EventSystem needed.
public sealed class AidWorldMenu
{
    readonly Transform root;
    readonly List<Transform> blocks=new List<Transform>();
    readonly List<TextMesh> texts=new List<TextMesh>();
    readonly System.Func<string,Material> material;
    readonly Transform[] pointers=new Transform[2], tips=new Transform[2];
    readonly Vector2[] hits=new Vector2[2];
    int blockCount,textCount,layer;
    public Vector2 Pointer {get; private set;}
    public bool Click {get; private set;}
    public bool Visible => root.gameObject.activeSelf;
    public AidWorldMenu(Transform parent,System.Func<string,Material> paint)
    {
        material=paint;
        root=new GameObject("First Aid • VR menu").transform;
        root.SetParent(parent,false);
        for(int i=0;i<2;i++){
            pointers[i]=Solid("Menu ray",parent);
            tips[i]=Solid("Cursor",parent);
        }
        Hide();
    }
    Transform Solid(string name,Transform parent)
    {
        var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
        o.name=name;
        o.transform.SetParent(parent,false);
        var c=o.GetComponent<Collider>();
        c.enabled=false;
        Object.Destroy(c);
        o.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return o.transform;
    }
    public void Hide()
    {
        root.gameObject.SetActive(false);
        for(int i=0;i<2;i++){pointers[i].gameObject.SetActive(false);tips[i].gameObject.SetActive(false);}
        Click=false;
    }
    public void Place(Transform eye)
    {
        var f=Vector3.ProjectOnPlane(eye.forward,Vector3.up);
        if(f.sqrMagnitude<.01f)f=Vector3.forward;
        root.rotation=Quaternion.LookRotation(f);
        root.position=eye.position+root.forward*1.04f+Vector3.up*.03f;
        root.gameObject.SetActive(true);
    }
    public void Begin(Transform eye,AidController[] pads,float scale,int preferred)
    {
        if(!Visible || Vector3.Distance(root.position,eye.position)>1.65f ||
           Vector3.Dot(root.forward,root.position-eye.position)<.44f)Place(eye);
        root.localScale=Vector3.one*(.0011f*scale);
        layer=blockCount=textCount=0;
        Click=false;
        int choice=preferred;
        for(int i=0;i<2;i++)
        {
            var pad=pads[i]; var h=pad.Hand;
            hits[i]=new Vector2(-1,-1);
            pointers[i].gameObject.SetActive(false);tips[i].gameObject.SetActive(false);
            if(!h || !h.gameObject.activeInHierarchy)continue;
            float denom=Vector3.Dot(root.forward,h.forward);
            float d=denom>.01f?Vector3.Dot(root.forward,root.position-h.position)/denom:-1;
            bool valid=d>.015f && d<3;
            Vector3 end=h.position+h.forward*(valid?d:.48f);
            var p=root.InverseTransformPoint(end);
            bool inside=valid && Mathf.Abs(p.x)<480 && Mathf.Abs(p.y)<286;
            if(inside){
                hits[i]=new Vector2(p.x+640,360-p.y);
                var tip=tips[i];
                tip.gameObject.SetActive(true);
                tip.position=end-root.forward*.018f;
                tip.rotation=root.rotation;
                tip.localScale=Vector3.one*.011f;
                tip.GetComponent<Renderer>().sharedMaterial=material("FFB545");
            }
            if(pad.Click){choice=i;Click=true;}
            var ray=pointers[i];ray.gameObject.SetActive(true);
            ray.rotation=h.rotation;ray.position=(h.position+end)*.5f;
            ray.localScale=new Vector3(.003f,.003f,Vector3.Distance(h.position,end));
            ray.GetComponent<Renderer>().sharedMaterial=material(inside?"FFC05A":"65D2D1");
        }
        if(!Click && hits[choice].x<0)choice=1-choice;
        Pointer=hits[choice];
    }
    public void Block(float x,float y,float w,float h,string color)
    {
        if(w<=0||h<=0)return;
        if(blockCount==blocks.Count)blocks.Add(Solid("Surface",root));
        var b=blocks[blockCount++]; b.gameObject.SetActive(true);
        b.localPosition=new Vector3(x+w*.5f-640,360-y-h*.5f,-.15f*layer++);
        b.localScale=new Vector3(w,h,.09f);
        b.GetComponent<Renderer>().sharedMaterial=material(color);
    }
    public void Text(float x,float y,float w,float h,string value,int size,string color,bool center)
    {
        if(textCount==texts.Count)
        {
            var label=new GameObject("Label").AddComponent<TextMesh>();
            label.transform.SetParent(root,false);
            label.fontSize=64;
            label.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            texts.Add(label);
        }
        var t=texts[textCount++];t.gameObject.SetActive(true);
        t.anchor=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
        t.alignment=center?TextAlignment.Center:TextAlignment.Left;
        t.transform.localPosition=new Vector3(x+(center?w*.5f:0)-640,360-y-h*.5f,-.15f*layer++-.12f);
        if(t.text!=value)t.text=value;
        t.characterSize=size*10f/64f;
        ColorUtility.TryParseHtmlString("#"+color,out Color c); t.color=c;
        var bounds=t.GetComponent<Renderer>().localBounds.size;
        float fit=Mathf.Min(1f,Mathf.Min((w-3)/Mathf.Max(1,bounds.x),(h-1)/Mathf.Max(1,bounds.y)));
        t.transform.localScale=Vector3.one*fit;
    }
    public void End()
    {
        for(int i=blockCount;i<blocks.Count;i++) blocks[i].gameObject.SetActive(false);
        for(int i=textCount;i<texts.Count;i++) texts[i].gameObject.SetActive(false);
    }
}
