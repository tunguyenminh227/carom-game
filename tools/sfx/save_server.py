import http.server, os, re, sys
# Server tạm để praise-sfx.html gửi file WAV về: lưu vào tools/sfx/out/.
root=os.path.dirname(os.path.abspath(__file__))
os.makedirs(os.path.join(root,"out"),exist_ok=True)
class H(http.server.SimpleHTTPRequestHandler):
    def __init__(s,*a,**k): super().__init__(*a,directory=root,**k)
    def do_POST(s):
        m=re.search(r"name=([a-z0-9_]+)",s.path)
        n=int(s.headers.get("Content-Length",0)); data=s.rfile.read(n)
        open(os.path.join(root,"out",m.group(1)+".wav"),"wb").write(data)
        s.send_response(200); s.end_headers(); s.wfile.write(b"ok")
http.server.ThreadingHTTPServer(("127.0.0.1",8766),H).serve_forever()
