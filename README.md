# 养条大肥鱼 · Vibe Lab Android 发布工程

此分支是 Unity 工程导出的 Android Gradle 项目，供 Vibe Lab 云端构建使用。
日常 Unity 开发请使用本仓库的 `main` 分支。这里保留同一个应用包名
`com.reefworkshop.lumareef` 和版本 `0.1.0`。

## 构建方式

- Unity 6000.3.30f1，IL2CPP，ARM64，Android minSdk 29 / targetSdk 36。
- 使用对应 Unity Android Build Support 附带的 OpenJDK、Gradle、Android SDK 和 NDK。
- 任务为 `:launcher:assembleRelease`。导出工程不额外添加 Gradle wrapper 启动器。
- `.vibelab-prebuilt.json` 记录预编译原生库清单。`buildIl2Cpp` 已禁用，云端不再编译 C++。
- 平台负责最终签名；本地验证保留 Unity 默认 debug 签名绑定，仓库不含密钥。
- `launcher` 为唯一 Application 模块，`unityLibrary` 为游戏代码和资源。

## 图标与素材

游戏的既有大肥鱼图标已生成单层 PICO 图标及对应 SDF 资源，单层不代表立体视差。
`launcher` Manifest 明确覆盖库模块的旧图标引用；重新导出时需要重新检查此集成。
发布用封面、截图和视频位于本地忽略目录 `/assets/`，不进入 Git。

## 验证边界

预编译前后的 18 个原生库已通过一致性检查，发布素材和最终提交状态另行记录。
部分 PICO 插件的 ELF LOAD 对齐仍为 4 KB，不能宣称支持 16 KB 页面设备。
本地构建成功不等于云端审核通过，也不等于头显上的交互体验已验收。
