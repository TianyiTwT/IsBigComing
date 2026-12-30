unsafe static partial class App
{
    // Tokens are in preorder. 'end' skips a whole subtree, so nested metadata
    // never shadows a field on the root. All pointers expire at the next parse.
    struct Token { public char kind; public char* text; public int end; }
    const int MaxTokens=65536, MaxBody=1048576;
    static Token* tok;
    static char* pos;
    static int count;
    static bool Digit(char c)=>c>='0' && c<='9';
    static bool Ws(char c)=>c==' ' || c=='\r' || c=='\n' || c=='\t';
    static void Space(){while(Ws(*pos))pos++;}
    static bool Eat(char c){ if(*pos!=c)return false;pos++;return true; }
    static bool Literal(string s)
    {
        for(char* p=P(s);*p!=0;p++)if(!Eat(*p))return false;
        return true;
    }
    static bool Digits()
    {
        if(!Digit(*pos))return false;
        while(Digit(*pos))pos++;
        return true;
    }
    static bool Number()
    {
        Eat('-');
        if(!Eat('0') && !Digits())return false;
        if(Eat('.') && !Digits())return false;
        if(Eat('e') || Eat('E')){ if(!Eat('-'))Eat('+');return Digits(); }
        return true;
    }
    static bool Quoted()
    {
        char* w=++pos;
        while(*pos!='"')
        {
            if(*pos<32)return false;
            char c=*pos++;
            if(c=='\\')
            {
                c=*pos++;
                if(c=='u')
                {
                    int v=0;
                    for(int j=0;j<4;j++)
                    {
                        int x=*pos++;
                        if(x>='0' && x<='9')x-='0';
                        else if((x|32)>='a' && (x|32)<='f')x=(x|32)-'a'+10;
                        else return false;
                        v=v*16+x;
                    }
                    if(v==0)return false;
                    c=(char)v;
                }
                else if(c=='n')c='\n';
                else if(c=='r')c='\r';
                else if(c=='t')c='\t';
                else if(c=='b')c='\b';
                else if(c=='f')c='\f';
                else if(c!='"' && c!='\\' && c!='/')return false;
            }
            *w++=c;
        }
        pos++;*w='\0';return true;
    }
    static bool Value(int depth)
    {
        if(depth>48 || count>=MaxTokens)return false;
        Space();
        Token* t=tok+count++;
        char c=t->kind=*pos;
        t->text=pos;
        if(c=='{' || c=='[')
        {
            pos++;Space();
            char close=c=='{'?'}':']';
            if(!Eat(close))
            {
                do
                {
                    Space();
                    if(c=='{'){
                        if(*pos!='"' || !Value(depth+1))return false;
                        Space();if(!Eat(':'))return false;
                    }
                    if(!Value(depth+1))return false;
                    Space();
                }while(Eat(','));
                if(!Eat(close))return false;
            }
        }
        else if(c=='"'){ t->text++; if(!Quoted())return false; }
        else if(c=='t'){if(!Literal("true"))return false;}
        else if(c=='f'){if(!Literal("false"))return false;}
        else if(c=='n'){if(!Literal("null"))return false;}
        else if(!Number())return false;
        t->end=count;
        return true;
    }
    static bool Parse(char* s)
    {
        pos=s;count=1;
        if(!Value(0))return false;
        Space();
        return *pos==0 && tok[1].kind=='{';
    }
    static int Field(int obj,string key)
    {
        if(tok[obj].kind!='{')return 0;
        for(int i=obj+1;i<tok[obj].end;i=tok[i+1].end)
            if(Is(tok[i].text,key))return i+1;
        return 0;
    }
    static char* Str(int obj,string key)
    {
        int i=Field(obj,key);return tok[i].kind=='"'?tok[i].text:P("");
    }
    static int Tokens(int obj,string key)
    {
        int i=Field(obj,key);
        if(!Digit(tok[i].kind))return -1;
        char* p=tok[i].text; int v=0;
        while(Digit(*p)){if(v>10000000)return -1;v=v*10+*p++-'0';}
        return Ws(*p)||*p==','||*p=='}'?v:-1;
    }
    static bool Sep(char c)=>Ws(c)||c=='-'||c=='_';
    static bool Prefix(char** pp,string prefix)
    {
        char* a=*pp;
        for(char* b=P(prefix);*b!=0;b++,a++)if((*a|32)!=*b)return false;
        *pp=a;return true;
    }
    static bool Pro(char* s)
    {
        if(Prefix(&s,"deepseek"))while(Sep(*s))s++;
        if((*s|32)=='v')s++;
        if(*s++!='4'||(*s!='.' && *s!='-' && *s!='_')||*++s!='1')return false;
        s++;while(Sep(*s))s++;
        if(!Prefix(&s,"pro"))return false;
        if(*s==0)return true;
        if(!Sep(*s))return false;
        while(Sep(*s))s++;
        int n=Len(s);
        if(n!=4 && n!=8 && n!=10)return false;
        if(n==10 && (s[0]!='2'||s[1]!='0'))return false;
        for(int i=0;i<n;i++)
            if(n==10 && (i==4||i==7)?s[i]!='-':!Digit(s[i]))return false;
        return true;
    }
    const string Flash="deepseek-flash", Old="deepseek-v4-pro";
    static char* Model(int i)=>P(i==1?Flash:Old);
    static char* flashName,flashId,proName,proId,badge;
    static bool found;
    static int Signals()
    {
        int data=Field(1,"data");
        if(tok[data].kind!='[')return -1;
        flashName=flashId=proName=proId=badge=P("");
        found=false; int n=0;
        for(int i=data+1;i<tok[data].end;i=tok[i].end)
        {
            char* id=Str(i,"id"),name=Str(i,"name");
            if(*id==0)continue;
            n++;
            if(Same(id,P(Flash),1))
            {
                flashId=id;flashName=name;
                badge=Str(Field(Field(Field(i,"client_metadata"),"deepseek-harness"),"badge"),"text");
            }
            if(Same(id,P("deepseek-pro"),1)||Pro(id)||Pro(name))
            { found=true;proId=id;proName=name; }
            else if(!found && Same(id,P(Old),1)){proId=id;proName=name;}
        }
        if(n==0)return -1;
        return (found?1:0) | (!Is(badge,"1214")?2:0) |
            (*flashName!=0 && !Same(flashName,P("DeepSeek-V4.1-Flash"),1)?4:0);
    }
}