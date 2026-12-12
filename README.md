# TextlessTalk · 录音剪贴板
Windows x64 托盘录音工具，使用默认麦克风，默认保存本地 M4A 文件，不转写，不主动联网。自动粘贴附件时，接收软件可能立即上传文件。
## 交给 Agent 安装
把下面这段话发给能操作 Windows 的 Agent。
> 请按 https://github.com/whfssecaccount/TextlessTalk/blob/main/INSTALL.md 安装 TextlessTalk。先问我程序和录音分别放在哪个文件夹。装好后带我设置录音目录、绑定并测试快捷键，再告诉我怎样用它给 Codex 发录音。
## 手动安装
自己安装可直接下载 [Windows 便携版](https://github.com/whfssecaccount/TextlessTalk/releases/latest)，参照 [安装指南](INSTALL.md)。
## 在 Codex 中使用
本项目目前只验证过 **GPT-6.3 Astra** 直接听取录音。请在 Codex 里选择这个模型，并确认输入框里出现了音频附件。[OpenAI 的说明](https://openai.com/index/introducing-gpt-6-3-astra/)介绍了它的原生音频理解能力。其他模型或客户端请先确认是否能直接读取音频。录音、保存和复制本身不需要 AI 账号。
## 使用
1. 启动 TextlessTalk.exe（源码构建后位于 bin 目录）。首次使用默认 Ctrl + Alt + 空格，之后沿用已保存的快捷键。单按右 Alt 需松开后才触发。
2. 按一次开始，再按一次停止。也可右键托盘图标操作。录音时屏幕下方显示计时和实时输入电平，停止时立即隐藏。最长两分钟。设置与测试窗口打开时暂停录音快捷键。
3. 正常停止后，文件写入历史目录，同时替换剪贴板内容。停止录音时若有可识别的可写输入框，程序会在转换后复核焦点与剪贴板，仅尝试一次 Ctrl + V，不按回车。未检测到输入框、密码框或目标改变时只复制。应用是否接受文件由其自身决定，部分应用粘贴后可能直接上传。可手动粘贴到资源管理器或支持文件的聊天窗口。仅接受文本的软件无法粘贴。文件请保留到粘贴完成，系统 Win + V 历史不保证保存文件。
4. 双击托盘图标进入录音设置，可更改保存目录、绑定和测试按键、试听提示音。更改目录立即生效，旧文件仍在原处。默认位置是程序旁的 Recordings 文件夹。手动删除或替换程序目录之前请先移走录音。M4A 使用 AAC-LC、44.1 kHz 单声道，目标码率 96 kbps，每分钟约 0.72 MB，不自动清理。托盘菜单可打开录音历史，或重新复制本次运行中的上次录音。
5. 开始录音时会将默认多媒体输出设备上正在播放的其他应用会话降至原音量的 20%，结束或正常退出时恢复。录音中手动调整过的会话保留新值。新开始播放的会话不受影响。强制终止进程可能需要手动恢复音量。
## 构建和验证
使用 Windows x64 和 .NET Framework 4.8。M4A 需要带 AAC 编码器的 ffmpeg.exe，放在程序旁或加入 PATH。停止时先封装 WAV，再转换并解码验证，成功后清理本次临时 WAV。缺少 FFmpeg 或转换失败时保留并复制 WAV。运行 powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Test 构建和测试。程序运行时可加 -Stage 另行生成 TextlessTalk.next.exe。
常规测试不录音、不修改系统剪贴板。运行 bin\Tests.exe -Encode 可用合成音测试 M4A 转换。额外运行 bin\Tests.exe -Mic 会录制约两秒音频，测试音量调节、文件长度和输入峰值，最后删除测试音频。配置位于 HKCU\Software\TextlessTalk。
## 许可
MIT，见 LICENSE。
