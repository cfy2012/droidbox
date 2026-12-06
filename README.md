# DroidBox

Windows 上一键开一台真安卓（Android 13 x86_64 模拟器），双击即用，不装 Android Studio、不装 Java。

跟课堂软件、任何具体 App 都没关系，就是一台自己的安卓手机。

## 用法

1. 从 Release 下 5 个文件，全部放进同一个文件夹：

```
DroidBox\
  DroidBox.exe
  DroidBox-Kit-1.zip          (458MB, emulator + adb)
  DroidBox-Kit-2.zip.001      (420MB)
  DroidBox-Kit-2.zip.002      (420MB)
  DroidBox-Kit-2.zip.003      (420MB)
  DroidBox-Kit-2.zip.004      (366MB, Android 13 系统镜像)
```

2. 双击 `DroidBox.exe`。第一次运行它自己干活：
   - 解压 `DroidBox-Kit-1.zip`
   - 把 `.001~.004` 按顺序合并成 `DroidBox-Kit-2.zip` 再解开，解完删掉临时合并文件
   - 得到 `kit\` 目录（解压后约 9.3G）
   - 自动挑一个空闲 12G 以上的盘建 AVD（`盘符:\DroidBoxAVD`）
   - 起模拟器并等开机完成
3. 手机窗口就是模拟器自己的窗口，标题 `Android Emulator - droidbox:5554`，鼠标当手指用。

## 界面

- **启动手机**：起模拟器 → 等 `sys.boot_completed=1` → 窗口可用
- **安装 APK**：选任意 `.apk` 装上并直接拉起
- **重启手机 / 关闭手机**：`adb reboot` / `adb emu kill`

## 命令行

```
DroidBox.exe --sdk D:\some\kit --auto
```

`--sdk` 指定 kit 目录，`--auto` 启动即开手机。

## 要求

- Windows 10/11 x64，CPU 开 VT-x / AMD-V（Hyper-V、WHPX 都行）
- 磁盘：kit 解压约 9.3G + AVD 约 2G，首次启动建议 12G 空闲
- 内存 8G 以上（模拟器占 2G）
- 模拟器里访问宿主机用 `10.0.2.2`，不是 `localhost`

## 组件来源

`emulator` 37.3.10、`system-images;android-33;google_apis;x86_64`、`platform-tools`，均取自 Android SDK，按 Google 的 SDK 许可分发。仓库里只放启动器源码和说明。

## 已知坑（都已在代码里处理）

- `-partition-size` 上限 2047，写 2048 直接报错退出
- C 盘放不下 AVD，必须挑别的盘
- AVD 的 `image.sysdir.1` 必须是相对路径
- AVD 不在默认目录时要设 `ANDROID_AVD_HOME`
