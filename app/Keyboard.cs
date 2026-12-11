using System;
using System.Runtime.InteropServices;
using System.Text;
namespace VNIKey {
internal sealed class Keyboard : IDisposable {
    // Native Edit/RichEdit or positively identified editable UI Automation focus.
    // No telemetry, disk storage, clipboard or network. Current word only.
    const uint Marker=0x564E4931;
    readonly HookProc keyboardProc,mouseProc;
    IntPtr keyboard,mouse,focus;
    string word="", previous="";
    char previousDigit; int focusEpoch;
    FocusGuard guard;
    bool overflow, needsProbe;
    readonly bool[] eatenDigits=new bool[256];
    IntPtr layout, draftWindow, draftFocus, draftLayout;
    uint draftThread;
    int draftTick;
    bool draftRoute;
    internal bool DraftActive=>draftWindow!=IntPtr.Zero;
    internal void EndDraft(){draftWindow=draftFocus=draftLayout=IntPtr.Zero;draftThread=0;draftRoute=false;Reset();}
    internal bool ArmZaloDraft(){
        EndDraft();if(!Enabled)return false;
        IntPtr win=GetForegroundWindow();uint tid=GetWindowThreadProcessId(win,out uint pid);
        if(tid==0||pid==0)return false;
        try{using(var p=System.Diagnostics.Process.GetProcessById((int)pid)){if(!p.ProcessName.Equals("Zalo",StringComparison.OrdinalIgnoreCase))return false;}}catch{return false;}
        var g=new GuiInfo{size=Marshal.SizeOf(typeof(GuiInfo))};
        if(!GetGUIThreadInfo(tid,ref g)||g.focus==IntPtr.Zero||guard==null||guard.KnownBlocked(g.focus,win))return false;
        var name=new StringBuilder(64);GetClassName(g.focus,name,name.Capacity);
        if(name.ToString().Equals("Edit",StringComparison.OrdinalIgnoreCase)||name.ToString().StartsWith("RichEdit",StringComparison.OrdinalIgnoreCase)){
            if((GetWindowLong(g.focus,-16)&0x820)!=0)return false;
            if(SendMessageTimeout(g.focus,0x00D2,IntPtr.Zero,IntPtr.Zero,2,20,out IntPtr password)==IntPtr.Zero||password!=IntPtr.Zero)return false;
        }
        draftWindow=win;draftFocus=g.focus;draftThread=tid;draftLayout=GetKeyboardLayout(tid);draftTick=Environment.TickCount;
        if(draftLayout==IntPtr.Zero||IsJapaneseLayout(draftLayout)){EndDraft();return false;}layout=draftLayout;focus=g.focus;
        LastStatus="Zalo PC - phiên gõ thử nghiệm đã bật";return true;
    }
    bool DraftMatches(IntPtr win,IntPtr hwnd,uint tid,IntPtr hkl){
        if(!DraftActive)return false;
        if(win!=draftWindow||hwnd!=draftFocus||tid!=draftThread||hkl!=draftLayout||unchecked(Environment.TickCount-draftTick)>60000||guard==null||guard.KnownBlocked(hwnd,win)){EndDraft();return false;}
        return true;
    }
    internal bool Compatibility {get;private set;}
    internal string LastStatus {get;private set;}="Chưa có lần xử lý phím số";
    string focusReason="Chưa xác định vùng nhập";
    bool diagnosticDigit;
    internal void SetCompatibility(bool enabled){Compatibility=enabled;Reset();}
    void Status(string value){if(diagnosticDigit)LastStatus=value;}
    internal Keyboard(){keyboardProc=OnKey;mouseProc=OnMouse;}
    internal bool Enabled=>keyboard!=IntPtr.Zero;
    internal bool Start(){
        if(Enabled)return true;Reset();
        IntPtr mod=GetModuleHandle(null);
        keyboard=SetWindowsHookEx(13,keyboardProc,mod,0);
        if(keyboard==IntPtr.Zero)return false;
        mouse=SetWindowsHookEx(14,mouseProc,mod,0);
        if(mouse==IntPtr.Zero){Stop();return false;}guard=new FocusGuard();guard.Start();return true;
    }
    internal void Stop(){
        EndDraft();
        if(keyboard!=IntPtr.Zero)UnhookWindowsHookEx(keyboard);
        if(mouse!=IntPtr.Zero)UnhookWindowsHookEx(mouse);
        keyboard=mouse=focus=layout=IntPtr.Zero;Array.Clear(eatenDigits,0,eatenDigits.Length);guard?.Dispose();guard=null;Reset();
    }
    void Reset(){word="";overflow=false;ClearUndo();}
    void ClearUndo(){previous="";previousDigit='\0';}
    public void Dispose()=>Stop();
    static bool Down(int vk)=>(GetAsyncKeyState(vk)&0x8000)!=0;
    IntPtr CurrentEdit(){
        needsProbe=false;draftRoute=false;focusReason="Không có cửa sổ nhập liệu";
        IntPtr window=GetForegroundWindow();uint thread=GetWindowThreadProcessId(window,IntPtr.Zero);
        if(thread==0){if(DraftActive)EndDraft();return IntPtr.Zero;}
        IntPtr activeLayout=GetKeyboardLayout(thread);
        if(activeLayout!=layout){Reset();layout=activeLayout;}
        if(activeLayout==IntPtr.Zero){focusReason="Không lấy được layout bàn phím";return IntPtr.Zero;}
        // Conservatively bypass the entire Japanese keyboard layout, even in Latin mode.
        if(IsJapaneseLayout(activeLayout)){if(DraftActive)EndDraft();Reset();focusReason="Layout Nhật - nhường IME";return IntPtr.Zero;}
        var g=new GuiInfo{size=Marshal.SizeOf(typeof(GuiInfo))};
        if(!GetGUIThreadInfo(thread,ref g)||g.focus==IntPtr.Zero){if(DraftActive)EndDraft();focusReason="Windows không cung cấp HWND focus";return IntPtr.Zero;}
        var cls=new StringBuilder(64);GetClassName(g.focus,cls,cls.Capacity);
        string s=cls.ToString();
        bool armed=DraftMatches(window,g.focus,thread,activeLayout);
        if(!s.Equals("Edit",StringComparison.OrdinalIgnoreCase)&&!s.StartsWith("RichEdit",StringComparison.OrdinalIgnoreCase)) {
            if(armed){draftRoute=true;focusReason="Zalo PC - phiên nháp chủ động";return g.focus;}
            needsProbe=true;
            focusReason=guard?.Describe(g.focus,GetForegroundWindow())??"UIA chưa khởi động";
            return guard!=null&&guard.Allows(g.focus,GetForegroundWindow())?g.focus:IntPtr.Zero;
        }
        int style=GetWindowLong(g.focus,-16);if((style&0x20)!=0||(style&0x800)!=0){focusReason="Win32: mật khẩu hoặc chỉ đọc";return IntPtr.Zero;}
        // A password character may be set dynamically even when the style is absent.
        if(SendMessageTimeout(g.focus,0x00D2,IntPtr.Zero,IntPtr.Zero,2,20,out IntPtr password)==IntPtr.Zero||password!=IntPtr.Zero){focusReason="Win32: không xác minh được trường không mật khẩu";return IntPtr.Zero;}
        focusReason="Win32: vùng Edit/RichEdit";return g.focus;
    }
    // Only layouts whose actual VK mapping matches ASCII are supported by this hook.
    internal static bool IsJapaneseLayout(IntPtr hkl)=> (hkl.ToInt64()&0x3ff)==0x11;
    static bool MatchesAscii(int vk,IntPtr hkl){
        uint mapped=MapVirtualKeyEx((uint)vk,2,hkl);
        return mapped==(uint)vk;
    }
    internal static bool PermitFallback(bool enabled,int probe,bool safeField,bool browser){
        return enabled&&probe==FocusGuard.NoTextPattern&&safeField&&!browser;
    }
    // A selected autocomplete tail must be deleted before deleting typed characters.
    internal static int DeleteCount(string before,string after,bool selected){
        int common=0;while(common<before.Length&&common<after.Length&&before[common]==after[common])common++;
        return before.Length-common+(selected?1:0);
    }
    internal static int SelfTest(){
        if(DeleteCount("chu","chư",false)!=1||DeleteCount("chu","chư",true)!=2||DeleteCount("chư","chữ",true)!=2||DeleteCount("co","cơ",false)!=1||DeleteCount("cơ","cỡ",true)!=2)return 101;
        if(!PermitFallback(true,FocusGuard.NoTextPattern,true,false)||PermitFallback(false,FocusGuard.NoTextPattern,true,false)||PermitFallback(true,FocusGuard.Unverified,true,false)||PermitFallback(true,FocusGuard.TimedOut,true,false)||PermitFallback(true,FocusGuard.NoTextPattern,false,false)||PermitFallback(true,FocusGuard.NoTextPattern,true,true))return 103;
        if(!IsJapaneseLayout(new IntPtr(0x0411))||IsJapaneseLayout(new IntPtr(0x0409))||IsJapaneseLayout(new IntPtr(0x042a)))return 104;
        return 0;
    }
    // Returns true if the physical key must be consumed (including partial delivery).
    bool ReplaceWord(IntPtr now,int epoch,int vk,string next,bool undo,char digit,bool space=false){
        int common=0;while(common<word.Length&&common<next.Length&&word[common]==next[common])common++;
        bool selected=false;
        if(needsProbe){
            int verified=guard?.VerifySuffix(now,GetForegroundWindow(),word)??-1;
            bool fallback=PermitFallback(Compatibility,verified,guard?.CanFallback(now,GetForegroundWindow())??false,false);
            if((verified<0&&!fallback)||CurrentEdit()!=now||(guard?.Epoch??0)!=epoch){
                Status(verified==FocusGuard.NoTextPattern?"Thiếu TextPattern - dùng TSF hoặc tiện ích Google":verified==FocusGuard.TimedOut?"UIA phản hồi chậm":"Không xác minh được âm tiết");Reset();return false;
            }
            selected=verified==1;
        }
        if(draftRoute&&(CurrentEdit()!=now||!draftRoute)){Reset();return false;}
        if(CurrentEdit()!=now||(!draftRoute&&(guard?.Epoch??0)!=epoch)){Reset();return false;}
        int deletes=DeleteCount(word,next,selected);
        var events=new Input[2*(deletes+next.Length-common+(space?1:0))];int i=0;
        for(int j=0;j<deletes;j++){events[i++]=Key(0,0x0e,8);events[i++]=Key(0,0x0e,10);}
        for(int j=common;j<next.Length;j++){events[i++]=Key(0,next[j],4);events[i++]=Key(0,next[j],6);}
        if(space){events[i++]=Key(0,0x39,8);events[i++]=Key(0,0x39,10);}
        uint sent=SendInput((uint)events.Length,events,Marshal.SizeOf(typeof(Input)));
        if(sent==events.Length){Status("SendInput đã nhận sự kiện - chưa xác minh hiển thị");eatenDigits[vk]=true;
            if(undo||space)Reset();else{previous=digit=='\0'?"":word;previousDigit=digit;word=next;}return true;}
        Status("Windows từ chối một phần hoặc toàn bộ Unicode");Reset();if(sent>0){eatenDigits[vk]=true;return true;}return false;
    }
    IntPtr OnMouse(int n,IntPtr w,IntPtr l){
        long msg=w.ToInt64();if(n>=0&&(msg==0x201||msg==0x204||msg==0x207||msg==0x20B||msg==0x20A)){if(DraftActive)EndDraft();Reset();guard?.Invalidate();}
        return CallNextHookEx(mouse,n,w,l);
    }
    IntPtr OnKey(int n,IntPtr w,IntPtr l){
        if(n<0)return CallNextHookEx(keyboard,n,w,l);
        long message=w.ToInt64();
        if(message!=0x100&&message!=0x104&&message!=0x101&&message!=0x105)return CallNextHookEx(keyboard,n,w,l);
        try {
            var k=(KeyData)Marshal.PtrToStructure(l,typeof(KeyData));
            if((k.flags&0x10)!=0){if(k.extra.ToUInt64()!=Marker)Reset();return CallNextHookEx(keyboard,n,w,l);}
            int vk=(int)k.vk;
            if(vk<0||vk>=256)return CallNextHookEx(keyboard,n,w,l);
            if(message==0x101||message==0x105){if(eatenDigits[vk]){eatenDigits[vk]=false;return new IntPtr(1);}return CallNextHookEx(keyboard,n,w,l);}
            if(eatenDigits[vk])return new IntPtr(1);
            diagnosticDigit=((vk>=0x30&&vk<=0x39)||(vk>=0x60&&vk<=0x69))&&!Down(0x10);
            if(vk==0x10||vk==0xA0||vk==0xA1||vk==0x11||vk==0x12||(vk>=0xA2&&vk<=0xA5))return CallNextHookEx(keyboard,n,w,l);
            if(vk==0x5A&&Down(0x11)&&Down(0x12)&&!Down(0x10))return CallNextHookEx(keyboard,n,w,l);
            if(Down(0x11)||Down(0x12)||Down(0x5B)||Down(0x5C)){if(DraftActive)EndDraft();Reset();guard?.Invalidate();return CallNextHookEx(keyboard,n,w,l);}
            IntPtr now=CurrentEdit();int epoch=guard?.Epoch??0;if(now!=focus||(!draftRoute&&epoch!=focusEpoch)){Reset();focus=now;focusEpoch=epoch;}
            if(draftRoute)draftTick=Environment.TickCount;
            if(now==IntPtr.Zero){Status(focusReason);Reset();return CallNextHookEx(keyboard,n,w,l);}
            bool shift=Down(0x10);
            if(vk>=0x41&&vk<=0x5A){
                if(!MatchesAscii(vk,layout)){Status("Layout không tương thích ASCII");Reset();return CallNextHookEx(keyboard,n,w,l);}
                ClearUndo();
                if(word.Length>=32){Reset();overflow=true;}
                if(!overflow){bool upper=shift^((GetKeyState(0x14)&1)!=0);string raw=word+(char)(vk+(upper?0:32));string next=Engine.NormalizeWord(raw);
                    if(next!=raw&&word.Length>0){if(ReplaceWord(now,epoch,vk,next,false,'\0'))return new IntPtr(1);Reset();}
                    else word=raw;
                }
            } else if(vk==8&&!shift){
                ClearUndo();if(word.Length>0){string raw=word.Substring(0,word.Length-1);string next=Engine.NormalizeWord(raw);
                    if(next!=raw){if(ReplaceWord(now,epoch,vk,next,false,'\0'))return new IntPtr(1);Reset();}else word=raw;
                }else Reset();
            } else if(vk==32&&!shift&&!overflow){
                string next=Engine.Correct(word);
                if(next!=word&&ReplaceWord(now,epoch,vk,next,false,'\0',true))return new IntPtr(1);
                Reset();
            } else if(!shift&&!overflow&&((vk>=0x30&&vk<=0x39)||(vk>=0x60&&vk<=0x69))){
                if(vk<0x60&&!MatchesAscii(vk,layout)){Status("Layout số không tương thích");Reset();return CallNextHookEx(keyboard,n,w,l);}
                char digit=(char)('0'+(vk>=0x60?vk-0x60:vk-0x30));
                bool undo=previousDigit==digit&&previous.Length>0;
                string next=undo?previous+digit:Engine.Apply(word,digit);
                if(next!=null){
                    Status("Đã tính dấu VNI - đang kiểm tra đường nhập");
                    if(ReplaceWord(now,epoch,vk,next,undo,digit))return new IntPtr(1);
                } else {Status(word.Length==0?"Bộ đệm âm tiết rỗng - focus chưa sẵn sàng hoặc đã reset":"Không có phép biến đổi VNI hợp lệ");Reset();}
            } else {Reset();if(vk==9||vk==13||vk==27||(vk>=33&&vk<=40)||vk==46){if(DraftActive)EndDraft();guard?.Invalidate();}}
        }catch{Status("Ngoại lệ trong đường nhập - đã reset");Reset();}
        return CallNextHookEx(keyboard,n,w,l);
    }
    static Input Key(ushort vk,ushort scan,uint flags)=>new Input{type=1,data=new Union{key=new KeyInput{vk=vk,scan=scan,flags=flags,extra=new UIntPtr(Marker)}}};
    delegate IntPtr HookProc(int n,IntPtr w,IntPtr l);
    [StructLayout(LayoutKind.Sequential)] struct KeyData{public uint vk,scan,flags,time;public UIntPtr extra;}
    [StructLayout(LayoutKind.Sequential)] struct Rect{public int l,t,r,b;}
    [StructLayout(LayoutKind.Sequential)] struct GuiInfo{public int size;public uint flags;public IntPtr active,focus,capture,menu,move,caret;public Rect rect;}
    [StructLayout(LayoutKind.Sequential)] struct Input{public uint type;public Union data;}
    [StructLayout(LayoutKind.Explicit)] struct Union{[FieldOffset(0)]public KeyInput key;[FieldOffset(0)]public MouseInput mouse;}
    [StructLayout(LayoutKind.Sequential)] struct KeyInput{public ushort vk,scan;public uint flags,time;public UIntPtr extra;}
    [StructLayout(LayoutKind.Sequential)] struct MouseInput{public int dx,dy;public uint data,flags,time;public UIntPtr extra;}
    [DllImport("user32.dll",SetLastError=true)]static extern IntPtr SetWindowsHookEx(int id,HookProc proc,IntPtr mod,uint tid);
    [DllImport("user32.dll")]static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")]static extern IntPtr CallNextHookEx(IntPtr h,int n,IntPtr w,IntPtr l);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern IntPtr GetModuleHandle(string name);
    [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")]static extern short GetKeyState(int key);
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,IntPtr pid);
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    [DllImport("user32.dll")]static extern IntPtr GetKeyboardLayout(uint id);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern uint MapVirtualKeyEx(uint code,uint mode,IntPtr hkl);
    [DllImport("user32.dll")]static extern bool GetGUIThreadInfo(uint id,ref GuiInfo info);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,StringBuilder name,int max);
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int GetWindowLong(IntPtr h,int index);
    [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr SendMessageTimeout(IntPtr h,uint msg,IntPtr w,IntPtr l,uint flags,uint timeout,out IntPtr result);
    [DllImport("user32.dll",SetLastError=true)]static extern uint SendInput(uint count,Input[] input,int size);
}
}
