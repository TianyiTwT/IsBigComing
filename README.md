# IsBigComing · 大的来了吗

一只住在 Windows 托盘里的小鲸鱼，帮你盯着 DeepSeek 模型列表。它会检查 Flash 徽标和展示名的变化，发现目标 Pro 版本时发出通知。还可以手动或定时查询后端指纹。

**[下载 Windows x64 单文件程序](https://github.com/TianyiTwT/IsBigComing/releases/latest/download/IsBigComing.exe)** · [发布记录与校验值](https://github.com/TianyiTwT/IsBigComing/releases)

v0.1.0 的 EXE 为 82 KiB（83,968 字节）。用 C# 和 NativeAOT 编译，界面由 Win32 和 GDI 绘制，网络请求使用 WinHTTP。无需另装 .NET，双击即可启动。使用 Windows 10 1703 或更新版本的桌面 API。

![离线快照演示，图中状态不代表当前模型版本](docs/dashboard.png)

## 快速开始

1. 下载上面的 EXE 并启动。已有 `DEEPSEEK_API_KEY` 环境变量时，程序会自动查询模型列表。也可以在窗口底部输入密钥。
2. 点击左下角的「间隔设置」，为模型列表和后端指纹分别选择间隔。下图以 37 秒和 2 小时为例。
3. **后端指纹会调用付费接口。** 默认关闭，仅在手动确认后发起。只想看模型列表时可以一直关着。

![两个任务的独立间隔设置](docs/intervals.png)

## 使用

- 启动时读取进程环境变量 DEEPSEEK_API_KEY，有效时立即查询模型列表。没有密钥时在底部输入并按回车或单击“应用密钥”。只接受 1–510 个可见 ASCII 字符。程序不保存密钥。若密钥只在某个终端中设置，请从那个终端启动程序。
- “间隔设置”中可分别填写列表和指纹间隔，支持 1–9999 的整数以及秒、分钟、小时。默认 5 分钟和 15 分钟。修改数值后从保存时重新计时，未改动的任务保持原计划。正在请求的任务以完成时刻为准。列表失败后间隔逐步加倍，最多加倍 6 次，超过 60 分钟的自定义间隔不会缩短。
- 列表和指纹请求串行执行，手动检查不受暂停影响。暂停会阻止后续自动查询，已经发出的请求仍会完成。恢复后若任务已到期，会立即执行。程序停止或系统睡眠期间不会查询。
- “测一次”和“自动 · 关”都需要确认。指纹请求会按 API 费率计费。开启自动查询会立即执行一轮，随后按设定间隔执行。每轮对 deepseek-flash、deepseek-v4-pro 各发一条内容为 1 的消息，关闭思考，最多输出 1 个 token。首次建立基线，未见过的指纹会在 1.5 秒后对相应模型追加一次请求复核。两次一致才记录并提醒，已知轮换不重复提醒。显示的用量来自响应，失败请求的用量可能未计入。每次启动自动指纹查询都关闭。秒级间隔可能产生大量付费请求。
- 关闭窗口收到托盘，左击托盘图标恢复，右击显示菜单。“退出程序”完全退出。托盘不可用时关闭窗口直接退出。通知横幅由 Windows 通知设置决定。
- 数据位于 %LOCALAPPDATA%\ProWatchTiny。settings.ini 只保存两个数值和单位，fingerprints.tsv 追加记录本地时间、模型 ID 和指纹，读取最近 100 条。检查日志仅在内存保留 60 条。原版历史不自动导入。

## 判定与局限

通过 WinHTTP 访问 https://api.deepseek.com/models 与 /chat/completions，使用系统证书校验并禁止重定向。模型列表只读取 data 下各条目的 id、name 和 client_metadata.deepseek-harness.badge.text。以 DeepSeek-V4.1-Flash 和 1214 为基线，识别 deepseek-pro 以及 V4.1 Pro 的正式命名和日期后缀。Flash 缺失或徽标缺失时提示未知。模型名称、徽标和后端指纹均不能独立证明模型权重变化。

Tiny 针对当前两个模型卡片设计，同时存在多个目标 Pro 时仅显示最后一个匹配项。去重缓存保留最近 128 个列表信号。JSON 响应上限为列表 1 MiB、指纹 128 KiB，深度 48，最多 65535 个词法单元，拒绝含 NUL 的字符串。不提供原版的 --once 命令行接口。使用自定义极简核心类型和非托管指针，不适合作为通用 .NET 项目模板。

## 从源码构建

使用 PowerShell 7、Windows x64、.NET 10 SDK、Visual Studio 的 C++ x64 生成工具和 Windows SDK。编译器包固定为 runtime.win-x64.Microsoft.DotNet.ILCompiler 10.0.14，缺失时尝试通过 NuGet 还原。只分发 bin\Whale.exe。

```powershell
.\build.ps1
$p = Start-Process .\bin\Whale.exe -ArgumentList '--self-test' -WindowStyle Hidden -Wait -PassThru
$p.ExitCode
```

退出码 0 表示离线自测通过。用 .\build.ps1 -TestBuild 可构建独立的离线演示版，使用原版快照和模拟指纹，不访问网络，--self-test 会额外覆盖指纹复核。演示版和正式版共用输出路径，完成后再执行 .\build.ps1 生成正式版。

- Core.cs 与 App.cs 提供编译器需要的类型、入口和有界字符串操作。Roslyn 使用 /nostdlib，NativeAOT 生成 x64 对象，再由 MSVC 链接系统导入库和安全 cookie 初始化代码。没有 CLR 和 GC，GC 切换钩子链接至空函数。应用逻辑全部使用 C#。
- Win32.cs、Window.cs、Draw.cs、Whale.cs 和 Timing.cs 负责消息循环、GDI 双缓冲、托盘、界面和调度设置。app.rc 包含图标、对话框和清单。
- Network.cs、Json.cs、Monitor.cs、History.cs 负责网络、解析、状态机和历史记录。Tests.cs 包含离线样例与断言。

## 验证范围

本机验证了 x64 构建、离线自测、原版快照、模拟指纹复核、窗口与托盘恢复、手动输入和环境变量两种虚拟密钥路径、官方 HTTPS 鉴权失败、间隔设置跨启动保存。未用真实凭据验证成功响应，未执行计费请求，未验证所有显示缩放比例或 Windows 通知横幅。