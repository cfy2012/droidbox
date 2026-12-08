# DroidBox

Windows 上的 Android 13 x86_64 模拟器启动器。不依赖 Android Studio 和 JDK，双击运行即可。

与任何特定应用无关，只提供一台可用的模拟器。

## 用法

1. 从 Release 下载以下 5 个文件，放到同一个目录：

```
DroidBox\
  DroidBox.exe
  DroidBox-Kit-1.zip          (458MB, emulator + adb)
  DroidBox-Kit-2.zip.001      (420MB)
  DroidBox-Kit-2.zip.002      (420MB)
  DroidBox-Kit-2.zip.003      (420MB)
  DroidBox-Kit-2.zip.004      (366MB, Android 13 系统镜像)
```

2. 双击 `DroidBox.exe`。首次运行时自动执行：

   - 解压 `DroidBox-Kit-1.zip`
   - 将 `.001~.004` 按顺序合并为 `DroidBox-Kit-2.zip` 后解压，完成后删除合并出的临时文件
   - 生成 `kit\` 目录，解压后约 9.3G
   - 选择剩余空间超过 12G 的固定盘创建 AVD（`盘符:\DroidBoxAVD`）
   - 启动模拟器并等待开机完成

3. 模拟器窗口标题为 `Android Emulator - droidbox:5554`，可直接用鼠标操作。

## 界面

- 启动手机：启动模拟器，等待 `sys.boot_completed=1` 后窗口可用
- 安装 APK：选择任意 `.apk` 安装，安装完成后自动打开该应用
- 重启手机 / 关闭手机：执行 `adb reboot` / `adb emu kill`

## 命令行

```
DroidBox.exe --sdk D:\some\kit --auto
```

`--sdk` 指定 kit 目录，`--auto` 启动后直接开机。

## 环境要求

- Windows 10/11 x64，CPU 支持 VT-x / AMD-V（Hyper-V、WHPX 均可）
- 磁盘：kit 解压约 9.3G，AVD 约 2G，首次启动建议预留 12G
- 内存 8G 以上，模拟器占用 2G
- 模拟器内访问宿主机使用 `10.0.2.2`，不是 `localhost`

## 组件来源

`emulator` 37.3.10、`system-images;android-33;google_apis;x86_64`、`platform-tools` 取自 Android SDK，按 Google 的 SDK 许可分发。仓库内只包含启动器源码和说明文档。

## 已知限制

- `-partition-size` 上限为 2047，超出会报错退出
- 系统盘空间不足时 AVD 无法创建
- AVD 的 `image.sysdir.1` 必须使用相对路径
- AVD 不在默认目录时需设置 `ANDROID_AVD_HOME`
