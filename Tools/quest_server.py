"""Run YOLO on JPEG frames uploaded by a Quest headset over USB reverse or LAN."""
import argparse
import base64
import io
import json
import threading
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

from detection_model import TARGETS, load_model


def infer(model, jpeg, confidence, sequence):
    import cv2
    import numpy as np
    from PIL import Image

    with Image.open(io.BytesIO(jpeg)) as source:
        if source.width * source.height > 4096 * 4096:
            raise ValueError("Image too large")
        image = cv2.cvtColor(np.array(source.convert("RGB")), cv2.COLOR_RGB2BGR)
    result = model.predict(image, conf=confidence, verbose=False)[0]
    detections = []
    for box in result.boxes:
        kind = TARGETS.get(result.names[int(box.cls.item())].lower())
        if kind is None:
            continue
        score = float(box.conf.item())
        x1, y1, x2, y2 = map(int, box.xyxy[0].tolist())
        height, width = image.shape[:2]
        detections.append({"objectType": kind, "confidence": score,
                           "x": x1 / width, "y": y1 / height,
                           "width": (x2-x1) / width, "height": (y2-y1) / height})
        cv2.rectangle(image, (x1, y1), (x2, y2), (0, 255, 0), 2)
        cv2.putText(image, f"{kind} {score:.0%}", (x1, max(22, y1-8)),
                    cv2.FONT_HERSHEY_SIMPLEX, 0.65, (0, 255, 0), 2)
    ok, encoded = cv2.imencode(".jpg", image, [cv2.IMWRITE_JPEG_QUALITY, 75])
    if not ok:
        raise ValueError("JPEG encoding failed")
    return {"error": "", "sequence": sequence, "detections": detections,
            "image": base64.b64encode(encoded).decode("ascii")}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--weights")
    parser.add_argument("--eggs", action="store_true", help="Use YOLO-World with all WaterVis food classes, table, computer and chair")
    parser.add_argument("--port", type=int, default=8765)
    parser.add_argument("--host", default="127.0.0.1")
    parser.add_argument("--confidence", type=float, default=0.35)
    args = parser.parse_args()
    print("Loading YOLO...", flush=True)
    model = load_model(args.weights, args.eggs)
    lock = threading.Lock()
    sequence = 0

    class Handler(BaseHTTPRequestHandler):
        def respond(self, code, payload):
            body = json.dumps(payload).encode()
            self.send_response(code)
            self.send_header("Content-Type", "application/json")
            self.send_header("Content-Length", str(len(body)))
            self.send_header("Cache-Control", "no-store")
            self.end_headers()
            try:
                self.wfile.write(body)
            except (BrokenPipeError, ConnectionResetError):
                pass

        def do_GET(self):
            if self.path == "/health":
                self.respond(200, {"source": "Quest headset upload", "sequence": sequence})
            else:
                self.respond(404, {"error": "POST a JPEG to /detect"})

        def do_POST(self):
            nonlocal sequence
            if self.path != "/detect":
                self.respond(404, {"error": "Unknown endpoint"})
                return
            try:
                length = int(self.headers.get("Content-Length", "0"))
                if not 0 < length <= 4 * 1024 * 1024:
                    self.respond(413, {"error": "JPEG must be between 1 byte and 4 MB"})
                    return
                self.connection.settimeout(10)
                jpeg = self.rfile.read(length)
                with lock:
                    sequence += 1
                    payload = infer(model, jpeg, args.confidence, sequence)
                self.respond(200, payload)
                if sequence % 30 == 1:
                    print(f"Quest frame {sequence}: {payload['detections']}", flush=True)
            except Exception as error:
                self.respond(400, {"error": str(error)})

        def log_message(self, *args):
            pass

    server = ThreadingHTTPServer((args.host, args.port), Handler)
    print(f"Ready: POST headset JPEG to http://{args.host}:{args.port}/detect", flush=True)
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        pass
    finally:
        server.server_close()


if __name__ == "__main__":
    main()
