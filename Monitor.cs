using System.Runtime.InteropServices;
unsafe static partial class App
{
    [DllImport("kernel32")] static extern nint CreateThread(void* sa,nuint stack,delegate* unmanaged<void*,uint> proc,void* arg,int flags,uint* id);
    [DllImport("user32")] static extern int PostMessageW(nint w,int msg,nint wp,nint lp);
    const int Done=0x8010;
    static char* key,title,summary,display,usage,seen,checkedAt;
    static int mode,interval,failures,seenCount;
    static bool paused,automatic,ready,changed,failed;
    static ulong nextCheck,nextProbe;
    static char* Cell(int i)=>display+256*i;
    static void InitMonitor()
    {
        key=Buf(512);display=Buf(7*256);title=Buf();summary=Buf();usage=Buf();checkedAt=Buf();
        history=Buf(100*130);seen=Buf(128*256);
        results=(Result*)Alloc(3*sizeof(Result));
        for(int i=1;i<=2;i++){results[i].value=Buf();results[i].message=Buf();}
        ReadTimes();
        Cp(title,P("等待第一次检查"));Cp(summary,P("输入 API Key 后即可开始监测"));
        Cp(usage,P("每轮请求两个模型，各最多输出 1 个 token"));
        Cp(Cell(0),P("Flash"));Cp(Cell(1),Model(1));Cp(Cell(3),P("V4 Pro"));Cp(Cell(4),Model(2));
    }
    static void UpdateFingerprints()
    {
        for(int i=1;i<=2;i++)Cp(Cell(i==1?2:5),*Last(i)==0?P("尚未采集指纹"):Last(i));
    }
    static bool Seen(char* s)
    {
        for(int i=0;i<seenCount && i<128;i++)if(Same(seen+256*i,s))return true;
        return false;
    }
    static void ApplyList(int flags)
    {
        ready=true;changed=flags!=0;
        Cp(Cell(0),*flashName==0?(*flashId==0?P("列表未返回"):flashId):flashName);
        Cp(Cell(1),flashId);Cp(Cell(6),*badge==0?P("未知"):badge);
        Cp(Cell(3),*proName==0?(*proId==0?P("列表未返回"):proId):proName);Cp(Cell(4),proId);
        Cp(title,P(found?"大的来了！":changed?"Flash 有变化":"大的还没来"));
        if(!changed)
        {
            Cp(summary,P("Flash 仍是 1214，暂未发现 deepseek-pro 或 V4.1 Pro。"));
            Log(P("Flash 1214  ·  暂无新 Pro"));return;
        }
        char* signals=stackalloc char[768];char* alert=stackalloc char[256];
        *alert=*summary='\0';int fresh=0;
        for(int i=0;i<3;i++)
        {
            if((flags&(1<<i))==0)continue;
            char* e=signals+256*i;
            if(i==0){Cp(e,P("发现 "));Add(e,proId);Add(e,P("  "));Add(e,proName);}
            if(i==1){
                if(*flashId==0)Cp(e,P("Flash 缺失，版本未知"));
                else if(*badge==0)Cp(e,P("Flash 徽标缺失，版本未知"));
                else Add(Cp(e,P("Flash 徽标变化  1214 → ")),badge);
            }
            if(i==2)Add(Cp(e,P("Flash 名称变化  ")),flashName);
            Log(e);
            if(*summary!=0)Add(summary,P("  ·  "));
            Add(summary,e);
            if(!Seen(e)){
                if(*alert!=0)Add(alert,P("\n"));
                Add(alert,e);fresh|=1<<i;
            }
        }
        if(fresh!=0 && Notify(alert))
            for(int i=0;i<3;i++)if((fresh&(1<<i))!=0)Cp(seen+256*(seenCount++%128),signals+256*i);
    }
    struct Result { public char* value; public char* message; public int input,output; public bool novel,ok; }
    static Result* results;
    static bool ReadProbe(int id,Result* r)
    {
#if TEST
        if(!MockProbe())return false;
#else
        if(!Fetch(id))return false;
#endif
        char* v=Str(1,"system_fingerprint");
        if(!Valid(v,128)){Cp(error,P("未返回有效指纹"));return false;}
        int u=Field(1,"usage");
        r->input=Tokens(u,"prompt_tokens");r->output=Tokens(u,"completion_tokens");
        Cp(r->value,v);
        return true;
    }
    static void Probe(int id)
    {
        Result* r=results+id;
        r->ok=r->novel=false;
        if(!ReadProbe(id,r)){Cp(r->message,error);return;}
        if(Novel(id,r->value))
        {
            char* first=stackalloc char[256];Cp(first,r->value);
            int a=r->input,b=r->output;
            Sleep(1500);
            if(!ReadProbe(id,r)){Cp(r->message,P("复核请求失败，保留原指纹"));return;}
            if(!Same(first,r->value)){Cp(r->message,P("复核结果不一致，保留原指纹"));return;}
            r->input=a<0||r->input<0?-1:a+r->input;
            r->output=b<0||r->output<0?-1:b+r->output;
            r->novel=true;
        }
        r->ok=true;
        Cp(r->message,P(r->novel?"确认新指纹":*Last(id)==0?"建立指纹基线":Same(Last(id),r->value)?"指纹未变":"切换到已知指纹"));
    }
    // At most one job owns the shared token arena. Only the UI commits results.
    [UnmanagedCallersOnly]
    static uint Work(void* arg)
    {
        int flags=-1;
        if(arg==null)
        {
#if TEST
            if(ExampleParse(Example)){
#else
            if(Fetch(0)){
#endif
                flags=Signals();
                if(flags<0)Cp(error,P("未收到有效模型列表"));
            }
        }
        else {Probe(1);Probe(2);}
        Clear(jobKey,512);
        PostMessageW(win,Done,flags,0);
        return 0;
    }
    static void Begin(int kind)
    {
        if(mode!=0 || *key==0)return;
        mode=kind;Cp(jobKey,key,512);
        nint thread=CreateThread(null,0,&Work,(void*)(kind-1),0,null);
        if(thread==0){Clear(jobKey,512);Cp(error,P("无法创建工作线程"));mode=0;Log(error);paused=true;}
        else CloseHandle(thread);
        Refresh();
    }
    static void ApplyProbe()
    {
        char* msg=stackalloc char[256];char* alert=stackalloc char[256];
        *alert=*usage='\0';
        for(int id=1;id<=2;id++)
        {
            Result* r=results+id;
            Cp(msg,P(id==1?"Flash  ·  ":"V4 Pro  ·  "));Add(msg,r->message);
            if(r->ok)
            {
                Save(id,r->value);
                if(r->novel){Add(alert,msg);Add(alert,P("\n"));}
            }
            if(id==2)Add(usage,P("     "));
            Add(usage,P(id==1?"Flash  ":"Pro  "));
            if(!r->ok)Add(usage,P("失败"));
            else if(r->input<0||r->output<0)Add(usage,P("用量未知"));
            else {Num(usage,r->input);Add(usage,P(" 入 / "));Num(usage,r->output);Add(usage,P(" 出"));}
            Log(msg);
        }
        UpdateFingerprints();
        if(diskError)Log(P("指纹记录写入失败，本次仅保留在内存"));
        if(*alert!=0)Notify(alert);
    }
    static void Complete(int flags)
    {
        if(mode==1)
        {
            failed=flags<0;
            if(failed)
            {
                if(failures<6)failures++;
                Cp(title,P("暂时无法检查"));Cp(summary,error);Log(error);
            }
            else{failures=0;Clock(checkedAt);ApplyList(flags);}
            ulong delay=ListDelay();
            // Never let the failure backoff shorten a user-selected long interval.
            if(failed && delay<3600000){
                delay<<=failures;
                if(delay>3600000)delay=3600000;
            }
            nextCheck=GetTickCount64()+delay;
        }
        else if(mode==2){ApplyProbe();nextProbe=GetTickCount64()+ProbeDelay();}
        mode=0;Refresh();
    }
    static void Tick()
    {
        ulong now=GetTickCount64();
        if(!configuring && mode==0 && !paused && *key!=0)
        {
            if(now>=nextCheck)Begin(1);
            else if(automatic && now>=nextProbe)Begin(2);
        }
    }
}