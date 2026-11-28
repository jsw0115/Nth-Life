# 프로토타입(초1~중3 + 고교 입시) 수치 초안 시뮬레이터
# 사용법: python3 sim.py params_draft_v2.json  (v1: params_draft_v1.json)
# 한 학교만 노리는 단순한 전략으로 학교별·집안 형편별 입학 성공률을 계산해요.
import random, json, sys
P=json.loads(open(sys.argv[1]).read())
ABIL=['language','math_science','coding','art','technical','sports']
SURV=['stamina','mental','health']
SCHOOL={'과학고':('math_science',80),'외고·국제고':('language',80),'예술고':('art',80),'취업학교':('technical',50)}
CH=P['choices']
def pool(cat,stage): return [c for c in CH if c['cat']==cat and c['stage'] in ('both',stage)]
def apply(s,eff,st):
    for k,v in eff.items():
        if k=='top':
            k=max(ABIL,key=lambda a:s[a])
        m=1.0
        if k in ABIL and v>0:
            if st['tend']>=P['tend_th'] and k in ('language','math_science','coding','technical'): m*=P['diligent_abil']
            if st['tend']<=-P['tend_th']: m*=P['free_abil']
            if st['talent']>=P['talent_th'] and k in ('art','sports'): m*=P['talent_abil']
        if k=='mental':
            if v<0 and st['tend']>=P['tend_th']: m*=P['diligent_mental_loss']
            if v>0 and st['tend']<=-P['tend_th']: m*=P['free_mental_gain']
        s[k]+=round(v*m)
def play(target,tier,rng):
    s={a:P['start_abil'] for a in ABIL}; s.update({k:P['start_surv'] for k in SURV})
    st={'tend':0,'talent':0}; money=0; zeros=0; forced=False
    for slot in range(27):
        stage='elem' if slot<18 else 'mid'
        money+=P['allowance'][tier]
        for k,v in P['decay'].items(): s[k]-=v
        if forced:
            apply(s,P['hospital'],st); forced=False
        else:
            opts=[]
            for cat in ('study','play','arts'):
                p=pool(cat,stage); w=[c.get('weight',1) for c in p]
                opts.append(rng.choices(p,w)[0])
            aff=[o for o in opts if o['cost']<=money]
            if not aff: aff=[{'name':'집에서 쉬기','cat':'play','cost':0,'eff':{'stamina':P['rest']}}]
            low=min(SURV,key=lambda k:s[k])
            if s[low]<P['warn']:
                apply(s,P['forced_rest'],st); pick=None
            else:
                tk=SCHOOL[target][0]
                sc=lambda o:(o['eff'].get('top',0) if max(ABIL,key=lambda a:s[a])==tk else 0)+o['eff'].get(tk,0)
                pick=max(aff,key=sc)
                if sc(pick)==0: pick=max(aff,key=lambda o:sum(o['eff'].get(k,0) for k in SURV))
                money-=pick['cost']; apply(s,pick['eff'],st)
                if stage=='mid':
                    if pick['cat']=='study': st['tend']+=1
                    elif pick['cat']=='play': st['tend']-=1
                if pick['cat']=='arts': st['talent']+=1
        for k in ABIL: s[k]=max(0,min(100,s[k]))
        for k in SURV:
            s[k]=min(100,s[k])
            if s[k]<=0:
                zeros+=1; s[k]=0
                if zeros>=2: return False,True,s
                forced=True
    k,need=SCHOOL[target]; return s[k]>=need,False,s
def run(n=4000,strat_rest=True):
    for t in SCHOOL:
        row=[]
        for tier in range(5):
            rng=random.Random(t+str(tier)); ok=0; end=0
            for _ in range(n):
                r,e,s=play(t,tier,rng); ok+=r; end+=e
            row.append(f'형편{tier+1} {round(ok/n*100)}%'+(f'(조기종료 {round(end/n*100,1)}%)' if end else ''))
        print(f'{t}: '+' / '.join(row))
run()
