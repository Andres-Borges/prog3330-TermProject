"""PROG3330 synthetic datasets. Python 3.10+ standard library; no network.
Run: python build_datasets.py --options A B C D E F G --rows 1000000
This generates inputs and an expected-output oracle, not the assessed C# application.
"""
from __future__ import annotations
import argparse, collections, copy, datetime as dt, hashlib, json, math, pathlib, random, shutil, time, zipfile

VERSION = '2026.11.20-v1'
SEED = 3330666
EVAL = '2026-11-20T00:00:00Z'
START = dt.datetime(2026, 10, 1, tzinfo=dt.timezone.utc)
DATES = [(START + dt.timedelta(days=d)).strftime('%Y-%m-%dT00:00:00Z') for d in range(51)]
TITLES = dict(A='Game Balance Analyzer', B='Game Launch Health Monitor', C='Creator Content Performance Analyzer', D='AI Model Quality Monitor', E='Community Health Signal Monitor', F='Outdoor Event Environment Monitor', G='Esports Team and Club Performance Analyzer')
SLUGS = dict(A='Game_Balance', B='Game_Launch', C='Creator_Content', D='AI_Model_Quality', E='Community_Health', F='Outdoor_Environment', G='Esports_Club')
# Required metric/tag fields by kind. Fields ending ? are allowed to be absent.
FIELDS = {
 'A': {'match-summary': ('wins matches', 'matchId patch character weapon outcome cohort'), 'checkpoint-summary': ('attempts deaths', 'checkpoint level patch cohort')},
 'B': {'session-summary': ('sessions crashes disconnects waitSeconds', 'sessionId region platform version outcome cohort'), 'error-event': ('occurrences', 'sessionId errorCode region platform version cohort')},
 'C': {'content-period': ('views likes comments shares watchSeconds durationSeconds', 'contentId topic format periodStartUtc periodEndUtc cohort')},
 'D': {'prediction': ('predictedClass actualClass? featureValue?', 'modelVersion batch cohort')},
 'E': {'region-day': ('value? expectedSites reportingSites population', 'region indicator unit cohort')},
 'F': {'sensor-reading': ('value', 'venue zone sensorId measurement unit quality cohort')},
 'G': {'match-summary': ('matches wins objectivePoints', 'matchId game team roster opponent map outcome cohort'), 'practice-attendance': ('scheduled attended', 'practiceId game team roster playerAlias attendanceStatus cohort')}
}

def ratio(a, b): return a / b if b else None
def mean(xs): return sum(xs) / len(xs) if xs else None
def change(a, b): return (a - b) / b if a is not None and b not in (None, 0) else None
def leaf(kind, metric, op, threshold): return dict(type=kind, metric=metric, operator=op, threshold=threshold)
def AND(*children): return dict(type='AND', children=list(children))
def OR(*children): return dict(type='OR', children=list(children))
def count(metric, n=5): return leaf('MinimumSample', metric, '>=', n)

def configuration(option):
    m = count('currentCount')
    before = count('baselineCount')
    defs = {
      'A': [('balance', 3, OR(AND(leaf('HighWinRate','winRate','>',.65),m), AND(leaf('HighUsage','usageRate','>',.45),m))),
            ('difficulty', 2, AND(count('attempts',10), OR(leaf('HighFailureRate','failureRate','>',.5), AND(leaf('HighWinRate','winRate','>',.8),m)))),
            ('patch-change', 2, AND(m,before,leaf('WinRateShift','absoluteWinRateChange','>',.2)))],
      'B': [('incident', 3, OR(AND(leaf('HighCrashRate','crashRate','>',.12),m),AND(leaf('HighDisconnectRate','disconnectRate','>',.15),m))),
            ('slow-matchmaking', 2, AND(m,OR(leaf('HighWait','meanWaitSeconds','>',60),AND(leaf('WaitIncrease','waitIncrease','>',.5),before)))),
            ('release-regression', 2, AND(m,before,leaf('CrashIncrease','crashRateIncrease','>',.1)))],
      'C': [('engagement-decline', 3, AND(m,before,OR(leaf('EngagementDecline','engagementChange','<',-.25),AND(leaf('LowEngagement','engagementRate','<',.03),count('views',100))))),
            ('retention-review', 2, OR(AND(leaf('LowRetention','retention','<',.4),count('views',100)),AND(leaf('RetentionDecline','retentionChange','<',-.2),m,before))),
            ('view-growth', 1, AND(m,before,leaf('ViewGrowth','viewsChange','>',.5)))],
      'D': [('quality-regression', 3, AND(count('labelledCount'),count('baselineLabelledCount'),OR(leaf('LowAccuracy','accuracy','<',.8),leaf('ErrorIncrease','errorRateIncrease','>',.1)))),
            ('input-quality', 2, OR(AND(leaf('MissingFeature','missingFeatureRate','>',.1),m),AND(leaf('InvalidFeature','outOfRangeRate','>',.05),m))),
            ('feature-drift', 2, AND(count('validFeatureCount'),count('baselineValidFeatureCount'),leaf('MeanShift','featureMeanShift','>',15)))],
      'E': [('sustained-increase', 3, AND(m,before,leaf('SustainedIncrease','sustainedDays','>=',3),OR(leaf('LargeIncrease','relativeIncrease','>',.5),AND(leaf('ModerateIncrease','relativeIncrease','>',.25),leaf('CompleteReports','completeness','>=',.9))))),
            ('reporting-gap', 2, OR(AND(leaf('LowCompleteness','completeness','<',.8),m),AND(leaf('MissingObservations','missingRate','>',.1),m))),
            ('large-deviation', 2, AND(m,before,leaf('LargeIncrease','relativeIncrease','>',.5),leaf('CompleteReports','completeness','>=',.9)))],
      'F': [('environment-breach', 3, AND(m,OR(AND(leaf('HighTemperature','temperatureMean','>',30),leaf('SustainedHeat','sustainedHeatSamples','>=',3)),AND(leaf('HighParticles','pm25Mean','>',25),leaf('SustainedParticles','sustainedPmSamples','>=',3))))),
            ('sensor-quality', 2, OR(AND(leaf('InvalidReadings','invalidRate','>',.1),m),AND(leaf('UnitMismatch','unitMismatchRate','>',.05),m))),
            ('stale-sensor', 2, AND(count('allCount',1),leaf('StaleSensor','ageHours','>',24)))],
      'G': [('map-losses', 3, AND(count('matchCount'),OR(leaf('LowWinRate','winRate','<',.4),AND(leaf('WinDecline','winRateChange','<',-.2),count('baselineMatchCount'))))),
            ('participation', 2, OR(AND(leaf('LowAttendance','attendanceRate','<',.75),count('scheduled',5)),AND(leaf('AttendanceDecline','attendanceChange','<',-.2),count('scheduled',5),count('baselineScheduled',5)))),
            ('objective-shortfall', 2, AND(count('matchCount'),leaf('LowObjectives','meanObjectives','<',40)))]
    }
    return {
      'datasetVersion': VERSION, 'seed': SEED, 'synthetic': True,
      'windows': {'baseline': {'startUtc':DATES[0], 'endUtc':DATES[25]}, 'current': {'startUtc':DATES[25], 'endUtc':DATES[50]}, 'endpointConvention':'start-inclusive,end-exclusive'},
      'grouping': {'A':'character for matches; checkpoint for checkpoint summaries', 'B':'region/platform; compare versions in fixed windows', 'C':'topic/format; sums of period totals', 'D':'modelVersion; compare reference/current batches', 'E':'region/indicator/unit', 'F':'sensorId/measurement; roll up only equal units to venues', 'G':'team/roster/map for matches; team/roster for practice'}[option],
      'featureRange': {'minimum':0, 'maximum':100},
      'sensorRanges': {'temperature':{'minimum':-50,'maximum':60,'unit':'C'},'pm25':{'minimum':0,'maximum':500,'unit':'ug/m3'}},
      'sensorCadenceHours':24, 'staleAfterHours':24,
      'sustainedIncreaseThreshold':.25, 'dailyCompletenessMinimum':.9,
      'positiveClass':1, 'roundingDecimalPlaces':6,
      'ruleTrees':[dict(id=f'{option}-{rid}',severity=sev,tree=tree) for rid,sev,tree in defs[option]],
      'rankingModes': {'severity':['severity DESC','priorityScore DESC','timestampUtc DESC','id ORDINAL ASC'], 'impact':['affectedCount DESC','severity DESC','timestampUtc DESC','id ORDINAL ASC']},
      'priorityDefinition':'Use the priorityScore formula in GUIDE.md; round to 6 decimals before ranking.'
    }

def h(x, salt=0):
    x = (x + SEED + salt * 104729) & 0xffffffff
    x ^= x >> 16; x = (x * 0x7feb352d) & 0xffffffff
    x ^= x >> 15; x = (x * 0x846ca68b) & 0xffffffff
    return (x ^ (x >> 16)) & 0xffffffff

def record(option, i):
    u, d = divmod(i-1,50)
    cur=d>=25; bad=(u%100)%3==0 if option=='G' else ((u%8)%3==0 if option=='A' else u%3==0); cohort='current' if cur else 'baseline'
    ts=DATES[d]; m={}; t={'cohort':cohort}; entity=''; kind=''
    if option=='A':
        patch='2.0' if cur else '1.0'
        if d%5==4:
            bad=(u%12)%3==0
            kind='checkpoint-summary'; entity=f'checkpoint-{u%12:02}'
            m={'attempts':10,'deaths':8 if bad and cur else 2}
            t.update(checkpoint=entity, level=f'level-{u%4+1}',patch=patch)
        else:
            kind='match-summary'; entity=f'character-{u%8:02}'
            win=int(d%5!=0 if bad and cur else d%5<2)
            m={'wins':win,'matches':1}
            t.update(matchId=f'M-{i:09}',patch=patch,character=entity,weapon=f'weapon-{h(u,1)%6:02}',outcome='win' if win else 'loss')
    elif option=='B':
        # Every group of five rows: four sessions followed by one linked error.
        # The error belongs to the first session of its group and shares its timestamp.
        base=i-(d%5); ts=DATES[d-d%5] if d%5==4 else ts
        entity=f'region-{u%6}/platform-{u%3}'; version='2.0' if cur else '1.0'
        t.update(region=f'region-{u%6}',platform=f'platform-{u%3}',version=version)
        if d%5==4:
            kind='error-event'; m={'occurrences':1}
            t.update(sessionId=f'S-{base:09}',errorCode='CRASH' if bad and cur else 'DISCONNECT')
        else:
            kind='session-summary'; crash=int(bad and cur and d%5==0)
            disc=int(d%5==0 and not crash)
            m={'sessions':1,'crashes':crash,'disconnects':disc,'waitSeconds':90+(h(i)%21) if bad and cur else 15+(h(i)%16)}
            t.update(sessionId=f'S-{i:09}',outcome='crash' if crash else 'disconnect' if disc else 'complete')
    elif option=='C':
        kind='content-period'; entity=f'topic-{u%6}/format-{u%2}'
        views=(300 if bad and cur else 100)+(h(i)%21)
        likes=int(views*(.01 if bad and cur else .08)); comments=views//100; shares=views//100
        retention=.25 if bad and cur else .75
        m=dict(views=views,likes=likes,comments=comments,shares=shares,watchSeconds=int(views*120*retention),durationSeconds=120)
        t.update(contentId=f'content-{u:06}',topic=f'topic-{u%6}',format=f'format-{u%2}',periodStartUtc=DATES[d],periodEndUtc=DATES[d+1])
    elif option=='D':
        kind='prediction'; entity=f'model-{u%3+1}'
        actual=d%2; predicted=1-actual if (bad and cur and d%4<2) or d%17==0 else actual
        m={'predictedClass':predicted}
        if d%11: m['actualClass']=actual
        if not (bad and cur and d%7==0): m['featureValue']=130 if bad and cur and d%13==0 else (75 if bad and cur else 40)+(h(i)%11)
        t.update(modelVersion=entity,batch='current' if cur else 'reference')
    elif option=='E':
        kind='region-day'; entity=f'region-{u:05}'
        reporting=0 if u%3==1 and cur and d%5==0 else (6 if u%3==1 and cur else 10)
        m=dict(expectedSites=10,reportingSites=reporting,population=100000+(u%10)*10000)
        if reporting: m['value']= (25 if bad and cur else 10)*reporting
        t.update(region=entity,indicator='synthetic-service-visits',unit='count')
    elif option=='F':
        kind='sensor-reading'; entity=f'sensor-{u:05}'
        measurement='temperature' if u%2==0 else 'pm25'; unit='C' if u%2==0 else 'ug/m3'
        value=35 if bad and cur else (22 if u%2==0 else 12)
        quality='good'
        if u%3==1 and cur and d%5==0: value=999; quality='invalid'
        if u%3==1 and cur and d%5==1: unit='F' if measurement=='temperature' else 'AQI'
        # These sensors stopped updating: distinct historical dates, no duplicate grain.
        if u%3==2: ts=(START+dt.timedelta(days=d-5)).strftime('%Y-%m-%dT00:00:00Z'); t['cohort']='baseline' if ts<DATES[25] else 'current'
        m={'value':value}; t.update(venue=f'venue-{u//10:04}',zone=f'zone-{u%5}',sensorId=entity,measurement=measurement,unit=unit,quality=quality)
    elif option=='G':
        team=f'team-{u%100:03}'; roster=f'roster-{u%2+1}'; entity=f'{team}/{roster}'
        t.update(game='Campus Arena',team=team,roster=roster)
        if d%5<3:
            kind='match-summary'; win=int(d%5==0 if bad and cur else d%5!=2)
            m=dict(matches=1,wins=win,objectivePoints=25 if bad and cur else 65+(h(i)%11))
            t.update(matchId=f'M-{i:09}',opponent=f'opponent-{h(i)%80:03}',map=f'map-{u%4+1}',outcome='win' if win else 'loss')
        else:
            kind='practice-attendance'; attended=int(not(bad and cur and d%5==4))
            m=dict(scheduled=1,attended=attended)
            t.update(practiceId=f'practice-{u:06}-{d:02}',playerAlias=f'player-{u%500:03}',attendanceStatus='present' if attended else 'absent')
    return dict(id=i,timestampUtc=ts,entityId=entity,kind=kind,metrics=m,tags=t)

def sample_records(option):
    rows=[record(option,i) for i in range(1,151)]
    # One isolated group makes insufficient-data behaviour visible in every pack.
    r=record(option,176); r['id']=151; r['entityId']='sparse-group'
    t=r['tags']
    if option=='A': t['character']='sparse-group'
    if option=='B': t.update(region='sparse-region',platform='sparse-platform')
    if option=='C': t.update(topic='sparse-topic',format='sparse-format',contentId='sparse-content')
    if option=='D': t['modelVersion']='sparse-group'
    if option=='E': t['region']='sparse-group'
    if option=='F': t['sensorId']='sparse-group'
    if option=='G': t.update(team='sparse-team',roster='sparse-roster',map='sparse-map')
    rows.append(r); random.Random(SEED).shuffle(rows)
    return rows

def group_key(o,r):
    t=r['tags']
    if o=='A': return t['character'] if r['kind']=='match-summary' else t['checkpoint']
    if o=='B': return t['region']+'/'+t['platform']
    if o=='C': return t['topic']+'/'+t['format']
    if o=='D': return t['modelVersion']
    if o=='E': return '/'.join(t[k] for k in ('region','indicator','unit'))
    if o=='F': return t['sensorId']+'/'+t['measurement']
    if o=='G': return '/'.join(t[k] for k in ('team','roster'))+('/'+t['map'] if r['kind']=='match-summary' else '/practice')

def longest_streak(rows, predicate):
    longest=run=0; previous=None
    for r in sorted(rows,key=lambda r:(r['timestampUtc'],r['id'])):
        day=dt.datetime.fromisoformat(r['timestampUtc'].replace('Z','+00:00'))
        if predicate(r):
            run=run+1 if previous is not None and day-previous==dt.timedelta(days=1) else 1
            longest=max(longest,run)
        else: run=0
        previous=day
    return longest

def contexts(o, rows):
    groups=collections.defaultdict(list)
    for r in rows: groups[group_key(o,r)].append(r)
    total_matches=sum(r['metrics'].get('matches',0) for r in rows if DATES[25]<=r['timestampUtc']<DATES[50])
    result={}
    for key,allrows in sorted(groups.items()):
        b=[r for r in allrows if DATES[0]<=r['timestampUtc']<DATES[25]]
        c=[r for r in allrows if DATES[25]<=r['timestampUtc']<DATES[50]]
        def s(rs,k): return sum(r['metrics'].get(k,0) for r in rs)
        x={'baselineCount':len(b),'currentCount':len(c),'allCount':len(allrows)}
        score=0
        if o=='A':
            nm=s(c,'matches'); bn=s(b,'matches'); attempts=s(c,'attempts')
            wr=ratio(s(c,'wins'),nm); bw=ratio(s(b,'wins'),bn)
            x.update(currentCount=nm if nm else attempts,baselineCount=bn if bn else s(b,'attempts'),matches=nm,wins=s(c,'wins'),baselineMatches=bn,baselineWins=s(b,'wins'),winRate=wr,baselineWinRate=bw,usageRate=ratio(nm,total_matches),attempts=attempts,deaths=s(c,'deaths'),failureRate=ratio(s(c,'deaths'),attempts),absoluteWinRateChange=abs(wr-bw) if wr is not None and bw is not None else None)
            score=max([v for v in (x['winRate'],x['failureRate'],x['absoluteWinRateChange']) if v is not None] or [0])*100
        elif o=='B':
            cs=[r for r in c if r['kind']=='session-summary']; bs=[r for r in b if r['kind']=='session-summary']
            cr=ratio(s(cs,'crashes'),len(cs)); br=ratio(s(bs,'crashes'),len(bs)); wait=ratio(s(cs,'waitSeconds'),len(cs)); bw=ratio(s(bs,'waitSeconds'),len(bs))
            x.update(currentCount=len(cs),baselineCount=len(bs),crashes=s(cs,'crashes'),disconnects=s(cs,'disconnects'),errorEventCount=len(c)-len(cs),crashRate=cr,disconnectRate=ratio(s(cs,'disconnects'),len(cs)),meanWaitSeconds=wait,baselineMeanWaitSeconds=bw,baselineCrashRate=br,waitIncrease=change(wait,bw),crashRateIncrease=cr-br if cr is not None and br is not None else None)
            score=max((cr or 0)*100,(x['disconnectRate'] or 0)*100,wait or 0)
        elif o=='C':
            views=s(c,'views'); bv=s(b,'views'); eng=ratio(s(c,'likes')+s(c,'comments')+s(c,'shares'),views); be=ratio(s(b,'likes')+s(b,'comments')+s(b,'shares'),bv)
            ret=ratio(s(c,'watchSeconds'),sum(r['metrics']['views']*r['metrics']['durationSeconds'] for r in c)); bre=ratio(s(b,'watchSeconds'),sum(r['metrics']['views']*r['metrics']['durationSeconds'] for r in b))
            x.update(views=views,baselineViews=bv,likes=s(c,'likes'),comments=s(c,'comments'),shares=s(c,'shares'),watchSeconds=s(c,'watchSeconds'),engagementRate=eng,baselineEngagementRate=be,retention=ret,baselineRetention=bre,viewsChange=change(views,bv),engagementChange=change(eng,be),retentionChange=ret-bre if ret is not None and bre is not None else None)
            score=100*max(abs(x['viewsChange'] or 0),abs(x['engagementChange'] or 0),1-(ret if ret is not None else 1))
        elif o=='D':
            labelled=[r for r in c if 'actualClass' in r['metrics']]; bl=[r for r in b if 'actualClass' in r['metrics']]
            def cm(rs,p,a): return sum(r['metrics']['predictedClass']==p and r['metrics']['actualClass']==a for r in rs)
            tp,fp,tn,fn=(cm(labelled,p,a) for p,a in [(1,1),(1,0),(0,0),(0,1)])
            acc=ratio(tp+tn,len(labelled)); ba=ratio(cm(bl,1,1)+cm(bl,0,0),len(bl))
            fv=[r['metrics']['featureValue'] for r in c if 'featureValue' in r['metrics'] and 0<=r['metrics']['featureValue']<=100]
            bf=[r['metrics']['featureValue'] for r in b if 'featureValue' in r['metrics'] and 0<=r['metrics']['featureValue']<=100]
            missing=sum('featureValue' not in r['metrics'] for r in c); invalid=sum('featureValue' in r['metrics'] and not 0<=r['metrics']['featureValue']<=100 for r in c)
            x.update(labelledCount=len(labelled),baselineLabelledCount=len(bl),unknownLabels=len(c)-len(labelled),truePositive=tp,falsePositive=fp,trueNegative=tn,falseNegative=fn,accuracy=acc,precision=ratio(tp,tp+fp),recall=ratio(tp,tp+fn),baselineAccuracy=ba,errorRateIncrease=ba-acc if ba is not None and acc is not None else None,missingFeatureCount=missing,outOfRangeCount=invalid,missingFeatureRate=ratio(missing,len(c)),outOfRangeRate=ratio(invalid,len(c)),validFeatureCount=len(fv),baselineValidFeatureCount=len(bf),featureMean=mean(fv),baselineFeatureMean=mean(bf),featureMeanShift=abs(mean(fv)-mean(bf)) if fv and bf else None)
            score=100*max(1-(acc if acc is not None else 1),x['missingFeatureRate'] or 0,x['outOfRangeRate'] or 0,(x['featureMeanShift'] or 0)/100)
        elif o=='E':
            available=[r for r in c if 'value' in r['metrics']]; baseline=[r for r in b if 'value' in r['metrics']]
            cv=mean([r['metrics']['value'] for r in available]); bv=mean([r['metrics']['value'] for r in baseline])
            def breach(r):
                z=r['metrics']; inc=change(z.get('value'),bv)
                return inc is not None and inc>.25 and ratio(z['reportingSites'],z['expectedSites'])>=.9
            x.update(currentCount=len(available),baselineCount=len(baseline),observationRows=len(c),total=s(available,'value'),meanValue=cv,baselineMean=bv,completeness=ratio(s(c,'reportingSites'),s(c,'expectedSites')),missingRate=ratio(len(c)-len(available),len(c)),relativeIncrease=change(cv,bv),sustainedDays=longest_streak(c,breach))
            score=100*max(abs(x['relativeIncrease'] or 0),1-(x['completeness'] if x['completeness'] is not None else 1))
        elif o=='F':
            ranges=configuration(o)['sensorRanges']; measurement=allrows[0]['tags']['measurement']; spec=ranges[measurement]
            def valid(r): return r['tags']['quality']=='good' and r['tags']['unit']==spec['unit'] and spec['minimum']<=r['metrics']['value']<=spec['maximum']
            vc=[r for r in c if valid(r)]; vb=[r for r in b if valid(r)]; vmean=mean([r['metrics']['value'] for r in vc])
            last=max(r['timestampUtc'] for r in allrows); age=(dt.datetime.fromisoformat(EVAL.replace('Z','+00:00'))-dt.datetime.fromisoformat(last.replace('Z','+00:00'))).total_seconds()/3600
            streak=longest_streak(c,lambda r:valid(r) and r['metrics']['value']>(30 if measurement=='temperature' else 25))
            x.update(validCount=len(vc),meanValue=vmean,baselineMean=mean([r['metrics']['value'] for r in vb]),temperatureMean=vmean if measurement=='temperature' else None,pm25Mean=vmean if measurement=='pm25' else None,sustainedHeatSamples=streak if measurement=='temperature' else None,sustainedPmSamples=streak if measurement=='pm25' else None,invalidCount=len(c)-len(vc),invalidRate=ratio(len(c)-len(vc),len(c)),unitMismatchRate=ratio(sum(r['tags']['unit']!=spec['unit'] for r in c),len(c)),ageHours=age,lastTimestampUtc=last)
            score=100*max((vmean or 0)/(30 if measurement=='temperature' else 25),x['invalidRate'] or 0,age/24)
        elif o=='G':
            nm=s(c,'matches'); bn=s(b,'matches'); wins=s(c,'wins'); bw=s(b,'wins'); sch=s(c,'scheduled'); bsch=s(b,'scheduled')
            wr=ratio(wins,nm); br=ratio(bw,bn); att=ratio(s(c,'attended'),sch); bat=ratio(s(b,'attended'),bsch)
            x.update(matchCount=nm,baselineMatchCount=bn,wins=wins,losses=nm-wins,winRate=wr,baselineWinRate=br,winRateChange=wr-br if wr is not None and br is not None else None,meanObjectives=ratio(s(c,'objectivePoints'),nm),scheduled=sch,baselineScheduled=bsch,attended=s(c,'attended'),attendanceRate=att,baselineAttendanceRate=bat,attendanceChange=att-bat if att is not None and bat is not None else None)
            score=100*max(1-(wr if wr is not None else 1),1-(att if att is not None else 1),max(0,40-(x['meanObjectives'] if x['meanObjectives'] is not None else 40))/40)
        x['priorityScore']=round(score,6)
        x['affectedCount']=x['views'] if o=='C' else x['currentCount']
        x['supportingRecordIds']=sorted(r['id'] for r in allrows)
        result[key]=x
    return result

def evaluate(tree, ctx):
    if tree['type'] in ('AND','OR'):
        v=[evaluate(t,ctx) for t in tree['children']]
        if tree['type']=='AND': return 'NoMatch' if 'NoMatch' in v else ('Match' if all(t=='Match' for t in v) else 'InsufficientData')
        return 'Match' if 'Match' in v else ('NoMatch' if all(t=='NoMatch' for t in v) else 'InsufficientData')
    v=ctx.get(tree['metric']); t=tree['threshold']
    if v is None: return 'InsufficientData'
    if tree['type']=='MinimumSample' and v<t: return 'InsufficientData'
    return 'Match' if {'>':lambda:v>t,'>=':lambda:v>=t,'<':lambda:v<t,'<=':lambda:v<=t}[tree['operator']]() else 'NoMatch'

def round_all(x):
    if isinstance(x,float): return round(x,6)
    if isinstance(x,dict): return {k:round_all(v) for k,v in x.items()}
    if isinstance(x,list): return [round_all(v) for v in x]
    return x

def expected(option, rows):
    ctx=contexts(option,rows); rules=configuration(option)['ruleTrees']; findings=[]; outcomes={}
    for key,x in ctx.items():
        outcomes[key]={}
        for rule in rules:
            outcome=evaluate(rule['tree'],x); outcomes[key][rule['id']]=outcome
            if outcome=='Match':
                findings.append(dict(id=rule['id']+'|'+key,ruleId=rule['id'],entityId=key,timestampUtc=EVAL,severity=rule['severity'],priorityScore=x['priorityScore'],affectedCount=x['affectedCount'],explanation=f"{rule['id']} matched for {key}; see domainMetrics and ruleOutcomes.",supportingRecordIds=x['supportingRecordIds']))
    severity=sorted(findings,key=lambda f:(-f['severity'],-f['priorityScore'],f['id']))
    impact=sorted(findings,key=lambda f:(-f['affectedCount'],-f['severity'],f['id']))
    return round_all(dict(datasetVersion=VERSION,acceptedCount=len(rows),rejectedCount=0,lookup={'found':[rows[0]['id'],rows[-1]['id']],'notFound':[9223372036854775806]},iteratorOrder=[r['id'] for r in rows],domainMetrics=ctx,ruleOutcomes=outcomes,findings=severity,orderedFindingIds={ 'severity':[f['id'] for f in severity], 'impact':[f['id'] for f in impact]}))

def envelope(option, records): return dict(schemaVersion='1.0',option=option,evaluationTimeUtc=EVAL,configuration=configuration(option),records=records)
def write_json(path,obj): path.parent.mkdir(parents=True,exist_ok=True); path.write_text(json.dumps(obj,ensure_ascii=False,indent=2,allow_nan=False)+'\n',encoding='utf-8')
def sha(path):
    z=hashlib.sha256()
    with path.open('rb') as f:
        for b in iter(lambda:f.read(4*1024*1024),b''): z.update(b)
    return z.hexdigest()

def write_stream(path,option,n,order):
    ids=list(range(1,n+1))
    if order=='shuffled': random.Random(SEED+ord(option)).shuffle(ids)
    head=envelope(option,[]); del head['records']
    with path.open('w',encoding='utf-8',newline='\n',buffering=1024*1024) as f:
        f.write(json.dumps(head,separators=(',',':'))[:-1]+',"records":[\n')
        for j,i in enumerate(ids):
            f.write(json.dumps(record(option,i),separators=(',',':'),allow_nan=False)+(',' if j<n-1 else '')+'\n')
        f.write(']}\n')

def numeric(kind='number',minimum=None,maximum=None):
    x={'type':kind}
    if minimum is not None:x['minimum']=minimum
    if maximum is not None:x['maximum']=maximum
    return x

def schema(option):
    variants=[]
    ints={'wins','matches','attempts','deaths','sessions','crashes','disconnects','occurrences','views','likes','comments','shares','predictedClass','actualClass','expectedSites','reportingSites','population','scheduled','attended'}
    binaries={'wins','matches','sessions','crashes','disconnects','predictedClass','actualClass','scheduled','attended'}
    for kind,(metrics,tags) in FIELDS[option].items():
        props={}
        for field in metrics.split():
            name=field.rstrip('?'); props[name]=numeric('integer' if name in ints else 'number',None if name in ('featureValue','value') else 0,1 if name in binaries else None)
        variants.append({'type':'object','additionalProperties':False,'required':['id','timestampUtc','entityId','kind','metrics','tags'],'properties':{
         'id':numeric('integer',1,9223372036854775807),'timestampUtc':{'type':'string','format':'date-time','pattern':'Z$'},'entityId':{'type':'string','minLength':1},'kind':{'const':kind},
         'metrics':{'type':'object','required':[x for x in metrics.split() if not x.endswith('?')],'additionalProperties':False,'properties':props},
         'tags':{'type':'object','required':tags.split(),'additionalProperties':False,'properties':{x:({'enum':['baseline','current']} if x=='cohort' else {'type':'string','minLength':1}) for x in tags.split()}}}})
    config=configuration(option)
    return {'$schema':'https://json-schema.org/draft/2020-12/schema','title':TITLES[option]+' dataset','type':'object','additionalProperties':False,'required':['schemaVersion','option','evaluationTimeUtc','configuration','records'],'properties':{
     'schemaVersion':{'const':'1.0'},'option':{'const':option},'evaluationTimeUtc':{'type':'string','format':'date-time','pattern':'Z$'},
     'configuration':{'type':'object','required':list(config),'properties':{k:{'type':('boolean' if isinstance(v,bool) else 'integer' if isinstance(v,int) else 'number' if isinstance(v,float) else 'string' if isinstance(v,str) else 'array' if isinstance(v,list) else 'object')} for k,v in config.items()},'additionalProperties':False},
     'records':{'type':'array','items':{'oneOf':variants}}},'$comment':'Also enforce semantic constraints, date/window consistency and rule configuration checks listed in GUIDE.md. JSON Schema alone does not check cross-record constraints.'}

def record_errors(o,r):
    errors=[]
    if set(r)!=set(('id','timestampUtc','entityId','kind','metrics','tags')):return ['required record fields or unknown fields']
    if type(r['id']) is not int or not 1<=r['id']<=9223372036854775807:errors.append('id must be positive Int64')
    try:
        assert r['timestampUtc'].endswith('Z'); dt.datetime.fromisoformat(r['timestampUtc'].replace('Z','+00:00'))
    except (ValueError,AssertionError,AttributeError): errors.append('invalid UTC timestamp')
    if r['kind'] not in FIELDS[o]:return errors+['unknown kind']
    if not isinstance(r['entityId'],str) or not r['entityId']: errors.append('empty entityId')
    fields,tags=FIELDS[o][r['kind']]; m=r['metrics']; t=r['tags']; allowed={x.rstrip('?') for x in fields.split()}
    if any(x not in m for x in fields.split() if not x.endswith('?')) or not set(m)<=allowed:errors.append('invalid metric fields')
    if set(t)!=set(tags.split()) or any(not isinstance(v,str) or not v for v in t.values()):errors.append('invalid tag fields')
    if errors:return errors
    for k,v in m.items():
        if type(v) not in (int,float) or not math.isfinite(v): errors.append('non-numeric metric');continue
        if k not in ('value','featureValue') and v<0:errors.append('negative metric')
    if errors:return errors
    binary={'wins','matches','sessions','crashes','disconnects','predictedClass','actualClass','scheduled','attended'}
    if any(m[k] not in (0,1) for k in binary & m.keys()):errors.append('invalid binary metric')
    if t['cohort'] not in ('baseline','current'):errors.append('unknown cohort')
    if t['cohort']!=('baseline' if r['timestampUtc']<DATES[25] else 'current'):errors.append('cohort/timestamp mismatch')
    if r['timestampUtc']>=EVAL:errors.append('timestamp at or after evaluation')
    if o=='A':
        if r['kind']=='match-summary' and (m['matches']!=1 or t['outcome']!=('win' if m['wins'] else 'loss')): errors.append('outcome mismatch')
        if r['kind']=='checkpoint-summary' and not 0<=m['deaths']<=m['attempts']: errors.append('deaths exceed attempts')
    if o=='B' and r['kind']=='session-summary':
        if m['sessions']!=1 or m['crashes']+m['disconnects']>1:errors.append('invalid session outcome')
    if o=='C':
        if m['durationSeconds']<=0 or m['watchSeconds']>m['views']*m['durationSeconds']:errors.append('invalid watch time')
        if max(m['likes'],m['comments'],m['shares'])>m['views']:errors.append('interactions exceed views')
        if not t['periodStartUtc']==r['timestampUtc']<t['periodEndUtc']: errors.append('invalid period')
    if o=='E':
        if not 0<=m['reportingSites']<=m['expectedSites'] or m['expectedSites']<=0:errors.append('invalid site counts')
        if ('value' in m)!=(m['reportingSites']>0):errors.append('missing/value reporting inconsistency')
        if m.get('value',0)<0: errors.append('negative aggregate count')
    if o=='F' and t['measurement'] not in ('temperature','pm25'):errors.append('unknown measurement')
    if o=='G':
        if r['kind']=='match-summary' and m['matches']!=1:errors.append('invalid match denominator')
        if r['kind']=='practice-attendance' and (m['scheduled']!=1 or m['attended']>m['scheduled']):errors.append('invalid attendance denominator')
    return errors

def verify_stream(path,o,n,order):
    seen=bytearray(n+1); kinds=collections.Counter(); cohorts=collections.Counter(); count_rows=0; last=0; ties=set(); sessions=set(); errors=[]
    with path.open(encoding='utf-8') as f:
        header=f.readline().rstrip('\n'); meta=json.loads(header[:-len(',"records":[')]+'}')
        assert meta['option']==o and meta['configuration']==configuration(o)
        for idx in range(n):
            line=f.readline().rstrip('\n'); assert line.endswith(',')==(idx<n-1)
            r=json.loads(line[:-1] if idx<n-1 else line); issues=record_errors(o,r)
            assert not issues,(path,idx,issues)
            i=r['id']; assert 1<=i<=n and not seen[i]; seen[i]=1
            if order=='increasing':assert i>last
            last=i; count_rows+=1; kinds[r['kind']]+=1; cohorts[r['tags']['cohort']]+=1
            if o=='B':
                if r['kind']=='session-summary':sessions.add(r['tags']['sessionId'])
                else:errors.append(r['tags']['sessionId'])
        assert f.readline()==']}\n' and f.read()==''
    if o=='B':assert all(s in sessions for s in errors)
    assert count_rows==n and sum(seen)==n
    return dict(file=path.name,recordCount=n,uniqueIds=n,accepted=n,rejected=0,order=order,kinds=dict(kinds),cohorts=dict(cohorts),bytes=path.stat().st_size,sha256=sha(path),status='PASS')

def invalid_fixtures(folder,o,rows):
    fixtures=folder/'fixtures'; fixtures.mkdir(exist_ok=True)
    valid=[record(o,i) for i in (1,2,3)]; bad=[]
    duplicate=copy.deepcopy(valid[0]);bad.append(duplicate)
    x=copy.deepcopy(valid[1]);x['id']=9001;del x['timestampUtc'];bad.append(x)
    x=copy.deepcopy(valid[1]);x['id']=9002;x['kind']='unknown-kind';bad.append(x)
    x=copy.deepcopy(valid[1]);x['id']=-1;bad.append(x)
    x=copy.deepcopy(valid[1]);x['id']=9004;x['timestampUtc']='2026-02-30T25:00:00Z';bad.append(x)
    x=copy.deepcopy(valid[1]);x['id']=9005;x['metrics'][next(iter(x['metrics']))]='not-a-number';bad.append(x)
    x=copy.deepcopy(valid[1]);x['id']=9006;x['metrics']={};bad.append(x)
    x=copy.deepcopy(valid[1]);x['id']=9007;x['entityId']='';bad.append(x)
    combined=valid+bad
    write_json(fixtures/'mixed_invalid.json',envelope(o,combined))
    rejected=[]; seen=set(); accepted=[]
    for i,r in enumerate(combined):
        errs=record_errors(o,r)
        if not errs and r['id'] in seen:errs=['duplicate id']
        if errs:rejected.append(dict(recordIndex=i,reasons=errs))
        else:seen.add(r['id']);accepted.append(r['id'])
    assert len(accepted)==3 and len(rejected)==8
    write_json(fixtures/'expected_import_results.json',{'mixed_invalid.json':{'acceptedCount':3,'rejectedCount':8,'acceptedIds':accepted,'rejections':rejected},'empty.json':{'acceptedCount':0,'rejectedCount':0,'result':'empty or insufficient data'},'malformed.json':{'abortLoad':True,'preservePreviousState':True},'invalid_envelope.json':{'abortLoad':True,'preservePreviousState':True},'invalid_configuration.json':{'abortLoad':True,'preservePreviousState':True},'append_valid.json':{'acceptedCount':1,'rejectedCount':0},'append_duplicate.json':{'acceptedCount':0,'rejectedCount':1,'precondition':'Load sample_verified.json first.'}})
    write_json(fixtures/'empty.json',envelope(o,[]))
    (fixtures/'malformed.json').write_text('{"schemaVersion":"1.0","records":[',encoding='utf-8')
    x=envelope(o,[]);x['schemaVersion']='99';write_json(fixtures/'invalid_envelope.json',x)
    x=envelope(o,[]);x['configuration']['ruleTrees'][0]['tree']={'type':'AND','children':[]};write_json(fixtures/'invalid_configuration.json',x)
    x=copy.deepcopy(rows[0]);x['id']=2000000001
    if o=='B' and x['kind']=='error-event':x=record(o,2000000001);x['timestampUtc']=DATES[30];x['tags']['cohort']='current'
    # Use isolated identity for append, so no duplicate logical grain is introduced.
    x=record(o,2000000001); x['timestampUtc']=DATES[30];x['tags']['cohort']='current'
    if o=='A':x['tags']['patch']='2.0'
    if o=='B':x['tags']['version']='2.0'
    if o=='D':x['tags']['batch']='current'
    if o=='C':x['tags'].update(periodStartUtc=DATES[30],periodEndUtc=DATES[31])
    write_json(fixtures/'append_valid.json',envelope(o,[x]))
    write_json(fixtures/'append_duplicate.json',envelope(o,[rows[0]]))
    write_json(fixtures/'timestamp_ties_and_out_of_order.json',envelope(o,[record(o,i) for i in (26,1,51,2,52)]))
    extension_rows=copy.deepcopy(rows)
    write_json(fixtures/'extension.json',envelope(o,extension_rows))
    spec={'ruleId':o+'-extension-volume','newLeafType':'MinimumAffectedVolume','metric':'affectedCount','operator':'>=','threshold':5,'task':'Add this new leaf through your creation mechanism; existing rules must retain identical outputs. This is an exercise specification, not an added baseline requirement.'}
    write_json(fixtures/'extension_rule.json',spec)
    write_json(fixtures/'extension_expected.json',{k:('Match' if v['affectedCount']>=5 else 'NoMatch') for k,v in contexts(o,extension_rows).items()})
    bounds={'metric':'value','operator':'>','threshold':.5,'cases':[{'value':.49,'expected':'NoMatch'},{'value':.5,'expected':'NoMatch'},{'value':.51,'expected':'Match'},{'value':None,'expected':'InsufficientData'}], 'compositeCases':[{'type':'AND','children':['Match','InsufficientData'],'expected':'InsufficientData'},{'type':'AND','children':['NoMatch','InsufficientData'],'expected':'NoMatch'},{'type':'OR','children':['Match','InsufficientData'],'expected':'Match'},{'type':'OR','children':['NoMatch','InsufficientData'],'expected':'InsufficientData'}]}
    write_json(fixtures/'rule_boundaries.json',bounds)

def sorting_fixtures(folder,o):
    p=folder/'sorting';p.mkdir(exist_ok=True)
    for n in (100,1000,10000):
        rows=[dict(id=f'finding-{i:05}',ruleId='benchmark',entityId=f'entity-{i%25:02}',timestampUtc=DATES[i%50],severity=i%3+1,priorityScore=float(i%17),affectedCount=i%37,explanation='Synthetic sorting fixture; not a domain alert.',supportingRecordIds=[i%100+1]) for i in range(1,n+1)]
        def key(f):return (-f['severity'],-f['priorityScore'],-dt.datetime.fromisoformat(f['timestampUtc'].replace('Z','+00:00')).timestamp(),f['id'])
        sorted_rows=sorted(rows,key=key);random.Random(SEED+n).shuffle(rows)
        for label,data in [('shuffled',rows),('sorted',sorted_rows),('reversed',sorted_rows[::-1])]:write_json(p/f'findings_{n}_{label}.json',data)
        impact=sorted(rows,key=lambda f:(-f['affectedCount'],-f['severity'],-dt.datetime.fromisoformat(f['timestampUtc'].replace('Z','+00:00')).timestamp(),f['id']))
        write_json(p/f'expected_order_{n}.json',{'severity':[r['id'] for r in sorted_rows],'impact':[r['id'] for r in impact]})
    write_json(p/'updates.json',{'append':dict(id='finding-new',ruleId='benchmark',entityId='entity-new',timestampUtc=EVAL,severity=3,priorityScore=99.0,affectedCount=99,explanation='Append fixture',supportingRecordIds=[1]),'priorityUpdate':{'id':'finding-00001','severity':3,'priorityScore':100.0},'expectedFirstAfterAppend':'finding-new','expectedFirstAfterPriorityUpdate':'finding-00001','precondition':'Use findings_100_sorted.json; apply append first, then update; severity ranking.'})

def lookup_fixtures(folder,n):
    write_json(folder/'fixtures'/'lookup_queries.json',{'instruction':'For each listed dataset size, use these exact queries for both increasing and shuffled files, and for AVL and linear lookup. Preserve query order. IDs refer to alternative scale files, not sample_verified.json.','sizes':{str(size):{'queries':[1,size//2,size,size+1,9223372036854775806],'expectedFound':[True,True,True,False,False]} for size in sorted({100,1000,10000,n})}})

COMMON_GUIDE = '''
## Start here

1. Extract this ZIP. Read `GUIDE.md` and `schema.json`.
2. Load `sample_verified.json` (151 accepted records); compare against `expected_sample.json`.
3. Exercise import failures in `fixtures/`; use a disposable analysis state for tests.
4. Use `scale/` at 100, 1,000 and 10,000 records, comparing shuffled and increasing IDs.
5. Load `data_1000000_shuffled.json` for the million-record test. Each object in `records` is one row.
6. Use `sorting/` for the separate 100 / 1,000 / 10,000 finding experiment. Do not run insertion sort on one million findings as a required test.

The top-level JSON is a single UTF-8 document, with one record object per physical line in the scale files. It is NOT JSONL. Do not treat the header and footer as records. JSON input is mandatory in the syllabus; CSV is optional and is not included. No network, account, external data source or generator execution is needed to use the supplied files.

All observations, people, teams, regions and organizations are fictional. These are educational test inputs, not representative real-world distributions or official health/environment thresholds. Each option has its own one-million-record file, supporting all four domain use cases for that option. Secondary record kinds are included in that total; each kind is not separately one million rows.

## Common contract

Schema version `1.0`, dataset version `2026.11.20-v1`; fixed seed `3330666`. Mandatory record fields: positive Int64 `id`, UTC `timestampUtc`, nonempty `entityId`, `kind`, numeric `metrics`, and string `tags`. Missing optional measurements are omitted, never zero-filled. JSON null, NaN and Infinity are not stored as numeric input. The answer file uses null for an undefined metric.

IDs are unique within a dataset, not across different alternative scale files. Load/reset between sizes; do not concatenate them. `sample_verified.json` is an independently curated small fixture with one sparse group. The scale files use IDs 1..N and are alternative samples. A full dataset represents a single simulation run. Use record IDs for evidence retrieval. Do not use source row numbers as record IDs.

Import rejects a malformed record, keeps the first valid instance of an ID, and reports its zero-based records-array index and reasons. Malformed JSON, invalid envelope/schema version, or invalid configuration aborts the entire load and preserves previous state. An empty valid dataset is permitted. Schema validation is supplemented by the semantic constraints below; values deliberately marked as domain quality problems in D/F are accepted records.

Configuration validation: require every field listed in `schema.json`; reject unknown option/version, absent/invalid UTC endpoints, nonpositive window length, overlapping windows, noninteger/negative count thresholds, nonnumeric/nonfinite thresholds, unknown leaf types/metrics/operators, duplicate rule IDs, severity outside 1..3, empty AND/OR children, malformed/cyclic rule trees, invalid feature/sensor ranges, unknown ranking mode, and nonpositive sensor cadence. Leaf fields are `type`, `metric`, `operator`, `threshold`; group fields are `type`, `children`; each root has `id`, `severity`, `tree`. Supported leaf names are those in the supplied option configuration plus the separately specified extension. Configuration is configurable: do not require every threshold to equal the supplied value.

Time windows are [start, end): baseline October 1–26, 2026; current October 26–November 20, 2026. Both contain 25 days. Evaluation is fixed at November 20, 2026 00:00:00 UTC. Analytical cohorts follow timestamps; the cohort tag must agree. Historical F readings can precede the baseline; they contribute to latest-reading/staleness, not window means. File order is intentionally unrelated to timestamp order. Late observations in a selected window participate when analysis is rerun. Do not read the machine clock.

Compute rates using summed numerators / summed denominators, not unweighted averages of row percentages. Division by zero and absent baseline mean yield an undefined metric and `InsufficientData` for a leaf that needs it. Evaluate thresholds on unrounded values; round displayed metrics and finding priority scores to six decimal places (midpoint to even). Compare expected numeric results with absolute tolerance 0.000001. A fractional change of 0.25 is 25%; a rate difference of 0.25 is 25 percentage points.

AND: NoMatch if any child is NoMatch; Match if all are Match; otherwise InsufficientData. OR: Match if any child is Match; NoMatch if all are NoMatch; otherwise InsufficientData. MinimumSample is a sufficiency leaf: it returns Match when the count meets the minimum, otherwise InsufficientData, including when the count is absent. Other comparison leaves return NoMatch when their known value fails the comparison. Keep every root result visible even when it emits no finding. Some rule types do not apply to every record kind: their metric is undefined in that group.

For each matching root and group, emit one finding. ID = root rule ID + `|` + analysis group key. `entityId` is that group key; `timestampUtc` is evaluation time. Severity is the root's fixed educational score: 3 high, 2 medium, 1 informational. `supportingRecordIds` contains the group's IDs in increasing order, including baseline evidence; explanations may use different wording but must identify the matching rule and its metrics. `affectedCount` is current group count except A uses current matches or attempts, B unique sessions, C views, E observed nonmissing days. Sorting modes are supplied in configuration; compare IDs using ordinal comparison, independent of locale. Rebuild deterministically so reruns do not duplicate findings.

## Test fixtures

`fixtures/mixed_invalid.json`: 3 accepted, 8 rejected. `expected_import_results.json` gives indexes and reasons. `empty.json` is valid. `malformed.json`, `invalid_envelope.json`, and `invalid_configuration.json` abort the load. `append_valid.json` supplies one new ID; `append_duplicate.json` targets the verified sample. `timestamp_ties_and_out_of_order.json` exercises stable file traversal. `rule_boundaries.json` supplies exact boundary and three-valued logic checks. Extension files specify a new volume leaf and its expected outcomes without implementing the student application.

`sorting/` contains ordinary finding arrays, NOT dataset envelopes. They are inputs to the sorting benchmark, not domain import. `expected_order_*` contains complete expected finding-ID orders for both ranking modes; `updates.json` exercises append and priority changes. Supporting IDs in these sorting fixtures are opaque benchmark references, not assertions that all belong to the small sample.

## Reproduction and performance

The supplied Python generator uses only the standard library (Python 3.10+). From an extracted pack, run `python build_datasets.py --options A --rows 1000000 --out regenerated` (replace A with your option). It writes ready-to-load files and verifies them. The generator and expected-answer calculation are instructor tooling; they are not the required C# implementation or a substitute for student tests.

ZIPs are much smaller than extracted JSON; ensure sufficient disk space. At one million records, object-based JSON deserialization and an AVL tree may require several GB of RAM. Record actual memory/time limits; students are not assigned a universal speed threshold. Use the smaller files for correctness first, avoid printing every row, and time loading separately from algorithms. An input stream or System.Text.Json can be used; no custom JSON parser is expected.

SHA-256 and exact counts are in `manifest.json`; verification details are in `validation_report.json`. Synthetic data created for this course; no third-party source data was copied. Permission is granted to use, modify and redistribute these generated fixtures and generator for teaching, assessment and testing. Course academic-integrity rules still govern student work.
'''

DETAILS = {
 'A': '''Grain: one selected-side match result (not both teams/players) or one aggregate batch of ten checkpoint attempts. Match IDs are unique; the selected side's character/weapon receives the result. Checkpoint rows are independent batches, identified by record ID. Current patch is 2.0; baseline patch 1.0. No draws. Deaths count failed attempts, with 0 <= deaths <= attempts. Group matches by character, checkpoints by checkpoint; weapon summaries use the same formulas regrouped by weapon. Rates: winRate = wins/matches; usageRate = character matches / all current match-summary rows; failureRate = deaths/attempts; absoluteWinRateChange = |current winRate - baseline winRate|. A1 uses match totals/rates, A2 the balance root, A3 the difficulty root, A4 patch deltas and ranked findings. `currentCount`/`baselineCount` mean matches for character groups and attempts for checkpoint groups. Priority = 100 * max(defined winRate, failureRate, absoluteWinRateChange), using zero when all are undefined.''',
 'B': '''Grain: one session summary or one linked error event. Group by region/platform, retaining version for comparisons (1.0 baseline, 2.0 current). Every block of five source IDs has four sessions and one error referencing the first session; the referenced session may occur later in the shuffled file. Validate links after collecting accepted rows, not before forward references can resolve. A bad foreign reference rejects that error; it does not reject the whole file. Count unique session-summary rows only in denominators. Crash and disconnect are mutually exclusive flags here; errors are evidence and MUST NOT add sessions or crashes to these totals. Error timestamps and version/region/platform match their parent sessions. crashRate = crashes/sessions; disconnectRate = disconnects/sessions; meanWaitSeconds = sum waitSeconds/sessions; waitIncrease = (current mean - baseline mean)/baseline mean; crashRateIncrease = current crashRate - baseline crashRate. B1 reports these aggregates, B2 evaluates roots over the fixed windows, B3 retrieves errors and parent sessions by evidence IDs, B4 compares releases in the equal 25-day periods. Priority = max(crashRate*100, disconnectRate*100, meanWaitSeconds), ignoring undefined values.''',
 'C': '''Grain: one content item per nonoverlapping one-day reporting period. Metrics are PERIOD TOTALS, never cumulative snapshots. Each contentId keeps its topic/format and duration (120 seconds). No watch-time loops: 0 <= watchSeconds <= views*durationSeconds. Likes/comments/shares each lie within 0..views; counts may overlap across interaction types. Group by topic/format. views = sum views; engagementRate = (likes+comments+shares)/views; retention = sum watchSeconds / sum(views*durationSeconds). Growth and engagementChange are relative changes against the baseline; retentionChange is current minus baseline retention (percentage-point difference). C1 reports totals/rates; C2 detects growth, engagement decline and low retention; C3 compares equal windows and groups; C4 ranks and retrieves supporting records. Priority = 100 * max(|viewsChange|, |engagementChange|, 1-retention); missing components contribute zero.''',
 'D': '''Grain: one binary prediction. Positive class is 1. predictedClass is required (0 or 1); actualClass and featureValue may be absent. Labels are never inferred. Missing features and numeric feature values outside [0,100] are VALID imports and should trigger D2 quality signals. Compute accuracy=(TP+TN)/labelledCount, precision=TP/(TP+FP), recall=TP/(TP+FN), excluding missing labels from every confusion-matrix denominator. Input-quality denominators include all current prediction rows. Feature mean includes present, in-range values only. featureMeanShift is the absolute difference between current and reference means, in feature units; errorRateIncrease = baselineAccuracy-currentAccuracy. Groups are modelVersion; batch reference/current is aligned with baseline/current windows. D1 evaluates labels, D2 reports missing/out-of-range values, D3 evaluates distribution change, D4 compares model groups and ranks findings. This fixture is not a paired causal model comparison. Priority = 100 * max(1-accuracy, missingFeatureRate, outOfRangeRate, featureMeanShift/100), missing components contributing zero.''',
 'E': '''Grain: one fictional region/indicator/day. At one million rows there are 20,000 fictional regions and 50 days each; this is a scale test, not a claim about Canadian geography. Indicator synthetic-service-visits is a count of visits reported by participating sites. population is metadata and no population rate is calculated. expectedSites=10; 0 <= reportingSites <= expectedSites. `value` is absent exactly when reportingSites=0; missing reports are not zero visits. Group by region/indicator/unit. Totals sum observed values only, means average observed days only, completeness=sum reportingSites/sum expectedSites. Missing rate = number of current rows lacking value / all current rows. Baseline is the mean of observed baseline days. relativeIncrease = (current observed mean - baseline mean)/baseline mean. A sustained day must exceed the baseline by >25% and have daily completeness >=90%; the sustainedDays metric is the longest consecutive daily run in the current window. Missing dates, missing values and low-completeness dates break a run. E1 summarizes with reporting caveats, E2 compares baseline, E3 evaluates duration/magnitude/completeness, E4 ranks and exposes supporting dates. Raw totals are not adjusted for unreported sites. Priority = 100 * max(|relativeIncrease|, 1-completeness), with absent components zero.''',
 'F': '''Grain: one measurement from one sensor per day. Synthetic long-history event-venue simulation; sample cadence is 24 hours. Each sensor measures either temperature in C or PM2.5 in ug/m3. Do not mix measurements or convert AQI into mass concentration. Group by sensorId/measurement; venue/zone reports aggregate only compatible valid values. Quality statuses are good or invalid. Wrong units, impossible numeric values and invalid flags are VALID input records: F3 must expose these domain defects. A usable temperature is [-50,60] C; usable PM2.5 is [0,500] ug/m3; quality must be good. Means and breach detection exclude unusable records. In the current window, heat exceeds 30 C, particles exceed 25 ug/m3; a sustained breach is three consecutive expected daily samples (48 hours from first to third). Missing/invalid/nonbreach days break the run. ageHours = evaluation time - latest timestamp for that sensor, including invalid updates; stale means ageHours >24. F1 reports valid means by venue and measurement; F2 detects sustained breaches; F3 reports invalid, wrong-unit and stale inputs; F4 compares equal periods and ranks. Some sensors stop five days early to exercise staleness. Priority = 100 * max(valid mean/measurement threshold, invalidRate, ageHours/24); absent mean/invalidRate contributes zero. A1-style means are not official exposure guidelines. Entirely absent sensors cannot be inferred; monitoring scope is sensors observed at least once.''',
 'G': '''Grain: one selected-team match result OR one player scheduled for one practice. All data is for the fictional game Campus Arena. A match has one result, never one result per player; no draws. Each practice row explicitly supplies scheduled=1 and attended=0/1, so absent players remain in denominators. Fictional player aliases are unique labels, not personal data. Group matches by team/roster/map, practice by team/roster/practice-group. Match and attendance counts are never mixed. G1: wins/matches, losses=matches-wins, mean objectivePoints/matches by roster and map. G2: attendanceRate = attended/scheduled. G3 applies map-loss, attendance and objective roots. G4 compares current vs baseline win and attendance rates (percentage-point differences) and map/objective means. For roster totals, sum underlying match numerators/denominators over maps, not unweighted map percentages. Priority = 100 * max(1-winRate, 1-attendanceRate, max(0,40-meanObjectives)/40); undefined components contribute zero. Coaching signals are educational review prompts.'''
}

def build(option,n,out):
    started=time.time(); folder=out/f'Option_{option}_{SLUGS[option]}';folder.mkdir(parents=True,exist_ok=True)
    sample=sample_records(option)
    assert all(not record_errors(option,r) for r in sample)
    answer=expected(option,sample)
    assert any('InsufficientData' in v.values() for v in answer['ruleOutcomes'].values()), option
    assert len({f['ruleId'] for f in answer['findings']})==3,(option,'Missing small-sample finding type')
    write_json(folder/'sample_verified.json',envelope(option,sample));write_json(folder/'expected_sample.json',answer)
    write_json(folder/'schema.json',schema(option))
    invalid_fixtures(folder,option,sample); sorting_fixtures(folder,option); lookup_fixtures(folder,n)
    dictionary='\n\n## Data dictionary\n\n| Record kind | Numeric metrics | String tags |\n|---|---|---|\n'
    for kind,(m,t) in FIELDS[option].items(): dictionary+=f'| {kind} | {m.replace(" ",", ")} | {t.replace(" ",", ")} |\n'
    dictionary+='\nA trailing ? marks an optional metric; it is not part of the field name. Counts are nonnegative integers. Flags/classes are 0 or 1. Other metrics are finite JSON numbers. Record and tag properties not in the schema are rejected. See formulas below for units and further cross-field constraints.\n'
    guide=f'# Option {option}: {TITLES[option]}\n\n**Instructor dataset pack · {VERSION} · Synthetic**\n'+COMMON_GUIDE+dictionary+'\n## Domain definitions and use-case mapping\n\n'+DETAILS[option]+'\n\n## Rule configurations\n\nThe complete runnable configuration is embedded in every dataset. `expected_sample.json` lists the aggregate context, three-valued result of every root in every group, supporting record IDs, and full ordered findings. `baselineCount` and `currentCount` count rows unless a domain-specific exception is stated above. Additional count/denominator fields are named in each metric context.\n'
    (folder/'GUIDE.md').write_text(guide,encoding='utf-8')
    shutil.copyfile(__file__,folder/'build_datasets.py')
    (folder/'scale').mkdir(exist_ok=True); reports=[]
    for size in (100,1000,10000):
        for order in ('increasing','shuffled'):
            p=folder/'scale'/f'data_{size}_{order}.json';write_stream(p,option,size,order);reports.append(verify_stream(p,option,size,order))
    p=folder/f'data_{n}_shuffled.json'
    print(f'{option}: generating {n:,} records',flush=True)
    write_stream(p,option,n,'shuffled'); reports.append(verify_stream(p,option,n,'shuffled'))
    # Independent fixed checks on the deterministic first entity in the verified sample.
    x=answer['domainMetrics']
    if option=='A':assert x['character-00']['wins']==15 and x['character-00']['matches']==20 and x['checkpoint-00']['failureRate']==.8
    if option=='B':assert x['region-0/platform-0']['crashes']==5 and x['region-0/platform-0']['currentCount']==20
    if option=='C':assert x['topic-0/format-0']['retention']==.25
    if option=='D':assert sum(x['model-1'][k] for k in ['truePositive','falsePositive','trueNegative','falseNegative'])==x['model-1']['labelledCount']
    if option=='E':assert x['region-00000/synthetic-service-visits/count']['relativeIncrease']==1.5 and x['region-00000/synthetic-service-visits/count']['sustainedDays']==25
    if option=='F':assert x['sensor-00000/temperature']['sustainedHeatSamples']==25 and x['sensor-00002/temperature']['ageHours']==144
    if option=='G':assert x['team-000/roster-1/map-1']['winRate']==round(1/3,6) and x['team-000/roster-1/practice']['attendanceRate']==.5
    try:
        import jsonschema
        jsonschema.Draft202012Validator(schema(option),format_checker=jsonschema.FormatChecker()).validate(envelope(option,sample))
        schema_check='PASS: complete small sample validated with JSON Schema and format checking'
    except ImportError: schema_check='not run: optional jsonschema package absent; semantic stream validation passed'
    report={'option':option,'version':VERSION,'sampleRecords':151,'sampleFindings':len(answer['findings']),'sampleFindingTypes':3,'sparseCasePresent':True,'smallSampleFixedArithmeticChecks':'PASS','sampleSchemaValidation':schema_check,'scaleFiles':reports,'largeFileValidation':'Every row parsed, IDs checked for uniqueness, required fields and semantic constraints checked. B error/session foreign keys checked. Header/footer verified; actual row counts and SHA-256 recorded.','elapsedSeconds':round(time.time()-started,2)}
    write_json(folder/'validation_report.json',report)
    files=[p for p in folder.rglob('*') if p.is_file() and p.name!='manifest.json']
    manifest={'version':VERSION,'option':option,'title':TITLES[option],'synthetic':True,'seed':SEED,'primaryRecordCount':n,'source':'Generated fictional educational data; no third-party source records.','files':[{'path':p.relative_to(folder).as_posix(),'bytes':p.stat().st_size,'sha256':sha(p)} for p in sorted(files)]}
    write_json(folder/'manifest.json',manifest)
    size_label=f'{n//1000000}M' if n%1000000==0 else str(n)
    zpath=out/f'PROG3330_Option_{option}_{SLUGS[option]}_{size_label}.zip'
    with zipfile.ZipFile(zpath,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=6) as z:
        for p in sorted(folder.rglob('*')):
            if p.is_file():z.write(p,folder.name+'/'+p.relative_to(folder).as_posix())
    with zipfile.ZipFile(zpath) as z:assert z.testzip() is None
    result={'option':option,'title':TITLES[option],'records':n,'zip':str(zpath.resolve()),'zipBytes':zpath.stat().st_size,'extractedBytes':sum(p.stat().st_size for p in folder.rglob('*') if p.is_file()),'zipSha256':sha(zpath),'validation':'PASS'}
    print(json.dumps(result),flush=True);return result

def main():
    parser=argparse.ArgumentParser();parser.add_argument('--options',nargs='+',default=list(TITLES),choices=list(TITLES));parser.add_argument('--rows',type=int,default=1000000);parser.add_argument('--out',type=pathlib.Path,default=pathlib.Path('generated'))
    args=parser.parse_args();assert args.rows>=100 and args.rows%50==0,'Use a multiple of 50, at least 100.'
    args.out.mkdir(parents=True,exist_ok=True);results=[]
    for o in args.options:results.append(build(o,args.rows,args.out))
    write_json(args.out/'PACK_SUMMARY.json',results)
if __name__=='__main__': main()
