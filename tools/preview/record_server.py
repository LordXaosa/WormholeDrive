"""Serves the preview folder and saves frames posted to /frame/<n> as JPEGs, for recording the loop video.
    python record_server.py <port> <preview folder> <frames folder>"""
import http.server, os, sys
port, root, frames = int(sys.argv[1]), sys.argv[2], sys.argv[3]
os.makedirs(frames, exist_ok=True)

class Handler(http.server.SimpleHTTPRequestHandler):
    def __init__(self, *a, **k):
        super().__init__(*a, directory=root, **k)

    def do_POST(self):
        name = os.path.basename(self.path)
        if not self.path.startswith("/frame/") or not name.isdigit():
            self.send_error(404)
            return
        data = self.rfile.read(int(self.headers["Content-Length"]))
        with open(os.path.join(frames, f"{int(name):05d}.jpg"), "wb") as f:
            f.write(data)
        self.send_response(204)
        self.end_headers()

    def log_message(self, *a):
        pass

http.server.ThreadingHTTPServer(("127.0.0.1", port), Handler).serve_forever()
