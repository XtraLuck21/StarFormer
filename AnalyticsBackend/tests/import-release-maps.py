#!/usr/bin/env python3
# Imports images/metadata only. Never edits Sheet events or the runtime map manifest.
from pathlib import Path
import hashlib,json,re,shutil
import argparse
parser=argparse.ArgumentParser(description='Import Unity-rendered maps from exact release source checkouts.')
parser.add_argument('--release',action='append',nargs=4,required=True,metavar=('BUILD','SOURCE_COMMIT','PUBLISHING_COMMIT','EXPORT_PROJECT'))
parser.add_argument('--reported-project',action='append',nargs=2,default=[],metavar=('BUILD','PROJECT'),help='Original runtime catalog carried by a published game; preserve its stale IDs as explicit release aliases.')
parser.add_argument('--recorded-source',action='append',nargs=2,default=[],metavar=('BUILD','REVISION'),help='Recorded build revision when the verified scene snapshot has a different Git revision (for example a rebased commit).')
parser.add_argument('--catalog-evidence',action='append',nargs=2,default=[],metavar=('BUILD','COMMIT'))
parser.add_argument('--source-line-endings',action='append',nargs=2,default=[],metavar=('BUILD','lf|crlf'),help='Explicit saved-scene newline format used by the release checkout; never changes source files or recorded map IDs.')
args=parser.parse_args()
root=Path(__file__).resolve().parents[1]
releases=args.release
reported_projects=dict(args.reported_project);recorded_sources=dict(args.recorded_source);catalog_evidence=dict(args.catalog_evidence)
source_line_endings=dict(args.source_line_endings)
assert all(value in ('lf','crlf') for value in source_line_endings.values())
def binding(release,m):
 value={'map_version':m['map_version'],'source_commit':release['source_commit']}
 if m.get('reported_map_versions'):value['reported_map_versions']=m['reported_map_versions']
 if m.get('resource'):value['resource']=m['resource']
 return value
catalog=json.loads((root/'MapCatalog.html').read_text());bindings={};evidence=[]
prior=root/'Maps/releases.json'
if prior.exists():
 evidence=json.loads(prior.read_text())['releases']
 for release in evidence:
  bindings[release['build']]={m['level_name']:binding(release,m) for m in release['maps']}
updated={r[0] for r in releases}
evidence=[r for r in evidence if r['build'] not in updated]
for build,commit,publishing,folder in releases:
 assert re.fullmatch(r'[0-9a-f]{40}',commit) and re.fullmatch(r'[0-9a-f]{40}',publishing)
 project=Path(folder).resolve()
 manifest=project/'AnalyticsBackend/Maps/manifest.json'
 if not manifest.exists():raise RuntimeError('Export not complete: '+folder)
 maps=json.loads(manifest.read_text())['maps'];embedded=json.loads((project/'AnalyticsBackend/MapCatalog.html').read_text())['maps'];bindings[build]={}
 reported={}
 if build in reported_projects:
  reported={m['level_name']:m['map_version'] for m in json.loads((Path(reported_projects[build])/'Assets/Resources/AnalyticsMapCatalog.json').read_text())['maps']}
 for m in maps:
  level=m['level_name'];scene=project/f'Assets/Scenes/{level}.unity'
  source_bytes=scene.read_bytes()
  newline_format=source_line_endings.get(build)
  if newline_format:
   source_bytes=source_bytes.replace(b'\r\n',b'\n')
   if newline_format=='crlf':source_bytes=source_bytes.replace(b'\n',b'\r\n')
  assert hashlib.sha256(source_bytes).hexdigest()==m['source_scene_hash'], 'Scene does not match released hash: '+level
  image=project/'AnalyticsBackend'/m['image_file'];assert hashlib.sha256(image.read_bytes()).hexdigest()[:12]==m['map_version'].split('-')[-1]
  dest=root/m['image_file'];dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy(image,dest)
  full=next(v for v in embedded if v['level_name']==level and v['map_version']==m['map_version'])
  existing=next((v for v in catalog['maps'] if v['level_name']==level and v['map_version']==m['map_version']),None)
  # Partial historical exports may serialize empty optional fields onto old maps.
  # Keep the exact retained asset when pixels/coordinates did not change.
  if existing and not full.get('source_dependency_hash'):
   assert all(existing[key]==full[key] for key in ['image_data_url','min_x','max_x','min_y','max_y','width','height'])
   full=existing
  catalog['maps']=[v for v in catalog['maps'] if not(v['level_name']==level and v['map_version']==m['map_version'])]+[full]
  if level in reported:m['reported_map_versions']=[reported[level]]
  bindings[build][level]=binding({'source_commit':commit},m)
 included=[scene for enabled,scene in re.findall(r'- enabled: ([01])\s+path: Assets/Scenes/([\w-]+)\.unity',(project/'ProjectSettings/EditorBuildSettings.asset').read_text()) if enabled=='1' and scene in {m['level_name'] for m in maps}]
 tracked=re.findall(r'^\s*-\s*([\w-]+)\s*$',(project/'Assets/Resources/AnalyticsSettings.asset').read_text().split('trackedScenes:',1)[1],re.M)
 release={'build':build,'source_commit':commit,'publishing_commit':publishing,'included_scenes':included,'tracked_scenes':tracked,'maps':maps}
 if build in recorded_sources:
  release['recorded_source_revision']=recorded_sources[build]
  release['source_commit_role']='scene-hash verification snapshot; not the recorded build commit'
 if build in catalog_evidence:release['catalog_evidence_commit']=catalog_evidence[build]
 if build in source_line_endings:release['source_line_endings']=source_line_endings[build]
 evidence.append(release)
(root/'MapCatalog.html').write_text(json.dumps(catalog,separators=(',',':')))
(root/'Maps/releases.json').write_text(json.dumps({'releases':evidence},indent=2)+'\n')
p=root/'DashboardData.gs';s=p.read_text();s=re.sub(r'  const bindings = .*; // RELEASE_MAP_BINDINGS',lambda _: '  const bindings = '+json.dumps(bindings,separators=(',',':'))+'; // RELEASE_MAP_BINDINGS',s);config={r['build']:{'included_scenes':r.get('included_scenes',[m['level_name'] for m in r['maps']]),'tracked_scenes':r.get('tracked_scenes',[])} for r in evidence}
s=re.sub(r'  const releases = .*; // RELEASE_BUILD_METADATA',lambda _: '  const releases = '+json.dumps(config,separators=(',',':'))+'; // RELEASE_BUILD_METADATA',s)
p.write_text(s)
print('Imported',len(bindings),'release bindings;',len(catalog['maps']),'total map assets')
