import gzip,json,re,sys,collections
from pathlib import Path
hf=Path(sys.argv[1])/'native'
sh=Path(sys.argv[2])/'src/stat_editor_offline.lua'
def text(name):return (hf/'src'/name).read_text(encoding='utf8')
rules={(k,c,int(o)):s for s,k,c,o in re.findall(r'\{"(\w+)","([^"]+)","(\w+)",(\d+),',text('shodan_transfer.h'))}
aliases=dict(re.findall(r'\{"([^"]+)", "([0-9A-F]{16}) ',text('shodan_aliases.h')))
items={h:(name,cat) for name,cat,h in re.findall(r"\{ '([^']+)', '([^']+)', '([A-F0-9]{16})'",sh.read_text(encoding='utf8'))}
print(len(rules),len(aliases),len(items))
def rows(x):
 if isinstance(x,list):
  for a in x:yield from rows(a)
 elif isinstance(x,dict):
  if 'cat' in x and 'key' in x and 'target' in x:yield x
  else:
   for a in x.values():yield from rows(a)
out={};bad=set();cnt=collections.Counter()
for path in sorted(list((hf/'catalog').glob('editor-catalog-*.json'))+list((hf/'recovered-data').glob('editor-catalog-*.json.parts'))):
 d=json.loads(b''.join(f.read_bytes() for f in sorted(path.glob('part-*'))) if path.is_dir() else path.read_bytes())
 assert d['build']=='25480438'
 for ob in d['objects']:
  h=aliases.get(ob['id'],'')
  for r in rows(ob['page']):
   k=r['key'];id='F8|'+r['cat']+'|'+r['target']+'|'+k
   logical=k.replace('projectile.primary.','projectile.').replace('damage.primary.','damage.')
   stat=rules.get((logical,r['component'],r['offset']),'') if h in items else ''
   a=[d['category'],ob['name'],r['label'],id,r['type'],r.get('min'),r.get('max'),r.get('unit'),r.get('applies'),int(bool(r.get('shared'))),h+' '+stat if stat else '',(r.get('hd2r') or [''])[0] if r.get('hd2rKind')=='number' and not r.get('hd2rAs') else '']
   if id in out and out[id][4:7]!=a[4:7]:bad.add(id)
   out[id]=a
   cnt[d['category']]+=1
   if ob['name']=='M-105 Stalwart' and stat:print(k,stat,r['type'],r.get('min'),r.get('max'))
   if k=='weapon.sway' and r['cat']=='weapons' and h in items and ob['name']==items[h][0]:
    alt='F8|weapons|'+ob['name']+'|shodan.weapon.one_handed'
    out.setdefault(alt,[d['category'],ob['name'],'One-handed (host dependent)',alt,'u8',0,1,'','respawn',0,h+' one_handed',''])
for k in bad:out.pop(k)
freq=collections.Counter(a[10] for a in out.values() if a[10])
for a in out.values():
 if freq[a[10]]>1:a[10]=''
print(cnt,len(out),len(bad),sum(bool(a[10]) for a in out.values()))
with gzip.GzipFile('fields.gz','wb',mtime=0) as f:
 for a in out.values():
  line='\t'.join('' if x==None else str(x).replace('\n',' ').replace('\t',' ') for x in a)
  f.write((line+'\n').encode())
