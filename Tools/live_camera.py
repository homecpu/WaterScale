"""Serve YOLO-annotated computer-camera frames to Unity over HTTP."""
import argparse
import json
import threading
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

TARGETS = {"egg": "Eggs", "apple": "Apple", "beef": "Beef", "beer": "Beer",
           "chocolate": "Chocolate", "coffee": "Coffee", "eggs": "Eggs",
           "pasta": "Pasta", "pizza": "Pizza", "rice": "Rice", "tofu": "Tofu"}


class Frames:
    def __init__(self):
        self.lock = threading.Lock()
        self.payload = {"error": "Camera starting"}
        self.updated = 0.0

    def publish(self, payload):
        with self.lock:
            self.payload = payload
            self.updated = time.monotonic()

    def read(self):
        with self.lock:
            if time.monotonic() - self.updated > 10:
                return {"error": "Camera stalled or disconnected"}
            return self.payload


def capture(args, frames, stop):
    import base64
    import cv2
    from detection_model import load_model

    camera = None
    try:
        model = load_model(args.weights, args.eggs)
        camera = cv2.VideoCapture(args.camera)
        camera.set(cv2.CAP_PROP_FRAME_WIDTH, 640)
        camera.set(cv2.CAP_PROP_FRAME_HEIGHT, 480)
        if not camera.isOpened():
            raise RuntimeError("Cannot open camera. Check macOS camera permission or --camera index.")
        sequence = 0
        black_frames = 0
        while not stop.is_set():
            ok, image = camera.read()
            if not ok:
                raise RuntimeError("Camera disconnected or frame capture failed")
            if not image.any():
                black_frames += 1
                if black_frames >= 10:
                    message = ("Camera is returning completely black frames. Uncover the camera, "
                               "check macOS camera permission, or restart with --camera 1.")
                    frames.publish({"error": message})
                    if black_frames == 10:
                        print(message, flush=True)
                stop.wait(0.1)
                continue
            black_frames = 0
            result = model.predict(image, conf=args.confidence, verbose=False)[0]
            detections = []
            for box in result.boxes:
                label = result.names[int(box.cls.item())].lower()
                if label not in TARGETS:
                    continue
                x1, y1, x2, y2 = box.xyxy[0].tolist()
                score = float(box.conf.item())
                kind = TARGETS[label]
                detections.append({"objectType": kind, "confidence": score})
                cv2.rectangle(image, (int(x1), int(y1)), (int(x2), int(y2)), (0, 255, 0), 2)
                cv2.putText(image, f"{kind} {score:.0%}", (int(x1), max(22, int(y1)-8)),
                            cv2.FONT_HERSHEY_SIMPLEX, 0.65, (0, 255, 0), 2)
            ok, jpeg = cv2.imencode(".jpg", image, [cv2.IMWRITE_JPEG_QUALITY, 75])
            if not ok:
                raise RuntimeError("JPEG encoding failed")
            sequence += 1
            frames.publish({"error": "", "sequence": sequence, "detections": detections,
                            "image": base64.b64encode(jpeg).decode("ascii")})
            stop.wait(0.03)
    except Exception as error:
        frames.publish({"error": str(error)})
        print(f"Camera error: {error}", flush=True)
    finally:
        if camera is not None:
            camera.release()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--camera", type=int, default=0)
    parser.add_argument("--weights", help="Optional model path; with --eggs use YOLO-World weights")
    parser.add_argument("--eggs", action="store_true", help="Use YOLO-World for apple, pizza and egg")
    parser.add_argument("--port", type=int, default=8765)
    parser.add_argument("--host", default="0.0.0.0")
    parser.add_argument("--confidence", type=float, default=0.35)
    args = parser.parse_args()
    frames, stop = Frames(), threading.Event()

    class Handler(BaseHTTPRequestHandler):
        def do_GET(self):
            if self.path not in ("/frame", "/health"):
                self.send_error(404)
                return
            payload = frames.read()
            if self.path == "/health":
                payload = {"error": payload.get("error", ""), "sequence": payload.get("sequence", 0)}
            body = json.dumps(payload).encode()
            self.send_response(200)
            self.send_header("Content-Type", "application/json")
            self.send_header("Cache-Control", "no-store")
            self.send_header("Content-Length", str(len(body)))
            self.end_headers()
            try:
                self.wfile.write(body)
            except (BrokenPipeError, ConnectionResetError):
                pass

        def log_message(self, *args):
            pass

    server = ThreadingHTTPServer((args.host, args.port), Handler)
    worker = threading.Thread(target=server.serve_forever, daemon=True)
    worker.start()
    print(f"Unity endpoint http://COMPUTER_IP:{args.port}/frame", flush=True)
    print("Egg mode: YOLO-World apple/pizza/egg." if args.eggs else "Default weights support Apple/Pizza.", flush=True)
    try:
        # AVFoundation must request macOS camera permission on the main thread.
        capture(args, frames, stop)
    except KeyboardInterrupt:
        pass
    finally:
        stop.set()
        server.shutdown()
        server.server_close()
        worker.join(timeout=3)


if __name__ == "__main__":
    main()
