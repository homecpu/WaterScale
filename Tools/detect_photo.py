"""Run YOLO once and write a Unity-readable photo and normalized detections."""
import argparse
import json
from pathlib import Path


def detect(photo, output, weights, eggs=False):
    from PIL import Image, ImageOps
    from detection_model import load_model

    output.mkdir(parents=True, exist_ok=True)
    image = ImageOps.exif_transpose(Image.open(photo)).convert("RGB")
    model = load_model(weights, eggs)
    names = {"egg": "Eggs", "apple": "Apple", "beef": "Beef", "beer": "Beer",
             "chocolate": "Chocolate", "coffee": "Coffee", "eggs": "Eggs",
             "pasta": "Pasta", "pizza": "Pizza", "rice": "Rice", "tofu": "Tofu"}
    result = model.predict(image, conf=0.35, verbose=False)[0]
    detections = []
    for box in result.boxes:
        label = result.names[int(box.cls.item())].lower()
        if label not in names:
            continue
        x1, y1, x2, y2 = box.xyxyn[0].tolist()
        detections.append(dict(objectType=names[label], confidence=float(box.conf.item()),
                               x=x1, y=y1, width=x2-x1, height=y2-y1))
    image.save(output / "photo.jpg")
    payload = dict(model=weights or ("yolov8s-worldv2.pt" if eggs else "yolo11n.pt"), detections=detections)
    (output / "detections.json").write_text(json.dumps(payload, indent=2), encoding="utf-8")
    print(f"Saved {len(detections)} target detections to {output}")
    print("Egg mode: apple/pizza/egg." if eggs else "Default COCO weights support Apple/Pizza here.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("photo", type=Path)
    parser.add_argument("--weights", help="Optional model path; with --eggs use YOLO-World weights")
    parser.add_argument("--eggs", action="store_true", help="Use YOLO-World for apple, pizza and egg")
    parser.add_argument("--output", type=Path,
                        default=Path(__file__).resolve().parents[1] / "Assets/StreamingAssets/PhotoDetection")
    args = parser.parse_args()
    detect(args.photo, args.output, args.weights, args.eggs)
