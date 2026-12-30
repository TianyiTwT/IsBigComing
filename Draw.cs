unsafe static partial class App
{
    const int Bg=0xf1f5fc,White=0xffffff,Ink=0x10264c,Muted=0x566e91,Blue=0x245cf3,Line=0xdbe5f5;
    static nint* fonts;
    static nint dc;
    static int Color(int rgb)=>((rgb&255)<<16)|(rgb&0xff00)|((rgb>>16)&255);
    static Rect Box(int x,int y,int w,int h)
    {
        Rect r;r.x=S(x);r.y=S(y);r.r=S(x+w);r.b=S(y+h);return r;
    }
    static void MakeFonts()
    {
        if(fonts==null)fonts=(nint*)Alloc(64);
        for(int i=0;i<7;i++){
            if(fonts[i]!=0)DeleteObject(fonts[i]);
            int sz=i==0?14:i==1?13:i==2?16:i==3?20:i==4?31:i==5?13:12;
            fonts[i]=CreateFontW(-S(sz),0,0,0,i>=2&&i<=4?700:400,0,0,0,1,0,0,5,0,
                P(i==5?"Consolas":"Microsoft YaHei UI"));
        }
    }
    static void Fill(int x,int y,int w,int h,int color)
    {
        Rect r=Box(x,y,w,h);
        SetDCBrushColor(dc,Color(color));FillRect(dc,&r,GetStockObject(18));
    }
    static void Round(int x,int y,int w,int h,int radius,int color)
    {
        SetDCBrushColor(dc,Color(color));
        RoundRect(dc,S(x),S(y),S(x+w)+1,S(y+h)+1,S(2*radius),S(2*radius));
    }
    static void Card(int x,int y,int w,int h,int r=16)
    {
        Round(x,y,w,h,r,Line);Round(x+1,y+1,w-2,h-2,r-1,White);
    }
    static void Text(int x,int y,int w,int h,char* s,int font,int color,int align=0)
    {
        Rect r=Box(x,y,w,h);SelectObject(dc,fonts[font]);SetTextColor(dc,Color(color));
        DrawTextW(dc,s,-1,&r,0x8824|align);
    }
    static void Setup(nint context)
    {
        dc=context;
        SelectObject(dc,GetStockObject(8));SelectObject(dc,GetStockObject(18));SetBkMode(dc,1);
    }
    static void Button(DrawItem* b)
    {
        nint prev=dc;Setup(b->dc);
        int id=b->id,w=(b->rect.r*96+dpi/2)/dpi,h=(b->rect.b*96+dpi/2)/dpi;
        bool down=(b->state&1)!=0,off=(b->state&4)!=0,solid=id==4||(id==2 && automatic)||(id==6 && editing);
        int bg=id<=2?White:Bg;
        Fill(0,0,w+1,h+1,bg);
        if(solid)Round(0,0,w-1,h-1,9,off?0x91ade9:down?0x1744be:Blue);
        else if(id<=5 || down){
            Round(0,0,w-1,h-1,9,Line);
            Round(1,1,w-3,h-3,8,down?0xe1ebff:White);
        }
        char* label=stackalloc char[64];GetWindowTextW(b->window,label,64);
        Text(0,down?1:0,w,h,label,0,solid?White:off?Muted:id==1?Blue:Ink,1);
        if((b->state&16)!=0 && (b->state&512)==0){Rect r=Box(4,4,w-8,h-8);DrawFocusRect(dc,&r);}
        dc=prev;
    }
    static int Blend(int a,int b,int i,int n)
    {
        int c=0;
        for(int j=0;j<=16;j+=8)c|=((((a>>j)&255)*(n-i)+((b>>j)&255)*i)/n)<<j;
        return c;
    }
    static int Wave(int i)
    {
        int q=i%24;return q<12?q-6:18-q;
    }
    static void Sky()
    {
        nint clip=CreateRoundRectRgn(S(22),S(18),S(714)+1,S(158)+1,S(36),S(36));
        SelectClipRgn(dc,clip);DeleteObject(clip);
        for(int x=0;x<692;x+=4)Fill(22+x,18,4,140,Blend(0x10234b,0x1d53ac,x,692));
        uint seed=1214;
        for(int i=0;i<61;i++){
            seed=seed*1664525+1013904223;int x=367+(int)((seed>>16)%347);
            seed=seed*1664525+1013904223;int y=20+(int)((seed>>16)%103);
            int c=Blend(0x548cdc,0xe2f7ff,Wave(frame+i*7)+6,12);
            Fill(x,y,i%7==0?3:1,1,c);
            if(i%12==0){Fill(x-4,y,10,2,c);Fill(x,y-4,2,10,c);}
        }
        for(int j=-7;j<=7;j++)
            for(int i=-7;i<=7;i++)
                if(i*i+j*j<=56 && (i-4)*(i-4)+(j+3)*(j+3)>48)
                    Fill(612+i*3,55+j*3,3,3,0xffe4ac);
        for(int i=0;i<81;i++)
        {
            int h=18+Wave(i+frame/2);
            int n=i<24?i:24;
            Fill(394+4*i,158-h,4,h,Blend(0x173d80,0x2866c3,n,24));
            if(i%7<4)Fill(394+4*i,158-h,4,2,Blend(0x173d80,0x4c93e8,n,24));
        }
        char* whale=P(Whale);
        int top=30+Wave(frame)/2;
        for(int y=0;y<21;y++)
            for(int x=0;x<35;x++)
            {
                char c=whale[y*35+x];if(c==' ')continue;
                int color=c=='b'?0x38acff:c=='c'?0x80ecff:c=='n'?0x102445:
                    c=='w'?0xf2fdff:c=='p'?0xff9ba9:c=='a'?0x2385eb:0x0c407f;
                Fill(464+5*x,top+5*y,5,5,color);
            }
        SelectClipRgn(dc,0);
        Round(48,46,8,8,4,failed?0xffad80:paused||editing||*key==0?0xffd884:0x57ebbf);
        Text(64,37,310,25,P(mode==1?"正在查询   /   DeepSeek 模型监测":
            paused?"已暂停   /   DeepSeek 模型监测":editing||*key==0?"等待密钥   /   DeepSeek 模型监测":
            failed?"等待重试   /   DeepSeek 模型监测":"监测中   /   DeepSeek 模型监测"),1,0xb6dcff);
        Text(46,64,402,47,title,4,White);
        Text(48,112,399,25,summary,1,0xe0eeff);
    }
    static void ModelCard(bool pro)
    {
        int x=pro?376:22,idx=pro?3:0,c=pro?0x7347dd:Blue;
        Card(x,172,338,140);
        Round(x+20,193,10,10,5,c);
        Text(x+39,184,124,28,P(pro?"Pro":"Flash"),2,Ink);
        char* tag=stackalloc char[256];
        if(!ready)Cp(tag,P("待检查"));
        else if(pro)Cp(tag,P(found?"新版本":*Cell(4)==0?"未返回":"原有版本"));
        else Add(Cp(tag,P("徽标  ")),Cell(6));
        Round(x+215,186,104,24,8,pro?0xf1edff:0xeaf3ff);
        Text(x+217,186,100,24,tag,1,c,1);
        Text(x+19,214,300,33,Cell(idx),3,Ink);
        Text(x+20,249,300,22,Cell(idx+1),5,Muted);
        Text(x+20,274,300,22,Cell(idx+2),5,Blue);
    }
    static void Dashboard()
    {
        Fill(0,0,W,H,Bg);
        Sky();ModelCard(false);ModelCard(true);
        Card(22,326,692,68);
        Text(40,335,450,24,P("后端指纹  ·  按量计费"),0,Ink);
        Text(40,360,456,23,usage,1,Muted);
        Text(22,404,320,25,P("检查记录"),2,Ink);
        char* status=stackalloc char[256];
        Cp(status,P("上次成功  "));Add(status,*checkedAt==0?P("—"):checkedAt);
        Add(status,P("     ·     "));
        if(paused || editing || *key==0 || mode!=0)Add(status,P(paused?"自动检查已暂停":editing||*key==0?"等待输入密钥":"查询中…"));
        else {
            Add(status,P("下次检查  "));
            ulong now=GetTickCount64();int left=nextCheck>now?(int)((nextCheck-now+999)/1000):0;
            if(left>=3600){Num(status,left/3600,2);Add(status,P(":"));}
            Num(status,left/60%60,2);Add(status,P(":"));Num(status,left%60,2);
        }
        Text(22,430,470,22,status,1,Muted);
        Card(22,462,692,158);
        if(editing){
            Text(132,638,57,34,P("API Key"),1,Muted);
            Card(187,637,243,36,8);
        }else{
            Cp(status,P("列表  "));FormatTime(status,interval,listUnit);
            Add(status,P("    /    指纹  "));FormatTime(status,probeEvery,probeUnit);
            Text(132,638,298,34,status,1,Muted);
        }
    }
    static void Paint(nint h,nint target)
    {
        byte* ps=stackalloc byte[96];
        nint dest=target!=0?target:BeginPaint(h,ps);
        nint buffer=CreateCompatibleDC(dest);
        nint bitmap=CreateCompatibleBitmap(dest,S(W),S(H));
        nint old=SelectObject(buffer,bitmap);
        Setup(buffer);Dashboard();
        BitBlt(dest,0,0,S(W),S(H),buffer,0,0,0x00cc0020);
        SelectObject(buffer,old);DeleteObject(bitmap);DeleteDC(buffer);
        if(target==0)EndPaint(h,ps);
    }
}