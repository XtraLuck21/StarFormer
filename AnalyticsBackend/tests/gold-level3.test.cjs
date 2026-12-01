/* In-memory fixtures only: this never contacts Sheets or posts production events. */
const {runtime,event}=require('./backend.test.cjs');
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'..'),releases=JSON.parse(fs.readFileSync(path.join(root,'Maps/releases.json'))).releases;
const gold=releases.find(r=>r.build==='gold-0.1.1'),fixed=releases.find(r=>r.build==='gold-0.1.1-analytics.1');
assert.equal(gold.maps.length,7);assert.equal(gold.current_maps.length,11);assert.equal(fixed.tracked_scenes.length,11);
const rt=runtime(),api=rt.context,header=Array.from(api.columns),rows=[];
rt.sheets.RawEvents_Production=rt.sheet('production',[header]);rt.sheets.RawEvents_Test=rt.sheet('test',[header]);
for(const map of fixed.maps)assert.equal(api.getDashboardData({build:fixed.build,level:map.level_name}).selected_map_version,map.map_version);
for(const map of gold.current_maps){
 const latest=api.getDashboardData({build:gold.build,level:map.level_name});
 assert.equal(latest.levels.length,11);
 const image=api.getDashboardMap(map.level_name,latest.selected_map_version,gold.build);
 assert.equal(image.map_version,map.map_version);
 assert.ok(image.image_data_url.startsWith('data:image/webp;base64,'));
 const original=api.getDashboardMap(map.level_name,'legacy',gold.build),old=gold.maps.find(m=>m.level_name===map.level_name);
 assert.equal(original.map_version,old?old.map_version:map.map_version);
 assert.equal(api.getDashboardMap(map.level_name,'unknown-future-map',gold.build),null);
 const common={environment:'production',build_version:fixed.build,level_name:map.level_name,map_version:map.map_version,level_run_id:map.level_name};
 const add=(type,time,extra={})=>rows.push(event({...common,event_type:type,level_active_seconds:time,client_timestamp:new Date(Date.UTC(2026,10,30,12,0,time)).toISOString(),...extra}));
 add('level_start',0);add('death',12,{position_x:(map.min_x+map.max_x)/2,position_y:(map.min_y+map.max_y)/2});
 add('attempt_start',12,{start_reason:'death_respawn'});add('checkpoint_reached',20,{checkpoint_id:'CP1'});add('level_complete',35,{checkpoint_id:'CP1'});
}
// Add old and new Nov30 Gold events with the same build label: do not mix layouts.
for(const map of gold.maps){
 const current=gold.current_maps.find(m=>m.level_name===map.level_name);
 rows.push(event({environment:'production',event_type:'death',build_version:gold.build,level_name:map.level_name,level_run_id:'old-'+map.level_name,map_version:map.reported_map_versions[0]}));
 rows.push(event({environment:'production',event_type:'death',build_version:gold.build,level_name:map.level_name,level_run_id:'new-'+map.level_name,map_version:current.reported_map_versions[0]}));
}
rt.store.clear();rt.sheets.RawEvents_Production=rt.sheet('production',[header,...rows.map(r=>header.map(c=>r[c]??''))]);
const before=JSON.stringify(rt.sheets.RawEvents_Production.data);
for(const map of fixed.maps){
 const result=api.getDashboardData({build:fixed.build,level:map.level_name});
 assert.equal(result.release_collects_level,true);assert.equal(result.view.deaths,1);assert.equal(result.view.completion.mean_seconds,35);
 assert.equal(result.view.checkpoint_intervals.find(r=>r.to==='CP1').mean_seconds,20);
 const image=api.getDashboardMap(map.level_name,result.selected_map_version,fixed.build),point=result.view.death_points[0];
 assert.ok(Math.abs((point.x-image.min_x)/(image.max_x-image.min_x)-.5)<1e-7);
 assert.ok(Math.abs((image.max_y-point.y)/(image.max_y-image.min_y)-.5)<1e-7);
}
for(const map of gold.maps){
 const current=gold.current_maps.find(m=>m.level_name===map.level_name),selected=api.getDashboardData({build:gold.build,level:map.level_name});
 assert.equal(selected.view.deaths,1);assert.equal(selected.selected_map_version,current.reported_map_versions[0]);
 const historical=api.getDashboardData({build:gold.build,level:map.level_name,map_version:map.reported_map_versions[0]});
 assert.equal(historical.view.deaths,1);assert.equal(api.getDashboardMap(map.level_name,historical.selected_map_version,gold.build).map_version,map.map_version);
}
assert.equal(JSON.stringify(rt.sheets.RawEvents_Production.data),before);
assert.equal(api.doGet({parameter:{health:'1'}}).body.levels.filter(n=>n.startsWith('Level03-')).length,4);
console.log('PASS: latest Gold eleven maps, all Level3 receiver/collection settings, source coordinate alignment, cumulative retries, completion, reused Gold label isolation, immutable old rows.');

// Authored chapter entry checkpoints are full section starts; later stage retries are not.
for(const [level,checkpoint] of Object.entries({'Level03-water':'Level03-water-entry','Level03-carrier':'Level03-carrier-entry','Level03-UCLA':'Level03-ucla-entry'})){
 const base={environment:'production',build_version:fixed.build,level_name:level,checkpoint_id:checkpoint};
 const start=event({...base,event_type:'level_start',start_reason:'scene_start',level_active_seconds:0});
 const goal=event({...base,event_type:'level_complete',level_active_seconds:45,client_timestamp:'2026-11-01T10:00:45Z'});
 const view=api.buildDashboardView_([start,goal]);assert.equal(view.completion.count,1);assert.equal(view.completion.mean_seconds,45);
 for(const patch of [{checkpoint_id:'UCLA-stage'},{build_version:'unknown-build'},{start_reason:'death_respawn'},{level_active_seconds:5},{entry_reason:'return'}]){
  const rejected=api.buildDashboardView_([{...start,...patch},goal]);assert.equal(rejected.completion.count,0);
 }
}
console.log('PASS: verified Level3 section-entry checkpoints count full starts; stage resumes, unknown builds, missing starts, nonzero entry clocks and returns stay excluded.');
