# Bilibili Cookie Tools

在无法使用手机的电脑上登录 B 站的工具集。全部为单文件 exe，依赖 Windows 自带的 .NET Framework 4.x，无需安装任何运行时或开发环境。

## 功能

| 程序 | 说明 |
| --- | --- |
| LoginBili.exe | 登录端。读取 ck 目录下的账号文件，启动独立 Edge 实例并注入 Cookie，打开 B 站。支持普通 / 隐私两种模式。 |
| CookieTool.exe | 加密工具。用 AES-GCM 加密 Cookie 文件，密钥由 U 盘卷序列号派生，加密后复制到指定 U 盘。 |
| ExtractCookie.exe | 提取工具。引导用户从浏览器开发者工具复制 Cookie，自动解析并验证后保存到 ck 目录。 |
| ExportCookie.exe | 导出工具。浏览器登录后自动抓取 Cookie，通过 B 站接口反查用户名并保存。 |

## 目录结构

    build.bat            一键编译入口
    build.ps1            编译脚本（PowerShell）
    src/                 源码
      InjectorLite.cs    登录端
      CkTool.cs          加密工具界面
      EncryptCk.cs       加密内核
      Extractor.cs       提取工具
      Exporter.cs        导出工具
    tools/               编译产物
    ck/                  账号 Cookie 目录

## 编译

双击 build.bat，或在命令行执行：

    powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1

需要 Windows 自带的 .NET Framework 4.x（Windows 7 及以上系统默认自带）。

## 使用流程

1. 提取 Cookie：运行 ExtractCookie.exe，按界面提示在浏览器中复制 Cookie，粘贴后生成 ck 下的账号文件。
2. 登录 B 站：运行 LoginBili.exe，选择账号，点击「启动并登录 B 站」。
3. 加密保护（可选）：运行 CookieTool.exe，选择 Cookie 文件与目标 U 盘，加密后文件只能在绑定的 U 盘上解密使用。

## 技术说明

- 使用独立浏览器配置目录 + CDP 协议注入 Cookie，避开浏览器对默认配置目录开启调试端口的限制。
- 只注入核心字段（SESSDATA、DedeUserID、DedeUserID__ckMd5），由 B 站按当前设备环境重新下发会话令牌，避免跨设备指纹不匹配导致的 CSRF 校验失败。
- U 盘绑定加密使用 AES-GCM，密钥由卷序列号经 SHA-256 派生；加密文件离开绑定 U 盘无法解密，且必须存放在可移动磁盘上运行。
- 源码已放出，如果想要自行改进的话可以自取，在src文件夹中。

## 免责声明

1. 本项目仅供个人学习与技术研究使用，用于在自己拥有或已获授权的设备上便捷登录自己的账号。
2. Cookie 等同于账号登录凭据。使用者应妥善保管自己的 Cookie 文件，因保管不当导致的账号被盗、信息泄露等后果由使用者自行承担。
3. 严禁将本项目用于登录他人账号、批量操作、爬取数据、绕过平台风控或任何违反法律法规及平台用户协议的行为。
4. 使用者因违反上述约定或相关法律法规而产生的任何法律责任，由使用者自行承担，项目作者不承担任何连带责任。
5. 本项目按「现状」提供，不提供任何明示或暗示的担保。作者不对使用本项目造成的任何直接或间接损失负责。
6. 如 B 站或相关平台调整技术策略导致本工具部分功能失效，作者无义务保证持续可用或及时更新。

使用本项目即表示你已阅读、理解并同意以上全部条款。

## License

MIT

