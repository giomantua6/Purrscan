"""Audit original breed images and prepare a reproducible, duplicate-grouped split.
Original images are left untouched. Files in the prepared split must not be edited in place.
"""
import pathlib,json,hashlib,collections,random,os
from PIL import Image,ImageOps
ROOT=pathlib.Path(__file__).resolve().parents[1]
SOURCE=ROOT/'Assets/Cat images breed/images'
DEST_ROOT=ROOT/'MLTraining/prepared'
DEST=DEST_ROOT
LABELS=json.loads((ROOT/'Assets/ml for cat/Cat breed detector/purrscan_class_names.json').read_text())
rows=[];invalid=[]
for label in LABELS:
 for p in sorted((SOURCE/label).glob('*')):
  if p.suffix.lower() not in ('.jpg','.jpeg','.png'):continue
  try:
   with Image.open(p) as original:
    im=ImageOps.exif_transpose(original).convert('RGB')
    h=hashlib.sha256(str(im.size).encode()+im.tobytes()).hexdigest()
    small=im.convert('L').resize((9,8),Image.Resampling.BILINEAR);px=list(small.get_flattened_data())
    dh=sum(int(px[y*9+x]>px[y*9+x+1])<<(y*8+x) for y in range(8) for x in range(8))
   rows.append({'source':str(p.relative_to(ROOT)).replace('\\','/'),'breed':label,'pixel_hash':h,'dhash':dh})
  except Exception as e:invalid.append({'source':str(p),'error':str(e)})
print('Decoded',len(rows),'images; grouping duplicates',flush=True)
parent=list(range(len(rows)))
def find(x):
 while parent[x]!=x:parent[x]=parent[parent[x]];x=parent[x]
 return x
def union(a,b):parent[find(a)]=find(b)
seen={};near=0
for i,r in enumerate(rows):
 if r['pixel_hash'] in seen:union(i,seen[r['pixel_hash']])
 seen[r['pixel_hash']]=i
 for j in range(i):
  if (r['dhash']^rows[j]['dhash']).bit_count()<=4:union(i,j);near+=1
clusters=collections.defaultdict(list)
for i in range(len(rows)):clusters[find(i)].append(i)
byclass=collections.defaultdict(list);conflicts=[];removed_duplicates=0
for group in clusters.values():
 breeds={rows[i]['breed'] for i in group}
 if len(breeds)>1:
  conflicts.append([rows[i]['source'] for i in group]);continue
 # Keep one representative of exactly equal pixel images, but group similar images together.
 unique={}
 for i in group:unique.setdefault(rows[i]['pixel_hash'],i)
 removed_duplicates+=len(group)-len(unique)
 byclass[next(iter(breeds))].append(list(unique.values()))
fingerprint=hashlib.sha256(json.dumps([(r['source'],r['pixel_hash']) for r in rows]).encode()).hexdigest()[:16]
DEST=DEST_ROOT/fingerprint
manifest=[];counts={};rng=random.Random(42)
for breed in LABELS:
 groups=byclass[breed];rng.shuffle(groups)
 total=sum(len(g) for g in groups);used=collections.Counter()
 for g in groups:
  split='train' if used['train']<round(total*.8) else ('validation' if used['validation']<round(total*.1) else 'test')
  for i in g:
   r=rows[i];target=DEST/split/breed/pathlib.Path(r['source']).name
   target.parent.mkdir(parents=True,exist_ok=True)
   source=ROOT/r['source']
   if not target.exists():
    try:os.link(source,target)
    except OSError:
     import shutil;shutil.copy2(source,target)
   used[split]+=1;manifest.append({**r,'split':split,'prepared':str(target.relative_to(ROOT)).replace('\\','/')})
 counts[breed]=dict(used)
missing=[label for label in LABELS if not any(r['breed']==label for r in rows)]
report={'prepared_root':str(DEST),'source_images':len(rows),'label_count':len(LABELS),'missing_classes':missing,'invalid_images':invalid,'exact_duplicates_removed':removed_duplicates,'similar_pairs':near,'cross_label_conflict_groups':conflicts,'split_counts':counts,'split_seed':42,'can_train_all_model_classes':not missing and all(counts[x].get('test',0)>0 and counts[x].get('validation',0)>0 for x in LABELS),'evaluation_caveat':'Old model training history is unknown; this new split is not proven held-out from the old model. Near-duplicate grouping does not replace identity/photographer/source review. Prepared files may be hardlinks; never modify them in place.'}
(DEST_ROOT/'manifest.json').write_text(json.dumps(manifest,indent=2))
(DEST_ROOT/'audit.json').write_text(json.dumps(report,indent=2))
print(json.dumps({k:v for k,v in report.items() if k not in ('split_counts','cross_label_conflict_groups')},indent=2));print('Conflict groups',len(conflicts));print('Split totals',dict(collections.Counter(x['split'] for x in manifest)))
