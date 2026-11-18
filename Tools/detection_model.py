"""Shared model loading for photo and computer-camera detection."""


def load_model(weights, eggs=False):
    if eggs:
        from ultralytics import YOLOWorld
        model = YOLOWorld(weights or "yolov8s-worldv2.pt")
        model.set_classes(["apple", "pizza", "egg"])
        return model
    from ultralytics import YOLO
    return YOLO(weights or "yolo11n.pt")
