using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation.Text;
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
    sealed class Probe {
        internal IntPtr Focus, Window;
        internal int Epoch;
        internal string Word;
        internal readonly TaskCompletionSource<int> Result=new TaskCompletionSource<int>();
    }
    Probe pending;
    readonly AutoResetEvent wake=new AutoResetEvent(false);
    Snapshot current;
    // Only the current typed word is compared, never the whole URL or document.
    // No writes, selection changes, storage or logging on the UIA worker.
    internal int VerifySuffix(IntPtr focus,IntPtr window,string word){
        if(stop||string.IsNullOrEmpty(word)||word.Length>32||!Allows(focus,window))return -1;
        var p=new Probe{Focus=focus,Window=window,Epoch=Epoch,Word=word};
        if(Interlocked.CompareExchange(ref pending,p,null)!=null)return -1;
        wake.Set();
        if(!p.Result.Task.Wait(70)){
            Interlocked.CompareExchange(ref pending,null,p);
            return -1;
        }
        return p.Result.Task.Result;
    }
    // A rich editor is accepted only when its provider explicitly reports an editable caret.
    // No application-name allowlist and no password/unknown-control bypass.
    internal static bool EditablePolicy(bool safeFocus,bool? valueReadOnly,bool? textReadOnly){
        return safeFocus && valueReadOnly!=true && textReadOnly!=true &&
            (valueReadOnly==false || textReadOnly==false);
    }
    static bool? TextReadOnly(AutomationElement a){
        if(!a.TryGetCurrentPattern(TextPattern.Pattern,out object raw))return null;
        var ranges=((TextPattern)raw).GetSelection();
        if(ranges==null||ranges.Length!=1)return null;
        object flag=ranges[0].GetAttributeValue(TextPattern.IsReadOnlyAttribute);
        return flag is bool b?(bool?)b:null;
    }
    static bool Editable(AutomationElement a){
        object type=a.GetCurrentPropertyValue(AutomationElement.ControlTypeProperty,true);
        if(!Equals(type,ControlType.Edit)&&!Equals(type,ControlType.Document)&&!Equals(type,ControlType.Custom)&&!Equals(type,ControlType.Pane))return false;
        bool? value=null;
        if(a.TryGetCurrentPattern(ValuePattern.Pattern,out object v))value=((ValuePattern)v).Current.IsReadOnly;
        return EditablePolicy(true,value,TextReadOnly(a));
    }
    internal static int SelfTest(){
        if(!EditablePolicy(true,false,null)||!EditablePolicy(true,null,false)||!EditablePolicy(true,false,false)||
            EditablePolicy(false,false,false)||EditablePolicy(true,null,null)||EditablePolicy(true,true,false)||
            EditablePolicy(true,false,true)||EditablePolicy(true,null,true))return 102;
        return 0;
    }
    int CheckSuffix(Probe p){
        if(stop||p.Epoch!=Epoch||!Allows(p.Focus,p.Window)||GetForegroundWindow()!=p.Window)return -1;
        var a=AutomationElement.FocusedElement;var snap=Volatile.Read(ref current);
        if(a==null||snap==null||!snap.Id.SequenceEqual(a.GetRuntimeId()))return -1;
        object password=a.GetCurrentPropertyValue(AutomationElement.IsPasswordProperty,true);
        object focus=a.GetCurrentPropertyValue(AutomationElement.HasKeyboardFocusProperty,true);
        if(!(password is bool pw)||pw||!(focus is bool has)||!has||!Editable(a))return -1;
        if(!a.TryGetCurrentPattern(TextPattern.Pattern,out object raw))return -1;
        var ranges=((TextPattern)raw).GetSelection();
        if(ranges==null||ranges.Length!=1)return -1;
        var r=ranges[0];bool selected=r.CompareEndpoints(TextPatternRangeEndpoint.Start,r,TextPatternRangeEndpoint.End)!=0;
        // Never delete arbitrary user-selected rich text. Only a positively identified address bar may have an autocomplete tail.
        if(selected&&!IsAddressBar(a))return -1;
        var prefix=r.Clone();
        prefix.MoveEndpointByRange(TextPatternRangeEndpoint.End,r,TextPatternRangeEndpoint.Start);
        if(prefix.MoveEndpointByUnit(TextPatternRangeEndpoint.Start,TextUnit.Character,-p.Word.Length)!=-p.Word.Length)return -1;
        if(!string.Equals(prefix.GetText(p.Word.Length),p.Word,StringComparison.Ordinal))return -1;
        return p.Epoch==Epoch&&GetForegroundWindow()==p.Window?(selected?1:0):-1;
    }
    static bool IsAddressBar(AutomationElement a){
        string id=a.Current.AutomationId??"", cls=a.Current.ClassName??"";
        return id.Equals("addressEditBox",StringComparison.OrdinalIgnoreCase)||
            id.Equals("urlbar-input",StringComparison.OrdinalIgnoreCase)||
            cls.Equals("OmniboxViewViews",StringComparison.OrdinalIgnoreCase);
    }
    int epoch;
    volatile bool stop;
    internal int Epoch=>Volatile.Read(ref epoch);
    internal void Start(){var worker=new Thread(Run){IsBackground=true,Name="VNIKey focus metadata"};worker.SetApartmentState(ApartmentState.MTA);worker.Start();}
    internal void Invalidate(){Interlocked.Increment(ref epoch);Volatile.Write(ref current,null);}
    internal bool Allows(IntPtr focus,IntPtr window){
        var s=Volatile.Read(ref current);
        return s!=null&&s.Allowed&&s.Focus==focus&&s.Window==window&&s.Epoch==Epoch&&unchecked(Environment.TickCount-s.Tick)<500;
    }
    public void Dispose(){stop=true;Invalidate();wake.Set();}
    void Run(){
        AutomationFocusChangedEventHandler callback=(sender,args)=>Invalidate();
        bool subscribed=false;
        try{
            Automation.AddAutomationFocusChangedEventHandler(callback);subscribed=true;
            while(!stop){
                var p=Interlocked.Exchange(ref pending,null);
                if(p!=null){int result=-1;try{result=CheckSuffix(p);}catch{}p.Result.TrySetResult(result);}
                try{Refresh();}catch{Invalidate();}
                wake.WaitOne(100);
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
            allowed=Editable(a);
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
