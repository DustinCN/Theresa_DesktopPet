# 特蕾西娅桌宠

一只以《明日方舟》特蕾西娅为原型的 Windows 桌宠。她会眨眼、挥手、慢慢散步，也会抱着爱心睡觉。试着把她举高，在她落到任务栏之前接住她。

**[下载 Windows 版](https://github.com/DustinCN/Theresa_DesktopPet/releases/latest/download/Theresa_DesktopPet.exe)**　·　[版本说明](https://github.com/DustinCN/Theresa_DesktopPet/releases/latest)

<p align="center">
  <img src="assets/arc-preview.png" width="284" alt="环绕特蕾西娅的五个圆形按钮">
  <img src="assets/landing-preview.png" width="268" alt="从高处摔坐后晕乎乎的特蕾西娅">
  <img src="assets/chat-preview.png" width="246" alt="和特蕾西娅聊聊巴别塔的白花">
</p>

## 快速开始

下载 **Theresa_DesktopPet.exe**，双击即可运行。首次启动时，她会在主屏幕右下角向你挥手。无需安装，默认离线运行，开机自启动默认关闭。更新前请先从系统托盘退出旧版。

右键点她，五个按钮会围着她展开。屏幕空间充足时，正上方是「聊天」，右下角是[设置](assets/settings-preview.png)。再右键点她或按 Esc 就能收起菜单。

开关菜单时，她会留在原位。贴近任务栏时，按钮会沿头顶和两侧排成[上方圆弧](assets/menu-bottom.png)。靠近屏幕上沿时，圆弧会翻到下方。到了屏幕角落，按钮会沿着有空间的一侧排列。下落途中打开菜单时，她会悬停，收起后继续下落。

## 互动方式

| 操作 | 效果 |
| --- | --- |
| 点一下头发或脸 | 摸摸头。她会举起小拳头、吐舌头，还会冒出爱心。点击时不会弹起 |
| 点一下衣服或鞋子 | 和她说句话 |
| 按住左键拖动 | 把她放到喜欢的位置，也可以跨显示器拖动。散步中拖动会让她停下 |
| 在她身上或菜单按钮上滚动滚轮 | 大小可调至 60%～160%，菜单同步缩放。空间特别小时，按钮会缩小一些以免重叠。点设置里的百分比可恢复 100% |
| 右键 → 设置 → 开机自启动 | 开启后，每次登录当前 Windows 账号时自动运行桌宠。关掉开关即可取消 |
| 右键 → 重力 | 默认关闭。打开后松手会加速下落，落到当前屏幕工作区的底边。低处轻落，高处会摔坐、揉头、起身。下落时按住她可以接住 |
| 右键 → 散步 | 以 8 帧小步循环沿屏幕走动。再次点击「停下」回到陪伴模式 |
| 右键 → 聊天 | 输入文字后按 Enter 发送，Shift + Enter 换行，Esc 关闭 |
| 单击睡着的她 | 叫醒她，让她回到陪伴模式 |
| 右键单击托盘图标 | 显示桌宠菜单，可以隐藏、显示或退出 |

**如果找不到她，或开启了鼠标穿透**，双击系统托盘里的头像，或再打开一次 EXE。已有的桌宠会恢复显示和交互，不会重复启动。托盘图标有时会收在任务栏的上箭头里。

## 两种聊天方式

**剧情对话** 开箱即用。她会根据关键词和前一句话挑选预设台词，适合问候、聊近况和剧情。试试「还记得那片白花吗？」再问「后来呢？」。预设话题有限，遇到陌生问题可能无法准确回应。

**本地 AI** 支持自由提问和连续对话。点「本地 AI」→「下载并启用」才会开始下载。每台电脑单独选择，无需注册账号或填写密钥。

- 首次联网下载约 2.5 GB，包括 [llama.cpp 的 Windows x64 CPU 运行组件](https://github.com/ggml-org/llama.cpp/releases/tag/b13435)和 [Qwen3 4B Instruct 2507 的 Q4_K_M 量化模型](https://huggingface.co/unsloth/Qwen3-4B-Instruct-2507-GGUF)。支持暂停、续传和 SHA-256 校验。若下载失败，请检查 GitHub 和 Hugging Face 的访问情况及剩余磁盘空间。
- 需要 x64 Windows，建议至少 8 GB 内存，预留 3 GB 可用磁盘空间。首次提问需要等待模型载入，速度取决于 CPU。生成的回答可能偏离剧情。
- 模型下载完成后可以离线聊天。桌宠只把对话发给这台电脑上的本地推理进程。两种模式共用当前窗口的对话，关闭窗口会清空会话并结束推理进程。聊天记录不写入磁盘。
- 如需移除模型及下载缓存，退出桌宠后删除 `%LOCALAPPDATA%\TheresaDesktopPet\AI` 目录即可。

### 角色设定与剧情参考

这个非官方同人项目把聊天设定成一次想象中的重逢。特蕾西娅会称呼你为「博士」，从身边的事情聊起，偶尔打趣，谈到艰难的选择也会表达自己的立场。对话设计参考《巴别塔》的 [BB-4「悠长的旅途」](https://arknights.nideriji.top/events/babel/stages/bb-4_end)和 [BB-10「再见，再见」](https://arknights.nideriji.top/events/babel/stages/bb-10_beg)。后者涉及重要剧透。预设台词和 AI 角色设定可在 [Dialogue.cs](src/Dialogue.cs) 中查看。

## 文件与设置

- Windows 10 / 11，使用 .NET Framework 4.8 或更高版本。立绘、图标和菜单都已嵌入 EXE，单独复制这个文件即可运行。
- 开启自启动会在当前账号的启动文件夹创建 `特蕾西娅桌宠.lnk`，关闭时会移除这个快捷方式。若移动或重命名 EXE，请在新位置关闭再开启一次。卸载前可先关掉开关，或按 Win + R 输入 `shell:startup` 查看快捷方式。
- 位置、大小、置顶和重力选项保存在 `%LOCALAPPDATA%\TheresaDesktopPet\settings.txt`。退出桌宠后删除这个文件即可重置。鼠标穿透仅在本次运行中生效。
- 四张透明图集已嵌入桌宠，详见[美术素材与生成提示词](assets/README.md)。

## 重新构建

如果下载的是源代码，解压后在包含 `build.ps1` 的目录打开 PowerShell。先从菜单退出正在运行的桌宠，再使用系统自带的 .NET Framework C# 编译器构建并运行。

```powershell
./build.ps1
./特蕾西娅.exe
```

运行 `./build.ps1 -Test` 可检查角色动作、重力、聊天、菜单缩放、屏幕边界、鼠标穿透和设置恢复。测试会短暂显示桌宠窗口及菜单，使用临时设置文件。自启动测试使用 `build/` 下的临时文件夹，不修改 Windows 启动项。渲染预览保存在 `build/`，下载测试使用模拟数据。
