"""Validate the design contract, render its player reference, and reproduce targeted balance cases."""
import argparse
import json
import random
import re
from collections import Counter
from pathlib import Path
from combat import Combat

ROOT=Path(__file__).resolve().parents[1]
DATA=ROOT/'Gawr_Gura_v4.4_Beta_完整数据表.json'
DOC=ROOT/'Gawr_Gura_v4.4_Beta_完整角色设计档案.md'
RARITIES=('普通','罕见','稀有')
TYPES=('攻击','技能','能力')
FLAGS=('retain','exhaust','innate','has_blue_red_branches')
LABELS=('保留','消耗','固有')

def require(condition,message):
    if not condition:raise ValueError(message)

def load(path):
    def unique(pairs):
        result={}
        for k,v in pairs:
            require(k not in result,'JSON 重复键 '+k)
            result[k]=v
        return result
    def invalid(s):raise ValueError(s)
    return json.loads(path.read_text(encoding='utf-8-sig'),object_pairs_hook=unique,parse_constant=invalid)

def stats(data):
    cards=data['cards']
    regular=[c for c in cards if c['pool']=='常规']
    def dist(key,rows):return dict(sorted(Counter(str(c[key]) for c in rows).items()))
    grid={r:dist('type',[c for c in regular if c['rarity']==r]) for r in RARITIES}
    return dict(total_card_types=len(cards),regular_cards=len(regular),regular_rarity=dist('rarity',regular),
        regular_types=dist('type',regular),regular_rarity_type=grid,base_costs=dist('cost',regular),
        upgraded_costs=dist('upgraded_cost',regular),pool_sizes=dist('pool',cards),
        melody_ids=[c['id'] for c in regular if c['melody']],
        active_reprise_ids=[c['id'] for c in regular if c['active_reprise']],
        relic_count=len(data['relics']),potion_count=len(data['potions']))

def validate(d):
    def fields(obj,keys):
        require(all(k in obj and obj[k] is not None for k in keys.split()),f'缺字段 {obj.get("id",keys)}')
    fields(d,'character cards relics potions core_rules stats archetypes revision')
    char=d['character']
    fields(char,'name title game design_version max_hp starting_gold energy_per_turn base_draw initial_form initial_relic initial_deck core_mechanics design_status')
    require('initial_melody' in char and char['initial_melody'] is None,'初始旋律')
    cards=d['cards']
    ids=[x['id'] for k in ('cards','relics','potions') for x in d[k]]
    require(len(ids)==len(set(ids)),'跨表重复 ID')
    expected={f'{p}{i:02}' for p,n in zip('BCURMATLP',(4,20,35,25,5,2,1,9,3)) for i in range(1,n+1)}
    require(set(ids)==expected,'缺少或意外的设计编号')
    require(len(set(c['name'] for c in cards))==len(cards),'同名冲突')
    for c in cards:
        fields(c,'id name type rarity cost upgraded_cost effect upgrade upgraded_effect pool melody active_reprise theme design_role')
        for k in ('name','theme','effect','upgrade','upgraded_effect','design_role'):
            require(type(c[k]) is str and bool(c[k].strip()),c['id']+' '+k)
        require(c['type'] in TYPES,c['id']+' 牌型')
        pool='常规' if c['id'] in ('B03','B04') else {'B':'初始','C':'常规','U':'常规','R':'常规','M':'联机','A':'远古','T':'衍生'}[c['id'][0]]
        require(c['pool']==pool,c['id']+' 入池')
        rar=('基础' if c['id'] in ('B01','B02') else '普通' if c['id'] in ('B03','B04') else
             {'B':'基础','C':'普通','U':'罕见','R':'稀有','A':'远古','T':'衍生'}.get(c['id'][0]))
        require(c['rarity']==rar if rar else c['rarity'] in ('罕见','稀有'),c['id']+' 稀有度')
        require(all(type(c[k]) is bool for k in ('melody','active_reprise')),c['id']+' 标签')
        for p,e in (('','effect'),('upgraded_','upgraded_effect')):
            cost=c[p+'cost']
            require((c['id']=='R04' and cost=='X') or (c['id']!='R04' and type(cost) is int and 0<=cost<=3),c['id']+' 费用')
            for k in FLAGS:require(type(c.get(p+k)) is bool,c['id']+' '+p+k)
            for k,tag in zip(FLAGS,LABELS):
                present=bool(re.search(r'(?:^|[。；])'+tag+'。',c[e]))
                require(c[p+k]==present,c['id']+' '+p+k)
            require(c[p+'has_blue_red_branches']==('蓝：' in c[e] and '红：' in c[e]),c['id']+' 双分支')
            require(c['melody']==c[e].startswith('主旋律。'),c['id']+' 主旋律')
            if c['melody']:
                require(c['type']!='能力' and not c[p+'exhaust'] and not c['active_reprise'] and bool(c.get('reprise_targeting')),c['id']+' 可复唱性')
        require((c['cost'],c['effect'])!=(c['upgraded_cost'],c['upgraded_effect']),c['id']+' 空升级')
    s=stats(d)
    require(s==d['stats'],'派生统计不符')
    require(s['regular_rarity']==dict(zip(RARITIES,(22,35,25))) and s['regular_cards']==82,'常规奖励池构成')
    for r in RARITIES:
        for t in TYPES:
            n=s['regular_rarity_type'][r].get(t,0)
            require(n==0 if (r,t)==('普通','能力') else n>=3,r+t+' 药水换牌的不同候选数')
    for item in d['relics']+d['potions']:
        fields(item,'id name rarity effect')
        require(all(isinstance(item[k],str) and item[k].strip() for k in ('id','name','rarity','effect')),item['id'])
    require(all(isinstance(x.get('role'),str) and x['role'] for x in d['relics']),'遗物定位')
    require(char['initial_relic'] in {r['id'] for r in d['relics'] if r['rarity']=='初始'},'初始遗物')
    require(char['initial_deck']=={'B01':5,'B02':5},'初始牌组')
    require(len(d['archetypes'])==3,'主流派数量')
    for name,roles in d['archetypes'].items():
        for role in ('启动','引擎','润滑','终端'):
            members=roles[role]
            require(members and len(members)==len(set(members)) and set(members)<=set(c['id'] for c in cards if c['pool'] in ('常规','初始')),name+role)
    for group,rules in d['core_rules'].items():
        require(isinstance(rules,list) and all(isinstance(x,str) and x.strip() for x in rules),group)
        for ref in re.findall(r'(?<![A-Za-z])[BCURMATLP]\d{2}(?!\d)',' '.join(rules)):
            require(ref in ids,'无效规则引用 '+ref)

def table(header,rows):
    def row(cells):return '| '+' | '.join(str(c).replace('|','\\|') for c in cells)+' |'
    return '\n'.join([row(header),row(['---']*len(header)),*(row(r) for r in rows)])

def render(d):
    char=d['character'];s=d['stats'];cards=d['cards']
    doc=['# Gawr Gura · 古拉角色设计档案',f"{char['design_version']} · {d['revision']['target_game']}。{char['design_status']}",
         '## 开局',table(['角色','生命','金币','每回合能量','每回合抽牌','初始形态','主旋律'],[[
         char['name']+' / '+char['title'],char['max_hp'],char['starting_gold'],char['energy_per_turn'],char['base_draw'],char['initial_form'],'无' if char['initial_melody'] is None else char['initial_melody']]]),
         '初始卡组为'+'、'.join(f"{i} {next(c['name'] for c in cards if c['id']==i)} ×{n}" for i,n in char['initial_deck'].items())+'。初始遗物为'+char['initial_relic']+' '+next(r['name'] for r in d['relics'] if r['id']==char['initial_relic'])+'。',
         '## 构筑',table(['路线','起手组件','引擎','过渡与润滑','终端'],[[name,*['、'.join(roles[k]) for k in ('启动','引擎','润滑','终端')]] for name,roles in d['archetypes'].items()])]
    for name,roles in d['archetypes'].items():doc.append(f"**{name}**　{roles['决策']}")
    doc+=['## 奖励池',table(['稀有度','攻击','技能','能力','合计'],[[r,*[s['regular_rarity_type'][r].get(t,0) for t in TYPES],s['regular_rarity'][r]] for r in RARITIES]),
          table(['费用','0','1','2','3','X'],[[label,*[s[key].get(c,0) for c in ('0','1','2','3','X')]] for label,key in [('基础','base_costs'),('升级','upgraded_costs')]]),
          '## 卡牌','费用以基础 → 升级表示。两栏均写完整效果。卡面中的保留、消耗、固有和主旋律适用于该栏。']
    for pool,title in (('初始','初始卡'),('常规','常规奖励'),('联机','联机'),('远古','远古'),('衍生','衍生')):
        subset=[c for c in cards if c['pool']==pool]
        doc+=['### '+title+f'（{len(subset)}）',table(['ID','牌名','类型 · 稀有度','费用','基础效果','升级效果','升级变化'],[
            [c['id'],c['name'],c['type']+' · '+c['rarity'],f"{c['cost']} → {c['upgraded_cost']}",c['effect'],c['upgraded_effect'],c['upgrade']] for c in subset])]
    doc+=['## 遗物',table(['ID','名称','稀有度','效果'],[[r[k] for k in ('id','name','rarity','effect')] for r in d['relics']]),
          '## 药水',table(['ID','名称','稀有度','效果'],[[r[k] for k in ('id','name','rarity','effect')] for r in d['potions']]),
          '## 结算细则']
    for name,rules in d['core_rules'].items():doc+=['### '+name,'\n'.join('- '+rule for rule in rules)]
    doc+=['### 主旋律复唱目标',table(['牌','目标'],[[c['id']+' '+c['name'],c['reprise_targeting']] for c in cards if c['melody']])]
    return '\n\n'.join(doc)+'\n'

def loops(d):
    outcomes={}
    for card in ('C13+','U21','U24+','U06','U08+'):
        f=Combat(d,'应援',[],10,2)
        f.turn=1;f.energy=1;f.foes=[100000];f.hand=[card];f.discard=[card];f.sw=1
        if card=='C13+':f.used=['T01','T01']
        if card=='U21':f.power=['U32']
        if card=='U24+':f.power=['U34'];f.melody='U11'
        if card=='U06':f.hand+=['T01']*3
        count=0
        while card in f.hand and f.cost(card)<=f.energy and count<100:
            f.play(card)
            if card=='C13+':
                while 'T01' in f.hand:f.play('T01')
            count+=1
        outcomes[card]=count
    return outcomes

def boundary(d):
    f=Combat(d,'应援',[],1,2)
    f.hand=['U15+','T01','T01+'];f.play('U15+')
    require((f.energy,f.block,f.p,len(f.used))==(2,0,0,3),'消耗粉丝支付')
    f.hand=['R16+'];f.used=['R16+'];f.play('R16+')
    require(f.hand==[] and f.used==['R16+']*2,'同名回收')
    f.hand=['T01'];f.used=[];f.red=True;f.attr=20;f.foes=[100];f.vul=[3];f.power=['R19+']*3;f.stage_counts.clear()
    f.play('T01')
    require((f.damage,f.block)==(3,2),'红色固定伤害与格挡')
    f.hand=['T01'];f.play('T01')
    n=2
    while 'T01' in f.hand:
        require(n<8,'叠加回收长循环')
        f.play('T01');n+=1
    require(n==4,'重复回收次数')
    f=Combat(d,'应援',[],1,2);f.energy=3;f.hand=['C20']+['T01']*4;f.foes=[100,100]
    f.play('C20')
    require((f.block,f.damage,sum(x.startswith('T01') for x in f.hand))==(12,0,4),'海底安眠曲蓝色分支保留粉丝并按至多三张增加格挡')
    f=Combat(d,'应援',[],1,2);f.energy=3;f.hand=['C20+']+['T01']*4;f.foes=[100,100];f.red=True
    f.play('C20+')
    require((f.block,f.damage,sum(x.startswith('T01') for x in f.hand),len(f.used))==(6,30,1,3),'海底安眠曲红色升级分支消耗粉丝造成固定伤害')
    f.hand=['B04','B04'];f.energy=3;f.red=False
    for _ in range(2):f.play('B04',True)
    require(f.pending_strength==1,'倒影按同名共享机会')
    f=Combat(d,'应援',[],1,2);f.hand=['B01']*10;f.generate();f.used=['T01']
    require(f.generated==1 and f.discard==['T01'] and not f.recover() and f.used==['T01'],'满手实体归属')
    f=Combat(d,'形态',[],1,2);f.power=['U32+','U32+'];f.turn=1
    for _ in range(8):f.switch(not f.red)
    require((f.energy,f.temp)==(2,2),'多份切换能力')
    return n

def draft_access(d,seed_count=4096):
    """One pick per three distinct offers. Rarity weights are scenario inputs."""
    stats_by_route={}
    pools={r:[c['id'] for c in d['cards'] if c['pool']=='常规' and c['rarity']==r] for r in RARITIES}
    for name,roles in d['archetypes'].items():
        tally=Counter()
        for seed in range(seed_count):
            rng=random.Random(seed)
            deck=set(d['character']['initial_deck'])
            for _ in range(6):
                offer=[]
                while len(offer)<3:
                    rarity=rng.choices(RARITIES,weights=(65,30,5))[0]
                    card=rng.choice(pools[rarity])
                    if card not in offer:offer.append(card)
                def priority(c):
                    score=0
                    for key,w in [('启动',4),('引擎',3),('终端',3),('润滑',1)]:
                        if c in roles[key]:
                            score+=w if not deck.intersection(roles[key]) else .5
                    return score
                pick=max(offer,key=priority)
                if priority(pick)>0:deck.add(pick)
            for key in ('启动','引擎','润滑','终端'):
                tally[key]+=bool(deck.intersection(roles[key]))
            tally['奖励引擎']+=bool((deck-set(d['character']['initial_deck'])).intersection(roles['引擎']))
            tally['同时具备启动引擎终端']+=all(deck.intersection(roles[k]) for k in ('启动','引擎','终端'))
        stats_by_route[name]={k:round(100*v/seed_count,1) for k,v in tally.items()}
    return stats_by_route

def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('--data',type=Path,default=DATA)
    parser.add_argument('--doc',type=Path,default=DOC)
    parser.add_argument('--old',type=Path)
    parser.add_argument('--render',action='store_true')
    parser.add_argument('--draft',action='store_true')
    args=parser.parse_args()
    d=load(args.data);validate(d)
    expected=render(d)
    if args.render:args.doc.write_text(expected,encoding='utf8')
    require(args.doc.read_text(encoding='utf8')==expected,'角色卡与 JSON 不同步')
    outcomes=loops(d)
    require(all(n<100 for n in outcomes.values()),'薄牌组循环')
    if args.old:require(all(n==100 for n in loops(load(args.old)).values()),'回归夹具未复现原版路线')
    print('92 张牌、9 件遗物、3 瓶药水；双版本效果、关键词、8 个事件格及同源全文核验通过。')
    if args.draft:print('六次模拟三选一',draft_access(d))
    print('五种循环的实际施放次数',outcomes,'叠加回收后的粉丝实际出牌数',boundary(d))

if __name__=='__main__':main()
