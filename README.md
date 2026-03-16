# Wallhaven Desktop

一个基于 C# / WPF 的 Windows 壁纸客户端骨架，面向 `wallhaven.cc`。

## 已实现

- Wallhaven 搜索接口接入
- 分类、纯净度、排序筛选
- 包含标签 / 排除标签搜索
- 最低分辨率与主色过滤
- 分页浏览
- API Key 本地保存与授权校验
- 壁纸卡片流式展示与右侧预览
- 本地收藏夹与最近使用历史
- 下载原图到 `Pictures/WallhavenDesktop`
- 一键设置为当前 Windows 壁纸
- 自动轮换壁纸
- 多显示器目标屏幕选择
- 多显示器模式：单屏 / 全部同图 / 全部不同图
- 自动轮换来源策略：搜索结果 / 收藏夹 / 历史记录
- 系统托盘常驻与托盘快速操作
- 托盘快速收藏、下一张、暂停/恢复轮换
- 开机自启（注册到当前用户 `Run`）

## 设计说明

- 当前“登录”采用 `Wallhaven API Key` 授权，不直接采集站点账号密码
- 支持 `general / anime / people` 分类筛选
- 支持 `sfw / sketchy / nsfw` 纯净度筛选
- 支持包含标签与排除标签组合搜索
- 支持 `atleast` 最低分辨率和颜色过滤
- 支持选择某个显示器或全部显示器作为壁纸目标
- 支持单屏设置、全部显示器同一张图、全部显示器不同图三种应用模式
- 自动轮换可指定来源为当前搜索结果、收藏夹或历史记录
- 设置保存到 `%AppData%/WallhavenDesktop/settings.json`
- API Key 使用当前 Windows 用户的 DPAPI 加密后落盘
- 关闭窗口时默认最小化到托盘，使用托盘菜单可恢复或退出
- 托盘菜单支持快速收藏当前壁纸、立即换图、暂停或恢复轮换
- 开机自启会以 `--tray` 参数启动应用

## 运行前提

项目当前目标框架为 `net10.0-windows`，需要安装对应的 .NET SDK / Runtime。

安装 SDK 后可执行：

```powershell
dotnet restore
dotnet build
dotnet run
```

托盘模式启动：

```powershell
dotnet run -- --tray
```

## 下一步建议

- 增加托盘菜单中的快速收藏、下一张来源切换、暂停轮换
- 为多显示器加入“固定某屏来源、其他屏自动补位”的高级策略
- 升级为 WinUI 3 或引入更完整的桌面设计系统
