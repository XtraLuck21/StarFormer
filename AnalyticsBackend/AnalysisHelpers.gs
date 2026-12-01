// Read-only, metric-specific cleaning. Never edits or deletes source rows.
const DASHBOARD_CLEANING_REVISION = 'metric-cleaning-20261130-chapter-entry';
const DASHBOARD_FORM_SEGMENT_LIMIT = 120;

// These three room-entry checkpoints are the actual starts of sections in the
// verified Gold analytics build, not mid-section resumes. Raw IDs stay intact.
function dashboardFullRunStart_(row) {
  if (!row) return false;
  const checkpoint=String(row.checkpoint_id||'START');
  if(checkpoint==='START')return true;
  const entries={'Level03-water':'Level03-water-entry','Level03-carrier':'Level03-carrier-entry','Level03-UCLA':'Level03-ucla-entry'};
  return row.build_version==='gold-0.1.1-analytics.1' && entries[row.level_name]===checkpoint &&
    row.event_type==='level_start' && row.start_reason==='scene_start' &&
    dashboardDuration_(row.level_active_seconds)===0 && row.entry_reason==='normal';
}

function dashboardCleanRows_(input) {
  const seen=new Set(), records=[], groups=new Map();
  const audit={source_rows:input.length,duplicates:0,invalid_rows:0,quarantined_segments:0,
    ambiguous_form_segments:0,suspect_clock_runs:0,missing_start_runs:0,checkpoint_restart_runs:0,
    return_events:0,layout_conflict_runs:0,invalid_death_positions:0};
  input.forEach((original,index)=>{
    const row=Object.assign({},original),flags=[];
    if(!row.event_id||!row.player_id||!row.session_id||!row.build_version||
      !ALLOWED_EVENT_TYPES.has(row.event_type)||[1,2].indexOf(Number(row.schema_version))===-1||
      (row.event_type!=='session_start'&&ANALYTICS_LEVELS.indexOf(row.level_name)===-1)||
      ['test','production'].indexOf(row.environment)===-1){audit.invalid_rows++;return;}
    if(seen.has(String(row.event_id))){audit.duplicates++;return;}
    seen.add(String(row.event_id));
    row.map_version=row.map_version||'legacy';row.entry_reason=row.entry_reason||'normal';
    if(row.entry_reason!=='normal')audit.return_events++;
    if(!Number.isFinite(Date.parse(row.client_timestamp)))flags.push('invalid_timestamp');
    ['duration_seconds','attempt_active_seconds','level_active_seconds','death_count'].forEach(field=>{
      if(row[field]!==''&&row[field]!==undefined&&row[field]!==null&&dashboardDuration_(row[field])===null)
        flags.push('invalid_'+field);
    });
    const duration=dashboardDuration_(row.duration_seconds),clock=dashboardDuration_(row.level_active_seconds);
    if(row.event_type==='form_duration'){
      if(duration===null)flags.push('invalid_form_duration');
      if(duration>DASHBOARD_FORM_SEGMENT_LIMIT)flags.push('long_form_segment');
      if(duration!==null&&clock!==null&&duration>clock+.25)flags.push('duration_exceeds_clock');
    }
    if(row.event_type==='death'&&!dashboardHasPosition_(row))audit.invalid_death_positions++;
    const record={row:row,index:index,flags:flags};records.push(record);
    if(row.level_run_id){const key=dashboardRunKey_(row);if(!groups.has(key))groups.set(key,[]);groups.get(key).push(record);}
  });
  groups.forEach(events=>{
    events.sort((a,b)=>(Date.parse(a.row.client_timestamp)||0)-(Date.parse(b.row.client_timestamp)||0)||a.index-b.index);
    const start=events.find(e=>e.row.event_type==='level_start')||
      events.find(e=>e.row.event_type==='attempt_start'&&e.row.start_reason==='level_start');
    if(!start)audit.missing_start_runs++;
    const checkpointRestart=!!start&&!dashboardFullRunStart_(start.row);
    if(checkpointRestart)audit.checkpoint_restart_runs++;
    const conflict=events.some(e=>e.row.map_version==='legacy-layout-conflict')||
      /^alpha-0\.1\./.test(events[0].row.build_version)&&events.some(e=>/^ADV_CP\d+$/.test(e.row.checkpoint_id||''));
    if(conflict)audit.layout_conflict_runs++;
    let clockOK=!events.some(e=>e.flags.some(f=>['long_form_segment','duration_exceeds_clock',
      'invalid_level_active_seconds','invalid_timestamp'].indexOf(f)!==-1));
    let previous=null;
    events.forEach(e=>{const n=dashboardDuration_(e.row.level_active_seconds);
      if(n!==null){if(previous!==null&&n<previous-.25)clockOK=false;previous=n;}});
    if(!clockOK)audit.suspect_clock_runs++;
    const attempts=new Map(),ambiguous=new Set();
    events.forEach(e=>{if(e.row.attempt_id){if(!attempts.has(e.row.attempt_id))attempts.set(e.row.attempt_id,[]);attempts.get(e.row.attempt_id).push(e);}});
    attempts.forEach((items,id)=>{let form=null;items.forEach(e=>{
      if(e.row.event_type==='attempt_start'||e.row.event_type==='form_change')form=e.row.controlled_form;
      if(e.row.event_type==='death'&&form&&e.row.controlled_form&&form!==e.row.controlled_form)ambiguous.add(id);
    });});
    events.forEach(e=>{
      if(e.row.event_type==='form_duration'&&ambiguous.has(e.row.attempt_id))e.flags.push('ambiguous_form');
      e.row._clock_ok=clockOK;e.row._full_time_ok=clockOK&&!!start&&!checkpointRestart&&!conflict&&start.row.entry_reason==='normal';
    });
  });
  const rows=[];
  records.forEach(e=>{
    const row=e.row;
    row._form_ok=!e.flags.some(f=>['long_form_segment','invalid_form_duration','duration_exceeds_clock','ambiguous_form'].indexOf(f)!==-1);
    if(e.flags.indexOf('ambiguous_form')!==-1)audit.ambiguous_form_segments++;
    if(row.event_type==='form_duration'&&e.flags.some(f=>['long_form_segment','invalid_form_duration','duration_exceeds_clock'].indexOf(f)!==-1)){
      audit.quarantined_segments++;return;
    }
    row._quality_flags=e.flags;rows.push(row);
  });
  audit.retained_events=rows.length;
  return {rows:rows,audit:audit};
}

function dashboardStats_(values){
  const sorted=values.filter(Number.isFinite).slice().sort((a,b)=>a-b);
  return {n:sorted.length,median_seconds:dashboardMedian_(sorted),mean_seconds:dashboardMean_(sorted),
    p90_seconds:sorted.length?sorted[Math.max(0,Math.ceil(sorted.length*.9)-1)]:null};
}
function dashboardLogicalLevel_(level){return level==='FanTutorial'?'IntroFan':level;}

function getDashboardOverview_(sourceRows,environment){
  const key=environment+'-clean-overview-'+DASHBOARD_CLEANING_REVISION;
  const cached=dashboardCacheGet_(key);if(cached)return cached;
  const cleaned=dashboardCleanRows_(sourceRows||readDashboardRows_(environment));
  const rows=cleaned.rows,normal=rows.filter(row=>row.entry_reason==='normal');
  const allBuilds=new Set(rows.map(row=>row.build_version)),groups=new Map();
  normal.forEach(row=>{if(!row.level_run_id)return;const key=dashboardRunKey_(row);
    if(!groups.has(key))groups.set(key,[]);groups.get(key).push(row);});
  const runs=[];
  groups.forEach(events=>{
    events.sort((a,b)=>Date.parse(a.client_timestamp)-Date.parse(b.client_timestamp));
    const start=events.find(row=>row.event_type==='level_start')||events.find(row=>row.event_type==='attempt_start'&&row.start_reason==='level_start');
    const goal=events.find(row=>row.event_type==='level_complete');
    const proxy=!goal&&events.find(dashboardIsCheckpointFinish_);
    const deaths=events.filter(row=>row.event_type==='death');
    const finish=goal||proxy,seconds=finish&&dashboardDuration_(finish.level_active_seconds);
    const full=dashboardFullRunStart_(start);
    runs.push({build:events[0].build_version,level:dashboardLogicalLevel_(events[0].level_name),events:events,start:start,
      goal:goal,proxy:proxy,full:full,seconds:seconds,time_ok:!!finish&&finish._full_time_ok===true&&seconds!==null,
      deaths:deaths,latest:events.reduce((latest,row)=>{const stamp=dashboardTimestamp_(row.server_timestamp||row.client_timestamp);return stamp>latest?stamp:latest;},'')});
  });
  const order=['IntroBox','IntroBubble','IntroBouncyBall','Level01','IntroSpider','IntroFan','Level02'];
  const levelRows=order.map(level=>{
    const selected=normal.filter(row=>dashboardLogicalLevel_(row.level_name)===level),rr=runs.filter(run=>run.level===level);
    const full=rr.filter(run=>run.full),goals=full.filter(run=>run.goal),timed=goals.filter(run=>run.time_ok);
    return {level:level,anonymous_ids:new Set(selected.map(row=>row.player_id)).size,
      deaths:selected.filter(row=>row.event_type==='death').length,full_start_runs:full.length,real_goal_full_runs:goals.length,
      recorded_completion_rate:full.length?goals.length/full.length:null,
      checkpoint_estimates:rr.filter(run=>run.proxy).length,timing:dashboardStats_(timed.map(run=>run.seconds)),
      builds:new Set(selected.map(row=>row.build_version)).size};
  });
  const buildRows=[];
  Array.from(allBuilds).forEach(build=>['Level01','Level02'].forEach(level=>{
    const rr=runs.filter(run=>run.build===build&&run.level===level),selected=normal.filter(row=>row.build_version===build&&row.level_name===level);
    if(!rr.length&&!selected.length)return;
    const full=rr.filter(run=>run.full),goals=full.filter(run=>run.goal),timed=goals.filter(run=>run.time_ok);
    buildRows.push({build:build,level:level,anonymous_ids:new Set(selected.map(row=>row.player_id)).size,
      deaths:selected.filter(row=>row.event_type==='death').length,full_start_runs:full.length,real_goal_full_runs:goals.length,
      checkpoint_estimates:rr.filter(run=>run.proxy).length,timing:dashboardStats_(timed.map(run=>run.seconds)),
      latest:rr.reduce((value,run)=>run.latest>value?run.latest:value,'')});
  }));
  buildRows.sort((a,b)=>b.latest.localeCompare(a.latest)||a.level.localeCompare(b.level));
  const releaseRank=build=>{const match=/^(gold|beta|alpha)-(\d+)\.(\d+)\.(\d+)/.exec(build);
    return match?[{alpha:1,beta:2,gold:3}[match[1]],Number(match[2]),Number(match[3]),Number(match[4])]:[0,0,0,0];};
  const releaseRows=buildRows.slice().sort((a,b)=>{const left=releaseRank(a.build),right=releaseRank(b.build);
    for(let i=0;i<left.length;i++)if(left[i]!==right[i])return right[i]-left[i];return b.latest.localeCompare(a.latest);});
  const newest=releaseRows[0];
  const build=newest?newest.build:'',insights=[];
  function insight(title,evidence,interpretation,next){insights.push({title:title,evidence:evidence,interpretation:interpretation,next:next});}
  const latestDeaths=normal.filter(row=>row.build_version===build&&row.event_type==='death');
  const l1=latestDeaths.filter(row=>row.level_name==='Level01');
  if(l1.length){
    const counts={};l1.forEach(row=>{const cp=String(row.checkpoint_id||'START');counts[cp]=(counts[cp]||0)+1;});
    const top=Object.keys(counts).sort((a,b)=>counts[b]-counts[a])[0];
    insight('Level 1: a concentrated challenge',build+': '+counts[top]+' of '+l1.length+' deaths occurred after '+top+' ('+new Set(l1.filter(row=>row.checkpoint_id===top).map(row=>row.player_id)).size+' anonymous browser IDs).',
      'Concentration identifies a challenge to inspect, not proof of excessive difficulty. Route mode and intent are not recorded.',
      'Preserve intentional hazards. Check whether the active challenge and landing area are readable before changing difficulty.');
  }
  const l2=latestDeaths.filter(row=>row.level_name==='Level02'),falls=l2.filter(row=>row.death_cause==='OutOfBoundsLow');
  if(falls.length){
    const counts={};falls.forEach(row=>{counts[row.player_id]=(counts[row.player_id]||0)+1;});
    insight('Level 2: inspect falls in context',build+': '+falls.length+' of '+l2.length+' deaths were lower-bound falls; '+Object.keys(counts).length+' anonymous IDs, with at most '+Math.max(...Object.values(counts))+' from one ID.',
      'A death point is the end of a fall, not necessarily the place of the mistaken input. Repeated attempts can dominate a hotspot.',
      'Review take-off visibility and camera state; a fixed room overview may already cover the area. Do not assume every fall is a camera defect.');
  }
  const box=l2.filter(row=>row.checkpoint_id==='SMILE_HAND_BOX'&&row.death_cause==='Spike');
  if(box.length)insight('The final Box route is a precision task',build+': '+box.length+' spike deaths after the final Box checkpoint, across '+new Set(box.map(row=>row.player_id)).size+' anonymous IDs.',
    'Some deaths are an intended part of learning the resize-and-clearance challenge; death count alone cannot measure unfairness.',
    'Check the next clearance and the camera handoff before changing spikes or collision sizes.');
  const progress=['Level01','Level02'].map(level=>{
    const rr=runs.filter(run=>run.build===build&&run.level===level&&run.deaths.length);let advanced=0;
    rr.forEach(run=>{const death=run.deaths[run.deaths.length-1],stamp=Date.parse(death.client_timestamp);
      if(run.events.some(row=>Date.parse(row.client_timestamp)>stamp&&Date.parse(row.client_timestamp)<=stamp+120000&&
        (row.event_type==='level_complete'||row.event_type==='checkpoint_reached'&&row.checkpoint_id!==death.checkpoint_id)))advanced++;});
    return {level:level,runs:rr.length,advanced:advanced};
  });
  if(progress.some(item=>item.runs))insight('Failure can be followed by progress',progress.filter(item=>item.runs).map(item=>item.level+': '+item.advanced+'/'+item.runs+' death-containing runs reached another checkpoint or goal within 120 seconds after their last death.').join(' '),
    'This is observed follow-up, not enjoyment, voluntary retry or retention. Missing tails are unknown, not confirmed quits.',
    'Evaluate visibility and understandable mistakes while keeping intended challenge. The 120-second window is an analysis setting.');
  const timed=buildRows.filter(row=>row.build===build&&row.timing.n);
  if(timed.length)insight('Completion time needs a qualified sample',timed.map(row=>row.level+': median '+Math.round(row.timing.median_seconds)+'s from '+row.timing.n+' clean, real-goal full runs.').join(' '),
    'Only successful, timed runs enter these values. Builds may differ in maps, modes and player experience; a faster median does not prove a design improvement.',
    'Compare a specific change in a new uniquely labelled build, and report sample size and incomplete runs alongside time.');
  const result={generated_at:new Date().toISOString(),cleaning_revision:DASHBOARD_CLEANING_REVISION,
    raw_events:cleaned.audit.source_rows,retained_events:rows.length,anonymous_ids:new Set(rows.map(row=>row.player_id)).size,
    builds:allBuilds.size,levels:levelRows.filter(row=>row.anonymous_ids).length,
    deaths:normal.filter(row=>row.event_type==='death').length,
    real_goal_events:normal.filter(row=>row.event_type==='level_complete').length,
    checkpoint_estimates:runs.filter(run=>run.proxy).length,audit:cleaned.audit,
    level_rows:levelRows,build_rows:buildRows,insight_build:build,insights:insights,
    rules:['Duplicate IDs and invalid identities/types are excluded in memory; raw Sheet rows are never edited.',
      'Single form samples above 120s are quarantined against the expected 30s sampling cadence. This is not a maximum level duration.',
      'Suspect run clocks are excluded from time metrics; usable death events remain.',
      'Ambiguous form attribution is excluded only from form-time totals.',
      'Returns, missing starts and checkpoint restarts are not treated as full START-to-goal timing samples.',
      'Historical final-checkpoint estimates remain estimates and do not enter real-goal medians.',
      'All-version totals describe collected records, not a controlled comparison or a cohort retention funnel.']};
  dashboardCachePut_(key,result);return result;
}

// Editor smoke check: reads production summaries only; never uploads test events.
function verifyCleanedDashboard(){
  const data=getDashboardData({environment:'production',build:'gold-0.1.0',level:'Level01'});
  const level2=getDashboardData({environment:'production',build:'gold-0.1.0',level:'Level02'});
  const o=data.overview;
  const digest=Utilities.computeDigest(Utilities.DigestAlgorithm.SHA_256,
    HtmlService.createHtmlOutputFromFile('Dashboard').getContent(),Utilities.Charset.UTF_8);
  const pageSHA256=digest.map(value=>('0'+((value+256)%256).toString(16)).slice(-2)).join('');
  const summary={backend_revision:ANALYTICS_BACKEND_REVISION,cleaning_revision:DASHBOARD_CLEANING_REVISION,
    page_sha256:pageSHA256,raw:o.raw_events,retained:o.retained_events,audit:o.audit,
    levels:o.level_rows.length,builds:o.builds,deaths:o.deaths,insight_build:o.insight_build,
    insights:o.insights.length,gold_l1:{deaths:data.view.deaths,timed_runs:data.view.completion.count},
    gold_l2:{deaths:level2.view.deaths,timed_runs:level2.view.completion.count}};
  console.log(JSON.stringify(summary));return summary;
}

// Read-only hosted-build acceptance. Returns anonymous scene totals, never raw IDs.
function verifyGoldPublishedChapter() {
  const build='gold-0.1.1-analytics.1',all=readDashboardRows_('production'),results=[];
  ['Level03-fire-rope','Level03-water','Level03-carrier','Level03-UCLA'].forEach(level=>{
    const rows=all.filter(row=>row.build_version===build&&row.level_name===level&&row.entry_reason==='normal');
    const clean=dashboardCleanRows_(rows),view=buildDashboardView_(rows);
    const starts=clean.rows.filter(row=>row.event_type==='level_start');
    const binding=dashboardLegacyMapBinding_(build,level);
    const map=getDashboardMap(level,starts.length?starts[0].map_version:binding.map_version,build);
    if(!map)throw new Error('Hosted chapter map missing: '+level);
    const result={build:build,level:level,events:view.event_count,starts:starts.length,
      trusted_full_starts:starts.filter(row=>row._full_time_ok===true).length,
      checkpoint_restarts:clean.audit.checkpoint_restart_runs,completes:view.completes,
      timed_completes:view.completion.count,deaths:view.deaths,
      form_seconds:Object.values(view.form_durations).reduce((a,b)=>a+b,0),map_loaded:true};
    results.push(result);console.log(JSON.stringify(result));
  });
  return results;
}
