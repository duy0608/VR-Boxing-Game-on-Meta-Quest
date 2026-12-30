import asyncio
import os
import time
import unittest
from unittest.mock import AsyncMock, patch
from urllib.parse import urlparse,parse_qs

from aiohttp.test_utils import TestClient, TestServer
from arena import Duel,pack,COUNTDOWN,FIGHT,REST,FINISHED
from login import Google
from server import make_app


def pose(room,seq,hand=-1,z=.35,y=1.68,guard=0,kind=0):
    return dict(type='pose',room=room,seq=seq,round=1,hand=hand,kind=kind,
                root=pack((0,0,0),0),head=pack((0,1.68,0),0),
                left=pack((0,y,z),0),right=pack((.2,1.46,.3),0),yaw=0,guard=guard)


class Rules(unittest.TestCase):
    def setUp(self):
        self.duel=Duel('a',0)
        self.a,self.b=self.duel.players
        self.duel.tick(3)

    def test_stamina_and_recovery(self):
        for i in range(5):
            now=4+i*.3
            self.duel.input(0,pose('a',i+1,0),now)
            self.duel.tick(now+.25)
        self.assertEqual(self.a.energy,0)
        self.assertEqual(self.b.hp,100)
        self.assertTrue(self.a.tired)
        self.duel.input(0,pose('a',8,0),6)
        self.assertIsNone(self.a.swing)
        self.duel.tick(8)
        self.assertTrue(self.a.tired)
        self.duel.tick(9.2)
        self.assertFalse(self.a.tired)
        self.duel.tick(30)
        self.assertEqual(self.a.energy,100)

    def test_clocks_and_points(self):
        self.a.score=10
        self.a.hp=2
        self.a.energy=5
        self.duel.tick(48)
        self.assertEqual(self.duel.phase,REST)
        self.duel.tick(56)
        self.assertEqual(self.duel.phase,COUNTDOWN)
        self.assertEqual(self.duel.players[0].hp,100)
        self.assertEqual(self.duel.players[0].energy,100)
        for t in (59,104,112,115,160):
            self.duel.tick(t)
        self.assertEqual((self.duel.phase,self.duel.round),(FINISHED,3))
        self.assertEqual(self.duel.snapshot(1)['otherScore'],10)

    def test_both_sides_and_heavy_strikes(self):
        for i in (0,1):
            msg=pose("a",1,hand=1,kind=i+1)
            msg["right"]=pack((0,1.36,.91),0)
            self.duel.input(i,msg,4)
        self.duel.tick(4.01)
        self.assertEqual((self.a.energy,self.b.energy),(75,70))
        self.assertEqual((self.a.hp,self.b.hp),(77,80))
        self.assertEqual(self.duel.snapshot(1)["otherHp"],self.a.hp)

    def test_block_and_dedupe(self):
        self.duel.input(1,pose('a',1,guard=1),4)
        self.duel.input(0,pose('a',1,0,.88),4)
        self.duel.tick(4.01)
        self.assertEqual(self.b.hp,89)
        self.assertTrue(self.b.blocked)
        self.duel.input(0,pose('a',1,0,.9),5)
        self.duel.tick(5)
        self.assertEqual(self.b.hp,89)
        self.assertEqual(self.a.energy,80)

    def test_double_ko(self):
        for i in (0,1):
            self.duel.players[i].hp=1
            self.duel.input(i,pose('a',1,0,.9),4)
        self.duel.tick(4.01)
        self.assertEqual((self.duel.phase,self.a.hp,self.b.hp),(FINISHED,0,0))

    def test_wrong_room_invalid_data_and_bounds(self):
        self.duel.input(0,pose('stale',1,0,.95),5)
        self.assertEqual(self.a.energy,100)
        with self.assertRaises(ValueError):
            self.duel.input(0,pose('a',2,0,float('nan')),6)
        for i in range(10):
            self.duel.input(0,dict(pose('a',i+3),root={'x':12,'y':0,'z':0}),7)
        self.assertLessEqual(self.a.root[0],.26)

    def test_head_slip_and_miss(self):
        p=pose('a',1)
        p['head']['x']=.18  # Max Q/E lean in DesktopSlip
        self.duel.input(1,p,4)
        self.duel.input(0,pose('a',1,0,1.0),4)
        self.duel.tick(4.01)
        self.assertEqual(self.b.hp,100)
        self.assertEqual(self.a.energy,80)

    def test_guard_only_protects_covered_targets(self):
        for part,guard,hp in [(1.09,2,93),(1.09,1,86),(1.68,2,78),(1.68,1,89)]:
            d=Duel('a',0)
            d.tick(3)
            d.input(1,pose('a',1,guard=guard),4)
            d.input(0,pose('a',1,0,.90,y=part),4)
            d.tick(4.01)
            self.assertEqual(d.players[1].hp,hp)

    def test_reject_spam_and_wrong_round(self):
        self.duel.input(0,pose('a',1,0,.9),4)
        self.duel.tick(4.01)
        for i in range(2,40):
            self.duel.input(0,pose('a',i,0,.9),4.03)
        self.duel.input(0,dict(pose('a',45,0,.9),round=2),4.4)
        self.duel.tick(4.5)
        self.assertEqual(self.a.energy,80)
        self.assertEqual(self.b.hp,78)


async def receive(ws, name):
    async with asyncio.timeout(7):
        while True:
            m=await ws.receive_json()
            if m['type']==name:
                return m
            if m['type']=='error':
                raise AssertionError(m)


class Network(unittest.IsolatedAsyncioTestCase):
    async def asyncSetUp(self):
        with patch.dict(os.environ,{'GOOGLE_CLIENT_ID':'test-client','GOOGLE_CLIENT_SECRET':'fixture',
                                    'PUBLIC_ORIGIN':'http://localhost:8787'}):
            self.google=Google()
        self.client=TestClient(TestServer(make_app(True,self.google)))
        await self.client.start_server()
        self.a,self.b=await self.connect(),await self.connect()

    async def connect(self):
        ws=await self.client.ws_connect('/ws')
        self.assertTrue((await receive(ws,'hello'))['guests'])
        return ws

    async def asyncTearDown(self):
        await self.client.close()

    async def pair(self):
        await self.a.send_json(dict(type='join',alias='Duy',guest=True))
        await receive(self.a,'queued')
        await self.b.send_json(dict(type='join',alias='Khoa',guest=True))
        a,b=await receive(self.a,'matched'),await receive(self.b,'matched')
        self.assertEqual(a['room'],b['room'])
        self.assertEqual(a['alias'],'Khoa')
        return a['room']

    async def test_two_client_match(self):
        async with asyncio.timeout(9):
            await self.play_and_disconnect()

    async def play_and_disconnect(self):
        room=await self.pair()
        await self.a.send_json(pose(room,1,0,.9))
        for ws in (self.a,self.b):
            while (f:=await receive(ws,'frame'))['phase']!=FIGHT:
                self.assertEqual(f['hp'],100)
        await self.a.send_json(pose(room,2,0,.35))
        await asyncio.sleep(.06)
        await self.a.send_json(pose(room,3,z=.94))
        while (a:=await receive(self.a,'frame'))['score']==0:
            self.assertLess(a['ack'],4)
        while (b:=await receive(self.b,'frame'))['otherScore']==0:
            pass
        self.assertEqual((a['energy'],b['otherEnergy'],b['hp'],a['otherHp']),(80,80,78,78))
        self.assertEqual(a['score'],14)
        await self.a.close()
        await receive(self.b,'left')
        await self.b.send_json(dict(type='join',guest=True))
        await receive(self.b,'queued')

    async def test_four_guests_get_two_isolated_rooms(self):
        r1=await self.pair()
        c,d=await self.connect(),await self.connect()
        await c.send_json(dict(type='join',guest=True))
        await receive(c,'queued')
        await d.send_json(dict(type='join',guest=True))
        r2=(await receive(c,'matched'))['room']
        self.assertNotEqual(r1,r2)
        self.assertEqual((await receive(d,'matched'))['room'],r2)
        await self.a.send_json(dict(type='leave'))
        await receive(self.b,'left')
        self.assertEqual((await receive(c,'frame'))['room'],r2)
        await d.send_json(dict(type='leave'))
        await receive(c,'left')

    async def test_cancel_and_no_ghost(self):
        await self.a.send_json(dict(type='join',guest=True))
        await receive(self.a,'queued')
        await self.a.send_json(dict(type='leave'))
        await receive(self.a,'lobby')
        await self.b.send_json(dict(type='join',guest=True))
        await receive(self.b,'queued')
        await self.a.send_json(dict(type='join',guest=True))
        await receive(self.a,'matched')
        await self.a.send_json(dict(type='leave'))
        await receive(self.b,'left')

    async def test_browser_pairing_with_mock_google(self):
        self.google.exchange=AsyncMock(return_value=('same-user','Duy'))
        for ws in (self.a,self.b):
            await ws.send_json(dict(type='login'))
            q=parse_qs(urlparse((await receive(ws,'authorize'))['url']).query)
            self.assertIn('nonce',q)
            self.assertNotIn('client_secret',q)
            path='/oauth/google/callback?state='+q['state'][0]+'&code=mock'
            page=await self.client.get(path)
            self.assertEqual(page.status,200)
            pin=(await page.text()).split('là ')[1][:6]
            self.assertEqual((await self.client.get(path)).status,400)
            await receive(ws,'pin')
            await ws.send_json(dict(type='verify',code='wrong'))
            await receive(ws,'pin')
            await ws.send_json(dict(type='verify',code=pin))
            self.assertEqual((await receive(ws,'account'))['name'],'Duy')
        await self.a.send_json(dict(type='join'))
        await receive(self.a,'queued')
        await self.b.send_json(dict(type='join'))
        self.assertIn('Tài khoản',(await receive(self.b,'error'))['message'])
        await self.b.send_json(dict(type='logout'))
        self.assertEqual((await receive(self.b,'account'))['name'],'')
        await self.b.send_json(dict(type='join',guest=True))
        await receive(self.b,'queued')

    async def test_two_unique_google_players_with_mock_provider(self):
        self.google.exchange=AsyncMock(side_effect=[('account1','A'),('account2','B')])
        for ws in (self.a,self.b):
            await ws.send_json(dict(type='login'))
            url=(await receive(ws,'authorize'))['url']
            state=parse_qs(urlparse(url).query)['state'][0]
            page=await self.client.get('/oauth/google/callback?state='+state+'&code=test')
            code=(await page.text()).split('là ')[1][:6]
            await receive(ws,'pin')
            await ws.send_json(dict(type='verify',code=code))
            await receive(ws,'account')
        await self.a.send_json(dict(type='join',guest=False,alias="One"))
        await receive(self.a,'queued')
        await self.b.send_json(dict(type='join',guest=False,alias="Two"))
        match1,match2=await receive(self.a,'matched'),await receive(self.b,'matched')
        self.assertEqual(match1['room'],match2['room'])
        self.assertEqual((match1['alias'],match2['alias']),("Two","One"))

    async def test_google_id_token_checks_with_ephemeral_key(self):
        # No real browser account, external network, or credentials needed in CI.
        import jwt
        from cryptography.hazmat.primitives.asymmetric import rsa
        from unittest.mock import MagicMock
        private=rsa.generate_private_key(public_exponent=65537,key_size=2048)
        now=int(time.time())
        claims=dict(iss='https://accounts.google.com',sub='user',aud='test-client',
                    iat=now,exp=now+600,nonce='n',given_name='Duy')
        self.google.jwks=MagicMock()
        self.google.jwks.get_signing_key_from_jwt.return_value.key=private.public_key()
        with patch('login.ClientSession') as http:
            response=MagicMock()
            http.return_value.__aenter__.return_value.post=response
            reply=response.return_value.__aenter__.return_value
            reply.raise_for_status=MagicMock()
            async def verify(**overrides):
                raw=jwt.encode({**claims,**overrides},private,algorithm="RS256")
                reply.json=AsyncMock(return_value={'id_token':raw})
                return await self.google.exchange("code","n","verifier")
            self.assertEqual(await verify(),("user","Duy"))
            for field,value in [('aud','other'),('nonce','wrong'),('azp','other'),
                                ('exp',now-600),('iss','untrusted')]:
                with self.assertRaises((jwt.InvalidTokenError,ValueError)):
                    await verify(**{field:value})

    async def test_invalid_state_no_guest_fallback(self):
        self.assertEqual((await self.client.get('/oauth/google/callback?state=bogus')).status,400)
        await self.a.send_json(dict(type='join',uid="pretend",verified=True))
        await receive(self.a,'error')

if __name__=='__main__':
    unittest.main()
