using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
namespace VNIKey {
internal static class AssistantCore {
    // Deliberately conservative, no statistical model or hidden keystroke history.
    static readonly Regex Protected = new Regex(@"https?://\S+|www\.\S+|[\w.+-]+@[\w.-]+\.[A-Za-z]{2,}|\x60[^\x60\r\n]*\x60|[\p{L}\p{N}_.+-]*\d[\p{L}\p{N}_.+-]*|\b(?:npm|git|pip|docker|kubectl)\b[^\r\n.!?]*", RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    static readonly Regex Word=new Regex(@"\b[\p{L}]+\b",RegexOptions.CultureInvariant);
    static readonly Dictionary<string,string> Formal = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase) {
        {"ko","không"},{"dc","được"},{"đc","được"},{"bik","biết"},{"r","rồi"}
    };
    // Ambiguity is surfaced separately, never automatically guessed.
    internal static string Suggest(string text) {
        text=Protected.Replace(text??""," ");
        if(Regex.IsMatch(text,@"\bsuy nghỉ\b",RegexOptions.IgnoreCase))return "suy nghỉ → suy nghĩ";
        if(Regex.IsMatch(text,@"\bchia sẽ\b",RegexOptions.IgnoreCase))return "chia sẽ → chia sẻ";
        if(Regex.IsMatch(text,@"\bsửa chửa\b",RegexOptions.IgnoreCase))return "sửa chửa → sửa chữa";
        return "";
    }
    internal static string AcceptSuggestion(string text) {
        // Never rewrite protected spans.
        return Map(text, s=>Regex.Replace(s,@"\b(suy nghỉ|chia sẽ|sửa chửa)\b",m=>{
            string v=m.Value.ToLowerInvariant();string next=v=="suy nghỉ"?"suy nghĩ":v=="chia sẽ"?"chia sẻ":"sửa chữa";
            return char.IsUpper(m.Value[0])?char.ToUpperInvariant(next[0])+next.Substring(1):next;
        },RegexOptions.IgnoreCase));
    }
    static string Map(string text,Func<string,string> fn) {
        if(string.IsNullOrEmpty(text))return text??"";
        var b=new System.Text.StringBuilder();int pos=0;
        foreach(Match m in Protected.Matches(text)){
            b.Append(fn(text.Substring(pos,m.Index-pos))).Append(m.Value);pos=m.Index+m.Length;
        }
        return b.Append(fn(text.Substring(pos))).ToString();
    }
    internal static string Clean(string text,bool formal,ISet<string> keep) {
        if(string.IsNullOrEmpty(text))return text??"";
        string result=Map(text,s=>{
            s=Regex.Replace(s,@"[ \t]{2,}"," ");
            s=Regex.Replace(s,@"[ \t]+([,;!?])","$1");
            s=Regex.Replace(s,@"([,;!?])(?=\p{L})","$1 ");
            if(formal)s=Word.Replace(s,m=>{
                if(keep!=null&&keep.Contains(m.Value))return m.Value;
                if(!Formal.TryGetValue(m.Value,out string v))return m.Value;
                return char.IsUpper(m.Value[0])?char.ToUpperInvariant(v[0])+v.Substring(1):v;
            });
            return s;
        });
        // Only lowercase sentence initials; do not touch URLs, identifiers or mixed-case names.
        return Regex.Replace(result,@"(^|[!?\.][ \t]+|\r?\n)([a-zà-ỹđ])(?=[\p{L}]+(?:\s|$|[,;.!?]))",m=>{
            int index=m.Groups[2].Index;
            foreach(Match p in Protected.Matches(result))if(index>=p.Index&&index<p.Index+p.Length)return m.Value;
            return m.Groups[1].Value+char.ToUpperInvariant(m.Groups[2].Value[0]);
        },RegexOptions.CultureInvariant);
    }
    internal static int SelfTest(){
        var keep=new HashSet<string>(StringComparer.OrdinalIgnoreCase){"đc"};
        if(Clean("xin  chào , bạn!",false,keep)!="Xin chào, bạn!")return 201;
        if(Clean("ko đc",true,keep)!="Không đc")return 202;
        if(Clean("https://example.com/a  OKR  k8s",false,keep)!="https://example.com/a OKR k8s")return 203;
        if(AcceptSuggestion("tôi suy nghỉ")!="tôi suy nghĩ")return 204;
        if(Clean("npm install  rồi restart",true,keep)!="npm install  rồi restart")return 205;
        return 0;
    }
}
}
