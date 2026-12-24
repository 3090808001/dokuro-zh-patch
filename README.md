# 骷髅王子（Dokuro）简体中文汉化 + 键位调整 + 1080p 补丁

面向 Steam 版 **Dokuro（骷髅王子）**（Unity 4.2.1f4）的补丁生成器：给游戏加上
**简体中文文本 + 中文字体图集**、**更适合键盘的默认键位**、**游戏内可自定义键位的界面**，
并把窗口模式分辨率改成 **1920×1080**。

> 本仓库**不包含任何游戏原始文件或修改后的游戏二进制**（版权归 Game Arts / GungHo 所有）。
> 脚本只在你**自己合法拥有的游戏副本**上生成并写入补丁文件，供个人使用。
> 游戏中的「操作方法」插图为原版美术，未改动（仍是旧键位图）。

![中文标题界面](docs/screenshots/k_t0.png)
![键位设置界面](docs/screenshots/k_ui4.png)

## 补丁内容

| 项目 | 说明 |
|---|---|
| 简体中文 | `LocalizeText` 中 316 条英文字符串替换为简体中文（实际替换 315 条，1 条为无需翻译项） |
| 中文字体 | 原版为静态位图字体 `FOT-NewCinemaAStd-D`（无简体字形）。重排为 1024×1024 图集，用微软雅黑渲染 459 个新字形（含界面用字与半角空格），字形度量与原版字号（19px em，基线 17.72px）对齐 |
| 默认键位 | 移动 **W/A/S/D**、跳跃 **空格**、攻击/互动 **Q**、拿道具/抱公主 **F**、变身（骷髅/王子）**Tab**、暂停 **Esc**、屏幕粉笔输入 **鼠标左键** |
| 游戏内键位设置 | 暂停菜单（Esc）右下角 **?** 进入「键位设置」：点一行后按新键即可改键，冲突自动互换；「恢复默认」「返回」；保存在 `_mod\keymap.cfg` |
| 1080p | 窗口模式默认分辨率 960×544 → 1920×1080 |

## 使用方法

### 方式一：直接下载 Release 安装（推荐，最省事）

1. 打开 [Releases](https://github.com/3090808001/dokuro-zh-patch/releases)，下载最新 `dokuro-zh-patch-v1.0.0.zip`。
2. 把压缩包**完整解压到游戏根目录**（与 `main.exe` 同一层），会多出 `_mod\` 文件夹和 `使用说明.txt`。
3. 双击运行 `_mod\安装汉化补丁.bat`（首次安装会自动把 3 个原版文件备份到 `_mod\backup_original\`）。
4. 运行 `main.exe` 开始游戏。

还原原版：双击 `_mod\恢复原版.bat`。若备份丢失，可在 Steam 中“验证游戏文件的完整性”。

> Release 中的 `_mod\patched\` 是构建好的修改版游戏文件（`Assembly-CSharp.dll`、`DokuroKeys.dll`、`mainData`、`sharedassets0.assets`），仅供个人自用；仓库正文不包含这些文件，想自己生成请看方式二。

### 方式二：从源码重建并安装（自备工具链）

- Windows 10/11，Steam 正版 Dokuro（未打补丁；若已打过本补丁，先运行 `_mod\恢复原版.bat`）
- .NET Framework 4.x（Windows 自带 `csc.exe`；键位界面库用 3.5 的 `csc.exe`，缺失时自动回退）
- Python 3 + `pillow` `numpy`：`python -m pip install pillow numpy`
- 系统自带 **微软雅黑**（`C:\Windows\Fonts\msyh.ttc`）

### 一键构建并安装

```powershell
cd <本仓库目录>
powershell -ExecutionPolicy Bypass -File scripts\build_patch.ps1 -GameDir "F:\SteamLibrary\steamapps\common\Dokuro"
```

或直接双击 `scripts\build_patch.bat`（默认会猜测游戏目录，位于 `<游戏目录>\_mod\repo\` 下时自动识别；也可以把游戏目录作为参数传入）。

脚本会依次：校验原版文件 → 备份到 `_mod\backup_original\` → 编译工具 → 打 1080p/中文文本/键位/键位界面补丁 → 重建字体图集 → 生成 `_mod\patched\` → 安装到 `main_Data\`。

- 只生成不安装：加 `-NoInstall`，之后运行 `_mod\安装汉化补丁.bat`。
- 还原原版：运行 `_mod\恢复原版.bat`（删除 `DokuroKeys.dll` 并恢复 3 个原版文件）。

### 键位设置界面

进入游戏（任意关卡）→ 按 **Esc** 暂停 → 点右下角 **?** → 打开「键位设置」：

- 点击某一行（如「跳跃」）→ 行尾显示「请按下新按键…」→ 按任意键即修改并保存（Esc 取消本次改键）
- 若新键已被其他行占用，两行自动互换（例如把「向左移动」改为 D，则「向右移动」变为 A）
- 「恢复默认」还原全部默认键位；「返回」或再按 **Esc** 关闭界面回到暂停菜单
- 配置文件：`<游戏目录>\_mod\keymap.cfg`（`名称=虚拟键码`，可随时删除以恢复默认）
- 「屏幕粉笔输入」固定为鼠标左键，不可修改

可修改项：向左/向右/向上/向下移动、跳跃、攻击/互动、拿道具/抱公主、变身（骷髅/王子）、暂停。

## 已验证（参考构建）

- 标题界面、关卡选择、暂停菜单、声音设置、确认对话框、键位设置界面中文显示正常（无缺字/乱码）
- 键位界面：打开、改键保存、冲突互换、恢复默认、Esc/返回关闭、重启后读取 `keymap.cfg` 均正常
- 改键后游戏内实际生效：跳跃（H）、移动（A/D）实测有效；攻击动画、按键映射路径正常
- 恢复原版 / 安装补丁脚本均可用
- 说明：1-1 开局尝试 Tab 变身未触发（原版 `/` 同样未触发，应为关卡流程条件所致，映射路径与原版一致）；原版「操作方法」插图仍是旧键位（见下）

## 已知限制

- 暂停菜单里的「操作方法」页是**烘焙在图片里的原版美术**（旧键位示意图）。文字标签已被汉化，但键帽图案仍是原版；实际生效键位以「键位设置」界面和 `keymap.cfg` 为准。
- 本补丁只覆盖简体中文（对应游戏语言选项中的第 1 项），不会破坏其他语言分支。
- 字体使用系统自带微软雅黑离线渲染为位图，不随仓库分发字体文件；换字体可改 `tools/build_font.py` 顶部 `YH` 与 `EM`。
- 参考构建产物的大小（用于核对构建结果）：
  - `Assembly-CSharp.dll` 889,856 字节　SHA256 `F402D92D2F3E41FBB85878A76BE7A8902F1857D162D29035378F964D52524EE1`
  - `DokuroKeys.dll` 14,848 字节　SHA256 `AE4038E8715EAB98007B965B38A971984D047DB816F1AB09EAF3FBAA18047DD4`
  - `mainData` 24,352 字节　SHA256 `33C32857D21C80EC97BD12CFE38CA2426EDC24078C7D7B2D9DA803F516784EC8`
  - `sharedassets0.assets` 5,800,528 字节　SHA256 `356EC275D02B3F758AE008329105F1575E386190725D47EA8FC1DC462CE798DF`
  - （`DokuroKeys.dll` 每次重新编译程序集 MVID 不同，哈希可能变化，功能等价）

## 仓库结构

```
scripts/
  build_patch.ps1        一键构建并安装（主入口）
  build_patch.bat        双击包装
  安装汉化补丁.bat / 恢复原版.bat   构建后复制到 <游戏目录>\_mod\ 使用
  release/               Release 压缩包使用的安装/还原脚本与使用说明.txt
src/
  DokuroKeys/DokuroKeys.cs   键位设置界面（IMGUI）+ 输入映射 Hub（C# 3，.NET 3.5）
  InjectKeysUI.cs            Mono.Cecil 注入器：注入 Hub.Open / 改写 Ui_Pause::updateKey / 拦截 zzz 输入
  PatchKeys.cs               修改 mainData 中 InputManager 默认键位（保持节大小不变）
  PatchResolution.cs         修改 aaa::Awake 中 960×544 → 1920×1080
  PatchText.cs               替换 LocalizeText::.cctor 中英文（lang 0）字符串
  ExtractText.cs / ParseInput.cs   提取文本/解析 InputManager 的辅助工具
  lib/Mono.Cecil.dll         开源库（MIT），用于 IL 注入
tools/
  build_font.py              读取原版字体与图集 → 用微软雅黑渲染新增字形 → 重排图集并重写 sharedassets0.assets
  extra_chars.txt            界面用到的额外字符（合并进字形集合）
translations/
  translation_zh.tsv         简体中文译文（316 行：字段名 \t 行号 \t 文本）
docs/screenshots/            实机截图
```

## 版权与许可

- 本仓库的脚本与 C# 源码以 **MIT License** 发布（见 [LICENSE](LICENSE)）。
- 译文、游戏资源、商标、角色等归原作者及发行方（Game Arts / GungHo / Steam）所有；本仓库不包含、也不分发游戏本体或修改后的游戏文件。
- `src/lib/Mono.Cecil.dll` 为第三方开源库，许可见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。
- 仅供个人学习与自用；请支持正版。
