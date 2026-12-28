using UnityEngine;
using System.Collections.Generic;

// Breathing loop and rescue breath plus locally generated cues.
public sealed class FirstAidSounds
{
    const int Hz=24000;
    readonly AudioSource[] channels=new AudioSource[6];
    readonly List<AudioClip> clips=new List<AudioClip>();
    readonly AudioClip click,fail,success,beat,air,pulse,monitor;
    readonly AudioSource rescueSource;
    readonly AudioClip rescue;
    float lastRescue=-10f;
    float breathVolume;
    bool running;
    public const float Period=4.4f;
    public void PauseBreath()
    {
        if(!running)return;
        channels[5].Pause();
        running=false;
    }
    void Respiration(TrainingRound r,float clock,float distance)
    {
        if(r.Scenario==2 || r.Done){PauseBreath();return;}
        float proximity=Mathf.InverseLerp(1.05f,.23f,distance);
        PlayBreath(clock,proximity*proximity);
    }
    public void Demo(float seconds)
    {
        if(seconds<0 || seconds>=Period*2){PauseBreath();return;}
        PlayBreath(seconds,1f);
    }
    void PlayBreath(float clock,float gain)
    {
        if(!air){PauseBreath();return;}
        var source=channels[5];
        source.volume=breathVolume*gain;
        if(!running)
        {
            source.Stop();
            source.clip=air;
            source.loop=true;
            source.time=Mathf.Repeat(clock,Period);
            source.Play();
            running=true;
        }
    }
    static float Sin(float hz,float t)=>Mathf.Sin(Mathf.PI*2*hz*t);
    AudioClip Make(string name,float length,System.Func<float,float> sample)
    {
        var data=new float[(int)(Hz*length)];
        for(int i=0;i<data.Length;i++){
            float fade=Mathf.Min(1f,Mathf.Min(i,data.Length-1-i)/120f);
            data[i]=Mathf.Clamp(fade*sample(i/(float)Hz),-.8f,.8f);
        }
        var c=AudioClip.Create(name,data.Length,1,Hz,false);
        c.SetData(data,0); clips.Add(c); return c;
    }
    public FirstAidSounds(GameObject host,FirstAidPreferences prefs)
    {
        rescueSource=host.AddComponent<AudioSource>();
        rescueSource.playOnAwake=false;
        rescueSource.spatialBlend=0;
        rescue=Resources.Load<AudioClip>("FirstAidRescue");
        for(int i=1;i<6;i++){
            var source=host.AddComponent<AudioSource>();
            source.playOnAwake=false;source.spatialBlend=0;
            channels[i]=source;
        }
        click=Make("Select",.07f,t=>.26f*Sin(720,t)*Mathf.Exp(-42*t));
        success=Make("Accepted",.23f,t=>.29f*Sin(860,t)*Mathf.Exp(-14*t));
        fail=Make("Retry",.19f,t=>.24f*(Sin(175,t)+.3f*Sin(184,t))*Mathf.Exp(-10*t));
        beat=Make("CPR tick",.05f,t=>.55f*Sin(1240,t)*Mathf.Exp(-72*t));
        monitor=Make("Monitor",.081f,t=>.135f*Sin(980,t));
        pulse=Make("Pulse",.43f,t=>.48f*Sin(85,t)*Mathf.Exp(-23*t)+(t>.19f?.32f*Sin(104,t-.19f)*Mathf.Exp(-30*(t-.19f)):0));
        air=Resources.Load<AudioClip>("FirstAidBreath");
        channels[1].clip=Make("Ventilation",3f,t=>.008f*Sin(94,t)+.003f*Sin(188,t));
        channels[1].loop=true;
        Apply(prefs); channels[1].Play();
    }
    public void Apply(FirstAidPreferences p){for(int i=1;i<5;i++)channels[i].volume=p.Volume(i);rescueSource.volume=breathVolume=p.Volume(5);}
    public void Preview(int row){
        if(row==5)
        {
            var a=channels[5];a.Stop();a.loop=false;running=false;a.volume=breathVolume;
            if(air && breathVolume>0){a.clip=air;a.time=0;a.Play();}
        }
        else if(row==2) channels[2].PlayOneShot(pulse);
        else if(row==4) channels[4].PlayOneShot(beat);
        else if(row!=1) channels[3].PlayOneShot(click);
    }
    public void Action(int id,TrainingRound r)
    {
        if(r.LastError){channels[3].PlayOneShot(fail);return;}
        if(id==1 && r.Scenario!=2)channels[2].PlayOneShot(pulse);
        if(r.Done)PauseBreath();
        // The second breath can already have advanced the cycle or ended the round.
        if(id==2 && r.LastBreath>=0 && r.LastBreath!=lastRescue && rescue)
        {
            lastRescue=r.LastBreath;
            rescueSource.PlayOneShot(rescue);
            return;
        }
        if(r.Done)channels[3].PlayOneShot(success);
        else if(id!=8 && id!=2)channels[3].PlayOneShot(click);
    }
    int lastTick=-1,lastPulse=-1;
    public void EndPreview(){if(!running)channels[5].Stop();}
    public void Reset(){rescueSource.Stop();lastRescue=-10f;running=false;lastTick=lastPulse=-1;for(int i=2;i<=5;i++)channels[i].Stop();}
    public void Update(TrainingRound r,float clock,float start,bool inflating,float distance)
    {
        Respiration(r,clock,distance);
        if(r.Done)return;
        if(r.Scenario!=2)
        {
            int p=(int)(clock*1.2f);
            if(p!=lastPulse){lastPulse=p;channels[2].PlayOneShot(monitor);}

        }
        if(!r.Cpr||r.Ventilate||inflating){lastTick=-1;return;}
        int tick=(int)((clock-start)*110/60f);
        if(tick!=lastTick){lastTick=tick;channels[4].PlayOneShot(beat);}
    }
    public void Dispose(){foreach(var c in clips)if(c)Object.Destroy(c);}
}
