using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Automation;
using System.Text;
namespace VNIKey {
internal sealed class FocusGuard : IDisposable {
    sealed class Snapshot {
        internal IntPtr Focus, Window;
        internal int Epoch, Tick;
        internal bool Allowed;
        internal int[] Id;
    }
    Snapshot current;
    int epoch;
    volatile bool stop;
    internal int Epoch=>Volatile.Read(ref epoch);
    internal void Start(){var worker=new Thread(Run){IsBackground=true,Name="VNIKey focus metadata"};worker.SetApartmentState(ApartmentState.MTA);worker.Start();}
    internal void Invalidate(){Interlocked.Increment(ref epoch);Volatile.Write(ref current,null);}
    internal bool Allows(IntPtr focus,IntPtr window){
        var s=Volatile.Read(ref current);
        return s!=null&&s.Allowed&&s.Focus==focus&&s.Window==window&&s.Epoch==Epoch&&unchecked(Environment.TickCount-s.Tick)<500;
    }
    public void Dispose(){stop=true;Invalidate();}
    void Run(){
        AutomationFocusChangedEventHandler callback=(sender,args)=>Invalidate();
        bool subscribed=false;
        try{
            Automation.AddAutomationFocusChangedEventHandler(callback);subscribed=true;
            while(!stop){
                try{Refresh();}catch{Invalidate();}
                Thread.Sleep(100);
            }
        }catch{Invalidate();}
        finally{if(subscribed)try{Automation.RemoveAutomationFocusChangedEventHandler(callback);}catch{}}
    }
    void Refresh(){
        int e=Epoch;IntPtr win=GetForegroundWindow();
        var g=new GuiInfo{size=Marshal.SizeOf(typeof(GuiInfo))};
        uint tid=GetWindowThreadProcessId(win,IntPtr.Zero);
        if(tid==0||!GetGUIThreadInfo(tid,ref g)||g.focus==IntPtr.Zero){Volatile.Write(ref current,null);return;}
        var a=AutomationElement.FocusedElement;
        if(a==null){Volatile.Write(ref current,null);return;}
        var id=a.GetRuntimeId();if(id==null||id.Length==0){Volatile.Write(ref current,null);return;}
        var old=Volatile.Read(ref current);
        if(old!=null&&(!old.Id.SequenceEqual(id)||old.Focus!=g.focus||old.Window!=win)){Invalidate();e=Epoch;}
        object password=a.GetCurrentPropertyValue(AutomationElement.IsPasswordProperty,true);
        object enabled=a.GetCurrentPropertyValue(AutomationElement.IsEnabledProperty,true);
        object hasFocus=a.GetCurrentPropertyValue(AutomationElement.HasKeyboardFocusProperty,true);
        bool allowed=false;
        if(password is bool p&&!p&&enabled is bool en&&en&&hasFocus is bool f&&f){
            object type=a.GetCurrentPropertyValue(AutomationElement.ControlTypeProperty,true);
            if(Equals(type,ControlType.Edit)){
                if(a.TryGetCurrentPattern(ValuePattern.Pattern,out object v))allowed=!((ValuePattern)v).Current.IsReadOnly;
            }else if(Equals(type,ControlType.Document)){
                var cls=new StringBuilder(64);GetClassName(g.focus,cls,cls.Capacity);
                allowed=cls.ToString()=="_WwG"&&a.TryGetCurrentPattern(TextPattern.Pattern,out _);
            }
        }
        if(!stop&&Epoch==e&&GetForegroundWindow()==win)
            Volatile.Write(ref current,new Snapshot{Focus=g.focus,Window=win,Epoch=e,Tick=Environment.TickCount,Allowed=allowed,Id=id});
    }
    [StructLayout(LayoutKind.Sequential)] struct Rect{public int l,t,r,b;}
    [StructLayout(LayoutKind.Sequential)] struct GuiInfo{public int size;public uint flags;public IntPtr active,focus,capture,menu,move,caret;public Rect rect;}
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,IntPtr pid);
    [DllImport("user32.dll")]static extern bool GetGUIThreadInfo(uint id,ref GuiInfo info);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,StringBuilder name,int max);
}
}
