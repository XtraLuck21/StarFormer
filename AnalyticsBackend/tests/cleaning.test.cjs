const {runtime,event}=require('./backend.test.cjs');
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const rt=runtime(),api=rt.context;
function e(type,clock,extra={}){return event({environment:'production',event_type:type,
  client_timestamp:new Date(Date.UTC(2026,10,22,12,0,clock)).toISOString(),
  level_active_seconds:clock,...extra});}
const source=[e('level_start',0),e('form_duration',300,{controlled_form:'Box',duration_seconds:300}),
  e('death',301,{death_cause:'Spike',position_x:10,position_y:11}),e('level_complete',310)];
const before=JSON.stringify(source),cleaned=api.dashboardCleanRows_(source.concat(source[0]));
assert.equal(cleaned.audit.quarantined_segments,1);assert.equal(cleaned.audit.suspect_clock_runs,1);
assert.equal(cleaned.audit.duplicates,1);assert.equal(cleaned.rows.filter(r=>r.event_type==='death').length,1);
assert.equal(JSON.stringify(source),before);
const view=api.buildDashboardView_(source);
assert.equal(view.completes,1);assert.equal(view.completion.count,0);assert.equal(view.deaths,1);
assert.equal(view.death_points[0].x,10);
assert.equal(api.buildDashboardView_([e('level_start',0,{checkpoint_id:'CP2'}),e('level_complete',20)]).completion.count,0);
const ambiguous=[e('level_start',0,{controlled_form:'Star'}),e('attempt_start',0,{controlled_form:'Star'}),
  e('form_duration',5,{controlled_form:'Star',duration_seconds:5}),e('death',6,{controlled_form:'Box',death_cause:'Spike'})];
const av=api.buildDashboardView_(ambiguous);
assert.equal(av.quality.ambiguous_form_segments,1);assert.equal(Object.keys(av.form_durations).length,0);assert.equal(av.deaths,1);
const proxy=[e('level_start',0,{build_version:'beta-0.1.3',level_name:'Level02'}),
  e('checkpoint_reached',50,{build_version:'beta-0.1.3',level_name:'Level02',checkpoint_id:'SMILE_HAND_BOX'})];
const combined=api.buildDashboardView_(proxy.concat([e('level_start',0,{level_run_id:'real'}),e('level_complete',100,{level_run_id:'real'})]));
assert.equal(combined.completion.median_seconds,100);assert.equal(combined.estimated_completion.median_seconds,50);
assert.equal(combined.checkpoint_estimates,1);
const invalid=api.dashboardCleanRows_([e('death',2,{player_id:''}),e('death',2,{event_type:'not-allowed'})]);
assert.equal(invalid.audit.invalid_rows,2);assert.equal(invalid.rows.length,0);
console.log('PASS: long/invalid timing quarantine, death preservation, body attribution, START-only timing, separate estimated endpoints, immutable input and duplicate audit.');

const snapshot=path.resolve(__dirname,'../../raw_snapshot.json');
if(fs.existsSync(snapshot)){
 const raw=JSON.parse(fs.readFileSync(snapshot,'utf8')),bytes=JSON.stringify(raw);
 const report=api.dashboardCleanRows_(raw);
 assert.equal(report.audit.source_rows,15710);assert.equal(report.audit.retained_events,15663);
 assert.equal(report.audit.quarantined_segments,47);assert.equal(report.audit.ambiguous_form_segments,41);
 assert.equal(report.audit.suspect_clock_runs,39);
 assert.equal(raw.filter(r=>r.event_type==='death').length,report.rows.filter(r=>r.event_type==='death').length);
 const headers=Array.from(api.columns);
 rt.sheets.RawEvents_Production=rt.sheet('RawEvents_Production',[headers,...raw.map(row=>headers.map(key=>row[key]??''))]);
 rt.sheets.RawEvents_Test=rt.sheet('RawEvents_Test',[headers]);
 const sheetBefore=JSON.stringify(rt.sheets.RawEvents_Production.data);
 const overview=api.getDashboardOverview_(raw,'production');
 const a=api.getDashboardData({build:'gold-0.1.0',level:'Level01'});
 const b=api.getDashboardData({build:'beta-0.1.4',level:'Level02'});
 assert.equal(JSON.stringify(a.overview),JSON.stringify(b.overview));
 assert.equal(a.view.deaths,22);assert.equal(a.view.completion.count,4);
 assert.equal(api.getDashboardData({build:'gold-0.1.0',level:'Level02'}).view.completion.count,5);
 assert.equal(overview.level_rows.reduce((sum,row)=>sum+row.deaths,0),overview.deaths);
 const output=JSON.stringify(overview);
 for(const key of ['player_id','session_id','level_run_id','_source_row','event_id'])assert.ok(!output.includes('"'+key+'"'));
 assert.equal(JSON.stringify(rt.sheets.RawEvents_Production.data),sheetBefore);
 assert.equal(JSON.stringify(raw),bytes);
 fs.writeFileSync(path.resolve(__dirname,'../../cleaned-overview.json'),JSON.stringify(overview,null,2));
 console.log(JSON.stringify({audit:overview.audit,anonymous_ids:overview.anonymous_ids,builds:overview.builds,
   deaths:overview.deaths,real_goal_events:overview.real_goal_events,checkpoint_estimates:overview.checkpoint_estimates,
   levels:overview.level_rows.map(row=>({level:row.level,deaths:row.deaths,goals:row.real_goal_full_runs,starts:row.full_start_runs,median:row.timing.median_seconds,n:row.timing.n})),insights:overview.insights.length}));
 console.log('PASS: current real snapshot reconciles with prior offline cleaning; global summary is filter-independent; no raw identities or source writes; Gold strict timing counts verified.');
}
