"""Shared model loading for photo and computer-camera detection."""


def load_model(weights, eggs=False):
    if eggs:
        from ultralytics import YOLOWorld
        model = YOLOWorld(weights or "yolov8s-worldv2.pt")
        model.set_classes([
            "apple", "beef", "beer", "chocolate", "coffee",
            "egg", "pasta", "pizza", "rice", "tofu",
            "table", "laptop", "computer monitor", "desktop computer", "chair",
        ])
        return model
    from ultralytics import YOLO
    return YOLO(weights or "yolo11n.pt")


# Normalize pretrained and text-prompt labels to Unity's stable object names.
TARGETS = {
    "egg": "Eggs", "eggs": "Eggs", "apple": "Apple", "beef": "Beef",
    "beer": "Beer", "chocolate": "Chocolate", "coffee": "Coffee",
    "pasta": "Pasta", "pizza": "Pizza", "rice": "Rice", "tofu": "Tofu",
    "chair": "Chair",
    "table": "Table", "dining table": "Table",
    "computer": "Computer", "laptop": "Computer",
    "computer monitor": "Computer", "desktop computer": "Computer",
}
