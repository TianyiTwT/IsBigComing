using System.Runtime.InteropServices;
unsafe static partial class App
{
    [DllImport("user32")] static extern nint DialogBoxParamW(nint mod,nint resource,nint parent,delegate* unmanaged<nint,int,nint,nint,nint> proc,nint data);
    [DllImport("user32")] static extern int EndDialog(nint h,nint result);
    [DllImport("user32")] static extern int SetDlgItemInt(nint h,int id,uint number,int signed);
    [DllImport("user32")] static extern uint GetDlgItemInt(nint h,int id,int* translated,int signed);
    [DllImport("user32")] static extern nint SendDlgItemMessageW(nint h,int id,int m,nint a,nint b);
    [DllImport("kernel32")] static extern uint GetPrivateProfileIntW(char* section,char* name,int fallback,char* file);
    [DllImport("kernel32")] static extern int WritePrivateProfileStringW(char* section,char* name,char* data,char* file);
    static int listUnit,probeUnit,probeEvery;
    static char* settingsPath;
    static bool configuring;
    static char* Unit(int u)=>P(u==0?"秒":u==1?"分钟":"小时");
    static ulong Delay(int n,int u)=>(ulong)n*(u==0?1000UL:u==1?60000UL:3600000UL);
    static ulong ListDelay()=>Delay(interval,listUnit);
    static ulong ProbeDelay()=>Delay(probeEvery,probeUnit);
    static void FormatTime(char* b,int n,int u){Num(b,n);Add(b,P(" "));Add(b,Unit(u));}
    static int Setting(string keyName,int d,int min,int max)
    {
        uint n=GetPrivateProfileIntW(P("Timing"),P(keyName),d,settingsPath);
        return n<min||n>max?d:(int)n;
    }
    static void ReadTimes()
    {
        interval=5;probeEvery=15;listUnit=probeUnit=1;
#if TEST
        settingsPath=null;
#else
        settingsPath=Buf(1024);
        uint n=GetEnvironmentVariableW(P("LOCALAPPDATA"),settingsPath,1024);
        if(n==0||n>950){*settingsPath='\0';return;}
        Add(settingsPath,P("\\ProWatchTiny\\settings.ini"),1024);
        interval=Setting("List",5,1,9999);listUnit=Setting("ListUnit",1,0,2);
        probeEvery=Setting("Probe",15,1,9999);probeUnit=Setting("ProbeUnit",1,0,2);
#endif
    }
    static bool WriteSetting(string keyName,int value)
    {
        char* v=stackalloc char[256];*v='\0';Num(v,value);
        return WritePrivateProfileStringW(P("Timing"),P(keyName),v,settingsPath)!=0;
    }
    static bool StoreTimes()
    {
        if(settingsPath==null || *settingsPath==0)return false;
        char* folder=stackalloc char[1024];Cp(folder,settingsPath,1024);
        int i=Len(folder);while(i>0 && folder[i]!='\\')i--;
        folder[i]='\0';CreateDirectoryW(folder,null);
        return WriteSetting("List",interval)&&WriteSetting("ListUnit",listUnit)
            &&WriteSetting("Probe",probeEvery)&&WriteSetting("ProbeUnit",probeUnit);
    }
    static void InitFields(nint h,int id,int number,int unit)
    {
        SendDlgItemMessageW(h,id,0xc5,4,0);SetDlgItemInt(h,id,(uint)number,0);
        for(int i=0;i<3;i++)SendDlgItemMessageW(h,id+1,0x143,0,(nint)Unit(i));
        SendDlgItemMessageW(h,id+1,0x14e,unit,0);
    }
    [UnmanagedCallersOnly]
    static nint TimesProc(nint h,int m,nint a,nint b)
    {
        if(m==0x110){InitFields(h,101,interval,listUnit);InitFields(h,103,probeEvery,probeUnit);return 1;}
        if(m==16 || (m==273 && (a&65535)==2)){EndDialog(h,0);return 1;}
        if(m!=273 || (a&65535)!=1)return 0;
        int list=(int)GetDlgItemInt(h,101,null,0),probe=(int)GetDlgItemInt(h,103,null,0);
        int lu=(int)SendDlgItemMessageW(h,102,0x147,0,0),pu=(int)SendDlgItemMessageW(h,104,0x147,0,0);
        if(list<1||list>9999||probe<1||probe>9999||lu<0||lu>2||pu<0||pu>2)
        {
            MessageBoxW(h,P("请为两项间隔分别输入 1 到 9999 的整数，并选择单位。"),P("检查间隔"),48);return 1;
        }
        bool alter=ProbeDelay()!=Delay(probe,pu);
        char* msg=stackalloc char[256];
        if(automatic && alter){
            Cp(msg,P("将按新间隔继续自动付费查询，每 "));FormatTime(msg,probe,pu);
            Add(msg,P(" 一轮，每轮 2 次请求，新指纹还会复核。确认修改？"));
            if(MessageBoxW(h,msg,P("后端指纹查询"),0x134)!=6)return 1;
        }
        ulong now=GetTickCount64();
        if(ListDelay()!=Delay(list,lu)){failures=0;nextCheck=now+Delay(list,lu);}
        if(alter)nextProbe=now+Delay(probe,pu);
        interval=list;listUnit=lu;probeEvery=probe;probeUnit=pu;
        Cp(msg,P("列表每 "));FormatTime(msg,list,lu);Add(msg,P("  ·  指纹每 "));FormatTime(msg,probe,pu);
        Log(msg);
#if !TEST
        if(!StoreTimes())Log(P("设置保存失败，间隔仅本次运行有效"));
#endif
        EndDialog(h,1);return 1;
    }
    static void Configure()
    {
        configuring=true;
        if(DialogBoxParamW(module,201,win,&TimesProc,0)==-1)Log(P("无法打开间隔设置"));
        configuring=false;Refresh();
    }
}