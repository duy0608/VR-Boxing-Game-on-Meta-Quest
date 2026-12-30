"""Ximi 1v1 lobby. Run one process per queue. No database or cloud account needed for practice."""
import asyncio
import argparse
import contextlib
import json
import os
import secrets
import time
from aiohttp import web, WSMsgType
from arena import Duel, FINISHED
from login import Google


class Peer:
    def __init__(self, socket, google_ok):
        self.socket = socket
        self.google_ok = google_ok
        self.out = asyncio.Queue(maxsize=48)
        self.uid = self.pin = self.identity = self.state = self.duel = None
        self.alias = self.name = ""
        self.side = 0
        self.expires = self.last_auth = 0.
        self.interval = self.last = time.monotonic()
        self.count = 0

    def send(self, **data):
        if self.socket.closed:
            return
        try:
            self.out.put_nowait(json.dumps(data,ensure_ascii=False,separators=(',',':')))
        except asyncio.QueueFull:
            # A client unable to consume snapshots is no longer a live opponent.
            self.last = 0

    async def write(self):
        while True:
            await asyncio.wait_for(self.socket.send_str(await self.out.get()),timeout=3)


class Lobby:
    def __init__(self, guests, google):
        self.guests,self.google = guests,google
        self.peers, self.waiting, self.rooms = set(), [], {}

    def leave(self, peer):
        if peer in self.waiting:
            self.waiting.remove(peer)
        if peer.duel is not None:
            _, players=self.rooms.pop(peer.duel.room)
            for p in players:
                if p is not peer:
                    p.send(type="left",message="Đối thủ đã rời trận hoặc mất kết nối. Trận đã hủy.")
                p.duel=None

    def join(self, peer, msg, now):
        if peer.uid is None and (not self.guests or msg.get('guest') is not True):
            peer.send(type="error",message="Hãy đăng nhập Google trước khi ghép trận.")
            return
        if peer.state or peer in self.waiting or peer.duel:
            return
        if peer.uid and any(p!=peer and p.uid==peer.uid and
                            (p.duel or p in self.waiting) for p in self.peers):
            peer.send(type="error",message="Tài khoản này đang tìm trận hoặc đã thi đấu.")
            return
        name = msg.get('alias','')
        if not isinstance(name,str):
            raise ValueError('name')
        name = ''.join(c for c in name if c.isalnum() or c in " -_.'")[:18].strip()
        peer.alias = name or "Võ sĩ "+str(secrets.randbelow(9000)+1000)
        peer.expires = now+120
        # Keep practice accounts separate from verified Google identities.
        first = next((p for p in self.waiting if not p.socket.closed and
                      p.expires>now and bool(p.uid)==bool(peer.uid)),None)
        if first is None:
            self.waiting.append(peer)
            peer.send(type="queued")
            return
        self.waiting.remove(first)
        room = secrets.token_hex(12)
        duel = Duel(room,now)
        players = [first,peer]
        self.rooms[room] = duel,players
        for side,p in enumerate(players):
            p.side,p.duel = side,duel
            p.send(type="matched",room=room,alias=players[1-side].alias)
            p.send(**duel.snapshot(side))

    def handle(self,p,data):
        now=time.monotonic()
        if now-p.interval >= 1:
            p.count=0
            p.interval=now
        p.count+=1
        if p.count>100 or not isinstance(data,dict):
            raise ValueError('message')
        p.last=now
        op=data.get('type')
        if op=="ping":
            p.send(type="pong")
        elif op=="leave":
            self.leave(p)
            p.send(type="lobby")
        elif op=="pose":
            if p.duel is not None:
                p.duel.input(p.side,data,now)
        elif op=="join":
            self.join(p,data,now)
        elif p.duel or p in self.waiting:
            return
        elif op=="login" and p.google_ok and not p.uid and now-p.last_auth>=2:
            p.last_auth=now
            p.send(type="authorize",url=self.google.start(p))
        elif op=="verify" and isinstance(data.get('code'),str):
            if self.google.verify(p,data['code']):
                p.send(type="account",name=p.name)
            elif p.pin:
                p.send(type="pin",message="Mã sai. Nhập lại mã trên trình duyệt.")
            else:
                p.send(type="error",message="Mã đã hết hạn. Đăng nhập lại.")
        elif op=="logout":
            self.google.cancel(p)
            p.uid,p.name=None,""
            p.send(type="account",name="")
        else:
            p.send(type="error",message="Thao tác không khả dụng. Vui lòng thử lại.")

    async def connection(self, request):
        # A native game has no browser Origin. This endpoint does not use cookies.
        if request.headers.get('Origin') or len(self.peers)>=128:
            raise web.HTTPForbidden()
        ws=web.WebSocketResponse(max_msg_size=4096,heartbeat=12,compress=False)
        await ws.prepare(request)
        local=request.remote in ('127.0.0.1','::1')
        p=Peer(ws,self.google.enabled and (not self.guests or local))
        self.peers.add(p)
        p.send(type="hello",version=1,guests=self.guests,google=p.google_ok)
        writer=asyncio.create_task(p.write())
        try:
            async for m in ws:
                if m.type!=WSMsgType.TEXT:
                    break
                try:
                    self.handle(p,json.loads(m.data))
                except (ValueError,KeyError,TypeError,OverflowError,RecursionError):
                    await ws.close(code=1008,message=b"Invalid message")
                    break
        finally:
            self.leave(p)
            self.peers.discard(p)
            self.google.cancel(p)
            writer.cancel()
            with contextlib.suppress(asyncio.CancelledError,ConnectionError,TimeoutError,RuntimeError):
                await writer
        return ws

    async def tick(self):
        while True:
            now=time.monotonic()
            for p in tuple(self.peers):
                if now-p.last>10:
                    self.leave(p)
                    if not p.socket.closed:
                        asyncio.create_task(p.socket.close(code=1001))
                elif p.expires<=now:
                    if p in self.waiting:
                        self.leave(p)
                        p.send(type="error",message="Hết 120 giây chờ. Hãy tìm lại.")
                    if p.state:
                        self.google.cancel(p)
                        p.send(type="error",message="Đã hết thời gian đăng nhập.")
            for room,(duel,players) in list(self.rooms.items()):
                duel.tick(now)
                for p in players:
                    p.send(**duel.snapshot(p.side))
                    if duel.phase==FINISHED:
                        p.duel=None
                if duel.phase==FINISHED:
                    del self.rooms[room]
            await asyncio.sleep(1/30)


def make_app(guests=True, google=None):
    lobby = Lobby(guests,google or Google())
    if not guests and (not lobby.google.enabled or lobby.google.local):
        raise ValueError("Public play requires Google OAuth credentials and PUBLIC_ORIGIN=https://...")
    app=web.Application(client_max_size=8192)
    async def run(app):
        task=asyncio.create_task(lobby.tick())
        yield
        task.cancel()
        with contextlib.suppress(asyncio.CancelledError):
            await task
    async def shutdown(app):
        await asyncio.gather(*(p.socket.close() for p in tuple(lobby.peers)))
    async def health(request):
        return web.json_response({"game":"Ximi","protocol":1,"practice":guests})
    app.cleanup_ctx.append(run)
    app.on_shutdown.append(shutdown)
    app.router.add_get('/health',health)
    app.router.add_get('/ws',lobby.connection)
    app.router.add_get('/oauth/google/callback',lobby.google.callback)
    return app


if __name__=="__main__":
    parser=argparse.ArgumentParser(description="Ximi VR Boxing PvP")
    modes=parser.add_mutually_exclusive_group()
    modes.add_argument('--lan',action='store_true',help='Practice on a trusted LAN only')
    modes.add_argument('--public',action='store_true',help='Google only, behind a TLS reverse proxy')
    modes.add_argument('--google',action='store_true',help='Prompt for Google Web credentials on the host PC')
    args=parser.parse_args()
    if args.google:
        from getpass import getpass
        print("Local Google sign-in. Registered URI: http://localhost:8787/oauth/google/callback")
        os.environ['PUBLIC_ORIGIN']='http://localhost:8787'
        if not os.getenv('GOOGLE_CLIENT_ID'):
            os.environ['GOOGLE_CLIENT_ID']=input("Google Web Client ID: ").strip()
        if not os.getenv('GOOGLE_CLIENT_SECRET'):
            os.environ['GOOGLE_CLIENT_SECRET']=getpass("Google Client Secret (hidden): ").strip()
        if not os.environ['GOOGLE_CLIENT_ID'] or not os.environ['GOOGLE_CLIENT_SECRET']:
            parser.error("Google sign-in needs both values. Use Start-Local.cmd for practice.")
    if args.lan:
        print("Private practice server. Do not forward port 8787 to the Internet.")
    web.run_app(make_app(not args.public),host="0.0.0.0" if args.lan else "127.0.0.1",
                port=8787,access_log=None)
