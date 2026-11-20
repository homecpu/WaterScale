# 电脑摄像头实时检测与 Quest 2

电脑运行 YOLO，Quest 2 经局域网接收带框视频，面板跟随头部。
视频来自电脑摄像头。默认模型只输出当前项目映射中的苹果和披萨。
用水数值直接来自 DataManager 演示数据，不估计实物重量。

## 电脑测试

在项目目录打开终端：

    source .venv-photo/bin/activate
    python -m pip install -r Tools/requirements-photo.txt
    python Tools/live_camera.py

第一次启动等待模型加载。macOS 如询问摄像头权限，允许终端访问。
如果之前拒绝，到系统设置 > 隐私与安全性 > 摄像头开启终端权限，再重新启动。
如果打不开相机，停止脚本，尝试 python Tools/live_camera.py --camera 1。
Ctrl+C 结束。其他相机软件可能占用摄像头，请关闭后重试。
依赖中的 ultralytics 会安装 opencv-python，摄像头使用 OpenCV 采集。

Unity 菜单 WaterVis > Create Live Camera Scene，保存已有场景。
Hierarchy 选择 Live Camera，在 Inspector 找 LiveCameraViewer 的 Server Url。
电脑 Play 测试可用 http://127.0.0.1:8765。
保持 Python 脚本运行，进入 Play，在 Game 视图把苹果举到电脑摄像头前。
确认框跟随苹果移动，移走苹果后该检测消失，帧号持续增长。
终止服务，确认面板出现连接错误并隐藏旧画面；重启后应自动恢复。

## Quest 2

1. Mac 和 Quest 2 连同一 Wi-Fi。系统设置 > Wi-Fi > 当前网络详细信息查看 Mac 的 IP，
   例如 192.168.1.20。访客网络可能禁止设备互通。
2. Unity 停止 Play，将 Live Camera 的 Server Url 改为 http://192.168.1.20:8765，
   替换为 Mac 实际 IP。保存场景。头显中的 127.0.0.1 指向头显自身。
3. 先在 Quest 浏览器访问 http://192.168.1.20:8765/health。
   应看到 JSON，其中 error 为空且 sequence 随刷新增长。若失败检查 Wi-Fi、IP、
   Mac 防火墙是否允许 Python 入站连接，以及 Python 是否运行。
4. Quest 开启开发者模式，USB 数据线连接 Mac，在头显中允许 USB 调试。
5. Unity Hub 为对应编辑器安装 Android Build Support、SDK & NDK、OpenJDK。
6. Unity File > Build Profiles 选择 Android/Meta Quest 并切换平台。
   场景列表仅启用 Assets/Scenes/LiveCamera.unity。
7. Edit > Project Settings > XR Plug-in Management，Android 页签启用 OpenXR，
   开启 Initialize XR on Startup。OpenXR Features 启用 Meta Quest Support，
   处理 Project Validation 显示的错误。Player Android 选择 IL2CPP、ARM64。
8. Run Device 选 Quest 2，点 Build And Run，APK 存在项目外或 Builds 文件夹。
   戴头显后看到电脑摄像头面板。Python 必须持续运行。
   再次运行可在头显应用库的 Unknown Sources 找到安装的应用。

菜单创建场景时会启用 Android Internet 权限，并允许局域网 HTTP。
服务器默认监听 0.0.0.0:8765，无登录，用于本地开发网络。
可用 --host 127.0.0.1 限制为仅电脑本机测试。

## 自定义类别

    python Tools/live_camera.py --weights "/模型路径/best.pt"

模型标签必须使用 apple, beef, beer, chocolate, coffee, eggs, pasta, pizza, rice, tofu。
默认模型不会将 cup/bottle 自动认成 coffee/beer。
同一 HTTP 响应包含 JPEG 和对应检测，减少框与图像错位。
本版本未实现 Quest 3 自带相机、头显端 YOLO 或实物三维定位。

## 鸡蛋检测选项

先安装文字编码依赖（在已激活的虚拟环境中）：

    python -m pip install 'git+https://github.com/ultralytics/CLIP.git'

实时模式：

    python Tools/live_camera.py --eggs

照片模式：

    python Tools/detect_photo.py "/鸡蛋照片路径.jpg" --eggs

首次启动会联网下载 YOLO-World 和文字编码模型，等待初始化。
--eggs 模式使用 apple、pizza、egg 三个文字类别，egg 映射至已有 Eggs。
不加 --eggs 时继续使用原模型。--eggs 与 --weights 同时使用时须提供 YOLO-World 模型。
Unity 场景、服务地址和 Quest APK 无需修改。更换照片后停止再进入 Play。
请用一枚带壳鸡蛋、不同背景/距离和无鸡蛋的场景测试漏检及误报。
当前没有用你的鸡蛋实物验证准确率，较大模型也可能降低 Mac 实时帧率。

## Table and computer detection

Restart the camera service to load the added categories.

    python Tools/live_camera.py --eggs

The YOLO-World mode now includes apple, pizza, egg, table, laptop, computer monitor,
and desktop computer. Laptop, computer monitor and desktop computer map to Computer.
Without --eggs, the default COCO model supports dining table and laptop, mapped to
Table and Computer. The COCO tv category is excluded because it may represent a television.
Photo detection uses the same mapping and supports --eggs.
Table and Computer display "Water data unavailable" until water-use data is defined.
Recognition accuracy for your physical table and computer requires testing.
