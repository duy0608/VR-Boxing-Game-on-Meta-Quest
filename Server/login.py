"""Google OIDC, browser authorization code flow. Only this server holds credentials."""
import asyncio
import hashlib
import base64
import os
import secrets
import time
from urllib.parse import urlencode, urlparse
from aiohttp import ClientSession, ClientTimeout, web


def token():
    return secrets.token_urlsafe(32)


class Google:
    def __init__(self):
        self.client = os.getenv("GOOGLE_CLIENT_ID", "").strip()
        self.secret = os.getenv("GOOGLE_CLIENT_SECRET", "").strip()
        origin = os.getenv("PUBLIC_ORIGIN", "http://localhost:8787").rstrip("/")
        u = urlparse(origin)
        self.local = u.hostname in ("localhost","127.0.0.1")
        if not u.hostname or u.username or u.password or u.path or u.query or u.fragment or (
            u.scheme!="https" and not (u.scheme=="http" and self.local)):
            raise ValueError("PUBLIC_ORIGIN must be an HTTPS origin or HTTP localhost")
        self.callback_url = origin+"/oauth/google/callback"
        if bool(self.client)!=bool(self.secret):
            raise ValueError("Set both Google OAuth variables or neither")
        self.enabled = bool(self.client)
        self.pending = {}
        if self.enabled:
            import jwt
            self.jwks = jwt.PyJWKClient("https://www.googleapis.com/oauth2/v3/certs",timeout=7)

    def cancel(self, peer):
        self.pending.pop(peer.state,None)
        peer.pin = peer.state = peer.identity = None

    def start(self, peer):
        self.cancel(peer)
        peer.state = token()
        peer.expires = time.monotonic()+180
        peer.attempts = 0
        verifier, nonce = token(), token()
        self.pending[peer.state] = (peer,nonce,verifier)
        challenge = base64.urlsafe_b64encode(hashlib.sha256(verifier.encode()).digest()).decode().rstrip('=')
        return 'https://accounts.google.com/o/oauth2/v2/auth?' + urlencode(dict(
            client_id=self.client,redirect_uri=self.callback_url,response_type='code',
            scope="openid profile",prompt="select_account",state=peer.state,nonce=nonce,
            code_challenge_method="S256",code_challenge=challenge))

    async def exchange(self, code, nonce, verifier):
        import jwt
        async with ClientSession(timeout=ClientTimeout(total=10)) as http:
            async with http.post("https://oauth2.googleapis.com/token",data=dict(
                code=code,code_verifier=verifier,client_id=self.client,client_secret=self.secret,
                grant_type="authorization_code",redirect_uri=self.callback_url),
                allow_redirects=False) as response:
                response.raise_for_status()
                raw = (await response.json())['id_token']
        key = await asyncio.to_thread(self.jwks.get_signing_key_from_jwt,raw)
        claims = jwt.decode(raw,key.key,algorithms=['RS256'],audience=self.client,
                            issuer=['accounts.google.com','https://accounts.google.com'],
                            options={'require':['iss','sub','aud','exp','iat','nonce']})
        if not secrets.compare_digest(claims['nonce'],nonce) or claims.get('azp',self.client)!=self.client:
            raise ValueError("invalid login")
        return (claims['sub'],str(claims.get('given_name') or "Võ sĩ")[:22])

    async def callback(self, request):
        def page(message,status=400):
            return web.Response(text="XIMI VR BOXING\n\n"+message, status=status,
                                headers={"Cache-Control":"no-store","Referrer-Policy":"no-referrer",
                                         "Content-Security-Policy":"default-src 'none'; frame-ancestors 'none'"})
        if self.local and request.remote not in ("127.0.0.1","::1"):
            return page("Hãy hoàn tất đăng nhập trên máy chủ cục bộ.",403)
        state=request.query.get('state','')
        item=self.pending.pop(state,None)
        if item is None:
            return page("Liên kết đã dùng hoặc không hợp lệ. Hãy thử lại từ game.")
        peer, nonce, verifier = item
        if time.monotonic()>=peer.expires:
            return page("Phiên đăng nhập đã hết hạn.")
        try:
            identity=await self.exchange(request.query['code'],nonce,verifier)
        except Exception:
            if peer.state==state:
                self.cancel(peer)
                peer.send(type="error",message="Không đăng nhập được Google. Hãy thử lại.")
            return page("Đã hủy hoặc không thể xác minh với Google. Quay lại game để thử lại.")
        if peer.state!=state or peer.socket.closed or time.monotonic()>=peer.expires:
            return page("Phiên đã đóng.")
        # Require possession of BOTH the browser and the original game connection.
        peer.pin = f"{secrets.randbelow(1000000):06d}"
        peer.identity = identity
        peer.expires = time.monotonic()+90
        peer.send(type="pin")
        return page("Mã ghép với game của bạn là "+peer.pin+
                    "\n\nNhập 6 số này vào cửa sổ Ximi vừa mở đăng nhập trong 90 giây. "
                    "Không gửi mã cho bất kỳ ai. Bạn có thể đóng trang sau khi nhập.",200)

    def verify(self, peer, pin):
        if peer.pin is None or time.monotonic()>=peer.expires:
            return False
        if len(pin)!=6 or not pin.isascii() or not secrets.compare_digest(pin,peer.pin):
            peer.attempts+=1
            if peer.attempts>=5:
                self.cancel(peer)
            return False
        peer.uid,peer.name=peer.identity
        self.cancel(peer)
        return True
