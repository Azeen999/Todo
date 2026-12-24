# Todo (v1.0)

一款轻量、精致的 Windows 原生桌面悬浮便签与待办工具（基于 .NET 10 / WPF 开发），支持屏幕边缘胶囊贴边收纳、鼠标悬停即时预览、柔和色系分类与自由倒计时提醒。

## ✨ 主要特性

- **边缘胶囊与类 macOS 最小化动画**：纸片可平滑缩放并飞向屏幕边缘收进胶囊，悬停即可预览，点击从胶囊位置反向弹出，不打扰桌面视线。
- **待办与笔记独立柔和配色 + 纯色圆点标签**：
  - 待办默认命名「待办」、笔记默认命名「笔记」，去除冗余数字后缀。
  - 待办 6 组温润色系（暖杏 / 青苔 / 雾蓝 / 浅藕 / 淡紫 / 柔陶）与笔记 6 组静谧色系（青瓷 / 靛蓝 / 橄榄 / 梅紫 / 晴空 / 银月）自动轮换区分，胶囊外圈强调色、勾选框与圆点标签色相完全统一。
  - 点击标题栏小圆点或右键菜单即可随时切换颜色。
- **纯净月牙白精简设置面板**：
  - 默认单列紧凑视图，仅展示高频核心项（常规 / 笔记与待办 / 视觉与文字）；一键开启「高级模式」可展开快捷键、工作区、插件与实验室等专业设置。
  - 每页右下角独立「恢复默认」，仅重置当前页面设置。
  - 内置开机自启动与桌面快捷方式一键管理。
- **自由提醒倒计时**：
  - 在设置与待办自定义提醒弹窗中，支持自由输入任意倒计时（小时 / 分钟）或指定具体时刻，待办行内实时显示剩余倒计时。
- **1–10 级精细字号与真实材质预览**：
  - 字体大小支持 1–10 数字档位自由调节（5 对应原「大」档）。
  - 皮肤选择器每一行直接渲染对应的真实材质效果（纸张 / 云母 / 亚克力 / 清透亚克力 / 硫酸纸 / Aero / 像素）。
- **连续管理体验**：在托盘或主胶囊列表中删除纸片时保持菜单打开并原地刷新，方便连续清理。
- **纯本地优先**：单文件绿色运行，数据保存在程序同目录 `data.json`。

## 🚀 构建与运行

需要 [.NET 10 SDK](https://dotnet.microsoft.com/)（Windows x64）：

```powershell
# 初始化子模块
git submodule update --init --recursive

# 发布自包含单文件 Todo.exe
dotnet publish .\PaperTodo.csproj `
  -c Release `
  -r win-x64 `
  --self-contained true `
  -o .\release `
  /p:PublishSingleFile=true `
  /p:IncludeNativeLibrariesForSelfExtract=true `
  /p:EnableCompressionInSingleFile=true
```

## 👤 Author

[Azeen999 (Azeen)](https://github.com/Azeen999)

## 📄 License & Attribution

本项目基于开源项目 **PaperTodo** 二次开发与深度精简优化，继续遵循原始非商业许可协议，完整条款请参阅 [LICENSE.md](LICENSE.md)。

> Required Notice: PaperTodo Copyright © 2026 snownico0722. PaperTodo is licensed under the PolyForm Noncommercial License 1.0.0 together with the PaperTodo Individual Professional Use Additional Permission 1.0, available in the original project LICENSE file at https://github.com/snownico0722/PaperTodo/blob/main/LICENSE.md. Original project: https://github.com/snownico0722/PaperTodo
