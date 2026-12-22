# Windows 补丁构建与验证

## 从 v1.1 生成两个发行包

使用 Python 3.9 或更高版本。在仓库根目录运行下面的命令，传入[原版 v1.1 ZIP](https://github.com/Know-Team/NITW_zh-Hans-CN_l10n/releases/tag/v1.1) 和尚不存在的输出目录。打包过程只使用 Python 标准库，不需要安装游戏。

```powershell
python -B tools/windows/package.py .\NITW_zh-Hans_l10n.v1.1.zip .\dist
```

完整包沿用 v1.1 的文件布局。增量包仅包含下表四个文件，覆盖到已安装 v1.1 的游戏目录后，结果与使用完整包一致。

| 文件 | 生成方式 |
| --- | --- |
| `Night in the Woods_Data/Managed/NightintheWoods.dll` | `fix_font.py` 从 v1.1 读取并修复字体模块，校验输入和输出摘要 |
| `Night in the Woods_Data/Managed/Assembly-CSharp.dll` | 使用仓库中的 `common/Assembly-CSharp.dll`，可按下文重建 |
| `说明.txt` | 更新安装及操作说明，从 README 取署名，保留早期贡献者和转载条款 |
| `更新日志.txt` | 将 `changes.txt` 加到旧版更新日志之前 |

## 两处程序修改

### 中文对话闪退

`MyFont.GetCharData` 在读取字形的宽、高和像素时，三次把地址转成 32 位整数再转回指针。在 64 位进程中，这可能丢失地址高位，导致访问无效内存。修复保留原有步长和分支位置，直接在原生宽度的地址上做加法。字库和对白内容保持原样。

### 标题菜单鼠标

`PersonalMenu.cs` 处理标题、选项和额外内容的鼠标输入。点击后消费当帧输入，避免同一次点击穿透到下一层菜单。调整分辨率或画质时，单击箭头立即应用，滚轮停止 0.3 秒或离开该行时应用。键盘和手柄继续走原输入流程。该功能不接管剧情、日记或小游戏。

## 可选的菜单 DLL 重建

在 64 位 Windows 上使用 PowerShell 7.4 或更高版本、.NET Framework 4.8 和 [Microsoft.NET.ILLink.Tasks 8.0.22](https://www.nuget.org/packages/Microsoft.NET.ILLink.Tasks/8.0.22) 包内的 `tools` 目录。脚本使用其中的两份 Mono.Cecil。请将 v1.1 补丁解压到独立目录，使用原始游戏的 Managed 目录提供 Unity 引用。下例中的路径按实际位置调整。

```powershell
./tools/windows/BuildMenu.ps1 -OriginalDll '.\v1.1\Night in the Woods_Data\Managed\Assembly-CSharp.dll' -ManagedDir '.\game\Night in the Woods_Data\Managed' -ILLinkTools '.\microsoft.net.illink.tasks.8.0.22\tools' -OutputDir '.\build'
Get-FileHash .\build\out\Assembly-CSharp.dll, .\common\Assembly-CSharp.dll
```

脚本先运行离线鼠标用例，再编译菜单代码并由 `Link.cs` 合入程序集。最后检查七处调用、成员访问、公开字段和程序集依赖。脚本只写入新的构建目录，测试程序不进入发行包。

## 游戏内复测

1. 在相同进度下到录像店与安格斯交谈，检查首句“嗨，梅。”、后续对白和选项。对比 v1.1 和新版时保持画面设置一致。
2. 用鼠标进入选项和额外内容，检查悬停、单击、右键返回和音量拖动。调整分辨率或画质后直接移开鼠标，检查最终选择是否生效。
3. 将鼠标停在菜单上，切换到键盘或手柄操作。检查选中项不会被静止的鼠标移回，进入剧情后鼠标不会代替角色操作。
