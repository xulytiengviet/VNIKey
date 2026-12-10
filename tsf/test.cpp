#include "engine.h"
#include <iostream>
int main(){
 int n=0;for(auto& c:Cases){++n;if(vni::apply(c.word,c.key)!=c.expected){std::cerr<<"fixture "<<n<<" failed\n";return 1;}}
 auto check=[](const wchar_t* in,const wchar_t* expected){vni::State s;std::wstring out;for(auto c:std::wstring(in)){if(s.step(c)){out+=s.word;s.clear();}}return out+s.word==expected;};
 if(!check(L"a11",L"a1")||!check(L"test123",L"test123")||!check(L"tie6ng1",L"tiếng")||!check(L"Vie6t5",L"Việt")||!check(L"chu74",L"chữ")||!check(L"co74",L"cỡ")||!check(L"Ban5",L"Bạn")||!check(L"oi7",L"ơi")||!check(L"the61",L"thế")||!check(L"nao2",L"nào")||!check(L"roi62",L"rồi"))return 2;
 for(auto& p:Sequences)if(!check(p.input,p.output))return 3;
 std::cout<<n<<" native parity fixtures and 11 sequence tests passed\n";
}
