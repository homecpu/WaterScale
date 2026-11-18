# 照片检测验证

当前版本在电脑上用 YOLO 处理照片，Unity 加载真实检测结果并显示照片、检测框、类别和既有用水数据。
它适合先在 Unity Game 视图验证。Quest 实时相机、头显空间 UI 和端侧推理尚未接入。

## 1. 生成检测结果

使用 Python 3.10 或更高版本，在项目目录打开终端运行：

    python3 -m venv .venv-photo
    source .venv-photo/bin/activate
    python -m pip install -r Tools/requirements-photo.txt
    python Tools/detect_photo.py "/照片的完整路径.jpg"

第一次运行会下载 YOLO11n 模型，需要联网。推荐先用清晰的苹果或披萨照片。
脚本会纠正手机照片旋转方向，输出到 Assets/StreamingAssets/PhotoDetection：
photo.jpg 和 detections.json。Unity 显示的是处理后的同一张照片。

默认 COCO 模型在当前映射中只覆盖 Apple、Pizza。
杯子不会被当作 Coffee，瓶子不会被当作 Beer。
其他类别需要用这些名称训练检测模型：
apple, beef, beer, chocolate, coffee, eggs, pasta, pizza, rice, tofu。

已有自定义模型时：

    python Tools/detect_photo.py "/照片路径.jpg" --weights "/模型路径/best.pt"

## 2. 在 Unity 验证

1. Unity Hub 添加本项目，使用 6000.6.7f1 打开。
2. 等待导入完成，检查 Console 没有编译错误。
3. 菜单选择 WaterVis > Create Photo Detection Scene，按提示保存已有场景。
4. 点击 Play，在 Game 视图查看照片。
5. 苹果应显示 Apple、置信度和 822 L (per kg)，披萨应显示 Pizza 和 1259 L (per pizza)。
6. 把框位置与照片中的实物比较。用不含目标物的照片重新运行脚本，
   停止再进入 Play，检查是否显示 0 detections。
7. 如果显示 0，查看照片中是否属于模型支持类别、物体是否过小或遮挡。
   0 是真实模型结果。单张照片无法证明所有类别都识别正确。

822 L 等数字直接使用 DataManager 现有演示数据和计量单位，
不根据照片估算实物重量。数据本身需由项目作者核验。

## 后续 Quest 3

保留类别到 WorldObject 的映射，后续加入 PassthroughCameraAccess
和 Unity Inference Engine 实时推理，替换离线 JSON 输入。
当前照片预览为屏幕 UI，Quest 世界空间 UI 和 Quest 3 相机流程需单独实现、真机验证。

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
