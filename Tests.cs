unsafe static partial class App
{
    const string Example="""{"object":"list","data":[{"id":"deepseek-flash","object":"model","owned_by":"deepseek","name":"DeepSeek-V4.1-Flash","context_window":1048576,"max_output_tokens":393216,"input_modalities":["text","image"],"output_modalities":["text"],"effort":{"supported_levels":["low","high","max"],"default_level":"high"},"api_capabilities":{"anthropic_messages":{"system_prompt_update":"in-history","tool_update":"addition-only"}},"client_metadata":{"deepseek-harness":{"badge":{"text":"1214","tone":"info"}}}},{"id":"deepseek-v4-pro","object":"model","owned_by":"deepseek","name":"DeepSeek-V4-Pro","context_window":1048576,"max_output_tokens":393216,"input_modalities":["text"],"output_modalities":["text"],"effort":{"supported_levels":["low","high","max"],"default_level":"high"},"api_capabilities":{"anthropic_messages":{"system_prompt_update":"leading-only","tool_update":"leading-only"}}}]}""";
    static bool ExampleParse(string s)=>Parse(Cp(raw,P(s),MaxBody));
    static int SelfTest()
    {
        if(!ExampleParse(Example)||Signals()!=0)return 1;
        if(!ExampleParse("{\"data\":[{\"id\":\"deepseek-pro\"}]}")||Signals()!=3)return 2;
        if(!Pro(P("DeepSeek-V4.1-Pro"))||!Pro(P("DeepSeek V4_1 Pro 2026-12-30"))||!Pro(P("deepseek-v4-1-pro-1214")))return 3;
        if(Pro(P("deepseek-v4.10-pro"))||Pro(P("V4.1-Pro-Preview"))||Pro(P("DeepSeek-V4-Pro")))return 4;
        if(ExampleParse("{\"data\":[1,]}")||ExampleParse("{\"x\":\"\\u00\"}")||ExampleParse("{}x"))return 5;
        if(!ExampleParse("{\"usage\":{\"prompt_tokens\":5,\"completion_tokens\":1},\"system_fingerprint\":\"a\\u0062c\",\"extra\":[-1.2e-4,null,true,false]}") ||
           !Is(Str(1,"system_fingerprint"),"abc") || Tokens(Field(1,"usage"),"prompt_tokens")!=5)return 6;
        if(Valid(P("a\r\nb"),128)||Valid(P(""),128)||!Valid(P("fp_123"),128))return 7;
        for(int i=1;i<=2;i++){
            int n=Payload(i,body);
            int k=MultiByteToWideChar(65001,8,body,n,raw,MaxBody);
            raw[k]='\0';
            if(!Parse(raw)||!Same(Str(1,"model"),Model(i))||Tokens(1,"max_tokens")!=1)return 8;
        }
        if(Payload(3,body)!=0)return 9;
        if(!ExampleParse("{\"data\":[{\"id\":\"deepseek-flash\",\"name\":\"new\"}]}")||Signals()!=6)return 10;
        if(!ExampleParse("{\"data\":[]}")||Signals()!=-1)return 11;
        InitMonitor();
        if(Novel(1,P("first")))return 12;
        Remember(1,P("first"));Remember(1,P("second"));
        if(!Novel(1,P("third"))||Novel(1,P("first"))||Novel(2,P("second"))||!Is(Last(1),"second"))return 13;
        for(int i=0;i<100;i++)Remember(2,P("same"));
        if(*Last(1)!=0 || !Is(Last(2),"same"))return 14;
        if(!ExampleParse("{\"data\":[{\"id\":\"deepseek-flash\",\"client_metadata\":{\"deepseek-harness\":{\"badge\":{\"text\":\"0101\"}}}},{\"id\":\"deepseek-v4-pro\",\"name\":\"DeepSeek V4.1 Pro\"}]}")||Signals()!=3)return 15;
        if(!ExampleParse("{\"data\":[{\"id\":\"deepseek-flash\",\"name\":\"DeepSeek-V4.1-Flash\",\"client_metadata\":{\"deepseek-harness\":{\"badge\":{\"text\":\"1214\"}}}},{\"id\":\"deepseek-v4-pro\",\"input_modalities\":[\"text\",\"image\"]}]}")||Signals()!=0)return 16;
        if(ExampleParse("{\"data\":[01]}")||ExampleParse("{\"data\":[1e+]}"))return 17;
        if(Delay(37,0)!=37000 || Delay(2,2)!=7200000 || Delay(9999,2)!=35996400000UL || Delay(15,1)!=900000)return 19;
        listUnit=0;interval=37;probeEvery=2;probeUnit=2;
        if(ListDelay()!=37000 || ProbeDelay()!=7200000)return 20;
        interval=1;
        if(ProbeDelay()!=7200000)return 21;
#if TEST
        if(!ProbeTests())return 18;
#endif
        return 0;
    }
#if TEST
    static int scenario,calls;
    static bool ProbeTests()
    {
        records=0;
        scenario=1;Probe(1);
        Result* r=results+1;
        if(!r->ok || r->novel || calls!=1)return false;
        Remember(1,r->value);
        scenario=2;calls=0;Probe(1);
        if(!r->ok || !r->novel || calls!=2 || r->input!=10)return false;
        Remember(1,r->value);
        scenario=1;calls=0;Probe(1);
        if(!r->ok || r->novel || calls!=1)return false;
        scenario=3;calls=0;Probe(1);
        if(r->ok || calls!=2 || !Is(Last(1),"b"))return false;
        return true;
    }
    static bool MockProbe()
    {
        calls++;
        if(scenario==1)return ExampleParse("{\"system_fingerprint\":\"a\"}");
        if(scenario==2)return ExampleParse("{\"system_fingerprint\":\"b\",\"usage\":{\"prompt_tokens\":5,\"completion_tokens\":1}}");
        return ExampleParse(calls==1?"{\"system_fingerprint\":\"c\"}":"{\"system_fingerprint\":\"d\"}");
    }
    static void Demo()
    {
        Cp(key,P("demo"));paused=false;
        Log(P("演示模式  ·  使用离线样例，未发送网络请求"));
        ExampleParse(Example);Clock(checkedAt);ApplyList(Signals());
        nextCheck=GetTickCount64()+300000;
    }
#endif
}