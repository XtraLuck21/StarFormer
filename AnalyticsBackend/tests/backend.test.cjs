/* Run: node AnalyticsBackend/tests/backend.test.cjs. No network or real Sheet writes. */
const fs=require('node:fs'),path=require('node:path'),vm=require('node:vm'),crypto=require('node:crypto'),assert=require('node:assert/strict');
const root=path.resolve(__dirname,'..');
function runtime(){
  const store=new Map(),sheets={};
  const spreadsheet={getSheetByName:name=>sheets[name],insertSheet:name=>(sheets[name]=sheet(name,[]))};
  function sheet(name,data){
    return {name,data,maxColumns:40,backups:[],getName(){return this.name;},setName(name){this.name=name;return this;},
      getParent:()=>spreadsheet,getLastRow(){return this.data.length;},getLastColumn(){return Math.max(0,...this.data.map(row=>row.length));},getMaxColumns(){return this.maxColumns;},
      insertColumnsAfter(index,count){this.maxColumns+=count;},setFrozenRows(){},appendRow(row){this.data.push(row);},
      copyTo(){const backup=sheet(this.name+'_copy',JSON.parse(JSON.stringify(this.data)));this.backups.push(backup);return backup;},
      getDataRange(){return {getValues:()=>this.data};},getRange(r,c,n,m){return {
        getValues:()=>Array.from({length:n},(_,i)=>Array.from({length:m},(_,j)=>this.data[r+i-1]?.[c+j-1]??'')),
        setValues:values=>values.forEach((row,i)=>row.forEach((value,j)=>{this.data[r+i-1]??=[];this.data[r+i-1][c+j-1]=value;})),
        createTextFinder:text=>({matchEntireCell:()=>({findNext:()=>this.data.slice(r-1,r-1+n).some(row=>row[c-1]===text)?{}:null})})
      };}};
  }
  const context=vm.createContext({console,Date,Map,Set,JSON,Number,String,Array,Object,Math,
    CacheService:{getScriptCache:()=>({get:key=>store.get(key)||null,put:(key,value)=>store.set(key,value),getAll:keys=>Object.fromEntries(keys.filter(k=>store.has(k)).map(k=>[k,store.get(k)])),putAll:items=>Object.entries(items).forEach(([k,v])=>store.set(k,v))})},
    Utilities:{DigestAlgorithm:{SHA_256:'sha256'},Charset:{UTF_8:'utf8'},computeDigest:(_,value)=>crypto.createHash('sha256').update(value).digest(),
      base64EncodeWebSafe:value=>Buffer.from(value).toString('base64url'),base64DecodeWebSafe:value=>Buffer.from(value,'base64url'),
      newBlob:value=>({getDataAsString:()=>Buffer.from(value).toString('utf8')}),getUuid:()=>crypto.randomUUID()},
    HtmlService:{createHtmlOutputFromFile:name=>({getContent:()=>fs.readFileSync(path.join(root,name+'.html'),'utf8'),setTitle(){return this;}})},
    ContentService:{MimeType:{JSON:'json'},createTextOutput:value=>({setMimeType:()=>({body:JSON.parse(value)})})},
    LockService:{getScriptLock:()=>({waitLock(){},releaseLock(){}})},PropertiesService:{getScriptProperties:()=>({getProperty:()=>null})},
    SpreadsheetApp:{getActiveSpreadsheet:()=>spreadsheet}
  });
  vm.runInContext(fs.readFileSync(path.join(root,'Code.gs'),'utf8')+'\n'+fs.readFileSync(path.join(root,'DashboardData.gs'),'utf8')+'\n'+fs.readFileSync(path.join(root,'AnalysisHelpers.gs'),'utf8')+'\nthis.columns=ANALYTICS_COLUMNS;this.levels=ANALYTICS_LEVELS;',context);
  return {context,sheets,store,sheet};
}
function event(overrides={}){return {schema_version:2,environment:'test',event_id:crypto.randomUUID(),event_type:'attempt_start',
  player_id:'private-player-a',session_id:'session',level_run_id:'run-a',attempt_id:'attempt',client_timestamp:'2026-11-01T10:00:00Z',
  level_name:'Level01',map_version:'map-a',entry_reason:'normal',build_version:'test-build',start_reason:'level_start',checkpoint_id:'START',
  has_position:true,position_x:0,position_y:0,...overrides};}
const rt=runtime(),api=rt.context;
// v1 migration appends two columns, backs up first, and leaves data intact.
const legacyHeader=Array.from(api.columns).slice(0,-2),legacyRow=legacyHeader.map(key=>event({schema_version:1})[key]??'');
const old=rt.sheet('RawEvents_Test',[legacyHeader,legacyRow]);rt.sheets.RawEvents_Test=old;
api.ensureHeader_(old);assert.equal(old.backups.length,1);assert.deepEqual(old.data[1],legacyRow);
assert.equal(old.data[0].length,29);api.ensureHeader_(old);assert.equal(old.backups.length,1);
const invalid=rt.sheet('bad',[['different']]);assert.throws(()=>api.ensureHeader_(invalid));assert.equal(invalid.backups.length,0);
for(const level of api.levels){const payload=event({level_name:level});assert.equal(api.validatePayload_(payload),'');
  assert.equal(api.doPost({postData:{contents:JSON.stringify(payload)}}).body.ok,true);
  assert.equal(api.doPost({postData:{contents:JSON.stringify(payload)}}).body.duplicate,true);}
assert.equal(api.validatePayload_(event({schema_version:1,map_version:undefined,entry_reason:undefined})),'');
assert.equal(api.validatePayload_(event({level_name:'Mainmenu'})),'invalid_level_name');
assert.equal(api.validatePayload_(event({event_type:'death',position_x:NaN})),'invalid_death_position');
assert.equal(api.validatePayload_(event({event_type:'death',has_position:false})),'invalid_death_position');
assert.equal(api.validatePayload_(event({duration_seconds:-1})),'invalid_duration_seconds');
// Each attempt has a unique ID; a successful interval may span many death respawns.
let serial=0;
function runEvents(run,player,retries,complete=true) {
  let active=0;const rows=[],base={level_run_id:run,player_id:player};
  const add=(type,extra={})=>rows.push(event({...base,event_type:type,client_timestamp:new Date(Date.UTC(2026,10,1,10,0,++serial)).toISOString(),level_active_seconds:active,attempt_id:run+'-'+serial,...extra}));
  add('level_start');add('attempt_start');active=10;
  add('checkpoint_reached',{checkpoint_id:'A',attempt_active_seconds:10});
  add('attempt_start',{checkpoint_id:'A',start_reason:'checkpoint_reached'});
  for(let i=0;i<retries;i++) {
    active+=7;add('death',{checkpoint_id:'A',attempt_active_seconds:7,controlled_form:'Box',death_cause:'Spike',position_x:999});
    add('attempt_start',{checkpoint_id:'A',start_reason:'death_respawn'});
  }
  add('form_duration',{controlled_form:'Box',duration_seconds:10});
  add('analytics_snapshot',{controlled_form:'Box',duration_seconds:20});
  if(complete) {
    active+=12;add('checkpoint_reached',{checkpoint_id:'B',attempt_active_seconds:12});
    add('attempt_start',{checkpoint_id:'B',start_reason:'checkpoint_reached'});active+=9;
    add('level_complete',{level_active_seconds:active});
    add('level_complete',{level_active_seconds:active}); // repeated completion callback counts once
  }
  return rows;
}
const rows=runEvents('run-1','private-player-a',3).concat(runEvents('run-2','private-player-b',0),runEvents('unfinished','private-player-c',4,false));
const view=api.buildDashboardView_(rows),ab=view.checkpoint_intervals.find(i=>i.from==='A'&&i.to==='B');
assert.equal(view.runs,3);assert.equal(view.completes,2);assert.equal(view.form_durations.Box,30);assert.equal(view.deaths,7);
assert.equal(ab.passed,2);assert.equal(ab.mean_seconds,22.5);assert.equal(ab.sample_count,2);assert.equal(ab.mean_respawns,undefined);
assert.equal(view.checkpoint_intervals.find(i=>i.from==='START').mean_seconds,10);
assert.equal(view.checkpoint_intervals.find(i=>i.to==='FINISH').mean_seconds,9);
assert.equal(view.unpassed_intervals.find(i=>i.from==='A').count,1);
assert.equal(view.completion.mean_seconds,41.5);assert.equal(view.completion.distribution[0].count,2);
assert.equal(view.death_points[0].x,999);assert.equal(view.death_times,undefined);
assert.equal(Object.keys(view.death_points[0]).sort().join(','),'x,y');
assert.ok(!JSON.stringify(view).includes('private-player'));
assert.equal(JSON.stringify(view.completion_runs),JSON.stringify([
  {player_label:'Player 01',seconds:52,deaths:3,run_number:1},
  {player_label:'Player 02',seconds:31,deaths:0,run_number:1}
]));
// Labels and completed-run ordering survive out-of-order network delivery.
assert.equal(JSON.stringify(api.buildDashboardView_(rows.slice().reverse()).completion_runs),JSON.stringify(view.completion_runs));
const repeatRows=rows.concat(runEvents('another-run','private-player-a',1));
const repeated=api.buildDashboardView_(repeatRows.concat(repeatRows));
assert.equal(repeated.completion_runs.length,3);
assert.equal(repeated.completion_runs[1].player_label,'Player 01');assert.equal(repeated.completion_runs[1].run_number,2);
assert.equal(repeated.completion_runs[1].seconds,38);assert.equal(repeated.completion_runs[1].deaths,1);
const afterCompletion=api.buildDashboardView_(rows.concat(event({level_run_id:'run-1',event_type:'death',level_active_seconds:1000,client_timestamp:'2026-11-01T11:00:00Z'})));
assert.equal(afterCompletion.completion_runs[0].deaths,3);
const invalidCompletion=api.buildDashboardView_(runEvents('invalid-time','private-player-a',0).map(row=>row.event_type==='level_complete'?{...row,level_active_seconds:''}:row));
assert.equal(invalidCompletion.completes,1);assert.equal(invalidCompletion.completion_runs.length,0);assert.equal(invalidCompletion.invalid_completion_times,1);
assert.ok(!JSON.stringify(repeated).includes('private-player'));assert.ok(!JSON.stringify(repeated.completion_runs).includes('another-run'));
// Reversed network delivery and repeated event / attempt IDs do not change counts.
assert.equal(api.buildDashboardView_(rows.slice().reverse()).checkpoint_intervals.find(i=>i.from==='A'&&i.to==='B').mean_seconds,22.5);
const respawn=rows.find(r=>r.start_reason==='death_respawn');
assert.equal(api.buildDashboardView_(rows.concat({...respawn,event_id:crypto.randomUUID()})).checkpoint_intervals.find(i=>i.from==='A'&&i.to==='B').mean_seconds,22.5);
assert.equal(api.buildDashboardView_(rows.concat(rows)).deaths,7);
const orphan=api.buildDashboardView_([event({event_type:'level_complete'})]);assert.equal(orphan.completes,0);assert.equal(orphan.orphan_completions,1);assert.equal(orphan.completion.count,0);
const partial=api.buildDashboardView_([event({start_reason:'death_respawn',checkpoint_id:'A'}),event({event_type:'level_complete'})]);
assert.equal(partial.checkpoint_intervals[0].mean_seconds,null);assert.equal(partial.unverified_intervals,1);
const missing=api.buildDashboardView_(runEvents('missing','p',1).filter(r=>r.start_reason!=='death_respawn'));
assert.equal(missing.checkpoint_intervals.find(i=>i.from==='A').mean_seconds,19); // level clock includes the missing respawn's time
const tutorial=api.buildDashboardView_([event({event_type:'level_start',level_active_seconds:0}),event({start_reason:'death_respawn',level_active_seconds:15}),event({event_type:'level_complete',level_active_seconds:60})]);
assert.equal(tutorial.checkpoint_intervals[0].from,'START');assert.equal(tutorial.checkpoint_intervals[0].to,'FINISH');assert.equal(tutorial.checkpoint_intervals[0].mean_seconds,60);
const missingClock=runEvents('missing-clock','p',0).map(r=>r.checkpoint_id==='B'?{...r,level_active_seconds:''}:r);
assert.equal(api.buildDashboardView_(missingClock).checkpoint_intervals.find(i=>i.from==='A').mean_seconds,null);
const invalidTimes=api.buildDashboardView_([event({event_type:'death',has_position:false,attempt_active_seconds:''})]);
assert.equal(invalidTimes.invalid_death_positions,1);assert.equal(invalidTimes.death_points.length,0);
// Separate levels, maps, builds and environments; always ALL players and normal visits.
const data=rows.concat(event({map_version:'map-b'}),event({entry_reason:'return',level_run_id:'return-run'}));
rt.sheets.RawEvents_Production=rt.sheet('RawEvents_Production',[Array.from(api.columns),...data.map(row=>Array.from(api.columns).map(c=>row[c]??''))]);
const normal=api.getDashboardData({build:'test-build',level:'Level01',map_version:'map-a'});
assert.equal(normal.view.runs,3);assert.equal(normal.levels.length,api.levels.length);assert.equal(normal.view.event_count,rows.length);
const attemptedFilters=api.getDashboardData({level:'Level01',map_version:'map-a',entry:'return',player:'Player 01'});
assert.equal(attemptedFilters.view.runs,3);assert.equal(attemptedFilters.players,undefined);assert.equal(attemptedFilters.selected_player,undefined);
assert.equal(api.getDashboardData({level:'Level01',map_version:'map-b'}).view.deaths,0);
assert.ok(!JSON.stringify(normal).includes('private-player'));
assert.equal(normal.view.completion_runs.length,2);
assert.equal(api.getDashboardData({level:'FanTutorial'}).view.event_count,0);
assert.equal(api.getDashboardData({environment:'test',level:'IntroSpider',map_version:'map-a'}).view.runs,1);
// Legacy Alpha labels reused with ADV checkpoint geometry must not use the old map.
const conflictRt=runtime(),capi=conflictRt.context;
const conflictRows=[event({build_version:'alpha-0.1.2',level_run_id:'advanced',map_version:'',checkpoint_id:'ADV_CP1'}),
  event({build_version:'alpha-0.1.2',level_run_id:'advanced',map_version:'',event_type:'death'}),
  event({build_version:'alpha-0.1.2',level_run_id:'released-alpha',map_version:''})];
conflictRt.sheets.RawEvents_Production=conflictRt.sheet('RawEvents_Production',[Array.from(capi.columns),...conflictRows.map(row=>Array.from(capi.columns).map(c=>row[c]??''))]);
const releasedView=capi.getDashboardData({build:'alpha-0.1.2',level:'Level01'});
assert.equal(releasedView.selected_map_version,'legacy');assert.equal(releasedView.view.deaths,0);
const conflictingView=capi.getDashboardData({build:'alpha-0.1.2',level:'Level01',map_version:'legacy-layout-conflict'});
assert.equal(conflictingView.view.deaths,1);assert.equal(capi.getDashboardMap('Level01','legacy-layout-conflict','alpha-0.1.2'),null);
assert.equal(conflictRt.sheets.RawEvents_Production.data[1][Array.from(capi.columns).indexOf('map_version')],'');
// A known released tutorial must show its map even when its event count is zero.
for(const scene of ['IntroBox','IntroBubble','IntroBouncyBall','IntroSpider','FanTutorial']) {
 const data=api.getDashboardData({build:'beta-0.1.0',level:scene});
 assert.equal(data.selected_level,scene);assert.equal(data.selected_map_version,'legacy');assert.equal(data.view.event_count,0);
 assert.equal(data.view.deaths,0);assert.equal(data.view.completion.count,0);assert.equal(data.release_collects_level,false);
 assert.ok(api.getDashboardMap(scene,data.selected_map_version,data.selected_build)?.image_data_url);
 assert.equal(data.levels.length,7);
}
const alphaTutorial=api.getDashboardData({build:'alpha-0.1.2',level:'IntroBox'});
assert.equal(alphaTutorial.view.event_count,0);assert.equal(alphaTutorial.levels.length,4);
assert.equal(alphaTutorial.levels.includes('FanTutorial'),false);assert.equal(alphaTutorial.levels.includes('IntroBouncyBall'),false);
assert.equal(api.getDashboardData({build:'beta-0.1.0',level:'Level01'}).release_collects_level,true);
// Shard large Unicode results safely and reject partially evicted values.
const large={text:'星星'.repeat(60000)};api.dashboardCachePut_('large',large);assert.equal(api.dashboardCacheGet_('large').text,large.text);
const shard=Array.from(rt.store.keys()).find(key=>key.includes('-0')&&key.startsWith(api.dashboardCacheKey_('large')));rt.store.delete(shard);assert.equal(api.dashboardCacheGet_('large'),null);
// All map images have matching runtime metadata and exactly preserve aspect.
const maps=JSON.parse(fs.readFileSync(path.join(root,'Maps/manifest.json'),'utf8')).maps;
for(const map of maps){assert.ok(fs.existsSync(path.join(root,map.image_file)));assert.ok(map.source_scene_hash);
  assert.ok(Math.abs((map.max_x-map.min_x)/(map.max_y-map.min_y)-map.width/map.height)<0.00001);
  const live=api.getDashboardMap(map.level_name,map.map_version,'gold-0.1.1-analytics.1');assert.ok(/^data:image\/(png|webp);base64,/.test(live?.image_data_url||''));}
const releases=JSON.parse(fs.readFileSync(path.join(root,'Maps/releases.json'),'utf8')).releases;
for(const release of releases)for(const map of release.maps) {
  const resolved=api.getDashboardMap(map.level_name,'legacy',release.build);
  assert.equal(resolved.map_version,map.map_version);assert.equal(resolved.source_commit,release.source_commit);
  assert.equal(resolved.historical_build,release.build);assert.ok(fs.existsSync(path.join(root,map.image_file)));
}
assert.notEqual(api.getDashboardMap('Level01','legacy','beta-0.1.0').map_version,api.getDashboardMap('Level01','legacy','alpha-0.1.2').map_version);
assert.equal(api.getDashboardMap('Level01','legacy','unknown-build'),null);assert.equal(api.getDashboardMap('Level01','unknown-map'),null);
const html=fs.readFileSync(path.join(root,'Dashboard.html'),'utf8');new Function(html.slice(html.indexOf('<script>')+8,html.lastIndexOf('</script>')));
assert.ok(!html.includes('id="player"'));assert.ok(!html.includes('id="entry"'));assert.ok(!html.includes('form-filter'));assert.ok(!html.includes('death-checkpoint'));assert.ok(!html.includes('retry-interval'));assert.ok(html.includes('Time between checkpoints'));assert.equal((html.match(/<section aria-labelledby=/g)||[]).length,4);
assert.ok(html.includes('Completion time by player'));assert.ok(html.includes('death')&&html.includes('before completion'));
console.log('PASS: ingestion/migration, anonymous completion bars and privacy, checkpoint travel durations across retries, unfinished/missing-time intervals, completion summaries, cache, map matching and four-metric frontend.');
module.exports={runtime,event};

// IntroFan is the current name; old published events and maps still use FanTutorial.
assert.ok(api.levels.includes('IntroFan'));assert.ok(api.levels.includes('FanTutorial'));
assert.equal(api.validatePayload_(event({level_name:'IntroFan'})),'');
const renamedFan=JSON.parse(fs.readFileSync(path.join(root,'Maps/manifest.json'),'utf8')).maps.find(m=>m.level_name==='IntroFan');
assert.ok(renamedFan);
const currentFanMap=api.getDashboardMap('IntroFan',renamedFan.map_version,'gold-0.1.1-analytics.1');
const historicalFan=api.dashboardLegacyMapBinding_('beta-0.1.1','FanTutorial');
const legacyFanMap=api.getDashboardMap('FanTutorial',historicalFan.map_version);
assert.equal(currentFanMap.level_name,'IntroFan');assert.equal(legacyFanMap.level_name,'FanTutorial');
assert.equal(api.getDashboardMap('IntroFan',historicalFan.map_version).image_data_url,legacyFanMap.image_data_url);
assert.equal(api.getDashboardMap('IntroFan','missing-map-version'),null);
console.log('PASS: IntroFan accepted alongside FanTutorial; exact-version map compatibility preserved.');

// Published Beta 0.1.2 carried old map IDs even though its geometry changed.
const stage1=runtime(),sapi=stage1.context;
const health=sapi.doGet({parameter:{health:'1'}}).body;
assert.equal(health.backend_revision,'gold-level3-20261130-entry');
assert.ok(health.levels.includes('IntroFan')&&health.levels.includes('FanTutorial'));
const beta12=releases.find(r=>r.build==='beta-0.1.2'),beta11=releases.find(r=>r.build==='beta-0.1.1');
assert.ok(beta12&&beta11);assert.equal(beta12.included_scenes.length,7);
assert.ok(!beta12.included_scenes.includes('Navigation'));
for(const release of [beta11,beta12])for(const map of release.maps){
 const reported=map.reported_map_versions[0];
 const resolved=sapi.getDashboardMap(map.level_name,reported,release.build);
 assert.equal(resolved.map_version,map.map_version);assert.equal(resolved.reported_map_version,reported);
 assert.equal(resolved.historical_build,release.build);
 const empty=sapi.getDashboardData({build:release.build,level:map.level_name});
 assert.equal(empty.selected_level,map.level_name);assert.equal(empty.selected_map_version,reported);
 assert.equal(empty.view.event_count,0);assert.equal(empty.release_collects_level,true);
 assert.equal(empty.levels.includes('IntroFan'),release.build==='beta-0.1.2');
 assert.equal(empty.levels.includes('FanTutorial'),release.build==='beta-0.1.1');
 assert.ok(sapi.getDashboardMap(empty.selected_level,empty.selected_map_version,release.build));
}
const repaired=beta12.maps.find(m=>m.level_name==='Level01'),oldId=repaired.reported_map_versions[0];
for(const release of [beta11,beta12]){
 const activeRoute=release.maps.find(m=>m.level_name==='Level02');
 assert.ok(activeRoute.min_y>0&&activeRoute.max_y<60);
 assert.ok(activeRoute.width/activeRoute.height>3);
 const resolved=sapi.getDashboardMap('Level02',activeRoute.reported_map_versions[0],release.build);
 assert.equal(resolved.map_version,activeRoute.map_version);
 assert.equal(resolved.min_y,activeRoute.min_y);
}
const oldMap=sapi.getDashboardMap('Level01',oldId,'beta-0.1.1');
const newMap=sapi.getDashboardMap('Level01',oldId,'beta-0.1.2');
assert.notEqual(oldMap.map_version,newMap.map_version);assert.equal(newMap.map_resolution,'release-reconstruction');
assert.equal(sapi.getDashboardMap('Level01',oldId,'unverified-build').map_version,oldId);
assert.equal(sapi.getDashboardMap('Level01','unrecognized-map','beta-0.1.2'),null);
assert.equal(sapi.getDashboardMap('Level01','legacy-layout-conflict','beta-0.1.2'),null);
const unchanged=event({build_version:'beta-0.1.2',event_type:'death',map_version:oldId,level_active_seconds:10,position_x:17,position_y:12});
const header=Array.from(sapi.columns);
stage1.sheets.RawEvents_Production=stage1.sheet('RawEvents_Production',[header,header.map(key=>unchanged[key]??'')]);
stage1.store.clear();
const originalRows=JSON.stringify(stage1.sheets.RawEvents_Production.data);
const reconstructed=sapi.getDashboardData({build:'beta-0.1.2',level:'Level01',map_version:oldId});
assert.equal(reconstructed.view.death_points[0].x,17);assert.equal(reconstructed.selected_map_version,oldId);
assert.equal(JSON.stringify(stage1.sheets.RawEvents_Production.data),originalRows);
console.log('PASS: 14 Beta release maps, zero-event scenes, build-scoped stale-ID reconstruction, old/new Fan names and unchanged historical rows.');

// 0.1.3 is a new layout, including the descent and lower seesaw room. It must
// remain selectable with a real map before its first event arrives.
const beta13=releases.find(r=>r.build==='beta-0.1.3');assert.ok(beta13);
assert.equal(beta13.source_line_endings,'crlf');assert.equal(beta13.maps.length,7);
for(const map of beta13.maps){
 const data=sapi.getDashboardData({build:'beta-0.1.3',level:map.level_name});
 assert.equal(data.selected_build,'beta-0.1.3');assert.equal(data.view.event_count,0);
 assert.equal(data.selected_map_version,map.map_version);
 assert.equal(data.release_collects_level,true);assert.equal(data.view.completion_runs.length,0);
 const emptyMap=sapi.getDashboardMap(map.level_name,data.selected_map_version,data.selected_build);
 const exactMap=sapi.getDashboardMap(map.level_name,map.map_version,'beta-0.1.3');
 assert.equal(emptyMap.map_version,map.map_version);assert.equal(exactMap.map_version,map.map_version);
 const hash=crypto.createHash('sha256').update(fs.readFileSync(path.join(root,map.image_file))).digest('hex');
 assert.equal(hash.slice(0,12),map.map_version.split('-').at(-1));
}
const newLevel2=beta13.maps.find(m=>m.level_name==='Level02');
assert.ok(newLevel2.min_y<-30&&newLevel2.max_y>30);
assert.notEqual(newLevel2.map_version,beta12.maps.find(m=>m.level_name==='Level02').map_version);
assert.equal(sapi.getDashboardMap('Level02','unknown-beta13-map','beta-0.1.3'),null);
const productionRows=runEvents('new-level2','private-beta13-player',2).map(row=>({...row,
 build_version:'beta-0.1.3',level_name:'Level02',map_version:newLevel2.map_version,
 checkpoint_id:row.checkpoint_id==='A'?'SEESAW_ROOM':row.checkpoint_id==='B'?'SMILE_HAND_BOX':row.checkpoint_id}));
stage1.sheets.RawEvents_Production.data.push(...productionRows.map(row=>header.map(key=>row[key]??'')));stage1.store.clear();
const beta13View=sapi.getDashboardData({build:'beta-0.1.3',level:'Level02'});
assert.equal(beta13View.view.completes,1);assert.equal(beta13View.view.completion_runs[0].deaths,2);
assert.equal(beta13View.view.checkpoint_intervals.find(item=>item.from==='SEESAW_ROOM').mean_seconds,26);
assert.equal(beta13View.selected_map_version,newLevel2.map_version);
assert.ok(!JSON.stringify(beta13View).includes('private-beta13-player'));
console.log('PASS: seven Beta 0.1.3 maps, CRLF release evidence, lower playable rooms, zero-event layouts, new checkpoints, completion bars and historical map isolation.');

const beta14=releases.find(r=>r.build==='beta-0.1.4');assert.ok(beta14);
assert.equal(beta14.publishing_commit,'b4b979ae4972063e7903413fd6e9f94787e51153');
assert.equal(beta14.source_line_endings,'lf');assert.equal(beta14.maps.length,7);
for(const map of beta14.maps){
 const data=sapi.getDashboardData({build:'beta-0.1.4',level:map.level_name});
 assert.equal(data.selected_build,'beta-0.1.4');assert.equal(data.selected_map_version,map.map_version);
 assert.equal(data.view.event_count,0);assert.equal(data.release_collects_level,true);
 const background=sapi.getDashboardMap(map.level_name,data.selected_map_version,data.selected_build);
 assert.equal(background.map_version,map.map_version);
 assert.equal(crypto.createHash('sha256').update(fs.readFileSync(path.join(root,map.image_file))).digest('hex').slice(0,12),map.map_version.split('-').at(-1));
}
const level14=beta14.maps.find(m=>m.level_name==='Level02');
assert.notEqual(level14.map_version,newLevel2.map_version);assert.ok(level14.min_y<-30);
const version14Rows=runEvents('new-level2','private-beta13-player',1).map(row=>({...row,
 build_version:'beta-0.1.4',level_name:'Level02',map_version:level14.map_version,position_x:25,position_y:-22,
 checkpoint_id:row.checkpoint_id==='A'?'SEESAW_ROOM':row.checkpoint_id==='B'?'SMILE_HAND_BOX':row.checkpoint_id}));
stage1.sheets.RawEvents_Production.data.push(...version14Rows.map(row=>header.map(key=>row[key]??'')));stage1.store.clear();
const rowsBeforeReading=JSON.stringify(stage1.sheets.RawEvents_Production.data);
const view14=sapi.getDashboardData({build:'beta-0.1.4',level:'Level02'});
assert.equal(view14.view.completes,1);assert.equal(view14.view.deaths,1);assert.equal(view14.view.completion_runs[0].seconds,38);
assert.equal(view14.view.completion_runs[0].deaths,1);assert.equal(view14.view.death_points[0].x,25);
assert.equal(sapi.getDashboardData({build:'beta-0.1.3',level:'Level02'}).view.deaths,2);
assert.equal(sapi.getDashboardMap('Level02',newLevel2.map_version,'beta-0.1.3').map_version,newLevel2.map_version);
assert.equal(sapi.getDashboardMap('Level02',level14.map_version,'beta-0.1.4').map_version,level14.map_version);
assert.equal(JSON.stringify(stage1.sheets.RawEvents_Production.data),rowsBeforeReading);
console.log('PASS: seven Beta 0.1.4 release maps, zero-event previews, per-run bars and strict 0.1.3/0.1.4 event/map isolation.');

// Combined reporting pools builds and map IDs, never source rows or run identity.
const cohort=runtime(),c=cohort.context,group=c.dashboardCombinedBuild_();
const fixture=[];
function pooledRun(build,map,retries,extra={}) {
  return runEvents('same-run-id','same-player',retries).map(row=>({...row,build_version:build,
    level_name:'Level02',map_version:map,...extra}));
}
fixture.push(...pooledRun('beta-0.1.3',newLevel2.map_version,1));
fixture.push(...pooledRun('beta-0.1.4',level14.map_version,3));
fixture.push(...pooledRun('beta-0.1.4','refreshed-mobile-map',0,{level_run_id:'mobile-run'}));
fixture.push(event({build_version:'beta-0.1.3',level_name:'Level02',event_type:'level_complete',
  map_version:newLevel2.map_version,level_run_id:'orphan',level_active_seconds:100}));
fixture.push(...pooledRun('gold-0.1.0',level14.map_version,9));
fixture.push(...pooledRun('beta-0.1.4',level14.map_version,9,{entry_reason:'return'}));
fixture.push(...pooledRun('beta-0.1.4',level14.map_version,9,{level_name:'Level01'}));
fixture.push(fixture[0]); // repeated delivery of one event ID
cohort.sheets.RawEvents_Production=cohort.sheet('RawEvents_Production',[header,...fixture.map(row=>header.map(key=>row[key]??''))]);
cohort.sheets.RawEvents_Test=cohort.sheet('RawEvents_Test',[header]);
const sourceBytes=JSON.stringify(cohort.sheets.RawEvents_Production.data);
const pooled=c.getDashboardData({build:group.id,level:'Level02',map_version:'arbitrary-filter'});
assert.equal(c.getDashboardData({level:'Level02'}).selected_build,group.id);
assert.equal(pooled.selected_map_version,level14.map_version);
assert.equal(pooled.map_versions.length,1);assert.equal(pooled.source_map_count,3);
assert.equal(pooled.view.runs,3);assert.equal(pooled.view.completes,3);
assert.equal(pooled.view.orphan_completions,1);assert.equal(pooled.view.deaths,4);
assert.equal(pooled.completion_coverage,null);
assert.equal(pooled.view.completion_runs.length,3);assert.equal(pooled.view.completion.mean_seconds,(38+52+31)/3);
assert.equal(pooled.view.checkpoint_intervals.find(i=>i.from==='A'&&i.to==='B').mean_seconds,(19+33+12)/3);
assert.equal(pooled.view.form_durations.Box,30);
assert.equal(new Set(pooled.view.completion_runs.map(run=>run.player_label)).size,1);
assert.equal(new Set(pooled.view.completion_runs.map(run=>run.run_number)).size,3);
assert.equal(pooled.source_counts.reduce((sum,source)=>sum+source.events,0),pooled.view.event_count);
assert.equal(pooled.source_counts.length,2);
assert.ok(!JSON.stringify(pooled).includes('same-player'));assert.ok(!JSON.stringify(pooled).includes('same-run-id'));
const pooledMap=c.getDashboardMap('Level02',pooled.selected_map_version,group.id);
assert.equal(pooledMap.map_resolution,'combined-reference');
assert.equal(pooledMap.image_data_url,c.getDashboardMap('Level02',level14.map_version,'beta-0.1.4').image_data_url);
assert.equal(c.getDashboardMap('Level02','arbitrary-filter',group.id),null);
assert.equal(c.getDashboardData({build:group.id,level:'Level02',environment:'test'}).view.event_count,0);
for(const level of beta14.maps.map(map=>map.level_name)){
 const selected=c.getDashboardData({build:group.id,level:level});
 assert.ok(c.getDashboardMap(level,selected.selected_map_version,group.id));
}
assert.equal(c.getDashboardData({build:'beta-0.1.3',level:'Level02'}).view.completes,1);
assert.equal(c.getDashboardData({build:'beta-0.1.3',level:'Level02'}).completion_coverage,null);
assert.equal(c.getDashboardData({build:group.id,level:'Level01'}).completion_coverage,null);
assert.equal(c.getDashboardData({build:'beta-0.1.4',level:'Level02',map_version:level14.map_version}).view.completes,1);
assert.equal(JSON.stringify(cohort.sheets.RawEvents_Production.data),sourceBytes);
console.log('PASS: merged Beta 0.1.3/0.1.4 cohort, every map ID, fixed reference map, weighted metrics, identity/run dedup, environment isolation and immutable source rows.');

// Historical goal proxy uses an observed FIRST ARRIVAL, never a saved checkpoint
// on restart, an ordinary snapshot or a death respawn. No source event is edited.
const proxyBase={build_version:'beta-0.1.3',level_name:'Level02',level_run_id:'proxy-run',map_version:newLevel2.map_version};
const proxyEvent=(type,seconds,extra={})=>event({...proxyBase,event_type:type,level_active_seconds:seconds,...extra});
const proxyRows=[proxyEvent('level_start',0),proxyEvent('checkpoint_reached',20,{checkpoint_id:'SMILE_FOREHEAD_ENTRY'}),
 proxyEvent('checkpoint_reached',70,{checkpoint_id:'SMILE_HAND_BOX'}),
 proxyEvent('attempt_start',70,{checkpoint_id:'SMILE_HAND_BOX',start_reason:'checkpoint_reached'}),
 proxyEvent('death',90,{checkpoint_id:'SMILE_HAND_BOX'})];
const proxyBytes=JSON.stringify(proxyRows),pv=c.buildDashboardView_(proxyRows.concat(proxyRows));
assert.equal(pv.completes,1);assert.equal(pv.checkpoint_estimates,1);assert.equal(pv.runs,1);
assert.equal(pv.completion_runs[0].seconds,70);assert.equal(pv.completion_runs[0].completion_basis,'checkpoint_estimate');
assert.equal(pv.completion_runs[0].deaths,0);assert.equal(pv.deaths,1);
assert.ok(!pv.checkpoint_intervals.some(i=>i.to==='FINISH'));assert.equal(pv.unpassed_intervals.length,0);
assert.equal(pv.checkpoint_intervals.find(i=>i.to==='SMILE_HAND_BOX').mean_seconds,50);
assert.equal(c.buildDashboardView_(proxyRows.map(r=>({...r,build_version:'beta-0.1.4'}))).completes,0);
assert.equal(c.buildDashboardView_(proxyRows.map(r=>({...r,level_name:'Level01'}))).completes,0);
for(const type of ['death_respawn','level_start']){
 const parked=[proxyEvent('attempt_start',0,{checkpoint_id:'SMILE_HAND_BOX',start_reason:type}),proxyEvent('analytics_snapshot',10,{checkpoint_id:'SMILE_HAND_BOX'})];
 assert.equal(c.buildDashboardView_(parked).checkpoint_estimates,0);
}
const missingStart=c.buildDashboardView_([proxyEvent('checkpoint_reached',70,{checkpoint_id:'SMILE_HAND_BOX'})]);
assert.equal(missingStart.checkpoint_estimates,1);assert.equal(missingStart.completes,1);
assert.equal(missingStart.runs,1);assert.equal(missingStart.inferred_start_runs,1);assert.equal(missingStart.observed_start_runs,0);
assert.equal(missingStart.completion_runs.length,0);
const arrivalAttempt=c.buildDashboardView_([proxyEvent('attempt_start',70,{checkpoint_id:'SMILE_HAND_BOX',start_reason:'checkpoint_reached'})]);
assert.equal(arrivalAttempt.checkpoint_estimates,1);assert.equal(arrivalAttempt.completion_runs.length,0);
const actual=c.buildDashboardView_(proxyRows.concat(proxyEvent('level_complete',100)));
assert.equal(actual.checkpoint_estimates,0);assert.equal(actual.completion_runs[0].seconds,100);
assert.equal(JSON.stringify(proxyRows),proxyBytes);
console.log('PASS: Beta 0.1.3 Level02 final-checkpoint proxy, explicit estimate labels, honest missing-start denominator, first-arrival dedup and no fabricated finish intervals/events.');
