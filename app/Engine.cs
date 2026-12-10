using System;
using System.Text;
using System.Text.RegularExpressions;
namespace VNIKey {
internal static class Engine {
    static readonly Regex Grammar=new Regex(Rules.Grammar,RegexOptions.CultureInvariant);
    static bool Eligible(string word) {
        var s=word.Normalize(NormalizationForm.FormD);var b=new StringBuilder(s.Length);
        foreach(char c in s)if(c<'\u0300'||c>'\u036f')b.Append(char.ToLowerInvariant(c));
        return Grammar.IsMatch(b.ToString());
    }
    static string Row(char c) { foreach(var s in Rules.Rows) if(s.IndexOf(c)>=0) return s; return null; }
    static char Base(char c) => char.ToLowerInvariant(Row(c)?[0] ?? c);
    static int Tone(char c) => Row(c)?.IndexOf(c) ?? 0;
    static char Mark(char c,int t) => Row(c)?[t] ?? c;
    static int Target(char[] a) {
        var v=new int[3]; int n=0;
        for(int i=0;i<a.Length;i++) if(Row(a[i])!=null) {
            if(i==1 && a.Length>2 && Row(a[2])!=null && ((Base(a[0])=='q'&&Base(a[i])=='u')||(Base(a[0])=='g'&&Base(a[i])=='i'))) continue;
            if(n==3 || (n>0&&i!=v[n-1]+1)) return -1; v[n++]=i;
        }
        if(n==0)return -1;
        foreach(var s in new[]{"êơ","âăô","ư"}) for(int i=0;i<n;i++) if(s.IndexOf(Base(a[v[i]]))>=0)return v[i];
        return n==3?v[1]:n==2&&v[1]<a.Length-1?v[1]:v[0];
    }
    static char Shape(char c,string pairs) {
        int i=pairs.IndexOf(Base(c)); if(i<0||i%2!=0)return c;
        char x=pairs[i+1]; return Mark(char.IsUpper(c)?char.ToUpperInvariant(x):x,Tone(c));
    }
    internal static string Correct(string word){
        if(string.IsNullOrEmpty(word))return word;
        string lower=word.ToLowerInvariant();
        for(int i=0;i<Rules.Corrections.GetLength(0);i++){
            if(lower!=Rules.Corrections[i,0])continue;
            string hit=Rules.Corrections[i,1];
            if(word==word.ToUpperInvariant())return hit.ToUpperInvariant();
            if(word==lower)return hit;
            if(word==char.ToUpperInvariant(word[0])+lower.Substring(1))return char.ToUpperInvariant(hit[0])+hit.Substring(1);
        }
        return word;
    }
    internal static string NormalizeWord(string word){
        var a=word.Normalize().ToCharArray();
        for(int i=1;i<a.Length;i++)if(Base(a[i-1])=='ư'&&Base(a[i])=='o')a[i]=Shape(a[i],Rules.Shapes[1]);
        int t=0;foreach(char c in a)if((t=Tone(c))>0)break;
        int at=Target(a);
        if(t>0&&at>=0&&Eligible(new string(a))){for(int i=0;i<a.Length;i++)a[i]=Mark(a[i],0);a[at]=Mark(a[at],t);}
        return new string(a);
    }
    internal static string Apply(string word,char key) {
        if(string.IsNullOrEmpty(word)||word.Length>32||key<'0'||key>'9'||!Eligible(word))return null;
        var a=word.Normalize().ToCharArray(); int old=0;
        foreach(char c in a) if(Tone(c)>0){old=Tone(c);break;}
        if(key=='9'){if(a[0]=='d'||a[0]=='D')a[0]=a[0]=='d'?'đ':'Đ';}
        else if(key<='5'){
            int i=Target(a);if(i<0&&key!='0')return null;
            for(int j=0;j<a.Length;j++)a[j]=Mark(a[j],0);
            if(i>=0)a[i]=Mark(a[i],key-'0');
        } else {
            string pairs=Rules.Shapes[key-'6'];
            for(int i=a.Length-1;i>=0;i--){
                if(key=='7'&&i==1&&Base(a[0])=='q'&&Base(a[i])=='u'&&a.Length>2&&Row(a[2])!=null)continue;
                char x=Shape(a[i],pairs);if(x==a[i])continue;
                if(key=='7'&&Base(a[i])=='o'&&i>0&&Base(a[i-1])=='u'&&!(i==2&&Base(a[0])=='q'))a[i-1]=Shape(a[i-1],pairs);
                a[i]=x;break;
            }
            if(old>0){int i=Target(a);if(i>=0){for(int j=0;j<a.Length;j++)a[j]=Mark(a[j],0);a[i]=Mark(a[i],old);}}
        }
        string output=new string(a).Normalize();return output==word?null:output;
    }
    // Explicit local composer: transform raw VNI text without hooks or target metadata.
    internal static string ConvertDraft(string input){
        var output=new StringBuilder();string word="",previous="";char last='\0';bool literal=false;
        foreach(char c in input){
            if(c>='0'&&c<='9'){
                if(!literal&&last==c&&previous.Length>0){output.Append(previous).Append(c);word=previous="";last='\0';literal=true;continue;}
                string next=literal?null:Apply(word,c);
                if(next!=null){previous=word;last=c;word=next;continue;}
                output.Append(word).Append(c);word=previous="";last='\0';literal=true;continue;
            }
            if(char.IsLetter(c)){if(literal)output.Append(c);else if(word.Length>=32){output.Append(word).Append(c);word="";literal=true;}else word=NormalizeWord(word+c);previous="";last='\0';}
            else{output.Append(Correct(word)).Append(c);word=previous="";last='\0';literal=false;}
        }
        return output.Append(word).ToString();
    }
    internal static int SelfTest(){
        for(int i=0;i<Rules.Cases.GetLength(0);i++)if(Apply(Rules.Cases[i,0],Rules.Cases[i,1][0])!=Rules.Cases[i,2])return i+1;
        if(ConvertDraft("Ban5 oi7 the61 nao2 roi62")!="Bạn ơi thế nào rồi"||ConvertDraft("chu74 co74 test123 a11")!="chữ cỡ test123 a1")return 104;
        for(int i=0;i<Rules.Sequences.GetLength(0);i++)if(ConvertDraft(Rules.Sequences[i,0])!=Rules.Sequences[i,1])return 110+i;
        return 0;
    }
}
}
