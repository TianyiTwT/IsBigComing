using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;

unsafe static partial class App
{
    // No GC or transition records exist in this program. The linker resolves
    // NativeAOT's four GC transition hooks to this x64 no-op.
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Empty() {}
    [System.Runtime.RuntimeExport("RhpFallbackFailFast")]
    static void Fail() { ExitProcess(0xc0000409); }
    [DllImport("vcruntime")] static extern void __security_init_cookie();
    [DllImport("kernel32")] static extern void ExitProcess(uint code);
    [DllImport("kernel32")] static extern void* VirtualAlloc(void* p,nuint bytes,uint type,uint protect);
    [DllImport("kernel32")] static extern int lstrlenW(char* p);
    [DllImport("kernel32")] static extern int CompareStringOrdinal(char* a,int n,char* b,int m,int ignoreCase);
    [DllImport("kernel32")] static extern void GetLocalTime(ushort* t);
    [DllImport("kernel32")] static extern ulong GetTickCount64();
    [DllImport("kernel32")] static extern uint GetLastError();
    [DllImport("kernel32")] static extern uint GetEnvironmentVariableW(char* name,char* dest,uint cap);
    [DllImport("kernel32")] static extern char* GetCommandLineW();
    [DllImport("kernel32")] static extern int CloseHandle(nint h);
    [DllImport("kernel32")] static extern void Sleep(uint ms);
    [DllImport("kernel32")] static extern int MultiByteToWideChar(int cp,int flags,byte* data,int bytes,char* dest,int cap);
    [DllImport("kernel32")] static extern int WideCharToMultiByte(int cp,int flags,char* data,int chars,byte* dest,int cap,void* def,void* used);
    static byte* Alloc(int bytes)
    {
        byte* p=(byte*)VirtualAlloc(null,(uint)bytes,0x3000,4);
        if(p==null) ExitProcess(8);
        return p;
    }
    // Pointers refer to read-only, zero-terminated literals in the frozen segment.
    static char* P(string s) { fixed(char* p=&s.first) return p; }
    static char* Buf(int chars=256) => (char*)Alloc(chars*2);
    static int Len(char* s) => s==null?0:lstrlenW(s);
    static bool Same(char* a,char* b,int fold=0) => a!=null && b!=null && CompareStringOrdinal(a,-1,b,-1,fold)==2;
    static bool Is(char* a,string b) => Same(a,P(b));
    static char* Cp(char* dest,char* src,int cap=256)
    {
        int i=0;
        if(src!=null) while(i+1<cap && src[i]!=0) { dest[i]=src[i]; i++; }
        dest[i]='\0';
        return dest;
    }
    static char* Add(char* d,char* s,int cap=256)
    {
        int n=Len(d);
        if(n<cap) Cp(d+n,s,cap-n);
        return d;
    }
    static char* Num(char* d,int v,int min=1,int cap=256)
    {
        char* tmp=stackalloc char[16];
        int i=15; tmp[i]='\0';
        do {tmp[--i]=(char)('0'+v%10);v/=10;min--;} while(v>0 || min>0);
        return Add(d,tmp+i,cap);
    }
    static void Clear(char* p,int count) {for(int i=0;i<count;i++)p[i]='\0';}
    static char* Clock(char* d,bool date=false)
    {
        ushort* t=stackalloc ushort[8]; GetLocalTime(t);
        *d='\0';
        if(date)
        {
            Num(d,t[0],4); Add(d,P("-")); Num(d,t[1],2); Add(d,P("-")); Num(d,t[3],2); Add(d,P("T"));
        }
        Num(d,t[4],2);Add(d,P(":"));Num(d,t[5],2);Add(d,P(":"));return Num(d,t[6],2);
    }
    static bool Valid(char* p,int limit)
    {
        if(p==null || *p==0)return false;
        for(int i=0;p[i]!=0;i++)if(i>=limit || p[i]<33 || p[i]>126)return false;
        return true;
    }
    static bool Argument(string wanted)
    {
        char* p=GetCommandLineW();
        bool quoted=false;
        while(*p!=0) { if(*p=='"')quoted=!quoted; if(!quoted && *p==' ')break; p++; }
        while(*p==' ')p++;
        return Is(p,wanted);
    }
    [System.Runtime.RuntimeExport("Start")]
    static void Start()
    {
        __security_init_cookie(); Empty();
        InitData();
        if(Argument("--self-test")) ExitProcess((uint)SelfTest());
        Run();
        ExitProcess(0);
    }
}