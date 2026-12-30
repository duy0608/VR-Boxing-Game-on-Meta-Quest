"""Server-owned boxing rules. All positions in metres, time is monotonic."""
from dataclasses import dataclass
from math import dist, isfinite, hypot, sin, cos, radians

COUNTDOWN, FIGHT, REST, FINISHED = 1, 2, 3, 4
COST = (20, 25, 30)
POWER = (16, 20, 23)


def clamp(x, lo, hi):
    return max(lo, min(hi, x))


def vector(v):
    if not isinstance(v, dict):
        raise ValueError("vector")
    xyz = tuple(v[k] for k in "xyz")
    if any(type(n) not in (float, int) or not isfinite(n) or abs(n) > 30 for n in xyz):
        raise ValueError("position")
    return xyz


def mirror(p, side):
    # Both clients face +Z at spawn. The second corner is rotated about (0, 0, .5).
    x, y, z = p
    return (-x, y, 1-z) if side else p


def pack(p, side):
    return dict(zip("xyz", (round(n, 4) for n in mirror(p, side))))


def segment_distance(point, a, b):
    delta = [v-u for u, v in zip(a, b)]
    t = clamp(sum((v-u)*d for v,u,d in zip(point,a,delta)) /
              max(1e-8, sum(d*d for d in delta)), 0, 1)
    return dist(point, [p+t*d for p,d in zip(a,delta)])


@dataclass
class Swing:
    hand: int
    kind: int
    start: float
    previous: tuple


class Boxer:
    def __init__(self, side, now):
        self.side, self.score, self.seq = side, 0, 0
        self.last_move, self.last_strike = now, -10
        self.hp, self.energy, self.tired = 100, 100., False
        self.root = mirror((0,0,0),side)
        self.head = mirror((0,1.68,0),side)
        self.hands = [mirror((x,1.46,.32),side) for x in (-.2,.2)]
        self.yaw = 180 * side
        self.guard, self.swing = 0, None
        self.credit = .05
        self.zone = 0
        self.blocked = False

    def pose(self, data, other, now):
        root, head, left, right = [mirror(vector(data[k]),self.side) for k in ('root','head','left','right')]
        yaw, guard = data['yaw'], data['guard']
        if type(yaw) not in (int,float) or not isfinite(yaw) or abs(yaw)>720 or type(guard)!=int or guard not in (0,1,2):
            raise ValueError('pose')
        # The movement budget replenishes with elapsed time, not packet count.
        self.credit = min(.26, self.credit + 1.95 * max(0, now-self.last_move))
        self.last_move = now
        x, _, z = self.root
        dx, dz = root[0]-x, root[2]-z
        n = hypot(dx,dz)
        used = min(self.credit,n)
        self.credit -= used
        x = clamp(x + dx*used/max(n,1e-6),-2.12,2.12)
        z = clamp(z + dz*used/max(n,1e-6),-1.62,2.62)
        if dist((x,0,z),other.root) >= .54:
            self.root = x,0,z
        x, _, z = self.root
        self.head = x+clamp(head[0]-root[0],-.25,.25),clamp(head[1],.85,2.05),z+clamp(head[2]-root[2],-.25,.25)
        self.yaw, self.guard = (yaw+180*self.side)%360,guard
        for i, p in enumerate((left,right)):
            offset = [p[k]-head[k] for k in range(3)]
            scale = min(1.,1.06/max(.001,dist((0,0,0),offset)))
            self.hands[i] = tuple(a+b*scale for a,b in zip(self.head,offset))

    def attack(self, hand, kind, now):
        if type(hand)!=int or hand not in (0,1) or type(kind)!=int or kind not in (0,1,2):
            raise ValueError("attack")
        if self.tired or self.energy < COST[kind] or now-self.last_strike < .22 or self.swing:
            return
        self.energy -= COST[kind]
        self.tired = self.energy < COST[0]
        self.last_strike = now
        self.swing = Swing(hand,kind,now,self.hands[hand])

    def regen(self, before, now):
        self.energy = min(100.,self.energy+16*max(0,now-max(before,self.last_strike+1.25)))
        if self.energy >= 40:
            self.tired = False

    def contact(self, target, now):
        swing = self.swing
        if not swing:
            return
        if now-swing.start > .24:
            self.swing = None
            return
        a, b = swing.previous, self.hands[swing.hand]
        swing.previous = b
        dx, dz = target.head[0]-self.head[0],target.head[2]-self.head[2]
        if dx*sin(radians(self.yaw)) + dz*cos(radians(self.yaw)) < .42*hypot(dx,dz):
            return
        x,y,z = target.head
        # PVP uses three simplified hit volumes, independent of local graphics/rig.
        for zone, drop, radius, mult in [(1,0,.201,1.4),(2,.32,.245,1.),(3,.59,.23,.9)]:
            if segment_distance((x,y-drop,z),a,b) > radius:
                continue
            facing = -dx*sin(radians(target.yaw))-dz*cos(radians(target.yaw)) > .2*hypot(dx,dz)
            blocked = facing and ((target.guard==1 and zone<=2) or (target.guard==2 and zone>=2))
            factor = mult * (.5 if blocked else 1.)
            target.hp = max(0,target.hp-round(POWER[swing.kind]*factor))
            self.score += round(10*factor)
            target.zone, target.blocked = zone,blocked
            self.swing = None
            return


class Duel:
    def __init__(self, room, now):
        self.room = room
        self.round = 1
        self.start_round(now)

    def start_round(self, now):
        self.phase, self.end, self.last = COUNTDOWN,now+3,now
        prev = getattr(self,'players',None)
        self.players = [Boxer(i,now) for i in range(2)]
        if prev:
            for p,old in zip(self.players,prev):
                p.score,p.seq = old.score,old.seq

    def input(self, side, data, now):
        if self.phase!=FIGHT or now>=self.end or data.get('room')!=self.room or data.get('round')!=self.round:
            return
        p = self.players[side]
        seq = data['seq']
        if type(seq)!=int or seq<=p.seq or seq>2147483647:
            return
        p.pose(data,self.players[1-side],now)
        p.seq = seq
        if data.get('hand',-1)!=-1:
            p.attack(data['hand'],data['kind'],now)

    def tick(self, now):
        for p in self.players:
            p.zone,p.blocked = 0,False
        if self.phase==COUNTDOWN and now>=self.end:
            self.phase,self.end = FIGHT,now+45
        elif self.phase==FIGHT:
            a,b = self.players
            for p,q in ((a,b),(b,a)):
                p.regen(self.last,now)
                p.contact(q,min(now,self.end))
            if min(a.hp,b.hp)<=0 or (now>=self.end and self.round>=3):
                self.phase,self.end = FINISHED,now
            elif now>=self.end:
                self.phase,self.end = REST,now+8
                a.swing = b.swing = None
        elif self.phase==REST and now>=self.end:
            self.round += 1
            self.start_round(now)
        self.last = now

    def snapshot(self, side):
        a,b = self.players[side],self.players[1-side]
        return dict(type="frame",room=self.room,round=self.round,phase=self.phase,
                    seconds=round(max(0,self.end-self.last),3),ack=a.seq,
                    hp=a.hp,otherHp=b.hp,score=a.score,otherScore=b.score,
                    energy=round(a.energy,3),otherEnergy=round(b.energy,3),
                    tired=a.tired,otherTired=b.tired,zone=a.zone,otherZone=b.zone,
                    blocked=a.blocked,otherBlocked=b.blocked,guard=b.guard,
                    mine=pack(a.root,side),root=pack(b.root,side),head=pack(b.head,side),
                    left=pack(b.hands[0],side),right=pack(b.hands[1],side),yaw=round((b.yaw+180*side)%360,2))
