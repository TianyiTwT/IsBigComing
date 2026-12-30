using System.Runtime.InteropServices;
unsafe static partial class App
{
    const int W=736,H=692, TrayMsg=0x8011,RestoreMsg=0x8012;
    const uint Style=0x02ca0000; // clip children, caption, system menu and minimize
    const string Caption="大的来了吗  ·  DeepSeek 监测", ClassName="ProWatchTiny.1";
    static nint win,module,icon;
#if !TEST
    static nint mutex;
#endif
    static nint* ctl;
    static int dpi,taskbar,frame;
    static bool tray,editing;
    static int S(int x)=>(x*dpi+48)/96;

    static void Log(char* text)
    {
        char* line=stackalloc char[256];Clock(line);Add(line,P("      "));Add(line,text);
        nint list=ctl[10];
        if(SendMessageW(list,0x18b,0,0)>=60)SendMessageW(list,0x182,59,0);
        SendMessageW(list,0x181,0,(nint)line);SendMessageW(list,0x197,0,0);
    }
    static bool Icon(int op,char* text=null)
    {
        // x64 NOTIFYICONDATAW, including the 8-byte alignment after cbSize.
        byte* data=stackalloc byte[976];
        *(int*)data=976;*(nint*)(data+8)=win;*(int*)(data+16)=1;
        *(int*)(data+20)=text==null?7:16;*(int*)(data+24)=TrayMsg;
        *(nint*)(data+32)=icon;Cp((char*)(data+40),P(Caption),128);
        if(text!=null){
            Cp((char*)(data+304),text);Cp((char*)(data+820),P("大的来了吗"),64);*(int*)(data+948)=1;
        }
        return Shell_NotifyIconW(op,data)!=0;
    }
    static bool Notify(char* text)
    {
        if(tray && Icon(1,text))return true;
        Show();MessageBoxW(win,text,P(Caption),64);return true;
    }
    static void Show(){ShowWindow(win,9);SetForegroundWindow(win);}
    static void Menu()
    {
        nint m=CreatePopupMenu();int x,y;

        {
            int* pt=stackalloc int[2];GetCursorPos(pt);x=pt[0];y=pt[1];
            AppendMenuW(m,0,11,P("打开面板"));AppendMenuW(m,0,3,P(paused?"恢复监测":"暂停监测"));
            AppendMenuW(m,0x800,0,null);AppendMenuW(m,0,8,P("退出程序"));
        }
        SetForegroundWindow(win);
        int id=TrackPopupMenu(m,0x122,x,y,0,win,null);DestroyMenu(m);
        if(id>0)Command(id);
    }
    static void Place(int id,int x,int y,int w,int h)
    {
        SetWindowPos(ctl[id],0,S(x),S(y),S(w),S(h),20);
        SendMessageW(ctl[id],0x30,fonts[id==10?1:0],1);
    }
    static void Layout()
    {
        MakeFonts();
        Place(1,510,343,80,34);Place(2,599,343,99,34);
        Place(3,501,410,94,36);Place(4,604,410,110,36);
        Place(5,22,638,96,34);Place(6,434,638,88,34);
        Place(7,530,638,88,34);Place(8,626,638,88,34);
        Place(9,198,641,222,28);Place(10,40,475,659,131);
        SendMessageW(ctl[10],0x1a0,0,S(26));
    }
    static void Controls()
    {
        ctl=(nint*)Alloc(12*sizeof(nint));
        for(int i=1;i<=10;i++){
            uint style=i==9?0x400100a0u:i==10?0x50210100u:0x5001000bu;
            ctl[i]=CreateWindowExW(0,P(i==9?"EDIT":i==10?"LISTBOX":"BUTTON"),P(""),style,
                0,0,1,1,win,i,module,null);
            if(ctl[i]==0)ExitProcess(20+(uint)i);
        }
        SendMessageW(ctl[9],0xc5,510,0);
        SendMessageW(ctl[9],0x1501,1,(nint)P("仅本次运行有效"));
        Layout();
    }
    static void Label(int id,string text,bool enabled=true)
    {
        SetWindowTextW(ctl[id],P(text));EnableWindow(ctl[id],enabled?1:0);InvalidateRect(ctl[id],null,0);
    }
    static void Refresh()
    {
        bool idle=mode==0;
        Label(1,mode==2?"查询中…":"测一次",idle);
        Label(2,automatic?"自动  ·  开":"自动  ·  关",automatic||idle);
        Label(3,paused?"恢复监测":"暂停监测");
        Label(4,mode==1?"检查中…":"立即检查",idle);
        Label(5,"间隔设置");
        Label(6,editing?"应用密钥":"API Key",idle);Label(7,editing?"取消":"测试通知");Label(8,"退出程序");
        ShowWindow(ctl[9],editing?5:0);
        InvalidateRect(win,null,0);
    }
    static void Edit(bool on)
    {
        editing=on;
        SetWindowTextW(ctl[9],P(""));
        Refresh();
        if(on)SetFocus(ctl[9]);
    }
    static void Command(int id)
    {
        if(id==8){DestroyWindow(win);return;}
        if(id==11){Show();return;}
        if(id==7){
            if(editing)Edit(false);
            else {Notify(P("通知测试成功，小鲸鱼正在值班。"));Log(P("已请求发送测试通知"));}
        }
        if(id==3){paused=!paused;Log(P(paused?"自动监测已暂停":"自动监测已恢复"));}
        if(id==5){Configure();return;}
        if(id==2 && automatic){automatic=false;Log(P("自动指纹查询已关闭"));Refresh();return;}
        if(mode!=0){Refresh();return;}
        if(id==6 && editing)
        {
            char* temp=stackalloc char[512];GetWindowTextW(ctl[9],temp,512);
            if(!Valid(temp,510)){Clear(temp,512);Log(P("请输入有效 API Key，不能包含空格"));SetFocus(ctl[9]);return;}
            Clear(key,512);Cp(key,temp,512);Clear(temp,512);Edit(false);
            automatic=false;failures=0;Begin(1);return;
        }
        if(id==6 || ((id==4||id==1||id==2) && (*key==0||editing))){if(!editing)Edit(true);else SetFocus(ctl[9]);return;}
        if(id==4)Begin(1);
        if(id==1||id==2)
        {
            if(id==2 && paused){MessageBoxW(win,P("请先恢复监测，再开启自动查询。"),P(Caption),64);return;}
            char* prompt=stackalloc char[256];
            if(id==2){
                Cp(prompt,P("立即查询，之后每 "));FormatTime(prompt,probeEvery,probeUnit);
                Add(prompt,P(" 一轮。每轮分别调用 Flash 和 V4 Pro，按量计费。新指纹会额外复核一次。是否开启？"));
            }else Cp(prompt,P("本轮将分别调用 Flash 和 V4 Pro，按量计费。新指纹会额外复核一次。继续吗？"));
            if(MessageBoxW(win,prompt,P("后端指纹查询"),0x124)!=6)return;
            if(mode!=0)return;
            if(id==2)automatic=true;
            Begin(2);
        }
        Refresh();
    }
    static Rect SizeFor(int scale,Rect area)
    {
        dpi=scale;
        Rect r;
        do{
            r.x=r.y=0;r.r=S(W);r.b=S(H);
            AdjustWindowRectExForDpi(&r,Style,0,0,scale);
            if((r.b-r.y<=area.b-area.y && r.r-r.x<=area.r-area.x)||dpi<=65)break;
            dpi-=2;
        }while(true);
        r.r-=r.x;r.b-=r.y;return r;
    }
    [UnmanagedCallersOnly]
    static nint Proc(nint h,int m,nint a,nint b)
    {
        if(m==2){if(tray)Icon(2);PostQuitMessage(0);return 0;}
        if(ctl==null)return DefWindowProcW(h,m,a,b);
        if(m==0x14)return 1;
        if(m==15){Paint(h,0);return 0;}
        if(m==0x318){Paint(h,a);return 0;}
        if(m==43){Button((DrawItem*)b);return 1;}
        if(m==0x134){SetTextColor(a,Color(Ink));SetBkColor(a,Color(White));return GetStockObject(0);}
        if(m==0x111){if((a>>16)==0)Command((int)a&65535);return 0;}
        if(m==16){if(tray)ShowWindow(h,0);else DestroyWindow(h);return 0;}
        if(m==RestoreMsg){Show();return 0;}
        if(m==Done){Complete((int)a);return 0;}
        if(m==TrayMsg){
            if(b==0x202 || b==0x405)Show();
            if(b==0x205)Menu();
            return 0;
        }
        if(m==taskbar && m!=0){tray=Icon(0);return 0;}
        if(m==0x113){
            Tick();
            if(IsWindowVisible(h)!=0 && IsIconic(h)==0){
                frame=(frame+1)%1200;
                Rect r=Box(20,16,696,144);InvalidateRect(h,&r,0);
                if(frame%5==0){r=Box(20,397,470,56);InvalidateRect(h,&r,0);}
            }
            return 0;
        }
        if(m==0x2e0){
            Rect* p=(Rect*)b;Rect area;SystemParametersInfoW(48,0,&area,0);
            Rect sz=SizeFor((int)a&65535,area);
            SetWindowPos(h,0,p->x,p->y,sz.r,sz.b,20);Layout();Refresh();return 0;
        }
        return DefWindowProcW(h,m,a,b);
    }
    static void Run()
    {
        InitMonitor();
#if !TEST
        mutex=CreateMutexW(null,0,P("Local\\ProWatchTiny.1"));
        if(mutex!=0 && GetLastError()==183){
            nint existing=FindWindowW(P(ClassName),null);
            if(existing!=0)PostMessageW(existing,RestoreMsg,0,0);
            return;
        }
        LoadHistory();
        uint n=GetEnvironmentVariableW(P("DEEPSEEK_API_KEY"),key,512);
        if(n>=511 || !Valid(key,510))Clear(key,512);
#endif
        UpdateFingerprints();
        module=GetModuleHandleW(null);
        icon=LoadImageW(module,1,1,16,16,0x8000);
        WC wc=default;wc.size=sizeof(WC);wc.proc=&Proc;wc.mod=module;
        wc.name=P(ClassName);wc.cursor=LoadCursorW(0,32512);wc.small=icon;
        wc.icon=LoadImageW(module,1,1,32,32,0x8000);
        if(RegisterClassExW(&wc)==0)ExitProcess(11);
        Rect area;SystemParametersInfoW(48,0,&area,0);
        Rect size=SizeFor(GetDpiForSystem(),area);
        win=CreateWindowExW(0,wc.name,P(Caption),Style,(area.r+area.x-size.r)/2,(area.b+area.y-size.b)/2,
            size.r,size.b,0,0,module,null);
        if(win==0)ExitProcess(12);
        Controls();
        taskbar=RegisterWindowMessageW(P("TaskbarCreated"));
        tray=Icon(0);
        if(!tray)Log(P("托盘不可用，关闭窗口将退出程序"));
        if(diskError)Log(P("历史记录读取失败"));
#if TEST
        Demo();
#else
        if(*key==0){Log(P("请在下方输入 API Key，密钥仅在本次运行中使用"));Edit(true);}
        else{
            char* msg=stackalloc char[256];Cp(msg,P("监测已启动，每 "));FormatTime(msg,interval,listUnit);
            Add(msg,P(" 检查一次"));Log(msg);Begin(1);
        }
#endif
        Refresh();ShowWindow(win,5);SetTimer(win,1,200,0);
        if(editing)SetFocus(ctl[9]);
        byte* packet=stackalloc byte[64];
        while(GetMessageW(packet,0,0,0)>0)
        {
            if(editing && *(int*)(packet+8)==0x100 && *(nint*)packet==ctl[9]){
                int k=*(int*)(packet+16);
                if(k==13 || k==27){Command(k==13?6:7);continue;}
            }
            if(IsDialogMessageW(win,packet)==0){TranslateMessage(packet);DispatchMessageW(packet);}
        }
        Clear(key,512);
    }
}