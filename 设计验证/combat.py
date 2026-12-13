"""Seeded combat fixture for the design table. Only explicitly modelled cards may enter a fight."""
import argparse
import copy
import json
import math
import random
import re
from collections import Counter
from functools import lru_cache
from pathlib import Path
from statistics import mean, median

# Each stage retains earlier rewards. Each slot is an alternative acquisition, equally likely.
# A plus sign spends one upgrade. An empty alternative is a skip.
PACKAGES = {
    '应援': [['C01 C04 C12', 'C02 C10 C13'], ['U27 U28 U29', 'C12+ C13+ C04+', 'U02 U06 U01', 'C05 C20 C18'], ['R01 R18 R02', 'U29+ U28+ U02+', 'C08 C10 C13']],
    '形态': [['B04 C07 C02', 'C03 C10 C16'], ['U32 U19 U21', 'C06+ C02+ C03+', 'U04 U08 U03', 'C05 C16 C10'], ['R07 R03 R22', 'U04+ U21+ U08+', 'C02 C16 C10']],
    '复唱': [['C04 C06 C12', 'C09 C19 C10'], ['U34 U35 U24', 'C06+ C19+ C04+', 'U11 U12 U25', 'C05 C18 C10'], ['R07 R01 R03', 'U12+ U24+ U11+', 'C19 C09 C10']],
    '铁甲': [['TwinStrike PommelStrike Thunderclap','IronWave ShrugItOff TwinStrike'], ['Inflame Uppercut Bludgeon','TwinStrike+ PommelStrike+ IronWave+','Uppercut Inflame Bludgeon','Thunderclap ShrugItOff IronWave'], ['DemonForm Impervious','Inflame+ Bludgeon+ Uppercut+','ShrugItOff TwinStrike PommelStrike']],
    '猎手': [['DaggerThrow PoisonedStab DaggerSpray', 'Backflip Slice PoisonedStab'], ['Footwork NoxiousFumes BouncingFlask', 'Backflip+ DaggerSpray+ PoisonedStab+', 'Dash LegSweep BouncingFlask', 'Backflip DaggerSpray Slice'], ['Adrenaline Assassinate Afterimage', 'Footwork+ NoxiousFumes+ Dash+', 'Backflip PoisonedStab DaggerThrow']]
}
# Frozen vanilla fixtures, v0.111.1. Strike/Defend are shared with the design table.
VANILLA = {'Neutralize':0,'Survivor':1,'DaggerThrow':1,'PoisonedStab':1,'DaggerSpray':1,'Backflip':1,'Slice':0,'Footwork':1,'NoxiousFumes':1,'BouncingFlask':2,'Dash':2,'LegSweep':2,'Adrenaline':0,'Assassinate':0,'Afterimage':1}
VANILLA.update(Bash=2,TwinStrike=1,PommelStrike=1,Thunderclap=1,IronWave=1,ShrugItOff=1,Inflame=1,Uppercut=2,Bludgeon=3,DemonForm=3,Impervious=2)
FIXTURES = [('一幕', [58], [8, 13, 6], 8), ('二幕',[44,48,52], [6,4,8],10), ('三幕',[310],[20,12,28,16],12)]

@lru_cache(maxsize=None)
def value(text, pattern):
    match = re.search(pattern, text)
    if not match:
        raise ValueError((text,pattern))
    return int(match[1])

class Combat:
    def __init__(self, data, route, deck, seed, stage):
        self.data=data
        self.cards={c['id']:c for c in data['cards']}
        self.legacy=data['character']['design_version'].startswith('v4.3')
        self.silent=route=='猎手'
        self.iron=route=='铁甲'
        self.rng=random.Random(seed)
        self.stage=stage
        self.drawpile=deck[:]
        self.rng.shuffle(self.drawpile)
        if "Assassinate" in self.drawpile:
            self.drawpile.remove("Assassinate")
            self.drawpile.append("Assassinate")
        self.hand=[]
        self.discard=[]
        self.used=[]
        self.power=[]
        self.foes=FIXTURES[stage][1][:]
        self.weak=[0]*len(self.foes)
        self.vul=[0]*len(self.foes)
        self.poison=[0]*len(self.foes)
        self.turn=0
        self.hp=70 if self.silent else 80 if self.iron else data['character']['max_hp']
        self.block=self.energy=self.delay=self.attr=self.temp=self.generated=self.quality=0
        self.played=self.p=self.low=self.sw=self.reprises=self.drawn=self.damage=0
        self.pending_strength=0
        self.melody=None
        self.red=self.preview=self.high=False
        self.used_flags=set()
        self.lifetime=Counter()
        self.stage_counts=Counter()
        self.history=[]
        self.audit=[]
        self.trace=[]
        self.base_energy=(3 if self.silent or self.iron else data['character']['energy_per_turn'])+int(stage==2)
        self.base_draw=5 if self.silent or self.iron else data['character']['base_draw']

    def trial(self):
        result=copy.copy(self)
        for key in ('hand','drawpile','discard','used','power','foes','weak','vul','poison'):
            setattr(result,key,getattr(self,key).copy())
        result.lifetime=self.lifetime.copy()
        result.stage_counts=self.stage_counts.copy()
        result.used_flags=self.used_flags.copy()
        result.preview=True
        return result

    def info(self,card):
        id=card.rstrip('+')
        plus=card.endswith('+')
        c=self.cards.get(id)
        return (id,plus,c, c['upgraded_effect' if plus else 'effect'] if c else '')
    def cost(self,card):
        id,plus,c,_=self.info(card)
        n=c['upgraded_cost' if plus else 'cost'] if c else VANILLA[id]
        return n-int(id=='U25' and self.high)
    def draw(self,n):
        for _ in range(n):
            if len(self.hand)>=10: break
            if not self.drawpile:
                self.drawpile,self.discard=self.discard,[]
                if not self.preview:self.rng.shuffle(self.drawpile)
            if not self.drawpile:break
            card=self.drawpile.pop()
            self.hand.append('?' if self.preview else card)
            self.drawn+=1
    def generate(self,plus=False,bonus=True):
        self.generated+=1
        self.quality+=plus
        (self.hand if len(self.hand)<10 else self.discard).append('T01+' if plus else 'T01')
        if bonus:
            for k,power in enumerate(self.power):
                if power.rstrip('+')=='U27' and self.once(k):
                    self.generate(power.endswith('+'),False)
                    if '固定伤害' in self.info(power)[3]:
                        for j in self.living():self.hit(j,4,True)
    def recover(self):
        if len(self.hand)<10:
            for i,c in enumerate(self.used):
                if c.rstrip('+')=='T01':
                    self.hand.append(self.used.pop(i))
                    return True
        return False
    def once(self,key):
        if key in self.used_flags:return False
        self.used_flags.add(key)
        return True
    def living(self):return [i for i,h in enumerate(self.foes) if h>0]
    def target(self,random_target=False):
        alive=self.living()
        if not alive:return 0
        if random_target and not self.preview:return self.rng.choice(alive)
        return min(alive,key=self.foes.__getitem__)
    def hit(self,t,n,fixed=False):
        if self.foes[t]<=0:return
        amount=n if fixed else math.floor((n+(self.attr+self.temp if self.red or self.iron else 0))*(1.5 if self.vul[t] else 1))
        dealt=min(amount,self.foes[t])
        self.foes[t]-=dealt
        self.damage+=dealt
    def defend(self,n,fixed=False):
        self.block+=n+(self.attr+self.temp if not self.red and not self.iron and not fixed else 0)
    def switch(self,red):
        if red==self.red:return False
        self.red=red
        self.sw+=1
        for k,p in enumerate(self.power):
            id=p.rstrip('+')
            if id=='U32' and (self.legacy or self.once(k)):
                self.energy+=1
                if '临时力量' in self.info(p)[3]:self.temp+=1
            if id=='R22' and (self.legacy or self.once(k)):self.attr+=1
        return True
    def replay(self,limit=3,typ=None):
        if not self.melody or not self.living():return
        id,plus,c,_=self.info(self.melody)
        cost=c['upgraded_cost' if plus else 'cost']
        if cost>limit or (typ and typ!=c['type']):return
        self.effect(self.melody,True)
        self.reprises+=1
        if cost<=1:
            self.low+=1
            for k,p in enumerate(self.power):
                if p.rstrip('+')=='U34' and (self.legacy or self.once(k)):
                    self.draw(1+int(not self.legacy and p.endswith('+')))
                    if self.legacy and p.endswith('+') and self.once(k):self.energy+=1
    def fan_trigger(self):
        self.played+=1
        self.p+=1
        for k,power in enumerate(self.power):
            id,up,_,_=self.info(power)
            self.lifetime[k]+=1
            self.stage_counts[k]+=1
            n=(2 if id=='U28' or up or (id=='U29' and '第二次' in self.info(power)[3]) else 3)
            early_draw=id=='U28' and '打出粉丝后，抽1张牌' in self.info(power)[3] and '第二次' not in self.info(power)[3] and not self.legacy
            trigger=self.lifetime[k]%n==0 if self.legacy else self.stage_counts[k]==n
            if early_draw:trigger=self.stage_counts[k]<=1+up
            if id in ('U28','U29','R19') and trigger:
                if id=='U28':self.draw(1+int(up and not self.legacy and not early_draw))
                elif id=='U29':
                    self.attr+=1
                    e=self.info(power)[3]
                    if '固定伤害' in e:
                        for j in self.living():self.hit(j,value(e,r'造成(\d+)点'),True)
                else:self.recover()

    def effect(self,card,replay=False,choice=None):
        id,up,c,e=self.info(card)
        t=self.target(replay)
        h=sum(x.startswith('T01') for x in self.hand)
        def num(pattern):return value(e,pattern)
        def attack():return num(r'造成(\d+)点(?:群体)?伤害')
        def block():return num(r'获得(\d+)点格挡')
        def draw_n():return num(r'抽(\d+)张')
        def group(n,fixed=False):
            for j in self.living():self.hit(j,n,fixed)
        if id=='B01':self.hit(t,attack())
        elif id=='B02':self.defend(block())
        elif id=='B03':
            self.hit(t,attack())
            if self.red:self.vul[t]+=1
            else:self.defend(block())
        elif id=='B04':
            if choice:
                self.switch(not self.red)
                if '下回合获得1点力量' in e and self.once('B04'):self.pending_strength+=1
            self.defend(block())
        elif id=='T01':
            if self.red and '红：' in e:
                red=e.split('红：')[1]
                if '固定格挡' in red:self.defend(value(red,r'获得(\d+)点'),True)
                self.hit(t,num(r'造成(\d+)点'),True)
            else:self.defend(num(r'获得(\d+)点'),fixed='固定格挡' in e)
        elif id=='C01':
            bonus=min(3,h)*3
            if '本场每生成' in e and self.red:
                bonus=(self.generated if self.legacy else min(6,self.generated))*num(r'伤害(?:\+|增加)(\d+)')
            self.hit(t,attack()+(bonus if self.red else 0))
            if not self.red:self.generate('粉丝+' in e)
        elif id=='C02':
            self.hit(t,attack())
            if self.red:self.hit(t,attack())
            else:self.defend(block())
        elif id in ('C03','U11'):
            self.hit(t,attack())
            (self.vul if self.red else self.weak)[t]+=num(r'施加(\d+)层')
        elif id=='C04':
            self.hit(t,attack())
            if self.red:self.draw(draw_n())
            else:self.generate('粉丝+' in e)
        elif id=='C05':
            group(attack())
            if self.legacy:
                for j in self.living():(self.vul if self.red else self.weak)[j]+=1
            elif self.red:self.vul[self.target()]+=1
            else:self.defend(block())
        elif id=='C06':
            self.hit(t,attack())
            if self.red:
                other=num(r'其他敌人造成(\d+)点')
                for j in self.living():
                    if j!=t:self.hit(j,other)
            else:self.defend(block())
        elif id=='C07':
            changed=self.switch(True)
            self.hit(t,attack())
            if up and changed:self.draw(1)
        elif id=='C08':
            bonus=min(self.p,2)*2
            if self.legacy:bonus=self.played*num(r'伤害\+(\d+)')
            elif '每打出过3张' in e:bonus=min(self.played//3*2,8)
            self.hit(t,attack()+bonus)
        elif id=='C09':
            self.hit(t,attack())
            self.replay(1,None if up else ('攻击' if self.red else '技能'))
        elif id=='C10':
            self.hit(t,attack())
            self.draw(draw_n())
        elif id in ('C12','U16'):
            for _ in range(num(r'生成(\d+)张')):self.generate('粉丝+' in e)
        elif id=='C13':
            if self.legacy:
                n=sum(self.recover() for _ in range(2))
                if n==2:self.draw(1)
            else:
                self.defend(block())
                if self.recover() and '升级它' in e:self.hand[-1]='T01+'
        elif id=='C16':
            changed=self.switch(False)
            self.defend(block())
            if up and changed:self.recover()
        elif id=='C18':
            self.draw(draw_n())
            if self.red:self.delay+=1
            else:self.recover()
        elif id=='C19':
            if not self.legacy:self.defend(block())
            self.replay(2 if up else 1)
        elif id=='C20':
            limit=h if self.legacy else min(3,h)
            if self.red:
                self.defend(block())
                spent=min(3,h)
                for _ in range(spent):
                    index=next(i for i,x in enumerate(self.hand) if x.startswith('T01'))
                    self.used.append(self.hand.pop(index))
                group(spent*num(r'造成(\d+)点固定伤害'),True)
            else:self.defend(block()+limit*num(r'(?:格挡\+|格挡增加)(\d+)'))
        elif id=='U01':
            per=num(r'(?:伤害\+|伤害增加)(\d+)')
            quantity=(self.hand+self.used).count('T01+') if '消耗堆中' in e else self.quality
            self.hit(t,attack()+(quantity if self.legacy else min(4,quantity))*per)
        elif id=='U02':
            for _ in range(1+(self.p if self.legacy else min(self.p,2))):self.hit(t,attack())
        elif id=='U03':
            old=self.foes[t]
            self.hit(t,attack()+(0 if self.red else self.block if self.legacy else min(10,self.block//2)))
            if self.red:self.defend(old-self.foes[t] if self.legacy else min(10,old-self.foes[t]))
        elif id=='U04':
            for _ in range((4 if self.legacy else 3)+2*self.red):self.hit(t,attack())
            if not self.red:self.defend(block())
        elif id=='U06':
            bonus=(h if self.legacy else min(3,h))*num(r'(?:伤害\+|伤害增加)(\d+)')
            self.hit(t,attack()+(bonus if self.red else 0))
            if not self.red and h>=num(r'至少(\d+)张'):
                self.draw(1)
                if self.legacy:self.energy+=1
        elif id=='U08':
            self.hit(t,attack())
            if self.sw:
                if not self.red:self.draw(1)
                elif self.legacy:self.energy+=1
                else:self.delay+=1
        elif id=='U12':
            self.hit(t,attack()+(self.low*num(r'伤害\+(\d+)') if self.legacy else 0))
            self.replay(1)
        elif id=='U15':
            if self.legacy:self.energy+=h//2
            else:
                for _ in range(min(h,2)):
                    token=next(x for x in self.hand if x.startswith('T01'))
                    self.hand.remove(token)
                    self.used.append(token)
                    self.energy+=1
        elif id=='R16':
            target=next((x for x in self.used if not x.startswith('T01') and not
                         ('Ash Again' in e and x.rstrip('+')=='R16')),None)
            if target and len(self.hand)<10:
                self.used.remove(target)
                self.hand.append(target)
        elif id=='U19':self.attr+=num(r'获得(\d+)点力量')+int(bool(self.sw) and '额外获得' in e)
        elif id=='U21':
            self.switch(not self.red)
            self.draw(draw_n())
        elif id=='U24':
            if not self.legacy:self.defend(block())
            for _ in range(2 if '两次' in e else 1):self.replay(1)
        elif id=='U25':
            if '点格挡' in e:self.defend(block())
            self.replay()
        elif id=='R01':
            per=num(r'(?:伤害\+|伤害增加)(\d+)')
            group(attack()+(self.generated if self.legacy else min(self.generated,6))*per)
        elif id=='R02':
            extra=h//2 if self.legacy else min(2,h//2)
            if '本回合打出过粉丝' in e:extra=int(h>0)+int(self.p>0)
            for _ in range(2+extra):self.hit(t,attack())
        elif id=='R03':
            for _ in range(2 if self.legacy and up else 1):self.defend(block())
            group(num(r'红：造成(\d+)点') if self.red else self.block if self.legacy else min(self.block,24))
        elif id=='R07':
            dmg=9 if self.red and up else attack()
            for _ in range(3+int(self.red)):
                if replay and self.foes[t]<=0 and self.living():t=self.target(True)
                self.hit(t,dmg)
            if not self.red:
                for _ in range(2+int(up)):self.defend(block())
        elif id in ('U27','U28','U29','U32','U34','U35','R18','R19','R22'):
            self.power.append(card)
            if id=='R22' and choice and '可以切换' in e:self.switch(not self.red)
            if id=='R18':
                for _ in range(num(r'生成(\d+)张')):self.generate(up)
            if id=='R19':self.recover()
        elif id in VANILLA:self.vanilla(id,up,t)
        else:raise ValueError('Unsupported card '+card)

    def vanilla(self,id,up,t):
        if id=='Bash':
            self.hit(t,8+2*up)
            self.vul[t]+=2+up
        elif id=='TwinStrike':
            for _ in range(2):self.hit(t,5+2*up)
        elif id=='PommelStrike':
            self.hit(t,9+up)
            self.draw(1+up)
        elif id=='Thunderclap':
            for j in self.living():
                self.hit(j,4+3*up)
                self.vul[j]+=1
        elif id=='IronWave':
            self.defend(5+2*up)
            self.hit(t,5+2*up)
        elif id=='ShrugItOff':
            self.defend(8+3*up)
            self.draw(1)
        elif id=='Uppercut':
            self.hit(t,13)
            self.vul[t]+=1+up
            self.weak[t]+=1+up
        elif id=='Bludgeon':self.hit(t,32+10*up)
        elif id=='Impervious':self.defend(30+10*up)
        elif id=='Inflame':
            self.attr+=2+up
            self.power.append(id)
        elif id=='DemonForm':self.power.append(id)
        elif id=='Neutralize':
            self.hit(t,3+up)
            self.weak[t]+=1+up
        elif id=='Survivor':
            self.defend(8+3*up)
            self.drop()
        elif id=='DaggerThrow':
            self.hit(t,9+3*up)
            self.draw(1)
            self.drop()
        elif id=='PoisonedStab':
            self.hit(t,6+2*up)
            self.poison[t]+=3+up
        elif id=='DaggerSpray':
            for _ in range(2):
                for j in self.living():self.hit(j,4+2*up)
        elif id=='Backflip':
            self.defend(5+3*up)
            self.draw(2)
        elif id=='Slice':self.hit(t,6+3*up)
        elif id=='Footwork':
            self.attr+=2+up
            self.power.append(id)
        elif id=='NoxiousFumes':self.power.append(id+('+' if up else ''))
        elif id=='BouncingFlask':
            for _ in range(3+up):self.poison[self.target(True)]+=3
        elif id=='Dash':
            self.hit(t,10+3*up)
            self.defend(10+3*up)
        elif id=='LegSweep':
            self.defend(11+3*up)
            self.weak[t]+=2+up
        elif id=='Adrenaline':
            self.energy+=1+up
            self.draw(2)
        elif id=='Assassinate':
            self.hit(t,10+3*up)
            self.vul[t]+=1+up
        elif id=='Afterimage':self.power.append(id)
    def drop(self):
        if self.hand:
            card=next((c for c in self.hand if c=='B02' and self.block>=self.threat()),None)
            card=card or next((c for c in self.hand if c in ('B01','B02')),self.hand[-1])
            self.hand.remove(card)
            self.discard.append(card)

    def threat(self):
        pattern=FIXTURES[self.stage][2]
        return sum(math.floor(pattern[(self.turn-1+j)%len(pattern)]*(.75 if self.weak[j] else 1)) for j in self.living())
    def play(self,card,choice=False):
        cost=self.cost(card)
        assert card in self.hand and cost<=self.energy
        passive_block=self.power.count('Afterimage')
        self.hand.remove(card)
        self.energy-=cost
        self.effect(card,choice=choice)
        id,up,c,_=self.info(card)
        if c and c['melody']:
            self.melody=card
            if self.cost(card)>=2:
                self.high=True
                for k,p in enumerate(self.power):
                    if p.rstrip('+')=='U35' and self.once(k):self.delay+=1+p.endswith('+')
        self.block+=passive_block
        if (c and c['type']=='能力') or id in ('Footwork','NoxiousFumes','Afterimage','Inflame','DemonForm'):pass
        elif (c and c['upgraded_exhaust' if up else 'exhaust']) or id in ('Adrenaline','Assassinate','Impervious'):self.used.append(card)
        else:self.discard.append(card)
        if id=='T01':self.fan_trigger()
    def start(self):
        self.turn+=1
        self.attr+=self.pending_strength
        self.pending_strength=0
        self.energy=self.base_energy+self.delay
        self.p=self.sw=self.temp=self.block=self.delay=0
        self.high=False
        self.used_flags.clear()
        self.stage_counts.clear()
        self.draw(self.base_draw+(2 if self.silent and self.turn==1 else 0))
        if not (self.iron or self.silent) and self.turn<=2:self.generate()
        for p in self.power:
            if p=='DemonForm':self.attr+=3
            if p.startswith('R18'):self.generate(p.endswith('+'))
            if p.startswith('NoxiousFumes'):
                for j in self.living():self.poison[j]+=2+p.endswith('+')
    def score(self,s,card):
        id=card.rstrip('+')
        incoming=max(0,self.threat()-self.block)
        saved=incoming-max(0,s.threat()-s.block)
        hurt=s.damage-self.damage
        # Score only visible combat outcomes and counts of drawn cards. Do not inspect future identities.
        horizon=min(6,sum(self.foes)/24)
        progress=(1+horizon)*(s.attr-self.attr)+.8*horizon*(s.pending_strength-self.pending_strength)
        if len(s.power)>len(self.power):
            per_turn={'NoxiousFumes':3,'Footwork':.5,'Afterimage':3,'R18':3.5,'U29':2.4,
                      'R22':2.4,'U32':1.8,'U35':1.7,'U27':2,'U28':1.6,'U34':1.5,'Inflame':.5,'DemonForm':3.5}
            progress+=per_turn[id]*horizon
        if id=='T01' and saved==0 and hurt==0:progress-=3
        if s.melody and s.melody!=self.melody:progress+=1
        if self.red!=s.red:
            # Compare the same visible follow-up in both forms without peeking into the deck.
            other=s.trial()
            other.red=not s.red
            def best_follow(board):
                utility=0
                for x in dict.fromkeys(board.hand):
                    if x=='?' or x.rstrip('+') in ('B04','U21','C07','C16') or board.cost(x)>board.energy:continue
                    after=board.trial()
                    after.play(x)
                    saved=max(0,board.threat()-board.block)-max(0,after.threat()-after.block)
                    utility=max(utility,after.damage-board.damage+1.55*saved)
                return utility
            progress+=.85*(best_follow(s)-best_follow(other))
        fan_delta=sum(x.startswith('T01') for x in s.hand)-sum(x.startswith('T01') for x in self.hand)
        delta_energy=s.energy-self.energy
        return (hurt+(1.85 if self.hp<28 else 1.4)*saved+progress+1.8*fan_delta+1.8*(s.drawn-self.drawn)
                +1.7*(s.delay-self.delay)+2.1*delta_energy+1.7*(sum(s.poison)-sum(self.poison))
                +.8*(sum(s.vul)-sum(self.vul))+.7*(sum(s.weak)-sum(self.weak)))
    def run(self,trace=False,limit=None):
        for _ in range(limit or FIXTURES[self.stage][3]):
            self.start()
            opening=self.hand[:]
            energy=self.energy
            before=self.damage
            actions=[]
            while self.living():
                best=None
                for c in dict.fromkeys(self.hand):
                    if self.cost(c)>self.energy:continue
                    for choice in ((False,True) if c.rstrip('+')=='B04' or (c.rstrip('+')=='R22' and '可以切换' in self.info(c)[3]) else (False,)):
                        trial=self.trial()
                        trial.play(c,choice)
                        score=self.score(trial,c)
                        if score>0 and (best is None or score>best[0]):best=(score,c,choice)
                if best is None:break
                _,card,choice=best
                self.play(card,choice)
                actions.append(card+('↔' if choice else ''))
                if len(actions)>150:raise RuntimeError('Repeatable play sequence: '+str(actions[-10:]))
            for j in self.living():
                self.hit(j,self.poison[j],True)
                self.poison[j]=max(0,self.poison[j]-1)
            threat=self.threat()
            loss=max(0,threat-self.block)
            self.hp-=loss
            gap=max(0,min((self.cost(c) for c in self.hand),default=0)-self.energy)
            self.audit.append((self.damage-before==0, gap,loss,len(actions), self.attr,self.generated,self.reprises))
            self.history.append(self.damage)
            if trace:self.trace.append([self.turn,opening,energy,actions,self.block,threat,self.damage-before,self.hp])
            for c in self.hand[:]:
                _,up,model,_=self.info(c)
                if not model or not model['upgraded_retain' if up else 'retain']:
                    self.hand.remove(c)
                    self.discard.append(c)
            self.vul=[max(0,n-1) for n in self.vul]
            self.weak=[max(0,n-1) for n in self.weak]
            if self.hp<=0 or not self.living():break
        if self.iron and not self.living() and self.hp>0:self.hp=min(80,self.hp+6)
        return self

def deck_for(route,stage,seed,starter=False,character=None):
    rng=random.Random(seed)
    deck=(['B01']*5+['B02']*5+['Neutralize','Survivor'] if route=='猎手'
          else ['B01']*5+['B02']*5)
    if character and route not in ('铁甲','猎手'):
        deck=[card for card,count in character['initial_deck'].items() for _ in range(count)]
    if route=='铁甲':deck=['B01']*5+['B02']*4+['Bash']
    if not starter:
        if stage>=1:deck.remove('B01')
        if stage==2:deck.remove('B02')
        for slots in PACKAGES[route][:stage+1]:
            for slot in slots:deck.append(rng.choice(slot.split()))
    return deck

def quantile(nums,p):
    a=sorted(nums)
    return a[round((len(a)-1)*p)]

def simulate(data,n,offset=0):
    rows=[]
    for stage in range(3):
        for route in PACKAGES:
            fights=[Combat(data,route,deck_for(route,stage,i,character=data['character']),10000+i,stage).run(i==offset+7) for i in range(offset,offset+n)]
            d3=[f.history[min(2,len(f.history)-1)] for f in fights]
            turns=[a for f in fights for a in f.audit]
            wins=sum(not f.living() and f.hp>0 for f in fights)
            rows.append(dict(stage=stage,route=route,n=n,d3=[quantile(d3,q) for q in (.1,.5,.9)],
                zero=round(100*mean(a[0] for a in turns),1),idle=round(100*mean(a[3]==0 for a in turns),2),gap=round(mean(a[1] for a in turns),2),
                loss=round(mean(a[2] for a in turns),1),wins=wins,dead=sum(f.hp<=0 for f in fights),
                finish=round(mean(f.damage for f in fights),1),t8=round(median([f.history[min(7,len(f.history)-1)] for f in fights]),1),
                growth=[round(mean(a[k] for f in fights for a in f.audit[5:6]),2) if any(len(f.audit)>=6 for f in fights) else None for k in (4,5,6)],
                trace=fights[7].trace[:3] if n>7 else []))
    return rows
if __name__=='__main__':
    p=argparse.ArgumentParser()
    p.add_argument('data',type=Path)
    p.add_argument('--seeds',type=int,default=128)
    p.add_argument('--out',type=Path)
    p.add_argument('--offset',type=int,default=0)
    a=p.parse_args()
    result=simulate(json.loads(a.data.read_text(encoding='utf-8-sig')),a.seeds,a.offset)
    text=json.dumps(result,ensure_ascii=False,indent=2)
    if a.out:a.out.write_text(text+'\n',encoding='utf8')
    else:print(text)
