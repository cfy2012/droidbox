# DroidBox

Windows 上一键开一台真安卓（Android 13 x86_64 模拟器），双击即用，不装 Android Studio。

不是 Cohort 的一部分，跟任何课堂软件无关；就是一台自己的安卓手机。

## 用法

1. 下载 `DroidBox.exe`、`DroidBox-Kit-1.zip`、`DroidBox-Kit-2.zip`（同一个 Release）。
2. 三个文件放同一个文件夹，两个 zip 都解压到这里（都自带 `kit\` 前缀，会合并成一份），最后是这样：

```
DroidBox\
  DroidBox.exe
  kit\
    emulator\
    system-images\android-33\google_apis\x86_64\
    platform-tools\
```

3. 双击 `DroidBox.exe`。第一次会选盘建 AVD（需要 12G 以上空闲，自动挑盘根目录下的 `DroidBoxAVD`），然后开窗口。

## 界面

- **启动**：起模拟器，等系统开机完成（`sys.boot_completed=1`），窗口就是手机屏幕，鼠标当手指用。
- **安装 APK**：选任意 `.apk` 装上，装完直接拉起。
- **重启手机 / 关闭手机**：`adb reboot` / `adb emu kill`。

## 命令行

```
DroidBox.exe --sdk D:\some\kit --auto
```

`--sdk` 指定 kit 目录，`--auto` 启动即开手机。

## 要求

- Windows 10/11 x64，CPU 开 VT-x / AMD-V（Hyper-V 或 WHPX 均可）。
- 磁盘：kit 解压约 9.3G，AVD 约 2G，首次启动留 12G 空闲更稳。
- 内存建议 8G 以上（模拟器占 2G）。
- 网络：模拟器里访问宿主机用 `10.0.2.2`，别用 `localhost`。

## kit 里是什么

`emulator` 37.3.10、`system-images;android-33;google_apis;x86_64`、`platform-tools`（adb），都来自 Android SDK，按 Google 的 SDK 许可分发。
本仓库只放启动器和说明，组件不重复打包。

## 已知坑

- `-partition-size` 最大 2047（写 2048 直接报错退出）。
- C 盘放不下 AVD，启动器会自动挑空闲盘。
- 模拟器窗口标题是 `Android Emulator - droidbox:5554`，任务栏里找这个。
