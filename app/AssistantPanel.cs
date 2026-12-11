using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows.Forms;
namespace VNIKey {
internal sealed class AssistantPanel : Form {
    readonly TextBox draft=new TextBox(), result=new TextBox(), personal=new TextBox();
    readonly Label status=new Label(), suggestion=new Label();
    readonly CheckBox formal=new CheckBox{Text="Văn phong chuyên nghiệp",AutoSize=true};
    readonly ComboBox voiceLang=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=110};
    string voiceCode="vi";
    readonly ComboBox direction=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};
    readonly Button voice=new Button{Text="F9 - Ghi âm"};
    readonly HashSet<string> keep=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    readonly string dictionary=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"VNIKey","words.txt");
    Process job; bool recording,stopping,paused,shutdown; int generation;
    string undo="";
    internal AssistantPanel(){
        Text="VNIKey - Trợ lý ngoại tuyến (Preview)";Font=new Font("Segoe UI",9);
        StartPosition=FormStartPosition.CenterScreen;MinimumSize=new Size(650,530);Size=new Size(750,620);
        var tabs=new TabControl{Dock=DockStyle.Fill};
        var edit=new TabPage("Trợ lý");var prefs=new TabPage("Từ điển & riêng tư");
        tabs.TabPages.AddRange(new[]{edit,prefs});Controls.Add(tabs);
        var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=8,Padding=new Padding(10)};
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute,30));layout.RowStyles.Add(new RowStyle(SizeType.Percent,50));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute,34));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,30));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent,50));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,38));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute,30));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,24));
        edit.Controls.Add(layout);
        layout.Controls.Add(new Label{Text="Văn bản của bạn (không đọc phím gõ ngoài cửa sổ này)",AutoSize=true},0,0);
        draft.Multiline=true;draft.ScrollBars=ScrollBars.Vertical;draft.Dock=DockStyle.Fill;draft.MaxLength=16000;layout.Controls.Add(draft,0,1);
        var toolbar=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false};
        voiceLang.Items.AddRange(new object[]{"Voice: Việt","Voice: English","Voice: Nhật"});voiceLang.SelectedIndex=0;toolbar.Controls.Add(voiceLang);toolbar.Controls.Add(formal);toolbar.Controls.Add(Button("Dọn văn bản",()=>Preview()));toolbar.Controls.Add(Button("Chọn gợi ý",()=>Accept()));
        layout.Controls.Add(toolbar,0,2);
        suggestion.AutoEllipsis=true;suggestion.Dock=DockStyle.Fill;layout.Controls.Add(suggestion,0,3);
        result.Multiline=true;result.ReadOnly=true;result.ScrollBars=ScrollBars.Vertical;result.Dock=DockStyle.Fill;layout.Controls.Add(result,0,4);
        var actions=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false};
        direction.Items.AddRange(new object[]{"Việt → Anh","Anh → Việt"});direction.SelectedIndex=0;direction.Width=110;
        actions.Controls.Add(direction);actions.Controls.Add(Button("Dịch",()=>Translate()));voice.AutoSize=true;voice.Click+=(s,e)=>VoiceToggle();actions.Controls.Add(voice);
        actions.Controls.Add(Button("Dùng kết quả",()=>Apply()));actions.Controls.Add(Button("Hoàn tác",()=>Undo()));actions.Controls.Add(Button("Sao chép",()=>Copy()));
        layout.Controls.Add(actions,0,5);
        status.Dock=DockStyle.Fill;status.AutoEllipsis=true;layout.Controls.Add(status,0,6);
        layout.Controls.Add(new Label{Text="Tab: chọn gợi ý | Ctrl+Z: hoàn tác trong bản nháp | Không tự gửi tin nhắn",AutoSize=true},0,7);
        var settings=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(12),AutoScroll=true};
        settings.Controls.Add(new Label{Text="Từ giữ nguyên (chỉ lưu khi bạn bấm Lưu, mỗi dòng một từ)",AutoSize=true});
        personal.Multiline=true;personal.Width=400;personal.Height=140;personal.ScrollBars=ScrollBars.Vertical;settings.Controls.Add(personal);
        settings.Controls.Add(Button("Lưu từ quen dùng",()=>SaveWords()));settings.Controls.Add(Button("Xóa từ điển cá nhân",()=>ClearWords()));settings.Controls.Add(Button("DeepSeek - dịch / chỉnh bản nháp",()=>{if(!paused&&job==null)using(var dialog=new DeepSeekDialog(result.TextLength>0?result.Text:draft.Text))dialog.ShowDialog(this);}));
        settings.Controls.Add(new Label{Text="Dịch / ASR: cần Python và mô hình cục bộ đã cài.\r\nKhông ghi âm nền; chế độ cục bộ không gửi văn bản lên mạng.\r\nDeepSeek chỉ gửi khi bạn chủ động yêu cầu.\r\nKhông lưu lịch sử bản nháp hoặc bản dịch.\r\nSao chép kết quả sẽ đưa văn bản vào Clipboard Windows.",AutoSize=true});
        prefs.Controls.Add(settings);
        try{if(File.Exists(dictionary)){var f=new FileInfo(dictionary);if(f.Length<=65536){personal.Text=File.ReadAllText(dictionary,Encoding.UTF8);LoadWords();}}}catch{}
        draft.TextChanged+=(s,e)=>{suggestion.Text=paused?"":AssistantCore.Suggest(draft.Text);if(job==null)Preview();};
        formal.CheckedChanged+=(s,e)=>{if(job==null)Preview();};
        draft.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Tab&&!e.Shift&&!e.Control&&!e.Alt&&suggestion.Text.Length>0&&!paused){Accept();e.SuppressKeyPress=true;}else if(e.Control&&e.KeyCode==Keys.Z&&undo.Length>0){Undo();e.SuppressKeyPress=true;}};
        FormClosing+=(s,e)=>{if(!shutdown){e.Cancel=true;Cancel();draft.Clear();result.Clear();undo="";Hide();}};
        status.Text="Sẵn sàng - sửa theo quy tắc, mô hình cục bộ là tùy chọn";
    }
    static Button Button(string label,Action action){var b=new Button{Text=label,AutoSize=true};b.Click+=(s,e)=>action();return b;}
    void LoadWords(){keep.Clear();foreach(var w in personal.Lines){string t=w.Trim();if(t.Length>0&&t.Length<=64&&keep.Count<500)keep.Add(t);}}
    void SaveWords(){try{LoadWords();Directory.CreateDirectory(Path.GetDirectoryName(dictionary));File.WriteAllLines(dictionary,keep,Encoding.UTF8);status.Text="Đã lưu từ điển cục bộ";Preview();}catch{status.Text="Không lưu được từ điển";}}
    void ClearWords(){try{if(File.Exists(dictionary))File.Delete(dictionary);keep.Clear();personal.Clear();Preview();status.Text="Đã xóa từ điển";}catch{status.Text="Không xóa được từ điển";}}
    internal void ShowPanel(){if(shutdown)return;Show();WindowState=FormWindowState.Normal;Activate();}
    internal void TogglePause(){paused=!paused;if(paused){Cancel();result.Clear();suggestion.Text="";}else {suggestion.Text=AssistantCore.Suggest(draft.Text);Preview();}status.Text=paused?"Đã tạm dừng trợ lý":"Trợ lý sẵn sàng";}
    internal bool Paused=>paused;
    void Preview(){if(paused||job!=null)return;result.Text=AssistantCore.Clean(draft.Text,formal.Checked,keep);}
    void Accept(){if(paused||job!=null)return;string next=AssistantCore.AcceptSuggestion(draft.Text);if(next!=draft.Text){undo=draft.Text;draft.Text=next;draft.SelectionStart=draft.TextLength;}}
    void Apply(){if(paused||job!=null||result.TextLength==0||result.TextLength>draft.MaxLength)return;undo=draft.Text;draft.Text=result.Text;}
    void Undo(){if(paused||job!=null||undo.Length==0)return;string old=undo;undo="";draft.Text=old;draft.SelectionStart=draft.TextLength;}
    void Copy(){if(paused||job!=null||result.TextLength==0)return;try{Clipboard.SetText(result.Text);status.Text="Đã sao chép theo yêu cầu";}catch{status.Text="Clipboard đang bận";}}
    void Cancel(){generation++;var p=job;job=null;recording=stopping=false;voice.Text="F9 - Ghi âm";if(p!=null)try{if(!p.HasExited)p.Kill();}catch{}}
    async void Translate(){if(paused||job!=null||string.IsNullOrWhiteSpace(draft.Text))return;string source=draft.Text;await Run("translate "+(direction.SelectedIndex==0?"vi en":"en vi"),source,false);}
    internal async void VoiceToggle(){
        if(paused||shutdown)return;
        if(recording){if(stopping)return;stopping=true;voice.Text="Đang nhận dạng";status.Text="Đang nhận dạng trên máy";try{job.StandardInput.WriteLine("stop");job.StandardInput.Close();}catch{Cancel();status.Text="Không dừng được ghi âm";}return;}
        if(job!=null)return;ShowPanel();voiceCode=new[]{"vi","en","ja"}[voiceLang.SelectedIndex];await Run("voice-live "+voiceCode,null,true);
    }
    async Task Run(string operation,string source,bool mic){
        int token=++generation;Process p=null;
        try{
            string python=Environment.GetEnvironmentVariable("VNIKEY_PYTHON")??"";
            string script=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assistant","local_worker.py");
            if(!Path.IsPathRooted(python)||!File.Exists(python)||!File.Exists(script))throw new InvalidOperationException();
            var info=new ProcessStartInfo(python,"-I \""+script+"\" "+operation){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8,WorkingDirectory=AppDomain.CurrentDomain.BaseDirectory};
            // -I ignores PYTHON* environment settings; worker sets stdout encoding itself.
            p=new Process{StartInfo=info};if(!p.Start())throw new InvalidOperationException();
            job=p;recording=mic;stopping=false;voice.Text=mic?"F9 - Dừng":"F9 - Ghi âm";status.Text=mic?"Đang chuẩn bị ASR / ghi âm (tối đa 120 giây)":"Đang dịch cục bộ";
            if(mic)result.Clear();
            var stdout=operation.StartsWith("voice-live ",StringComparison.Ordinal)?ReadVoiceChunks(p,token):p.StandardOutput.ReadToEndAsync();var stderr=p.StandardError.ReadToEndAsync();
            if(!mic){
                byte[] payload=Encoding.UTF8.GetBytes(source);
                await p.StandardInput.BaseStream.WriteAsync(payload,0,payload.Length);p.StandardInput.Close();
            }
            var exited=Task.Run(()=>p.WaitForExit());
            if(await Task.WhenAny(exited,Task.Delay(TimeSpan.FromMinutes(5)))!=exited){try{p.Kill();}catch{}throw new TimeoutException();}
            string output=await stdout;await stderr;
            if(token!=generation||shutdown)return;
            if(p.ExitCode!=0||string.IsNullOrWhiteSpace(output)||output.Length>16000)throw new InvalidOperationException();
            result.Text=mic&&voiceCode=="vi"?AssistantCore.Clean(output,formal.Checked,keep):output;
            status.Text=mic?"Đã nhận dạng - xem lại trước khi dùng":"Đã dịch - xem lại trước khi dùng";
        }catch{if(token==generation&&!shutdown)status.Text="Phiên ASR/dịch lỗi hoặc quá giới hạn; nếu có kết quả từng đoạn, hãy kiểm tra lại.";}
        finally{if(p!=null){try{if(!p.HasExited)p.Kill();}catch{}p.Dispose();}if(token==generation){job=null;recording=stopping=false;if(!shutdown)voice.Text="F9 - Ghi âm";}}
    }
    async Task<string> ReadVoiceChunks(Process process,int token){
        var all=new StringBuilder();string line;
        while((line=await process.StandardOutput.ReadLineAsync())!=null){
            if(token!=generation||shutdown)return "";
            line=line.Trim();if(line.Length==0)continue;
            if(all.Length+line.Length+1>16000){try{process.Kill();}catch{}throw new InvalidOperationException("Voice limit");}
            if(all.Length>0&&voiceCode!="ja")all.Append(' ');all.Append(line);
            result.Text=voiceCode=="vi"?AssistantCore.Clean(all.ToString(),formal.Checked,keep):all.ToString();
            if(!stopping)status.Text="Đang nhận dạng - kết quả từng đoạn";
        }
        return all.ToString();
    }
    internal async void TranslateSelection(){
        if(paused||job!=null||shutdown)return;
        IntPtr origin=GetForegroundWindow();int token=generation;
        var task=Task.Run(()=>ReadSelection(origin));
        string selected=(await Task.WhenAny(task,Task.Delay(1200)))==task?await task:"";
        if(token!=generation||paused||shutdown||job!=null)return;
        ShowPanel();if(selected.Length>0){draft.Text=selected;Translate();}else status.Text="Không xác minh được đoạn chọn. Hãy dán văn bản rồi chọn chiều dịch.";
    }
    static string ReadSelection(IntPtr origin){
        try{
            if(origin==IntPtr.Zero||GetForegroundWindow()!=origin)return "";
            var a=AutomationElement.FocusedElement;if(a==null)return "";
            if(!(a.GetCurrentPropertyValue(AutomationElement.IsPasswordProperty,true) is bool pw)||pw)return "";
            if(!(a.GetCurrentPropertyValue(AutomationElement.HasKeyboardFocusProperty,true) is bool focus)||!focus)return "";
            var type=a.Current.ControlType;if(type!=ControlType.Edit&&type!=ControlType.Document)return "";
            GetWindowThreadProcessId(origin,out uint pid);if(pid==0||a.Current.ProcessId!=(int)pid)return "";
            if(!a.TryGetCurrentPattern(TextPattern.Pattern,out object raw))return "";
            var ranges=((TextPattern)raw).GetSelection();if(ranges==null||ranges.Length!=1)return "";
            if(ranges[0].CompareEndpoints(System.Windows.Automation.Text.TextPatternRangeEndpoint.Start,ranges[0],System.Windows.Automation.Text.TextPatternRangeEndpoint.End)==0)return "";
            string text=ranges[0].GetText(16001);
            if(GetForegroundWindow()!=origin||text.Length>16000||!a.Current.HasKeyboardFocus||a.Current.IsPassword)return "";
            return text;
        }catch{return "";}
    }
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    protected override void Dispose(bool disposing){if(disposing){shutdown=true;Cancel();}base.Dispose(disposing);}
}
}
