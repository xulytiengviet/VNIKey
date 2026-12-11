using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
namespace VNIKey {
internal static class Program {
    [STAThread] static int Main(string[] args) {
        if(args.Length==1&&args[0]=="--self-test"){int result=Engine.SelfTest();if(result!=0)return result;result=Keyboard.SelfTest();if(result!=0)return result;result=FocusGuard.SelfTest();return result!=0?result:AssistantCore.SelfTest();}
        using(var one=new Mutex(true,"Local\\VNIKey.SingleInstance",out bool first)){
            if(!first)return 0;
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            using(var form=new MainForm())Application.Run(form);
        }return 0;
    }
}
internal sealed class MainForm : Form {
    readonly Keyboard engine=new Keyboard();
    readonly NotifyIcon tray=new NotifyIcon();
    readonly Icon logo=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
    readonly Button mode=new Button();
    readonly Label state=new Label();
    readonly ToolStripMenuItem toggle=new ToolStripMenuItem();
    readonly ToolStripMenuItem compatibility=new ToolStripMenuItem("Tương thích thử nghiệm");
    bool exiting,hotkey,zaloHotkey,voiceHotkey,translateHotkey,pauseHotkey;
    AssistantPanel assistant;
    AssistantPanel Assistant=>assistant??(assistant=new AssistantPanel());
    public MainForm(){
        Text="VNIKey 4.0.0 - Voice AI Preview";Icon=logo;Font=new Font("Segoe UI",9F);
        AutoScaleMode=AutoScaleMode.Dpi;ClientSize=new Size(448,310);
        FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
        var control=new GroupBox{Text="Điều khiển",Location=new Point(10,8),Size=new Size(330,104)};
        control.Controls.Add(new Label{Text="Bảng mã",Location=new Point(10,25),AutoSize=true});
        control.Controls.Add(FixedValue("Unicode",88,21));
        control.Controls.Add(new Label{Text="Kiểu gõ",Location=new Point(10,55),AutoSize=true});
        control.Controls.Add(FixedValue("VNI - Anh/Việt",88,51));
        Controls.Add(control);
        AddButton("✓ Đóng",350,15,88,28,()=>Hide());
        AddButton("× Thoát",350,49,88,28,Exit);
        mode.SetBounds(350,83,88,28);mode.FlatStyle=FlatStyle.Flat;mode.Click+=(s,e)=>Toggle();Controls.Add(mode);
        var tabs=new TabControl{Location=new Point(10,122),Size=new Size(428,142)};
        var basic=new TabPage("Cơ bản");var shortcut=new TabPage("Phím tắt");var system=new TabPage("Hệ thống");
        state.SetBounds(12,12,390,24);basic.Controls.Add(state);
        basic.Controls.Add(new Label{Text="Anh-Việt cùng chế độ, chỉ phím số thêm dấu.\n1-5: thanh   6-8: dấu chữ   9: đ   0: bỏ thanh\nLặp phím số để hoàn tác và nhập số thật.",Location=new Point(12,40),Size=new Size(390,72)});
        shortcut.Controls.Add(new Label{Text="Ctrl + Alt + V: bật/tắt tiếng Việt.\nNhấp đúp biểu tượng V: mở bảng điều khiển.",Location=new Point(12,12),Size=new Size(390,72)});
        system.Controls.Add(new Label{Text="Hoạt động ngoại tuyến. Không lưu phím gõ.\nKhông tự dùng Clipboard; sao chép theo yêu cầu.\nMenu khay: Tương thích thử nghiệm / Chẩn đoán.\nWindows x86/x64/ARM64.",Location=new Point(12,12),Size=new Size(390,90)});
        tabs.TabPages.AddRange(new[]{basic,shortcut,system});Controls.Add(tabs);
        AddButton("Mặc định",10,274,100,28,()=>{engine.Stop();engine.SetCompatibility(false);compatibility.Checked=false;RefreshMode();});
        var about=new Label{Text="VNIKey - Long Ngo",Location=new Point(280,280),AutoSize=true,ForeColor=Color.FromArgb(30,80,100)};Controls.Add(about);
        var menu=new ContextMenuStrip();toggle.Click+=(s,e)=>Toggle();menu.Items.Add(toggle);
        compatibility.Click+=(s,e)=>{
            bool enable=!engine.Compatibility;
            if(enable&&MessageBox.Show("Chế độ thử nghiệm dùng Backspace khi ô nhập xác nhận có thể sửa nhưng không có TextPattern. Có thể sửa nhầm nếu ứng dụng đổi con trỏ. Chỉ dùng với bản nháp, không dùng khi nhập dữ liệu nhạy cảm. Bật?","VNIKey",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)return;
            engine.SetCompatibility(enable);compatibility.Checked=enable;
        };
        menu.Items.Add(compatibility);
        menu.Items.Add("Gõ riêng Zalo PC (thử nghiệm)",null,(s,e)=>MessageBox.Show("Bật chế độ V, đặt con trỏ trong ô tin nhắn nháp Zalo PC, sau đó nhấn Ctrl + Alt + Z. Chỉ dùng ở ô nháp, không dùng mật khẩu hoặc dữ liệu nhạy cảm. Phiên tự ngắt khi đổi focus, click, phím tắt, Enter hoặc 60 giây không gõ. Có thể sửa nhầm nếu Zalo tự đổi con trỏ. Nhấn Ctrl + Alt + Z lần nữa để tắt; nếu lỗi, dùng Soạn VNI rồi sao chép.","VNIKey - Zalo PC"));
        menu.Items.Add("Voice AI Studio - Việt Anh Nhật",null,(s,e)=>OpenViSub());
        menu.Items.Add("Cấu hình / trợ lý DeepSeek",null,(s,e)=>{using(var dialog=new DeepSeekDialog())dialog.ShowDialog(this);});
        menu.Items.Add("Trợ lý AI ngoại tuyến",null,(s,e)=>Assistant.ShowPanel());
        menu.Items.Add("Tạm dừng / tiếp tục AI",null,(s,e)=>Assistant.TogglePause());
        menu.Items.Add("Soạn VNI rồi sao chép",null,(s,e)=>ShowComposer());
        menu.Items.Add("Chẩn đoán nhập liệu",null,(s,e)=>MessageBox.Show("Kết quả lần gõ phím số gần nhất:\n"+engine.LastStatus+"\n\nTương thích: "+(engine.Compatibility?"Bật":"Tắt"),"VNIKey - Chẩn đoán"));
        menu.Items.Add("Bảng điều khiển",null,(s,e)=>ShowPanel());menu.Items.Add("Thoát",null,(s,e)=>Exit());
        tray.Icon=logo;tray.Text="Yêu tiếng Việt";tray.ContextMenuStrip=menu;tray.Visible=true;tray.DoubleClick+=(s,e)=>ShowPanel();
        Resize+=(s,e)=>{if(WindowState==FormWindowState.Minimized)Hide();};
        RefreshMode();
    }
    static Control FixedValue(string text,int x,int y){
        return new TextBox{Text=text,ReadOnly=true,TabStop=false,Location=new Point(x,y),Size=new Size(230,24)};
    }
    void AddButton(string text,int x,int y,int w,int h,Action act){
        var b=new Button{Text=text};b.SetBounds(x,y,w,h);b.Click+=(s,e)=>act();Controls.Add(b);
    }
    void Toggle(){
        if(engine.Enabled)engine.Stop();
        else if(!engine.Start())MessageBox.Show("Không thể bật bộ gõ.","VNIKey",MessageBoxButtons.OK,MessageBoxIcon.Warning);
        RefreshMode();
    }
    void RefreshMode(){
        bool on=engine.Enabled;mode.Text=on?"Chế độ: V":"Chế độ: E";
        mode.BackColor=on?Color.FromArgb(139,0,0):Color.DimGray;mode.ForeColor=on?Color.Yellow:Color.White;
        state.Text=on?"● Anh-Việt đang bật":"○ Nhập nguyên văn - bấm Chế độ để bật";
        toggle.Text=on?"Tắt tiếng Việt":"Bật tiếng Việt";
    }
    void ShowComposer(){
        engine.EndDraft();
        using(var dialog=new Form{Text="VNIKey - Soạn VNI",Width=480,Height=350,StartPosition=FormStartPosition.CenterScreen,MinimizeBox=false,MaximizeBox=false})
        using(var raw=new TextBox{Multiline=true,ScrollBars=ScrollBars.Vertical,Left=12,Top=30,Width=440,Height=105})
        using(var result=new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Left=12,Top=160,Width=440,Height=105})
        using(var copy=new Button{Text="Sao chép kết quả",Left=12,Top=275,Width=150,Height=28}){
            bool was=engine.Enabled;engine.Stop();RefreshMode();
            try{
                dialog.Controls.Add(new Label{Text="Nhập VNI nguyên văn",Left=12,Top=10,AutoSize=true});
                dialog.Controls.Add(new Label{Text="Kết quả Unicode",Left=12,Top=140,AutoSize=true});
                dialog.Controls.AddRange(new Control[]{raw,result,copy});
                raw.TextChanged+=(s,e)=>result.Text=Engine.ConvertDraft(raw.Text);
                copy.Click+=(s,e)=>{if(result.Text.Length>0){try{Clipboard.SetText(result.Text);copy.Text="Đã sao chép";}catch{MessageBox.Show("Clipboard đang bận. Hãy chọn và sao chép kết quả thủ công.");}}};
                dialog.ShowDialog();
            }finally{if(was)engine.Start();RefreshMode();}
        }
    }
    void OpenViSub(){
        var folder=System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"browser","visub");
        if(!System.IO.File.Exists(System.IO.Path.Combine(folder,"manifest.json"))){MessageBox.Show("Chưa tìm thấy gói ViSub. Tải từ repository VNIKey/browser/visub hoặc cài bản có ViSub.","VNIKey");return;}
        try{
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(folder){UseShellExecute=true});
            MessageBox.Show("Trong Chrome, mở chrome://extensions, bật Chế độ nhà phát triển, chọn Tải tiện ích đã giải nén và chọn thư mục vừa mở. Ghim ViSub, mở video Nhật, bấm biểu tượng ViSub rồi Bắt đầu. Không cần bật lại mỗi lần cài đặt.","VNIKey - ViSub");
        }catch(Exception ex){MessageBox.Show(ex.Message,"VNIKey - ViSub");}
    }
    void ShowPanel(){Show();WindowState=FormWindowState.Normal;Activate();}
    void Exit(){exiting=true;Close();}
    protected override void OnFormClosing(FormClosingEventArgs e){
        if(!exiting&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}
        base.OnFormClosing(e);
    }
    protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);hotkey=RegisterHotKey(Handle,1,0x4003,0x56);zaloHotkey=RegisterHotKey(Handle,2,0x4003,0x5A);voiceHotkey=RegisterHotKey(Handle,3,0x4000,0x78);translateHotkey=RegisterHotKey(Handle,4,0x4003,0x54);pauseHotkey=RegisterHotKey(Handle,5,0x4007,0x41);}
    protected override void OnHandleDestroyed(EventArgs e){if(hotkey)UnregisterHotKey(Handle,1);if(zaloHotkey)UnregisterHotKey(Handle,2);if(voiceHotkey)UnregisterHotKey(Handle,3);if(translateHotkey)UnregisterHotKey(Handle,4);if(pauseHotkey)UnregisterHotKey(Handle,5);hotkey=zaloHotkey=voiceHotkey=translateHotkey=pauseHotkey=false;base.OnHandleDestroyed(e);}
    protected override void WndProc(ref Message m){if(m.Msg==0x312){int id=m.WParam.ToInt32();if(id==3){Assistant.VoiceToggle();return;}if(id==4){Assistant.TranslateSelection();return;}if(id==5){Assistant.TogglePause();tray.ShowBalloonTip(1000,"VNIKey",Assistant.Paused?"AI đã nghỉ":"AI sẵn sàng",ToolTipIcon.Info);return;}}if(m.Msg==0x312&&m.WParam.ToInt32()==1){Toggle();return;}if(m.Msg==0x312&&m.WParam.ToInt32()==2){if(engine.DraftActive){engine.EndDraft();tray.ShowBalloonTip(1000,"VNIKey","Đã tắt phiên Zalo PC",ToolTipIcon.Info);}else if(engine.ArmZaloDraft())tray.ShowBalloonTip(1000,"VNIKey","Đã bật phiên nháp Zalo PC",ToolTipIcon.Info);else tray.ShowBalloonTip(1500,"VNIKey","Không bật được. Bật V và đặt con trỏ trong Zalo PC.",ToolTipIcon.Warning);return;}base.WndProc(ref m);}
    protected override void Dispose(bool disposing){if(disposing){assistant?.Dispose();engine.Dispose();tray.Visible=false;tray.ContextMenuStrip?.Dispose();tray.Dispose();logo?.Dispose();}base.Dispose(disposing);}
    [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint key);
    [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr h,int id);
}
}
