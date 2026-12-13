# HS2 标题随机角色插件

每次进入 HoneySelect2 标题界面时，从你的角色卡里**随机抽一张**显示，而不是固定显示设置里指定的那一张。

## 效果

- 每次进标题（包括从设置界面返回）都会重新随机选一张角色卡
- 角色卡在子文件夹里也能用（会自动递归搜索）
- 默认排除 `_autosave` 自动存档卡
- 可在 F1 配置面板里随时开关、调整范围

## 安装

把 `HS2_TitleRandomizer.dll` 放进游戏的 `BepInEx/plugins/` 目录即可。

依赖：BepInEx 5 + HarmonyX（游戏本体已带）。与增强版 BrowserFolders 兼容。

## 使用

进游戏按 **F1** 打开配置面板，找到「标题随机角色 · HS2 Title Randomizer」：

| 选项 | 默认 | 说明 |
|---|---|---|
| 启用随机角色 | 开 | 关掉后恢复成设置里指定的固定角色 |
| 包含子文件夹 | 开 | 递归搜索所有子文件夹里的角色卡 |
| 排除自动存档 | 开 | 跳过 `_autosave` 目录里的卡 |
| 性别范围 | female | `female`（女）/ `male`（男）/ `both`（男女都要），填英文小写 |

改动即时生效，不用重启（下一次进标题就按新设置抽卡）。

## 原理

用 Harmony 给 `HS2.TitleScene.LoadChara()` 挂 Prefix。这个方法在每次进标题（`TitleScene.Start()`）和从设置返回（`ConfigEnd()`）时都会被调用。Prefix 里递归扫描 `UserData/chara/` 下的 png 角色卡，随机挑一张，临时改写 `Manager.Config.TitleData` 的三个字段：

- `isTitleCharaLoad = true`
- `isUseUserCharaCard = true`
- `charaCardFileNameFullPath = <随机卡的绝对路径>`

这样原生的加载逻辑就会去读这张随机卡。传绝对路径是因为原生 `ChaFileControl.ConvertCharaFilePath` 对绝对路径原样返回，所以子文件夹里的卡能正常加载，不需要依赖其它插件的路径补丁。

## 编译

源码 `TitleRandomizer.cs`，用 .NET SDK 的 csc 直接编译：

```
csc /target:library /langversion:latest /out:HS2_TitleRandomizer.dll \
  /r:<游戏>/HoneySelect2_Data/Managed/{mscorlib,System,System.Core,System.Xml,UnityEngine.CoreModule,UnityEngine,Assembly-CSharp,Assembly-CSharp-firstpass,IL}.dll \
  /r:<游戏>/BepInEx/core/{BepInEx,0Harmony}.dll \
  TitleRandomizer.cs
```

## 许可

MIT
