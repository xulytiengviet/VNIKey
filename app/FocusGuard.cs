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
        internal bool Allowed, ValueOnly, AddressBar, BrowserOrUnknown, Blocked;
        internal int[] Id;
        internal string Reason;
    }
    sealed class Probe {
        internal IntPtr Focus, Window;
        internal int Epoch;
        internal string Word;
        internal readonly TaskCompletionSource<int> Result=new TaskCompletionSource<int>();
    }
    internal const int Unverified=-1, NoTextPattern=-2, TimedOut=-3;
    Probe pending;
    readonly AutoResetEvent wake=new AutoResetEvent(false);
    Snapshot current;
    // Only the current typed word is compared, never the whole URL or document.
    // No writes, selection changes, storage or logging on the UIA worker.
    internal int VerifySuffix(IntPtr focus,IntPtr window,string word){
        if(stop||string.IsNullOrEmpty(word)||word.Length>32||!Allows(focus,window))return -1;
        var snap=Volatile.Read(ref current);
        if(snap!=null&&snap.ValueOnly&&!snap.AddressBar)return NoTextPattern;
        var p=new Probe{Focus=focus,Window=window,Epoch=Epoch,Word=word};
        if(Interlocked.CompareExchange(ref pending,p,null)!=null)return -1;
        wake.Set();
        if(!p.Result.Task.Wait(70)){
            Interlocked.CompareExchange(ref pending,null,p);
            return TimedOut;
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
    internal bool CanFallback(IntPtr focus,IntPtr window){
        var s=Volatile.Read(ref current);
        return s!=null&&s.ValueOnly&&!s.AddressBar&&!s.BrowserOrUnknown&&Allows(focus,window);
    }
    int CheckSuffix(Probe p){
        if(stop||p.Epoch!=Epoch||!Allows(p.Focus,p.Window)||GetForegroundWindow()!=p.Window)return -1;
        var a=AutomationElement.FocusedElement;var snap=Volatile.Read(ref current);
        if(a==null||snap==null||!snap.Id.SequenceEqual(a.GetRuntimeId()))return -1;
        object password=a.GetCurrentPropertyValue(AutomationElement.IsPasswordProperty,true);
        object focus=a.GetCurrentPropertyValue(AutomationElement.HasKeyboardFocusProperty,true);
        if(!(password is bool pw)||pw||!(focus is bool has)||!has||!Editable(a))return -1;
        if(!a.TryGetCurrentPattern(TextPattern.Pattern,out object raw))return NoTextPattern;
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
    internal void Invalidate(){Interlocked.Increment(ref epoch);Volatile.Write(ref current,null);wake.Set();}
    internal bool Allows(IntPtr focus,IntPtr window){
        var s=Volatile.Read(ref current);
        return s!=null&&s.Allowed&&s.Focus==focus&&s.Window==window&&s.Epoch==Epoch&&unchecked(Environment.TickCount-s.Tick)<500;
    }
    // Positive sensitive/readonly evidence always overrides the explicitly armed draft route.
    internal bool KnownBlocked(IntPtr focus,IntPtr window){
        var s=Volatile.Read(ref current);
        return s!=null&&s.Focus==focus&&s.Window==window&&s.Epoch==Epoch&&s.Blocked;
    }
    internal string Describe(IntPtr focus,IntPtr window){
        var s=Volatile.Read(ref current);
        if(s==null||s.Focus!=focus||s.Window!=window||s.Epoch!=Epoch||unchecked(Environment.TickCount-s.Tick)>=500)return "UIA chưa sẵn sàng hoặc focus thay đổi";
        return s.Reason??"UIA không xác định";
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
                wake.WaitOne(50);
            }
        }catch{Invalidate();}
        finally{if(subscribed)try{Automation.RemoveAutomationFocusChangedEventHandler(callback);}catch{}}
    }
    static bool BrowserOrUnknown(AutomationElement a){
        try{
            using(var p=System.Diagnostics.Process.GetProcessById(a.Current.ProcessId)){
                string n=p.ProcessName.ToLowerInvariant();
                return n=="chrome"||n=="msedge"||n=="firefox"||n=="brave"||n=="opera"||n=="vivaldi"||n=="iexplore"||n=="msedgewebview2"||n=="chromium"||n=="waterfox"||n=="arc"||n=="coccoc"||n.Length==0;
            }
        }catch{return true;}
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
        bool allowed=false,valueOnly=false,addressBar=false,browserOrUnknown=true;
        bool blocked=(password is bool pp&&pp)||(enabled is bool ee&&!ee);
        if(!blocked){try{if(a.TryGetCurrentPattern(ValuePattern.Pattern,out object v)&&((ValuePattern)v).Current.IsReadOnly)blocked=true; if(TextReadOnly(a)==true)blocked=true;}catch{}}
        string reason="UIA: mật khẩu hoặc trạng thái focus/enable không xác minh";
        if(password is bool p&&!p&&enabled is bool en&&en&&hasFocus is bool f&&f){
            allowed=Editable(a);
            reason=allowed?"UIA: vùng nhập cho phép":"UIA: thiếu metadata vùng nhập có thể sửa";
            if(allowed){
                addressBar=IsAddressBar(a);
                browserOrUnknown=BrowserOrUnknown(a);
                if(Equals(a.Current.ControlType,ControlType.Edit)&&a.TryGetCurrentPattern(ValuePattern.Pattern,out object value)&&!((ValuePattern)value).Current.IsReadOnly)
                    valueOnly=!a.TryGetCurrentPattern(TextPattern.Pattern,out _);
                reason=valueOnly?(addressBar||browserOrUnknown?"UIA: ValuePattern, fallback bị hạn chế":"UIA: ValuePattern không có TextPattern"):"UIA: vùng nhập cần xác minh TextPattern";
            }
        }
        if(!stop&&Epoch==e&&GetForegroundWindow()==win)
            Volatile.Write(ref current,new Snapshot{Focus=g.focus,Window=win,Epoch=e,Tick=Environment.TickCount,Allowed=allowed,ValueOnly=valueOnly,AddressBar=addressBar,BrowserOrUnknown=browserOrUnknown,Id=id,Reason=reason,Blocked=blocked});
    }
    [StructLayout(LayoutKind.Sequential)] struct Rect{public int l,t,r,b;}
    [StructLayout(LayoutKind.Sequential)] struct GuiInfo{public int size;public uint flags;public IntPtr active,focus,capture,menu,move,caret;public Rect rect;}
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,IntPtr pid);
    [DllImport("user32.dll")]static extern bool GetGUIThreadInfo(uint id,ref GuiInfo info);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,StringBuilder name,int max);
}
}
