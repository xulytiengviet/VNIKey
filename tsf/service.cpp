#include <windows.h>
#include <msctf.h>
#include <initguid.h>
#include <inputscope.h>
#include <wrl/client.h>
#include <atomic>
#include <functional>
#include <new>
#include "engine.h"
using Microsoft::WRL::ComPtr;
static HINSTANCE module;
static std::atomic<long> objects{0},locks{0};
static const CLSID ServiceId={0x0e19a584,0x4d07,0x4c47,{0x91,0xb1,0xb6,0x7a,0xa6,0x31,0x2f,0x20}};
static const GUID ProfileId={0x6d21418d,0xcde1,0x4bf6,{0xa2,0x9a,0x53,0xf8,0x91,0xc4,0xc3,0x5e}};
static constexpr LANGID Language=0x042a;
static constexpr wchar_t Name[]=L"VNIKey - Yêu tiếng Việt";
static bool down(int vk){return (GetKeyState(vk)&0x8000)!=0;}
class Session final:public ITfEditSession {
    ULONG refs=1;std::function<HRESULT(TfEditCookie)> fn;
public:
    explicit Session(std::function<HRESULT(TfEditCookie)> f):fn(std::move(f)){++objects;}
    ~Session(){--objects;}
    STDMETHODIMP QueryInterface(REFIID id,void** out) override{if(!out)return E_POINTER;*out=nullptr;if(id!=IID_IUnknown&&id!=IID_ITfEditSession)return E_NOINTERFACE;*out=static_cast<ITfEditSession*>(this);AddRef();return S_OK;}
    STDMETHODIMP_(ULONG) AddRef() override{return ++refs;}
    STDMETHODIMP_(ULONG) Release() override{auto n=--refs;if(!n)delete this;return n;}
    STDMETHODIMP DoEditSession(TfEditCookie ec) override{try{return fn(ec);}catch(...){return E_FAIL;}}
};
static HRESULT edit(ITfContext* c,TfClientId id,std::function<HRESULT(TfEditCookie)> fn){
    if(!c)return E_INVALIDARG;auto s=new(std::nothrow) Session(std::move(fn));if(!s)return E_OUTOFMEMORY;
    HRESULT result=E_FAIL,hr=c->RequestEditSession(id,s,TF_ES_SYNC|TF_ES_READWRITE,&result);s->Release();return FAILED(hr)?hr:result;
}
static bool compartment(ITfContext* c,REFGUID id){
    ComPtr<ITfCompartmentMgr> m;ComPtr<ITfCompartment> p;
    if(FAILED(c->QueryInterface(IID_PPV_ARGS(&m)))||FAILED(m->GetCompartment(id,&p)))return false;
    VARIANT v;VariantInit(&v);bool yes=SUCCEEDED(p->GetValue(&v))&&v.vt==VT_I4&&v.lVal!=0;VariantClear(&v);return yes;
}
static bool explicitlyClosed(ITfThreadMgr* mgr){
    if(!mgr)return false;
    ComPtr<ITfCompartmentMgr> cm;ComPtr<ITfCompartment> cp;
    if(FAILED(mgr->QueryInterface(IID_PPV_ARGS(&cm)))||FAILED(cm->GetCompartment(GUID_COMPARTMENT_KEYBOARD_OPENCLOSE,&cp)))return false;
    VARIANT v;VariantInit(&v);bool closed=SUCCEEDED(cp->GetValue(&v))&&v.vt==VT_I4&&v.lVal==0;VariantClear(&v);return closed;
}
static bool permitted(ITfContext* c,TfEditCookie ec,ITfRange* r){
    TF_STATUS status{};if(FAILED(c->GetStatus(&status))||(status.dwDynamicFlags&TF_SD_READONLY))return false;
    if(compartment(c,GUID_COMPARTMENT_KEYBOARD_DISABLED)||compartment(c,GUID_COMPARTMENT_EMPTYCONTEXT))return false;
    ComPtr<ITfReadOnlyProperty> p;VARIANT v;VariantInit(&v);
    bool allow=true;
    if(SUCCEEDED(c->GetAppProperty(GUID_PROP_INPUTSCOPE,&p))&&p&&SUCCEEDED(p->GetValue(ec,r,&v))&&v.vt==VT_UNKNOWN&&v.punkVal){
        ComPtr<ITfInputScope> scope;if(SUCCEEDED(v.punkVal->QueryInterface(IID_PPV_ARGS(&scope)))){
            InputScope* values=nullptr;UINT count=0;
            if(SUCCEEDED(scope->GetInputScopes(&values,&count))){
                for(UINT i=0;i<count;i++){int n=static_cast<int>(values[i]);if(n==31||n==63||n==64||n==65||n==66||n==static_cast<int>(IS_PRIVATE))allow=false;}
                CoTaskMemFree(values);
            }else allow=false;
        }else allow=false;
    }
    VariantClear(&v);return allow;
}
class Tip final:public ITfTextInputProcessorEx,public ITfKeyEventSink,public ITfCompositionSink,public ITfThreadMgrEventSink {
    ULONG refs=1;TfClientId client=TF_CLIENTID_NULL;
    ComPtr<ITfThreadMgr> mgr;ComPtr<ITfKeystrokeMgr> keys;
    ComPtr<ITfComposition> comp;ComPtr<ITfContext> ctx;DWORD cookie=TF_INVALID_COOKIE;
    vni::State state;bool secure=false; bool eatenKeys[256]{};
    void forget(){comp.Reset();ctx.Reset();state.clear();}
    HRESULT end(TfEditCookie ec){if(!comp){forget();return S_OK;}auto keep=comp;HRESULT hr=keep->EndComposition(ec);if(SUCCEEDED(hr))forget();return hr;}
    void finish(){if(!comp||!ctx)return;auto c=ctx;try{edit(c.Get(),client,[this](TfEditCookie ec){return end(ec);});}catch(...){}}
    static wchar_t character(WPARAM key){
        if(down(VK_CONTROL)||down(VK_MENU)||down(VK_LWIN)||down(VK_RWIN))return 0;
        if(key>='A'&&key<='Z'){bool upper=down(VK_SHIFT)^((GetKeyState(VK_CAPITAL)&1)!=0);return wchar_t(key+(upper?0:32));}
        if(!down(VK_SHIFT)&&key>='0'&&key<='9')return wchar_t(key);
        if(!down(VK_SHIFT)&&key>=VK_NUMPAD0&&key<=VK_NUMPAD9)return wchar_t(L'0'+key-VK_NUMPAD0);
        if(key==VK_SPACE&&!down(VK_SHIFT))return L' ';
        return key==VK_BACK&&!down(VK_SHIFT)?8:0;
    }
    bool wants(ITfContext* c,wchar_t ch){
        if(!c||secure||explicitlyClosed(mgr.Get())||compartment(c,GUID_COMPARTMENT_KEYBOARD_DISABLED)||compartment(c,GUID_COMPARTMENT_EMPTYCONTEXT))return false;
        if(ch>=L'a'&&ch<=L'z'||ch>=L'A'&&ch<=L'Z')return true;
        return comp&&ctx.Get()==c&&(ch==8||(ch>=L'0'&&ch<=L'9')||(ch==L' '&&vni::correct(state.word)!=state.word));
    }
    HRESULT change(ITfContext* c,TfEditCookie ec,wchar_t ch,bool& consumed){
        TF_SELECTION selection{};ULONG got=0;
        HRESULT hr=c->GetSelection(ec,TF_DEFAULT_SELECTION,1,&selection,&got);
        if(FAILED(hr)||got!=1||!selection.range)return S_FALSE;
        ComPtr<ITfRange> sel;sel.Attach(selection.range);
        if(!permitted(c,ec,sel.Get())){if(ctx.Get()==c)end(ec);return S_FALSE;}
        if(comp){
            if(ctx.Get()!=c)return S_FALSE;
            ComPtr<ITfRange> range;LONG a=1,b=1;
            if(FAILED(comp->GetRange(&range))||FAILED(range->CompareEnd(ec,sel.Get(),TF_ANCHOR_START,&a))||FAILED(range->CompareEnd(ec,sel.Get(),TF_ANCHOR_END,&b))||a||b){end(ec);return S_FALSE;}
            wchar_t actual[33]{};ULONG count=0;
            if(FAILED(range->GetText(ec,0,actual,33,&count))||count!=state.word.size()||state.word.compare(0,state.word.size(),actual,count)!=0){end(ec);return S_FALSE;}
        }
        if(!comp&&(ch==8||(ch>=L'0'&&ch<=L'9')))return S_FALSE;
        auto next=state;bool done=next.step(ch);
        ComPtr<ITfRange> range;
        if(!comp){
            ComPtr<ITfInsertAtSelection> insert;ComPtr<ITfContextComposition> cc;
            if(FAILED(c->QueryInterface(IID_PPV_ARGS(&insert)))||FAILED(c->QueryInterface(IID_PPV_ARGS(&cc))))return S_FALSE;
            if(FAILED(insert->InsertTextAtSelection(ec,TF_IAS_QUERYONLY,nullptr,0,&range)))return S_FALSE;
            if(FAILED(cc->StartComposition(ec,range.Get(),this,&comp))||!comp)return S_FALSE;
            ctx=c;
        }
        range.Reset();if(FAILED(comp->GetRange(&range))) {end(ec);return S_FALSE;}
        hr=range->SetText(ec,0,next.word.c_str(),static_cast<LONG>(next.word.size()));
        if(FAILED(hr)){end(ec);return S_FALSE;}
        consumed=true;state=std::move(next);
        if(SUCCEEDED(range->Collapse(ec,TF_ANCHOR_END))){
            TF_SELECTION caret{range.Get(),{TF_AE_NONE,FALSE}};
            if(FAILED(c->SetSelection(ec,1,&caret)))done=true;
        }else done=true;
        if(done)end(ec);
        return S_OK;
    }
public:
    Tip(){++objects;}~Tip(){--objects;}
    STDMETHODIMP QueryInterface(REFIID id,void** out) override{
        if(!out)return E_POINTER;*out=nullptr;
        if(id==IID_IUnknown||id==IID_ITfTextInputProcessor||id==IID_ITfTextInputProcessorEx)*out=static_cast<ITfTextInputProcessorEx*>(this);
        else if(id==IID_ITfKeyEventSink)*out=static_cast<ITfKeyEventSink*>(this);
        else if(id==IID_ITfCompositionSink)*out=static_cast<ITfCompositionSink*>(this);
        else if(id==IID_ITfThreadMgrEventSink)*out=static_cast<ITfThreadMgrEventSink*>(this);
        else return E_NOINTERFACE;AddRef();return S_OK;
    }
    STDMETHODIMP_(ULONG) AddRef() override{return ++refs;}
    STDMETHODIMP_(ULONG) Release() override{auto n=--refs;if(!n)delete this;return n;}
    STDMETHODIMP Activate(ITfThreadMgr* m,TfClientId id) override{return ActivateEx(m,id,0);}
    STDMETHODIMP ActivateEx(ITfThreadMgr* m,TfClientId id,DWORD flags) override{
        if(!m)return E_INVALIDARG;mgr=m;client=id;secure=(flags&TF_TMAE_SECUREMODE)!=0;
        if(secure)return S_OK;
        ComPtr<ITfCompartmentMgr> cm;ComPtr<ITfCompartment> cp;
        if(SUCCEEDED(mgr.As(&cm))&&SUCCEEDED(cm->GetCompartment(GUID_COMPARTMENT_KEYBOARD_OPENCLOSE,&cp))){VARIANT v;VariantInit(&v);v.vt=VT_I4;v.lVal=1;cp->SetValue(client,&v);}
        ComPtr<ITfSource> source;HRESULT hr=mgr.As(&keys);
        if(SUCCEEDED(hr))hr=keys->AdviseKeyEventSink(client,this,TRUE);
        if(SUCCEEDED(hr))hr=mgr.As(&source);
        if(SUCCEEDED(hr))hr=source->AdviseSink(IID_ITfThreadMgrEventSink,static_cast<ITfThreadMgrEventSink*>(this),&cookie);
        if(FAILED(hr))Deactivate();return hr;
    }
    STDMETHODIMP Deactivate() override{
        finish();ComPtr<ITfSource> source;
        if(mgr&&cookie!=TF_INVALID_COOKIE&&SUCCEEDED(mgr.As(&source)))source->UnadviseSink(cookie);
        if(keys)keys->UnadviseKeyEventSink(client);
        cookie=TF_INVALID_COOKIE;keys.Reset();mgr.Reset();forget();client=TF_CLIENTID_NULL;for(auto& b:eatenKeys)b=false;return S_OK;
    }
    STDMETHODIMP OnSetFocus(BOOL foreground) override{if(!foreground)finish();return S_OK;}
    STDMETHODIMP OnInitDocumentMgr(ITfDocumentMgr*) override{return S_OK;}
    STDMETHODIMP OnUninitDocumentMgr(ITfDocumentMgr*) override{return S_OK;}
    STDMETHODIMP OnSetFocus(ITfDocumentMgr*,ITfDocumentMgr*) override{finish();return S_OK;}
    STDMETHODIMP OnPushContext(ITfContext*) override{finish();return S_OK;}
    STDMETHODIMP OnPopContext(ITfContext* c) override{if(ctx.Get()==c)finish();return S_OK;}
    STDMETHODIMP OnTestKeyDown(ITfContext* c,WPARAM w,LPARAM,BOOL* eaten) override{
        if(!eaten)return E_POINTER;*eaten=wants(c,character(w));if(!*eaten&&comp)finish();return S_OK;
    }
    STDMETHODIMP OnKeyDown(ITfContext* c,WPARAM w,LPARAM lp,BOOL* eaten) override{
        if(!eaten)return E_POINTER;*eaten=FALSE;auto ch=character(w);
        if(w<256&&eatenKeys[w]&&ch>=L'0'&&ch<=L'9'&&(lp&(1L<<30))){*eaten=TRUE;return S_OK;}if(!wants(c,ch)){finish();return S_OK;}
        bool used=false;try{edit(c,client,[&](TfEditCookie ec){return change(c,ec,ch,used);});}catch(...){}*eaten=used;if(w<256&&used)eatenKeys[w]=true;return S_OK;
    }
    STDMETHODIMP OnTestKeyUp(ITfContext*,WPARAM w,LPARAM,BOOL* e) override{if(!e)return E_POINTER;*e=w<256&&eatenKeys[w];return S_OK;}
    STDMETHODIMP OnKeyUp(ITfContext*,WPARAM w,LPARAM,BOOL* e) override{if(!e)return E_POINTER;*e=w<256&&eatenKeys[w];if(w<256)eatenKeys[w]=false;return S_OK;}
    STDMETHODIMP OnPreservedKey(ITfContext*,REFGUID,BOOL* e) override{if(!e)return E_POINTER;*e=FALSE;return S_OK;}
    STDMETHODIMP OnCompositionTerminated(TfEditCookie,ITfComposition* c) override{if(comp.Get()==c)forget();return S_OK;}
};
class Factory final:public IClassFactory{
    ULONG refs=1;
public:
    Factory(){++objects;}~Factory(){--objects;}
    STDMETHODIMP QueryInterface(REFIID id,void** p) override{if(!p)return E_POINTER;*p=nullptr;if(id!=IID_IUnknown&&id!=IID_IClassFactory)return E_NOINTERFACE;*p=this;AddRef();return S_OK;}
    STDMETHODIMP_(ULONG) AddRef() override{return ++refs;}
    STDMETHODIMP_(ULONG) Release() override{auto n=--refs;if(!n)delete this;return n;}
    STDMETHODIMP CreateInstance(IUnknown* outer,REFIID id,void** p) override{if(!p)return E_POINTER;*p=nullptr;if(outer)return CLASS_E_NOAGGREGATION;auto t=new(std::nothrow) Tip;if(!t)return E_OUTOFMEMORY;auto hr=t->QueryInterface(id,p);t->Release();return hr;}
    STDMETHODIMP LockServer(BOOL lock) override{if(lock)++locks;else --locks;return S_OK;}
};
BOOL WINAPI DllMain(HINSTANCE h,DWORD why,LPVOID){if(why==DLL_PROCESS_ATTACH)module=h;return TRUE;}
STDAPI DllGetClassObject(REFCLSID id,REFIID iid,void** p){if(!p)return E_POINTER;*p=nullptr;if(id!=ServiceId)return CLASS_E_CLASSNOTAVAILABLE;auto f=new(std::nothrow) Factory;if(!f)return E_OUTOFMEMORY;auto hr=f->QueryInterface(iid,p);f->Release();return hr;}
STDAPI DllCanUnloadNow(){return objects==0&&locks==0?S_OK:S_FALSE;}
static std::wstring registryPath(){wchar_t id[40];StringFromGUID2(ServiceId,id,40);return std::wstring(L"Software\\Classes\\CLSID\\")+id;}
static HRESULT registration(bool install){
    HRESULT init=CoInitializeEx(nullptr,COINIT_APARTMENTTHREADED);if(FAILED(init)&&init!=RPC_E_CHANGED_MODE)return init;
    HRESULT hr=E_FAIL;
    {
        ComPtr<ITfInputProcessorProfileMgr> profiles;ComPtr<ITfCategoryMgr> categories;
        hr=CoCreateInstance(CLSID_TF_InputProcessorProfiles,nullptr,CLSCTX_INPROC_SERVER,IID_PPV_ARGS(&profiles));
        if(SUCCEEDED(hr))hr=CoCreateInstance(CLSID_TF_CategoryMgr,nullptr,CLSCTX_INPROC_SERVER,IID_PPV_ARGS(&categories));
        auto path=registryPath();
        if(!install){
            if(profiles)profiles->UnregisterProfile(ServiceId,Language,ProfileId,0);
            if(categories)categories->UnregisterCategory(ServiceId,GUID_TFCAT_TIP_KEYBOARD,ServiceId);
            auto result=RegDeleteTreeW(HKEY_LOCAL_MACHINE,path.c_str());hr=result==ERROR_FILE_NOT_FOUND?S_OK:HRESULT_FROM_WIN32(result);
        }else if(SUCCEEDED(hr)){
            wchar_t dll[MAX_PATH];DWORD len=GetModuleFileNameW(module,dll,MAX_PATH);
            if(!len||len>=MAX_PATH)hr=E_FAIL;
            else{
                HKEY k=nullptr;auto sub=path+L"\\InprocServer32";
                auto e=RegCreateKeyExW(HKEY_LOCAL_MACHINE,sub.c_str(),0,nullptr,0,KEY_WRITE,nullptr,&k,nullptr);
                if(e==ERROR_SUCCESS){e=RegSetValueExW(k,nullptr,0,REG_SZ,reinterpret_cast<const BYTE*>(dll),(len+1)*sizeof(wchar_t));if(e==ERROR_SUCCESS){constexpr wchar_t model[]=L"Apartment";e=RegSetValueExW(k,L"ThreadingModel",0,REG_SZ,reinterpret_cast<const BYTE*>(model),sizeof(model));}RegCloseKey(k);}
                hr=HRESULT_FROM_WIN32(e);
                if(SUCCEEDED(hr))hr=profiles->RegisterProfile(ServiceId,Language,ProfileId,Name,ARRAYSIZE(Name)-1,dll,len,0,nullptr,0,TRUE,0);
                if(SUCCEEDED(hr))hr=categories->RegisterCategory(ServiceId,GUID_TFCAT_TIP_KEYBOARD,ServiceId);
                if(FAILED(hr)){profiles->UnregisterProfile(ServiceId,Language,ProfileId,0);RegDeleteTreeW(HKEY_LOCAL_MACHINE,path.c_str());}
            }
        }
    }
    if(SUCCEEDED(init))CoUninitialize();return hr;
}
STDAPI DllRegisterServer(){try{return registration(true);}catch(...){return E_FAIL;}}
STDAPI DllUnregisterServer(){try{return registration(false);}catch(...){return E_FAIL;}}
