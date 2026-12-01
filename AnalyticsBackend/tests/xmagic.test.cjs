/* Offline only: mock Sheets, no POSTs to the public receiver. */
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),crypto=require('node:crypto');
const {runtime,event}=require('./backend.test.cjs');
const root=path.resolve(__dirname,'..'),repo=path.resolve(root,'..');
const release=JSON.parse(fs.readFileSync(path.join(root,'Maps/releases.json'),'utf8')).releases.find(x=>x.build==='X-MAGIC');
assert.equal(release.included_scenes.length,11);assert.equal(release.tracked_scenes.length,7);
const chapter=['Level03-water','Level03-carrier','Level03-fire-rope','Level03-UCLA'];
const rt=runtime(),api=rt.context,header=Array.from(api.columns),data=[];
rt.sheets.RawEvents_Production=rt.sheet('RawEvents_Production',[header]);
rt.sheets.RawEvents_Test=rt.sheet('RawEvents_Test',[header]);
for(const map of release.maps){
 const empty=api.getDashboardData({build:'X-MAGIC',level:map.level_name});
 assert.equal(empty.selected_build,'X-MAGIC');assert.equal(empty.selected_level,map.level_name);assert.equal(empty.levels.length,11);
 assert.equal(empty.view.deaths,0);assert.equal(empty.release_collects_level,!chapter.includes(map.level_name));
 const image=api.getDashboardMap(map.level_name,empty.selected_map_version,'X-MAGIC');
 assert.equal(image.map_version,map.map_version);assert.ok(image.image_data_url.startsWith('data:image/webp;base64,'));
 const bytes=Buffer.from(image.image_data_url.split(',')[1],'base64');assert.equal(bytes.subarray(0,4).toString(),'RIFF');
 assert.equal(crypto.createHash('sha256').update(bytes).digest('hex').slice(0,12),map.map_version.split('-').at(-1));
 assert.equal(fs.readFileSync(path.join(root,map.image_file)).equals(bytes),true);
 assert.ok(Math.abs((map.max_x-map.min_x)/(map.max_y-map.min_y)-map.width/map.height)<1e-7);
 const common={environment:'production',build_version:'X-MAGIC',level_name:map.level_name,level_run_id:'run-'+map.level_name,
   map_version:(map.reported_map_versions||[])[0]||map.map_version};
 data.push(event({...common,event_type:'level_start',level_active_seconds:0,client_timestamp:'2026-11-24T12:00:00Z'}),
  event({...common,event_type:'death',controlled_form:'Star',level_active_seconds:10,client_timestamp:'2026-11-24T12:00:10Z',
   position_x:(map.min_x+map.max_x)/2,position_y:(map.min_y+map.max_y)/2}),
  event({...common,event_type:'attempt_start',start_reason:'death_respawn',level_active_seconds:10,client_timestamp:'2026-11-24T12:00:11Z'}),
  event({...common,event_type:'checkpoint_reached',checkpoint_id:'CP1',level_active_seconds:25,client_timestamp:'2026-11-24T12:00:25Z'}),
  event({...common,event_type:'level_complete',checkpoint_id:'CP1',level_active_seconds:40,client_timestamp:'2026-11-24T12:00:40Z'}));
 const asLegacy=api.getDashboardMap(map.level_name,'legacy','X-MAGIC');assert.equal(asLegacy.map_version,map.map_version);
 if(map.reported_map_versions){
  const resolved=api.getDashboardMap(map.level_name,map.reported_map_versions[0],'X-MAGIC');
  assert.equal(resolved.map_version,map.map_version);assert.equal(resolved.map_resolution,'release-reconstruction');
  assert.equal(api.getDashboardMap(map.level_name,map.reported_map_versions[0],'unknown-build'),null);
 }
 assert.equal(api.getDashboardMap(map.level_name,'unknown-future-map','X-MAGIC'),null);
}
rt.store.clear();rt.sheets.RawEvents_Production=rt.sheet('RawEvents_Production',[header,...data.map(row=>header.map(c=>row[c]??''))]);
const before=JSON.stringify(rt.sheets.RawEvents_Production.data);
for(const map of release.maps){
 const result=api.getDashboardData({build:'X-MAGIC',level:map.level_name});
 assert.equal(result.view.deaths,1);assert.equal(result.view.completion.count,1);assert.equal(result.view.completion.mean_seconds,40);
 assert.equal(result.view.checkpoint_intervals.find(route=>route.to==='CP1').mean_seconds,25);
 const point=result.view.death_points[0],image=api.getDashboardMap(map.level_name,result.selected_map_version,'X-MAGIC');
 assert.ok(Math.abs((point.x-image.min_x)/(image.max_x-image.min_x)-.5)<1e-8);
 assert.ok(Math.abs((image.max_y-point.y)/(image.max_y-image.min_y)-.5)<1e-8);
}
assert.equal(JSON.stringify(rt.sheets.RawEvents_Production.data),before);
for(const level of chapter){
 const payload=event({level_name:level,build_version:'X-MAGIC-analytics-1',event_type:'death',position_x:5,position_y:7});
 assert.equal(api.validatePayload_(payload),'');assert.equal(api.doPost({postData:{contents:JSON.stringify(payload)}}).body.ok,true);
 for(const file of ['Assets/Scripts/Analytics/AnalyticsSettings.cs','Assets/Resources/AnalyticsSettings.asset','Assets/Editor/AnalyticsMapExporter.cs'])
  assert.ok(fs.readFileSync(path.join(repo,file),'utf8').includes(level),file+' misses '+level);
}
assert.equal(api.validatePayload_(event({level_name:'Navigation'})),'invalid_level_name');
const html=fs.readFileSync(path.join(root,'Dashboard.html'),'utf8');
assert.ok(!html.includes('OVERVIEW / ALL VERSIONS'));for(const name of chapter)assert.ok(html.includes(name));
console.log('PASS: X-MAGIC eleven real initial layouts, WebP hashes, explicit reported-ID aliases, world coordinate alignment, empty new scenes, truthful collection warning, four Level 3 receiver names, retries, completion, immutable source and old-version isolation.');
