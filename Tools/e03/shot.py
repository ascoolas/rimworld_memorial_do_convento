import json,sys,csv,os
D='/mnt/project-files/episodes/ep03/'
d=json.load(open(D+'ep03_timeline_v1.1.json'))
def words(nid):
    p=D+'voiced_v1/alignment/%s.tsv'%nid
    if not os.path.exists(p): return []
    rows=[r for r in csv.reader(open(p,encoding='utf-8'),delimiter='\t')]
    return [r for r in rows if len(r)>=5 and r[0]!='编号' and not r[0].startswith('#')]
for s in d['shots']:
    if s['id'] not in sys.argv[1:]: continue
    print('=== %s %s start %.2f dur %.2f pre %.2f post %.2f'%(s['id'],s['scene'],s['start'],s['dur'],s['pre'],s['post']))
    print('CAM',s['camera']); print('ACT',s['action']); print('NOTE',s.get('note',''))
    for n in s['narration']:
        off=n['start']-s['start']
        print('  %s @%.2f dur %.2f opt=%s | %s'%(n['id'],off,n['dur'],n['optional'],n['pt']))
        ws=words(n['id'])
        print('   ', ' '.join('%s@%.1f'%(w[2],off+float(w[3])) for w in ws))
