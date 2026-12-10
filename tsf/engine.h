#pragma once
#include <string>
#include <string_view>
#include <regex>
#include <vector>
#include <cwctype>
#include "generated/rules.h"
namespace vni {
inline int row(wchar_t c){for(int i=0;i<24;i++)if(std::wstring_view(Rows[i]).find(c)!=std::wstring_view::npos)return i;return -1;}
inline wchar_t lower(wchar_t c){if(c>=L'A'&&c<=L'Z')return c+32;if(c==L'Đ')return L'đ';return c;}
inline wchar_t base(wchar_t c){int r=row(c);return r<0?lower(c):Rows[r%12][0];}
inline int tone(wchar_t c){int r=row(c);return r<0?0:int(std::wstring_view(Rows[r]).find(c));}
inline wchar_t mark(wchar_t c,int t){int r=row(c);return r<0?c:Rows[r][t];}
inline bool eligible(const std::wstring& w){
    std::wstring s;for(auto c:w){auto b=base(c);switch(b){case L'ă':case L'â':b=L'a';break;case L'ê':b=L'e';break;case L'ô':case L'ơ':b=L'o';break;case L'ư':b=L'u';break;}s+=b;}
    static const std::wregex re(Grammar);return std::regex_match(s,re);
}
inline int target(const std::wstring& a){
    std::vector<int> v;for(int i=0;i<int(a.size());i++)if(row(a[i])>=0)v.push_back(i);
    if(v.size()>1&&v[0]==1&&v[1]==2&&((base(a[0])==L'q'&&base(a[1])==L'u')||(base(a[0])==L'g'&&base(a[1])==L'i')))v.erase(v.begin());
    if(v.empty()||v.size()>3)return -1;for(size_t i=1;i<v.size();i++)if(v[i]!=v[i-1]+1)return -1;
    for(auto s:{L"êơ",L"âăô",L"ư"})for(auto i:v)if(std::wstring_view(s).find(base(a[i]))!=std::wstring_view::npos)return i;
    return v.size()==3?v[1]:v.size()==2&&v[1]<int(a.size())-1?v[1]:v[0];
}
inline wchar_t shape(wchar_t c,std::wstring_view p){auto i=p.find(base(c));if(i==p.npos||i%2)return c;auto x=p[i+1];int r=row(x);if(row(c)>=12)x=Rows[r+12][0];return mark(x,tone(c));}
inline std::wstring correct(const std::wstring& w){
    if(w.empty())return w;
    std::wstring l;for(auto c:w){int r=row(c);l+=r>=12?Rows[r-12][tone(c)]:lower(c);}
    for(auto& p:Corrections)if(l==p.input){
        std::wstring hit=p.output,upper=hit;
        for(auto& c:upper){int r=row(c);if(r>=0)c=Rows[r%12+12][tone(c)];else if(c==L'đ')c=L'Đ';else if(c>=L'a'&&c<=L'z')c-=32;}
        if(w==l)return hit;
        std::wstring origUpper=l;for(auto& c:origUpper){int r=row(c);if(r>=0)c=Rows[r%12+12][tone(c)];else if(c==L'đ')c=L'Đ';else if(c>=L'a'&&c<=L'z')c-=32;}
        if(w==origUpper)return upper;
        if(w==origUpper.substr(0,1)+l.substr(1))return upper.substr(0,1)+hit.substr(1);
    }return w;
}
inline std::wstring normalizeWord(std::wstring a){
    for(size_t i=1;i<a.size();i++)if(base(a[i-1])==L'ư'&&base(a[i])==L'o')a[i]=shape(a[i],Shapes[1]);
    int t=0;for(auto c:a)if((t=tone(c))>0)break;
    int at=target(a);if(t>0&&at>=0&&eligible(a)){for(auto& c:a)c=mark(c,0);a[at]=mark(a[at],t);}return a;
}
inline std::wstring apply(const std::wstring& w,wchar_t key){
    if(w.empty()||w.size()>32||key<L'0'||key>L'9'||!eligible(w))return {};
    auto a=w;int old=0;for(auto c:a)if((old=tone(c))>0)break;
    if(key==L'9'){if(a[0]==L'd')a[0]=L'đ';else if(a[0]==L'D')a[0]=L'Đ';}
    else if(key<=L'5'){int i=target(a);if(i<0&&key!=L'0')return {};for(auto& c:a)c=mark(c,0);if(i>=0)a[i]=mark(a[i],key-L'0');}
    else{std::wstring_view p=Shapes[key-L'6'];for(int i=int(a.size())-1;i>=0;i--){
        if(key==L'7'&&i==1&&base(a[0])==L'q'&&base(a[i])==L'u'&&a.size()>2&&row(a[2])>=0)continue;
        auto x=shape(a[i],p);if(x==a[i])continue;
        if(key==L'7'&&base(a[i])==L'o'&&i>0&&base(a[i-1])==L'u'&&!(i==2&&base(a[0])==L'q'))a[i-1]=shape(a[i-1],p);
        a[i]=x;break;
    }if(old){int i=target(a);if(i>=0){for(auto& c:a)c=mark(c,0);a[i]=mark(a[i],old);}}}
    return a==w?std::wstring{}:a;
}
struct State {
    std::wstring word,previous;
    wchar_t digit=0;
    void clear(){word.clear();previous.clear();digit=0;}
    bool step(wchar_t c){ // true: end composition after writing
        if(c==8){if(!word.empty())word.pop_back();word=normalizeWord(word);previous.clear();digit=0;return word.empty();}
        if(c>=L'0'&&c<=L'9'){
            if(digit==c&&!previous.empty()){word=previous+c;return true;}
            auto next=vni::apply(word,c);if(next.empty()){word+=c;return true;}
            previous=word;digit=c;word=next;return false;
        }
        if(c==L' '){word=correct(word)+c;return true;}
        previous.clear();digit=0;word=normalizeWord(word+c);return word.size()>=32;
    }
};
}
