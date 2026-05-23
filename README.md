# Antigravity 汉化与免 TUN 代理一键更新器

本仓库包含了针对 **Antigravity 客户端** 的中文汉化字典、免 TUN 代理劫持文件，以及专为一键部署它们而设计的 C# 原生更新器源码与工具。

---

## 📦 仓库内容

- **`Antigravity-Update-Tool.exe`**: 整合编译的一键部署可执行程序 (推荐双击直接使用)。
- **`updater.cs`**: 一键更新器的 C# 5 源代码，可通过 Windows 自带的 `csc.exe` 重新编译。
- **`version.dll`**: DLL 劫持代理核心库。
- **`config.json`**: 免 TUN 代理的配置白名单 (已加入新版 `language_server.exe` 进程适配)。
- **`translations_patch.json`**: 中文汉化映射词典。
- **`localization_engine_template.js`**: 客户端内部汉化加载引擎模板。

---

## 🚀 如何使用 (仅需双击)

当您的 Antigravity 客户端升级、或者汉化与代理失效时：
1. 直接双击运行 **`Antigravity-Update-Tool.exe`**。
2. 工具会自动关闭正在运行的客户端及残留的语言服务器进程、释放文件锁、备份原 `app.asar` 文件，并快速释放全新的汉化补丁和免 TUN 代理文件。
3. 随后，它会自动重新拉起应用，您的界面汉化与免 TUN 代理即可瞬间恢复正常！

*(注：请确保以管理员身份运行此工具)*
