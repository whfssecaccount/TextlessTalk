# TextlessTalk 安装指南 · 给 Windows Agent
## 1. 先问用户
一次问清两个位置，已经指定的路径直接使用。
> 你希望把 TextlessTalk 装到哪个文件夹？录音历史想存到哪里？建议分开存放，方便日后升级时保留录音。
确认两个绝对路径及写入权限。检查是否已有实例或旧版，不要打断正在进行的录音。
## 2. 检查环境
目标为 Windows x64 桌面和 .NET Framework 4.8。无需 Python、Node.js 或模型密钥。
在程序目录和 PATH 中查找 ffmpeg.exe，优先复用本机版本。用 `ffmpeg -hide_banner -h encoder=aac` 确认列出 AAC 编码器。便携包不含 FFmpeg。若用户需要 M4A 但本机缺少编码器，请告知来源及位置，按用户许可从 [FFmpeg 的 Windows 下载入口](https://ffmpeg.org/download.html#build-windows) 获取可信构建，放在 TextlessTalk.exe 旁。也可直接使用 WAV，详见 [构建和验证](README.md#构建和验证)。
## 3. 安装便携版
从 [官方发布页](https://github.com/whfssecaccount/TextlessTalk/releases/latest) 获取同一版本的 TextlessTalk.exe 和 SHA256SUMS.txt。以下 PowerShell 示例只用于新装，先将第一行换成用户选定的实际路径。
```powershell
$dir = '在此填写用户选定的程序目录'
$ErrorActionPreference = 'Stop'
if (![IO.Path]::IsPathRooted($dir)) { throw '需要绝对路径' }
New-Item -ItemType Directory -Path $dir -Force | Out-Null
$exe = Join-Path $dir 'TextlessTalk.exe'
if (Test-Path -LiteralPath $exe) { throw '已有程序，请按升级流程处理' }
$release = Invoke-RestMethod 'https://api.github.com/repos/whfssecaccount/TextlessTalk/releases/latest'
$base = "https://github.com/whfssecaccount/TextlessTalk/releases/download/$($release.tag_name)"
$sum = (Invoke-WebRequest -UseBasicParsing "$base/SHA256SUMS.txt").Content
if ($sum -is [byte[]]) { $sum = [Text.Encoding]::ASCII.GetString($sum) }
if ($sum.Trim() -notmatch '^([0-9a-f]{64})\s+TextlessTalk\.exe$') { throw '校验清单格式异常' }
$expected = $Matches[1]
Invoke-WebRequest -UseBasicParsing "$base/TextlessTalk.exe" -OutFile $exe
if ((Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash -ne $expected) { throw '文件校验失败' }
Start-Process -FilePath $exe -ArgumentList '--settings'
```
校验失败时停止，不要运行文件。便携版没有代码签名，遇到安全提示请让用户判断，勿关闭系统防护。也可按 [源码构建说明](README.md#构建和验证) 生成程序。
## 4. 带用户完成首次设置
1. 在「录音设置」里点「更改目录」，选好第 1 步确认的录音目录，再点「打开录音历史」核对位置。更改立即生效，取消按钮不会撤销目录更改。
2. 问用户想用什么快捷键。推荐单按右 Alt，可以直接点「用右 Alt」。也可以点击按键框后按指定组合键。若输入法占用右 Alt，可改用 F8。
3. 点「保存并测试」或「测试绑定」，让用户按一次并松开。确认绿色成功提示和计数增加，再点「完成并退出设置」。测试页面不会录音。双击托盘图标可以重新设置。
4. 告诉用户程序目录、实际录音目录、生效按键，讲解 [日常操作](README.md#使用) 和 [Codex 的模型选择](README.md#在-codex-中使用)。提醒用户选择 GPT-6.3 Astra，并说明某些软件会在粘贴附件时直接上传。
## 5. 验收和交接
请用户在桌面空白处录一句不含隐私的短句。按一次快捷键，看到录音条和输入电平后说话，再按一次停止。检查历史目录是否出现新文件，录音条是否隐藏。未经用户许可，不要替用户打开麦克风、读取历史录音或上传测试文件。
用户想在 Codex 中测试时，请用户选好目标会话与模型，聚焦输入框，再录音。先检查是否已有附件，缺少时手动按 Ctrl + V 或选择历史文件。不要替用户发送消息。分别报告快捷键、录音和附件粘贴三个环节的实际验证结果。
## 升级或卸载
右键托盘图标退出。升级时将新版下载到独立目录，按第 3 步校验后只替换 TextlessTalk.exe。卸载前告知历史与配置位置，不要默认删除录音、共享的 FFmpeg 或用户配置。
