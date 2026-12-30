using UnityEngine;
using UnityEngine.InputSystem;

// Input System XR layouts support both simulated and physical controllers.
public sealed class AidController : System.IDisposable
{
    readonly InputAction trigger, grip, primary, secondary, menu;
    public readonly Transform Hand;
    public bool Click { get; private set; }
    public bool Grab { get; private set; }
    public bool Held { get; private set; }
    public bool Pause { get; private set; }
    public bool Help { get; private set; }
    public bool TriggerHeld => pressed;
    bool pressed,primaryDown,secondaryDown;
    readonly string prefix;
    InputAction Control(params string[] names)
    {
        var action=new InputAction(type:InputActionType.Value);
        foreach(string name in names) action.AddBinding(prefix+name);
        action.Enable();
        return action;
    }
    public AidController(Transform hand,bool left)
    {
        Hand=hand;
        prefix=left?"<XRController>{LeftHand}/":"<XRController>{RightHand}/";
        trigger=Control("trigger","triggerPressed","{TriggerButton}");
        grip=Control("grip","gripPressed","{GripButton}");
        primary=Control("primaryButton");
        secondary=Control("secondaryButton");
        menu=Control("menuButton");
    }
    static bool Down(float value,bool was) => value>=(was?.32f:.65f);
    public void Read()
    {
        bool t=Down(trigger.ReadValue<float>(),pressed);
        bool g=Down(grip.ReadValue<float>(),Held);
        bool p=Down(Mathf.Max(primary.ReadValue<float>(),menu.ReadValue<float>()),primaryDown);
        bool s=Down(secondary.ReadValue<float>(),secondaryDown);
        Click=t&&!pressed; Grab=g&&!Held; Pause=p&&!primaryDown; Help=s&&!secondaryDown;
        pressed=t; Held=g; primaryDown=p; secondaryDown=s;
    }
    public void Dispose()
    {
        trigger.Dispose();grip.Dispose();primary.Dispose();secondary.Dispose();menu.Dispose();
    }
}
