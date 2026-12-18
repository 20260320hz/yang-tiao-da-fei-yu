> 本页由本游戏主文档库同步，仅包含《养条大肥鱼》的选定资料。历史测试和计划保留原状态；当前构建与设备验收看[仓库 Step 3](../step-3-test.md)。无需访问原开发机路径即可阅读本文。

# 大肥鱼应用图标

[Step 7 构建与验收记录](../step-3-test.md) · [TODO](../TODO.md)

2026-12-18 用户要求生成大肥鱼应用图标并重新打包 APK。保留蓝发圆脸、白色发饰、蓝色鱼尾和捧心动作，面部居中，用简洁青蓝背景提高小尺寸辨识度。没有新增标题文字，不把游戏截图中的按钮画进图标。

使用内置 `image_gen`，参考实际游戏画面 `D:/PICO/UnityProjects/LumaReef/Logs/FirstPlay/3/Gift.jpg`。生成原图为 1254 × 1254 PNG，保存在源码工程 `Assets/Reef/Brand/FryAppIcon.png`。实际生成尺寸与提示中的 1024 不同；保留原图，由 Unity 图标导出器按各图标槽尺寸缩放。

集成采用 Unity 原生 Android 应用图标设置。现有应用的 Manifest 使用 `@mipmap/app_icon`，没有 PICO 立体图标元数据。本轮不要求立体视差，不能把一张完整图片宣称为分离的立体图层；也不直接修改会被下一次构建覆盖的 Gradle 缓存。具体入口、包内资源和新 APK 结果只在 Step 7 维护。

## 原始提示词

```text
Use case: stylized-concept. Create one finished square 1024x1024 Android/PICO app launcher icon for the existing game 养条大肥鱼, using the provided game screenshot ONLY as the character identity reference, not the composition. Preserve this same adorable chubby chibi female fish companion: rounded cheeks, deep cobalt blue long hair with soft blue highlights, one curled ahoge, white frilled headband, small blue fin-like hair ornaments and a recognisable large blue fish tail. Polished soft anime 3D illustration, smooth surfaces without faceted low-poly geometry, coherent beautifully simple shapes. Compose a large appealing face and short upper torso centrally, facing viewer, warm delighted smile with gently closed smiling eyes, tiny hands holding the same small pink heart at chest level; her blue fish tail curls upward beside her shoulder as a clearly readable silhouette. Keep head, hair curl, tail and heart inside the central 75 percent safe area for round launcher cropping. Background is a clean luminous mint/aqua to ocean blue gradient with a restrained soft halo behind the head, filled to all four canvas edges; light cream skin and pink heart contrast with cobalt hair. Strong silhouette, bright soft studio rim lighting, high clarity and charm at 48 pixels. One character only. No environment scenery, no trees, no other animals, no UI, no buttons, no lettering, no title, no logo text, no watermark, no border, no pre-rounded corners. This is final icon artwork filling the square, not an icon mockup on a device.
```
