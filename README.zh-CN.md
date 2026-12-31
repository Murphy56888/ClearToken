# Clear Token · Windows 桌面 AI 用量监控工具

在一个悬浮小窗中查看 **Claude Code、OpenAI Codex 和 WorkBuddy** 的 Token 消耗、费用估算和任务状态。支持查看 Codex 的 5 小时和每周剩余额度，无需安装 CC Switch。

[Windows x64 免安装版](https://github.com/Murphy56888/ClearToken/releases/download/v2.1/ClearToken-2.1.exe) · [SHA-256](https://github.com/Murphy56888/ClearToken/releases/download/v2.1/SHA256SUMS) · [版本说明](https://github.com/Murphy56888/ClearToken/releases/tag/v2.1) · [English](README.md) · [MIT](LICENSE)

![任务运行状态演示](docs/activity.gif)

![主界面、小窗与右键菜单，使用演示数据](docs/preview-zh.jpg)

## 切换界面语言

默认跟随 Windows 显示语言，没有对应翻译时使用英语。右键小窗，点击地球图标旁的「语言」，选择后立即生效，下次启动会记住选择。

支持简体中文、繁體中文、English、日本語、한국어、Español、Français、Deutsch 和 Português (Brasil)。日期和数字格式随区域调整。可选币种为美元和人民币，汇率输入框接受小数点和小数逗号，单价 CSV 使用小数点。

## 开始使用

1. 先右键退出旧版。如果旧版设置了登录启动，先在旧版关闭，再在新版按需开启。
2. 将 EXE 放在固定目录，双击运行。程序使用 Windows 自带的 WPF 组件，目标环境为 Windows 10 / 11 x64 和 .NET Framework 4.8。程序未经代码签名，可比对校验值或从源码编译。
3. 悬停展开，点标题栏保持展开，拖动标题栏移动，按 Esc 收起。右键设置置顶、玻璃效果、任务动画、额度查询和汇率。
4. 明细可以在「模型 / 应用 / 会话」与「费用 / Token」之间自由切换。悬停数值查看详情，悬停底部更新时间查看各应用本月记录和异常数。

## 数据口径

每 30 秒检查一次本地日志，按电脑本地时间统计本月和最近 7 天。只重新解析有变化的文件。日志格式变化、历史记录被清理或仅存于云端时，统计可能不完整。普通网页聊天和未在本地写入相应用量的桌面对话不在统计范围。

| 来源 | 默认目录（相对用户目录） | 处理方式 |
| --- | --- | --- |
| WorkBuddy | `.workbuddy/projects` | 读取逐次调用数据，排除会话累计值 |
| Claude Code | `.claude/projects` | 按助手消息 ID 去重，区分输入、输出和缓存读写 |
| Codex | `.codex/sessions`、`.codex/archived_sessions` | 优先计算累计值增量，缺少累计值时使用单次记录 |

支持绝对路径形式的 `CLAUDE_CONFIG_DIR` 与 `CODEX_HOME`。会话按应用与本地会话标识分组，只显示应用名和当天首次调用时间。图标动画根据本机进程、窗口控件及任务状态等信号判断，可能有延迟或误判。WorkBuddy 的任务状态可从其本地数据库只读获取。

<img src="docs/sessions-zh.jpg" alt="会话视图演示" width="350">

### 费用怎么算

金额为按参考单价换算的用量估值，实际扣费请以服务商账单为准。订阅、优惠、分层计价和不同代理的价格都可能影响结果。星号表示金额仅覆盖能计价的调用。缺少模型单价或无法拆分缓存的记录仍计入请求次数和 Token 总量。缓存命中率只用已知拆分的输入计算。整天都无法计价时，折线图会留空。

右键选「模型单价 → 编辑 CSV」即可更改本地价格。按完整模型名覆盖内置价，单位为美元 / 百万 Token，列顺序为模型、普通输入、输出、缓存读取、缓存写入。以 UTF-8 保存，下次刷新将重新计算当前统计期。以下为格式示例。

```csv
model,input,output,cache_read,cache_write
example-model,2,10,0.2,2.5
```

### 额度与隐私

- 用量统计在本机完成。程序逐行扫描可能包含对话的文件，提取统计所需的元数据。不会另存或上传对话正文。缓存仅在内存中，设置和自定义单价保存在 `%LOCALAPPDATA%\ClearToken`。
- 默认开启「查询 GPT 额度」。约每 3 分钟调用本机通过签名校验的官方 Codex 客户端，由它使用已有登录状态联网查询 5 小时与每周剩余额度。Clear Token 不读取登录密钥。右键可关闭此项。
- 查询失败时，只显示 15 分钟内且仍有效的本地额度快照，标注来源和时间。快照属于写入日志时的账号，切换账号后请以官方结果为准。缺少有效数据时显示横线。账号额度与本机日志覆盖范围可能不同。

## 本地构建

在项目根目录使用 Windows PowerShell。测试命令使用合成日志，测试输出位于 src/test，正式程序位于 src/dist。

```powershell
.\src\build.ps1
.\src\build.ps1 -Test
.\src\test\Check.exe --local
Get-FileHash .\downloads\ClearToken-2.1.exe -Algorithm SHA256
```

源码采用 MIT 许可证。第三方名称和标识归各自权利人所有，项目独立开发。
