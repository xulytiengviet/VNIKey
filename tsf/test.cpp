#include "engine.h"
#include <iostream>
int main(){
 int n=0;for(auto& c:Cases){++n;if(vni::apply(c.word,c.key)!=c.expected){std::cerr<<"fixture "<<n<<" failed\n";return 1;}}
 auto check=[](const wchar_t* in,const wchar_t* expected){vni::State s;std::wstring out;for(auto c:std::wstring(in)){if(s.step(c)){out+=s.word;s.clear();}}return out+s.word==expected;};
 if(!check(L"a11",L"a1")||!check(L"test123",L"test123")||!check(L"tie6ng1",L"tiếng")||!check(L"Vie6t5",L"Việt"))return 2;
 std::cout<<n<<" native parity fixtures and 4 sequence tests passed\n";
}
