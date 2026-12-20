<p align="center">
  <img src="res/HutaoLogo/HutaoRepoBanner2.png" alt="Snap Hutao Remastered Banner"/>
</p>

<h1 align="center">Snap Hutao Remastered</h1>

> [!WARNING]
> **个人自用修改分支 / Personal-use fork — 不保证可用，请勿当作发行版**
>
> 本分支（`refactor/pure-launcher`）是**个人自用改造**，不是上游的官方发行版，也不打算作为发行物分发。
>
> - **本分支的全部代码改动由 AI 生成**（DeepSeek Harness / `deepseek-flash`），只做过静态检查和有限的手工冒烟验证，**没有经过完整人工审查**。
> - **不保证可用性、正确性、安全性或数据完整性**，按「现状」提供，使用风险自负；遇到问题请自行备份数据目录与 `Userdata.db`。
> - 不要用它替代上游正式版本，也不要把这里的构建产物当作正式发行物传播。
> - 上游的 MIT 许可证与版权声明保留（见 [`LICENSE`](LICENSE)，每个文件头的 DGP Studio 声明未改动）。
>
> This branch is a **personal, AI-generated fork**. Every change in it was produced by an AI coding
> agent (DeepSeek Harness / `deepseek-flash`) and was only statically checked plus smoke tested by
> hand — it has **not** been reviewed end to end by a human. **No warranty of usability, correctness,
> safety or data integrity.** Do not ship it as a release build or redistribute its binaries as an
> official artifact. The upstream MIT license and copyright headers are kept.
>
> 该分支已移除：项目服务器、游戏进程注入、遥测、注册表写入、插件系统与远程更新通道；以及 AI 助手/账号洞察、成就、角色面板、养成计算、背包、Wiki、点亮/日历、BetterGI 与 Starward 联动。只保留米哈游/HoYoLAB API 交互与抽卡分析。元数据 git 仓库与静态资源地址改为在 `launcher.json` 中配置。详见 [`docs/decapitation.md`](docs/decapitation.md)。

<p align="center">
  🎮 开源的原神工具箱，专为 Windows 平台设计，改善桌面端玩家的游戏体验  
  <br/>
  🎮 An open-source Genshin Impact toolkit for Windows, designed to improve the desktop gaming experience
</p>

<div align="center">
  <table>
    <tr>
      <td align="center" style="padding:0 10px;">
        <b>Latest CI/CD Build</sub>
      </td>
      <td align="center" style="padding:0 10px;">
        <b>Latest Release</sub>
      </td>
      <td align="center" style="padding:0 10px;">
        <b>Downloads</sub>
      </td>
    </tr>
    <tr>
      <td align="center" style="padding:0 10px;">
        <a href="https://github.com/SnapHutaoRemasteringProject/Snap.Hutao.Remastered/actions/workflows/canary.yml">
          <img src="https://github.com/SnapHutaoRemasteringProject/Snap.Hutao.Remastered/actions/workflows/canary.yml/badge.svg" alt="Build Status"/>
        </a>
      </td>
      <td align="center" style="padding:0 10px;">
        <a href="https://github.com/SnapHutaoRemasteringProject/Snap.Hutao.Remastered/releases/latest">
          <img src="https://img.shields.io/github/release/SnapHutaoRemasteringProject/Snap.Hutao.Remastered?style=flat" alt="Release"/>
        </a>
      </td>
      <td align="center" style="padding:0 10px;">
        <img src="https://img.shields.io/github/downloads/SnapHutaoRemasteringProject/Snap.Hutao.Remastered/total.svg?style=flat" alt="Downloads"/>
      </td>
    </tr>
  </table>
</div>

---

## 📖 简介 / Introduction

**中文**  
胡桃工具箱是一款以 MIT 协议开源的原神工具箱，专为现代化 Windows 平台设计，旨在改善桌面端玩家的游戏体验。

**English**  
Snap Hutao is an open-source Genshin Impact toolkit under MIT license, designed for modern Windows platform to improve the gaming experience for desktop players.

---

## ✂️ 本分支改了什么 / What this branch changed

> 以下内容**全部由 AI 生成**，仅用于个人自用。详细说明、配置项与验证记录见 [`docs/decapitation.md`](docs/decapitation.md)。

### 移除（砍掉）

| 类别 | 移除内容 |
|---|---|
| 遥测 | Sentry SDK 与 DSN、382 处上报调用、设备指纹（`MD5(用户名 + MachineGuid)`）、公网 IP 上报、异常附件、HTTP/EF 埋点、异常窗口的反馈提交 |
| 注入 | Island（`GameIslandInterop`、DLL 注入、环境/状态）、Yae（protobuf 模型、命名管道服务、启动执行器）、FullTrust 提权进程与管道协议、`Snap.ContentDelivery` 强制同步 |
| 项目服务器 | Hutao Passport（账号/登录/注册/兑换码/页面）、深渊与角色战斗统计数据库、Wiki/攻略页、全局抽卡统计与预测、Homa 抽卡云同步、服务端下发的胡桃公告、反馈页、插件系统与 Plugin SDK、应用内脚本窗口、更新服务/更新日志/下载源 |
| 注册表写入 | 游戏 SDK 凭据读写与切号、Windows HDR 启动选项、免打包的 `hutao://` 协议注册、通知图标注册表改写、安装器的 `TrustedPeople` 证书安装与 HKLM 标记 |
| 其他 | 引导页依赖项目 CDN 的图片资源包下载（改为本地图标预取）、启动时的进程挂起+注入流程（固定改为 `ShellExecute`，只拼 `login_auth_ticket`） |

### 新增 / 改动

- **配置化数据源**：`launcher.json`（首次运行生成在 `Userdata.db` 旁边）可配置元数据 git 仓库与分支、静态资源根与布局（`Flat` / `Category`）；不再有内置的项目仓库列表或域名回退。
- **本地文件日志**：写入 `{数据目录}\logs\SnapHutaoRemastered-yyyyMMdd-NNN.log`，单文件 8 MB 滚动、保留 7 天；`ILogger`（Information 及以上）与所有 `System.Diagnostics.Trace` 调用进同一文件，EF SQL 与 HttpClient 的逐请求日志被过滤，**不向任何服务器发送**。
- **图标预取**：设置页「游戏图标资源」和引导页第 6 步可批量下载角色/武器/物品/圣遗物/成就图标，走现有图片缓存；镜像未提供的文件记为「未提供」而不是失败（例如 enka.network 不提供怪物图标）。
- **健壮性**：元数据缺键时返回占位符而不是抛异常杀进程；预取前会自动等待元数据仓库就绪，并给出中文提示。

### 第二次精简（2026-12-20）

1. 同步上游 `main` 到 `refactor/pure-launcher`，保留上游的元数据模型、AOT/JSON 上下文与启动稳定性修复，同时继续移除上游重新引入的项目服务/插件/更新/遥测代码。
2. 再次删掉非 API 功能：AI 助手与账号洞察窗口、成就/角色面板/养成计算/背包/仓库/ Wiki、旅行者日志与材料日历卡片、BetterGI/Starward 联动、图标预取服务与相关设置、项目服务器被动引入的 `Hutao*` 接口与设置。
3. 引导页简化为：语言 → 文档 → 环境 → 数据目录 → 常用设置 → 材质 → 完成（不再有资源下载步骤）。
4. 上游新增的 `Snap.Hutao.Plugin.SDK`、`Snap.Hutao.Database.Schema/Model` 生成工程以及插件宿主页面已一并删除；数据库仍使用仓库中已生成的 schema/编译模型，不依赖这些开发工程。

### 保留的功能

- 米哈游/HoYoLAB 登录（SToken → auth ticket）、启动游戏、签到、便笺、游戏内公告与活动。
- 抽卡记录导入/刷新/导出与抽卡分析（UIGF、本地统计）。
- 官方游戏记录 API：深渊、剧诗、幽境记录。
- 元数据加载（`launcher.json` 配置的 git 仓库）、图标缓存、本地日志、基础外观与热键设置、Geetest 验证、数据目录管理与备份。

### 验证状态

本次合并与二次精简在 WSL 中只做了静态检查（XAML/XML 解析、命名空间与类型引用、C# 语法解析、资源键校验），**尚未在 Windows 上编译验证**。请在 Windows 上按下面的命令构建并确认结果；**没有**完整回归测试、没有多语言/多分辨率验证，也不保证长期可用。

---

## 🚀 安装 / Installation

> **本分支没有发行包**：Windows 环境准备好 .NET 11 SDK 与 Windows SDK 后，在仓库根目录执行
> `dotnet restore src\Snap.Hutao.Remastered\Snap.Hutao.Remastered.slnx`
> `dotnet build src\Snap.Hutao.Remastered\Snap.Hutao.Remastered.slnx -c Debug -p:Platform=x64`
> 运行 `src\Snap.Hutao.Remastered\Snap.Hutao.Remastered\bin\x64\Debug\net11.0-windows10.0.26100.0\win-x64\Snap.Hutao.Remastered.exe`。
> 下面的说明来自上游，针对的是上游正式发行版。
>
> **This branch ships no installer.** Build it yourself and run the produced exe (or package it yourself);
> the instructions below belong to the upstream release.

**中文**  
你可以从GitHub Releases页面下载最新版本的安装包进行安装。  

**English**  
You can download the latest version installer from GitHub Releases page to install Snap Hutao。  

---

## 插件开发 / Plugin Development

插件开发文档统一发布于官方文档站：[开发者指南](https://snaphutaorp.org/zh/development/PluginSDK2-GettingStarted)、[API 参考](https://snaphutaorp.org/zh/development/PluginSDK2-API)、[迁移指南](https://snaphutaorp.org/zh/development/PluginSDK2-Migration)。

The official documentation provides the [developer guide](https://snaphutaorp.org/en/development/PluginSDK2-GettingStarted), [API reference](https://snaphutaorp.org/en/development/PluginSDK2-API), and [migration guide](https://snaphutaorp.org/en/development/PluginSDK2-Migration).

## 🌍 本地化翻译 / Localization

Snap Hutao Remastered 使用 [Crowdin](https://translate.snaphutaorp.org/) 作为客户端文本翻译平台，在该平台上你可以为你熟悉的语言提交翻译文本。我们感谢每一个为 Snap Hutao Remastered 做出贡献的社区成员，并且欢迎更多的朋友能参与到这个项目中。  

Snap Hutao Remastered uses [Crowdin](https://translate.snaphutaorp.org/) as a client text translation platform where you can submit translated text for languages you are familiar with. We are grateful to every community member who has contributed to Snap Hutao Remastered and welcome more friends to participate in this project.  

[![zh-TW translation](https://img.shields.io/badge/dynamic/json?color=blue&label=zh-TW&style=flat&logo=crowdin&query=%24.progress.13.data.translationProgress&url=https%3A%2F%2Fbadges.awesome-crowdin.com%2Fstats-17561192-914425.json)](https://translate.snaphutaorp.org/project/snap-hutao-remastered)
[![en translation](https://img.shields.io/badge/dynamic/json?color=blue&label=en&style=flat&logo=crowdin&query=%24.progress.1.data.translationProgress&url=https%3A%2F%2Fbadges.awesome-crowdin.com%2Fstats-17561192-914425.json)](https://translate.snaphutaorp.org/project/snap-hutao-remastered)
[![fr translation](https://img.shields.io/badge/dynamic/json?color=blue&label=fr&style=flat&logo=crowdin&query=%24.progress.3.data.translationProgress&url=https%3A%2F%2Fbadges.awesome-crowdin.com%2Fstats-17561192-914425.json)](https://translate.snaphutaorp.org/project/snap-hutao-remastered)
[![id translation](https://img.shields.io/badge/dynamic/json?color=blue&label=id&style=flat&logo=crowdin&query=%24.progress.4.data.translationProgress&url=https%3A%2F%2Fbadges.awesome-crowdin.com%2Fstats-17561192-914425.json)](https://translate.snaphutaorp.org/project/snap-hutao-remastered)
[![ja translation](https://img.shields.io/badge/dynamic/json?color=blue&label=ja&style=flat&logo=crowdin&query=%24.progress.6.data.translationProgress&url=https%3A%2F%2Fbadges.awesome-crowdin.com%2Fstats-17561192-914425.json)](https://translate.snaphutaorp.org/project/snap-hutao-remastered)
[![ko translation](https://img.shields.io/badge/dynamic/json?color=blue&label=ko&style=flat&logo=crowdin&query=%24.progress.7.data.translationProgress&url=https%3A%2F%2Fbadges.awesome-crowdin.com%2Fstats-17561192-914425.json)](https://translate.snaphutaorp.org/project/snap-hutao-remastered)
[![pt-PT translation](https://img.shields.io/badge/dynamic/json?color=blue&label=pt-PT&style=flat&logo=crowdin&query=%24.progress.8.data.translationProgress&url=https%3A%2F%2Fbadges.awesome-crowdin.com%2Fstats-17561192-914425.json)](https://translate.snaphutaorp.org/project/snap-hutao-remastered)
[![ru translation](https://img.shields.io/badge/dynamic/json?color=blue&label=ru&style=flat&logo=crowdin&query=%24.progress.9.data.translationProgress&url=https%3A%2F%2Fbadges.awesome-crowdin.com%2Fstats-17561192-914425.json)](https://translate.snaphutaorp.org/project/snap-hutao-remastered)
[![vi translation](https://img.shields.io/badge/dynamic/json?color=blue&label=vi&style=flat&logo=crowdin&query=%24.progress.12.data.translationProgress&url=https%3A%2F%2Fbadges.awesome-crowdin.com%2Fstats-17561192-914425.json)](https://translate.snaphutaorp.org/project/snap-hutao-remastered)

---

## 🛠️ 贡献 / Contribute

> 本分支是个人自用修改，**不接受 PR / Issue**，也不承诺处理反馈；下面的链接指向上游项目。
>
> This branch is a personal modification; it does not accept PRs or issues. Links below point at the
> upstream project.

- [向我们提交 PR / Make Pull Requests](https://github.com/SnapHutaoRemasteringProject/Snap.Hutao.Remastered/pulls)  
- [查看项目文档 / View Project Documentation](https://github.com/SnapHutaoRemasteringProject/Snap.Hutao.Remastered)  
- [通过 DeepWiKi 了解项目结构 / Understand Project Structure with DeepWiKi](https://deepwiki.com/SnapHutaoRemasteringProject/Snap.Hutao.Remastered)  
  - [![Ask DeepWiki](https://deepwiki.com/badge.svg)](https://deepwiki.com/SnapHutaoRemasteringProject/Snap.Hutao.Remastered)  

---

## 资源

**官网：**  
https://snaphutaorp.org/

**元数据仓库：**  
https://github.com/SnapHutaoRemasteringProject/Snap.Metadata  

**API：**  
https://api.snaphutaorp.org/  

---

## 如何卸载

卸载当前版本请前往*设置->应用->安装的应用*->找到 Snap.Hutao Remastered，选择卸载即可。（快捷操作：Win+X 打开安装的应用）

注意，如果应用用户数据文件夹调整为非默认位置目录，则在卸载后不会自动删除，卸载前请确认你的数据保存目录，未上传云服务的本地用户数据仅一份请注意保存或处理删除。不同的目录下包含了图片、元数据、用户设置等数据。缓存的图片等数据则会随卸载自动删除。

---

## 🙏 特别感谢 / Special Thanks

- [HolographicHat](https://github.com/HolographicHat)  
- [UIGF organization](https://uigf.org)  

**特定的原神项目 / Specific Genshin-related Projects**  
- [Scighost/Starward](https://github.com/Scighost/Starward)  

---

## 捐赠者 / Sponsors

感谢以下服务商为本项目提供的赞助与支持 / Thanks to the following sponsors for supporting this project:

| 赞助商 / Sponsor | 提供的支持 / Contribution |
| :---: | --- |
| [![Sentry](https://img.shields.io/badge/Sentry-362D59?style=for-the-badge&logo=sentry&logoColor=white)](https://sentry.io/) | 应用崩溃与性能监控服务 / Application error tracking and performance monitoring |
| [![Crowdin](https://img.shields.io/badge/Crowdin-2E3340?style=for-the-badge&logo=crowdin&logoColor=white)](https://crowdin.com/) | 客户端本地化翻译平台 / Client localization and translation platform |
| [![Netlify](https://img.shields.io/badge/Netlify-00C7B7?style=for-the-badge&logo=netlify&logoColor=white)](https://www.netlify.com/) | 官网与文档站点托管 / Website and documentation hosting |
| [![SignPath](https://img.shields.io/badge/SignPath-00B1E6?style=for-the-badge&logo=data:image/svg%2bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCA0NC4zNTIgMzguNDM3Ij48cGF0aCBkPSJNIDMzLjI3MiAwIEwgMTEuMTEyIDAgTCAwIDE5LjIxOCBMIDExLjA4IDM4LjQzNyBMIDMzLjI3MiAzOC40MzcgTCA0NC4zNTIgMTkuMjE4IFogTSAzMy44MDQgMjEuNDcyIEMgMzMuNTg1IDIxLjk3MyAzMy4wODQgMjIuMjg2IDMyLjUyMSAyMi4yODYgTCAyMS4wMDIgMjIuMjg2IEMgMjAuMjIgMjIuMjg2IDE5LjU5NCAyMS42NiAxOS41OTQgMjAuODc3IEMgMTkuNTk0IDIwLjA5NSAyMC4yMiAxOS40NjkgMjEuMDAyIDE5LjQ2OSBMIDI5LjM5MSAxOS40NjkgTCAyNi4xMDQgMTUuNzQ0IEMgMjUuODc4IDE1LjQ5IDI1Ljc1MiAxNS4xNjEgMjUuNzUyIDE0LjgyMSBDIDI1Ljc1MiAxNC40OCAyNS44NzggMTQuMTUxIDI2LjEwNCAxMy44OTcgTCAyOS4zOTEgMTAuMTczIEwgMTUuNTI1IDEwLjE3MyBMIDE1LjUyNSAzMi40NTggQyAxNS41MjUgMzMuMjQxIDE0Ljg5OSAzMy44NjcgMTQuMTE2IDMzLjg2NyBDIDEzLjMzNCAzMy44NjcgMTIuNzA4IDMzLjI0MSAxMi43MDggMzIuNDU4IEwgMTIuNzA4IDUuOTE2IEMgMTIuNzA4IDUuMTMzIDEzLjMzNCA0LjUwNyAxNC4xMTYgNC41MDcgQyAxNC44OTkgNC41MDcgMTUuNTI1IDUuMTMzIDE1LjUyNSA1LjkxNiBMIDE1LjUyNSA3LjM1NiBMIDMyLjUyMSA3LjM1NiBDIDMzLjA4NCA3LjM1NiAzMy41ODUgNy42NjkgMzMuODA0IDguMTY5IEMgMzQuMDIzIDguNjcgMzMuOTI5IDkuMjY1IDMzLjU4NSA5LjY3MiBMIDI5LjA3OCAxNC44MDUgTCAzMy41ODUgMTkuOTM4IEMgMzMuOTI5IDIwLjM3NiAzNC4wMjMgMjAuOTcxIDMzLjgwNCAyMS40NzIgWiIgZmlsbD0iI2ZmZiIvPjwvc3ZnPg%3D%3D)](https://signpath.io/) | 代码签名服务 / Code signing service |
| [![Greptile](https://img.shields.io/badge/Greptile-128B58?style=for-the-badge&logo=data:image/svg%2bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0yNi41IDAgNDIwIDQyMCI%2BPHBhdGggZD0iTTI0MC4yNjkgNDkuODE1NEwxNjYuODA0IDExNS45NjNMMTE1Ljk2NiAxNTkuNDRMMTgxLjMzNSAyMjAuNTg1TDI0OS43ODQgMTYyLjA0OEwxOTYuNzggMTEyLjQ3TDI1My4wNjggNjEuNzg4MUwzNjIuNjA1IDE2NC4yNDZMMTc4LjczOSAzMjEuNDg5TDMuMTQ1MDIgMTU3LjI0MkwxODcuMDExIDBMMjQwLjI2OSA0OS44MTU0WiIgZmlsbD0iI2ZmZiIvPjxyZWN0IHdpZHRoPSIyMzYuNDUzIiBoZWlnaHQ9IjgzLjQ1NjYiIHRyYW5zZm9ybT0ibWF0cml4KDAuNzU0NzEgLTAuNjU2MDU5IDAgMSAxODguMDE3IDMzNi41NDQpIiBmaWxsPSIjZmZmIi8%2BPHJlY3Qgd2lkdGg9IjIzNi40NTMiIGhlaWdodD0iODMuNDU2NiIgdHJhbnNmb3JtPSJtYXRyaXgoMC43MzEzNTQgMC42ODE5OTggMCAxIDAgMTc0Ljk2MikiIGZpbGw9IiNmZmYiLz48L3N2Zz4%3D)](https://www.greptile.com/) | AI 代码审查服务 / AI code review service |

---

## ⚙️ 使用的技术栈 / Tech Stack

- [CommunityToolkit/dotnet](https://github.com/CommunityToolkit/dotnet)  
- [CommunityToolkit/Labs-Windows](https://github.com/CommunityToolkit/Labs-Windows)  
- [CommunityToolkit/Windows](https://github.com/CommunityToolkit/Windows)  
- [dotnet/efcore](https://github.com/dotnet/efcore)  
- [dotnet/runtime](https://github.com/dotnet/runtime)  
- [ghost1372/DevWinUI](https://github.com/ghost1372/DevWinUI)  
- [microsoft/vs-validation](https://github.com/microsoft/vs-validation)  
- [microsoft/WindowsAppSDK](https://github.com/microsoft/WindowsAppSDK)  
- [microsoft/microsoft-ui-xaml](https://github.com/microsoft/microsoft-ui-xaml)  
- [quartznet/quartznet](https://github.com/quartznet/quartznet)  

---

## 📈 开发 / Development

![Alt](https://repobeats.axiom.co/api/embed/9876638ea2cec2a214a07632390215e57f4ecc40.svg "Repobeats analytics image")

---

## Star History

<a href="https://www.star-history.com/?repos=SnapHutaoRemasteringProject%2FSnap.Hutao.Remastered&type=date&legend=top-left">
 <picture>
   <source media="(prefers-color-scheme: dark)" srcset="https://api.star-history.com/chart?repos=SnapHutaoRemasteringProject/Snap.Hutao.Remastered&type=date&theme=dark&legend=top-left&sealed_token=ORY8opURoV5wW5OmY7E1bLmUY1Fqne0tMgEhfv-SLgga0E1qbZlgVXqQSBDuS-b5-FMDOHB635zSgvl9_l4S_ks4PJIicDmX3iqGMvsBL5x2CnI5lRAVlsdZPxEdmoAMnTr3qMtxXJSY_Omm1TrnOefKR8ZwQ3oJDu5m1J8iEy-24i8992L4sbU8hEcJ" />
   <source media="(prefers-color-scheme: light)" srcset="https://api.star-history.com/chart?repos=SnapHutaoRemasteringProject/Snap.Hutao.Remastered&type=date&legend=top-left&sealed_token=ORY8opURoV5wW5OmY7E1bLmUY1Fqne0tMgEhfv-SLgga0E1qbZlgVXqQSBDuS-b5-FMDOHB635zSgvl9_l4S_ks4PJIicDmX3iqGMvsBL5x2CnI5lRAVlsdZPxEdmoAMnTr3qMtxXJSY_Omm1TrnOefKR8ZwQ3oJDu5m1J8iEy-24i8992L4sbU8hEcJ" />
   <img alt="Star History Chart" src="https://api.star-history.com/chart?repos=SnapHutaoRemasteringProject/Snap.Hutao.Remastered&type=date&legend=top-left&sealed_token=ORY8opURoV5wW5OmY7E1bLmUY1Fqne0tMgEhfv-SLgga0E1qbZlgVXqQSBDuS-b5-FMDOHB635zSgvl9_l4S_ks4PJIicDmX3iqGMvsBL5x2CnI5lRAVlsdZPxEdmoAMnTr3qMtxXJSY_Omm1TrnOefKR8ZwQ3oJDu5m1J8iEy-24i8992L4sbU8hEcJ" />
 </picture>
</a>
