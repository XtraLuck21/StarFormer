// Four-metric dashboard. Raw identities stay on the server; completion bars use anonymous labels.
function readDashboardRows_(environment) {
  const values = getAnalyticsSheet_(environment || 'production').getDataRange().getValues();
  if (values.length < 2) return [];
  const header = values[0].map(String);
  ANALYTICS_COLUMNS.slice(0,-2).forEach(column => {
    if (header.indexOf(column) === -1) throw new Error('Missing source column: ' + column);
  });
  const rows = [];
  values.slice(1).forEach((valuesRow,sourceIndex) => {
    if(valuesRow.every(value=>value===''||value===null))return;
    const row = {};
    header.forEach((column,index) => { row[column] = valuesRow[index]; });
    row._source_row=sourceIndex+2;
    row.map_version = row.map_version || 'legacy';
    row.entry_reason = row.entry_reason || 'normal';
    rows.push(row);
  });
  // Some pre-Beta tests reused an Alpha build label with the rebuilt level.
  // The released Alpha maps have no ADV checkpoints: isolate provably conflicting
  // runs in memory instead of plotting their deaths on an incorrect background.
  const conflicts=new Set(rows.filter(row=>row.map_version==='legacy'&&/^alpha-0\.1\.[012]$/.test(row.build_version)&&
    row.level_name==='Level01'&&/^ADV_CP\d+$/.test(row.checkpoint_id||'')).map(dashboardRunKey_));
  rows.forEach(row=>{if(row.map_version==='legacy'&&conflicts.has(dashboardRunKey_(row)))row.map_version='legacy-layout-conflict';});
  return rows;
}
function dashboardRunKey_(row) {return JSON.stringify([row.player_id||'',row.session_id||'',row.level_run_id||'',row.build_version||'',row.level_name||'']);}

// A virtual reporting cohort: source rows keep their original build/map IDs.
function dashboardCombinedBuild_() {
  return {id:'beta-0.1.3+0.1.4',label:'Beta 0.1.3 + 0.1.4 (combined)',
    builds:['beta-0.1.3','beta-0.1.4'],reference_build:'beta-0.1.4'};
}

function getDashboardData(request) {
  request = request && typeof request === 'object' ? request : {};
  const environment = request.environment === 'test' ? 'test' : 'production';
  const metadataKey = environment + '-metadata';
  const cachedMetadata = dashboardCacheGet_(metadataKey);
  let rows;
  const metadata = cachedMetadata || buildDashboardMetadata_(rows = readDashboardRows_(environment));
  if (!cachedMetadata) dashboardCachePut_(metadataKey,metadata);
  // Map availability is independent of events: a zero-event tutorial still has a layout.
  const releaseBuilds=dashboardReleaseBuilds_();
  const combined=dashboardCombinedBuild_();
  const builds=[combined.id].concat(metadata.builds,Object.keys(releaseBuilds).filter(build=>metadata.builds.indexOf(build)===-1));
  const defaultBuild=metadata.builds.some(build=>combined.builds.indexOf(build)!==-1)?combined.id:builds[1]||combined.id;
  const build=builds.indexOf(request.build)!==-1?request.build:defaultBuild;
  const isCombined=build===combined.id;
  const release=releaseBuilds[isCombined?combined.reference_build:build];
  const levels=release?ANALYTICS_LEVELS.filter(level=>release.included_scenes.indexOf(level)!==-1):ANALYTICS_LEVELS;
  const level=levels.indexOf(request.level)!==-1?request.level:levels.indexOf('Level01')!==-1?'Level01':levels[0]||'';
  const releaseMap=dashboardLegacyMapBinding_(isCombined?combined.reference_build:build,level);
  // One canonical reference map; aggregation below includes ALL map versions.
  const versions=isCombined?(releaseMap?[releaseMap.map_version]:[]):((metadata.versions[build]||{})[level]||[]).slice();
  if(!versions.length&&releaseMap)versions.push(release&&release.uses_current_catalog?releaseMap.map_version:(releaseMap.reported_map_versions||[])[0]||'legacy');
  const currentMap=dashboardCurrentMapBinding_(build,level);
  const currentVersion=currentMap?((currentMap.reported_map_versions||[])[0]||'legacy'):null;
  if(currentVersion&&versions.indexOf(currentVersion)===-1)versions.unshift(currentVersion);
  const mapVersion=versions.indexOf(request.map_version)!==-1?request.map_version:currentVersion||versions.find(version=>version!=='legacy-layout-conflict')||versions[0]||'';
  // Always all players, normal entries. Old/bookmarked player or visits parameters are ignored.
  const key = JSON.stringify({environment:environment,build:build,level:level,map_version:mapVersion});
  let result = dashboardCacheGet_(key);
  if (!result) {
    if (!rows) rows = readDashboardRows_(environment);
    const selected = rows.filter(row => (isCombined?combined.builds.indexOf(row.build_version)!==-1:row.build_version===build) &&
      row.level_name === level && (isCombined||row.map_version===mapVersion) && row.entry_reason === 'normal');
    result = {generated_at:new Date().toISOString(),view:buildDashboardView_(selected),
      source_counts:isCombined?combined.builds.map(source=>({build:source,events:dashboardCleanRows_(selected).rows.filter(row=>row.build_version===source).length})):null,
      source_map_count:isCombined?new Set(selected.map(row=>row.map_version)).size:1};
    dashboardCachePut_(key,result);
  }
  return {
    ok:true,environment:environment,generated_at:result.generated_at,total_rows:metadata.total_rows,
    builds:builds,levels:levels,map_versions:versions,
    release_collects_level:release?release.tracked_scenes.indexOf(level)!==-1:null,
    selected_build:build,selected_level:level,selected_map_version:mapVersion,view:result.view,
    map_labels:currentVersion?{[currentVersion]:'Gold Nov 30 — current layout'}:{},
    combined_builds:isCombined?combined.builds:[],build_labels:{[combined.id]:combined.label},
    reference_build:isCombined?combined.reference_build:build,source_counts:result.source_counts,
    source_map_count:result.source_map_count,completion_coverage:result.completion_coverage||null,
    overview:getDashboardOverview_(rows,environment)
  };
}

function buildDashboardMetadata_(rows) {
  rows=dashboardCleanRows_(rows).rows;
  const latest = Object.create(null), versions = Object.create(null);
  rows.forEach(row => {
    if (!row.build_version || ANALYTICS_LEVELS.indexOf(row.level_name) === -1) return;
    const build = String(row.build_version), stamp = dashboardTimestamp_(row.server_timestamp || row.client_timestamp);
    latest[build] = !latest[build] || stamp > latest[build] ? stamp : latest[build];
    if (!versions[build]) versions[build] = Object.create(null);
    if (!versions[build][row.level_name]) versions[build][row.level_name] = [];
    const maps = versions[build][row.level_name], existing = maps.indexOf(row.map_version);
    if (existing !== -1) maps.splice(existing,1);
    maps.unshift(row.map_version);
  });
  return {total_rows:rows.length,versions:versions,
    builds:Object.keys(latest).sort((a,b) => latest[b].localeCompare(latest[a]))};
}

function dashboardDistribution_(values,limits,labels) {
  const counts = limits.map(() => 0);
  values.forEach(value => {const index=limits.findIndex(limit=>value<limit);if(index!==-1)counts[index]++;});
  return labels.map((label,index)=>({label:label,count:counts[index]}));
}
function dashboardMean_(values) {return values.length?values.reduce((sum,n)=>sum+n,0)/values.length:null;}
function dashboardDuration_(value) {
  if(value === '' || value === null || value === undefined)return null;
  const n=Number(value);return Number.isFinite(n)&&n>=0?n:null;
}
function dashboardIsCheckpointFinish_(row) {
  return row.build_version==='beta-0.1.3'&&row.level_name==='Level02'&&row.checkpoint_id==='SMILE_HAND_BOX'&&
    (row.event_type==='checkpoint_reached'||(row.event_type==='attempt_start'&&row.start_reason==='checkpoint_reached'));
}
function buildDashboardView_(inputRows) {
  const cleaned=dashboardCleanRows_(inputRows),rows=cleaned.rows;
  const runs=new Map(),formDurations=Object.create(null),deaths=[];
  let invalidDeaths=0;
  rows.forEach((row,index)=>{
    if(row.event_type==='form_duration'&&row._form_ok!==false) {
      const seconds=dashboardDuration_(row.duration_seconds),form=String(row.controlled_form||'Unknown');
      if(seconds!==null)formDurations[form]=(formDurations[form]||0)+seconds;
    }
    if(row.event_type==='death') {
      if(dashboardHasPosition_(row))deaths.push({x:Number(row.position_x),y:Number(row.position_y)});
      else invalidDeaths++;
    }
    if(!row.level_run_id)return;
    // Run UUIDs normally suffice; include identity/session defensively without exposing either.
    const key=dashboardRunKey_(row);
    if(!runs.has(key))runs.set(key,[]);
    runs.get(key).push({row:row,index:index});
  });
  const intervals=new Map(),unpassed=new Map(),completionTimes=[],estimatedTimes=[],completionRuns=[],playerLabels=new Map();
  // Number players by first recorded client time within this selection. Include
  // unfinished players so labels stay consistent with the observed cohort.
  const orderedRuns=Array.from(runs.entries()).sort((a,b)=>{
    const first=entry=>entry[1].map(e=>dashboardTimestamp_(e.row.client_timestamp)).sort()[0]||'';
    return first(a).localeCompare(first(b))||a[0].localeCompare(b[0]);
  });
  let observedStarts=0,completes=0,orphanCompletions=0,invalidCompletionTimes=0,unverifiedIntervals=0;
  let checkpointEstimates=0,inferredStartRuns=0;
  function interval(from,to) {
    const key=JSON.stringify([from,to]);
    if(!intervals.has(key))intervals.set(key,{from:from,to:to,durations:[],unverified:0});
    return intervals.get(key);
  }
  orderedRuns.forEach(([runKey,events])=>{
    const identity=String(events[0].row.player_id||'')||runKey;
    if(!playerLabels.has(identity))playerLabels.set(identity,'Player '+String(playerLabels.size+1).padStart(2,'0'));
    const playerLabel=playerLabels.get(identity);
    // Use the monotonic level clock when complete. If an endpoint clock is
    // missing, keep that boundary in timestamp order instead of treating it as 0.
    const completeClock=events.every(e=>dashboardDuration_(e.row.level_active_seconds)!==null);
    events.sort((a,b)=>{
      const stamp=dashboardTimestamp_(a.row.client_timestamp).localeCompare(dashboardTimestamp_(b.row.client_timestamp));
      return (completeClock?Number(a.row.level_active_seconds)-Number(b.row.level_active_seconds):0)||stamp||a.index-b.index;
    });
    const start=events.find(e=>e.row.event_type==='level_start') ||
      events.find(e=>e.row.event_type==='attempt_start'&&e.row.start_reason==='level_start');
    const hasGoalEvent=events.some(e=>e.row.event_type==='level_complete');
    if(start)observedStarts++;
    let segment=null,finished=false,recordedComplete=false,runDeaths=0;
    function pass(to,row) {
      if(!segment)return;
      const item=interval(segment.from,to),end=dashboardDuration_(row.level_active_seconds);
      // Keep the original checkpoint-arrival clock through every death/respawn.
      // Attempt time resets on respawn and would only measure the final attempt.
      if(row._clock_ok!==false&&segment.start_active!==null&&end!==null&&end>=segment.start_active)item.durations.push(end-segment.start_active);
      else {item.unverified++;unverifiedIntervals++;}
    }
    events.forEach(({row})=>{
      const type=row.event_type,cp=String(row.checkpoint_id||'START');
      if(finished)return;
      if(type==='death')runDeaths++;
      if(type==='level_start'||(type==='attempt_start'&&row.start_reason==='level_start')) {
        if(!segment)segment={from:cp,start_active:dashboardDuration_(row.level_active_seconds)};
      }
      if(type==='checkpoint_reached'||(type==='attempt_start'&&row.start_reason==='checkpoint_reached')) {
        // checkpoint_reached and its following attempt_start describe the same arrival.
        if(!segment||segment.from!==cp) {
          pass(cp,row);segment={from:cp,start_active:dashboardDuration_(row.level_active_seconds)};
        }
      }
      if(type==='attempt_start'&&row.start_reason==='death_respawn'&&(!segment||segment.from!==cp)) {
        // A respawn is not an observed arrival at the source checkpoint.
        if(segment)unpassed.set(segment.from,(unpassed.get(segment.from)||0)+1);
        segment={from:cp,start_active:null};
      }
      const checkpointFinish=!hasGoalEvent&&dashboardIsCheckpointFinish_(row);
      if((type==='level_complete'||checkpointFinish)&&!recordedComplete) {
        recordedComplete=true;
        if(start||checkpointFinish) {
          if(checkpointFinish){checkpointEstimates++;if(!start)inferredStartRuns++;}
          completes++;const seconds=dashboardDuration_(row.level_active_seconds);
          if(seconds!==null&&row._full_time_ok===true){
            (checkpointFinish?estimatedTimes:completionTimes).push(seconds);
            const completion={player_label:playerLabel,seconds:seconds,deaths:runDeaths};
            if(checkpointFinish)completion.completion_basis='checkpoint_estimate';
            completionRuns.push(completion);
          }else invalidCompletionTimes++;
        } else orphanCompletions++;
        // The real checkpoint arrival above already closed the previous route.
        // Never invent a zero-second checkpoint-to-goal segment for estimates.
        if(!checkpointFinish)pass('FINISH',row);segment=null;finished=true;
      }
      if(type==='level_end')finished=true;
    });
    if(segment) {
      const count=unpassed.get(segment.from)||0;unpassed.set(segment.from,count+1);
    }
  });
  const playerRunCounts=new Map();
  completionRuns.forEach(run=>{
    const n=(playerRunCounts.get(run.player_label)||0)+1;playerRunCounts.set(run.player_label,n);run.run_number=n;
  });
  completionRuns.sort((a,b)=>a.player_label.localeCompare(b.player_label,undefined,{numeric:true})||a.run_number-b.run_number);
  return {
    quality:cleaned.audit,event_count:rows.length,runs:observedStarts+inferredStartRuns,completes:completes,
    observed_start_runs:observedStarts,inferred_start_runs:inferredStartRuns,checkpoint_estimates:checkpointEstimates,
    orphan_completions:orphanCompletions,invalid_completion_times:invalidCompletionTimes,
    deaths:deaths.length+invalidDeaths,invalid_death_positions:invalidDeaths,
    death_points:deaths,form_durations:formDurations,
    completion_runs:completionRuns,
    completion:{count:completionTimes.length,mean_seconds:dashboardMean_(completionTimes),median_seconds:dashboardMedian_(completionTimes),
      distribution:dashboardDistribution_(completionTimes,[120,240,360,600,900,Infinity],['0–2m','2–4m','4–6m','6–10m','10–15m','15m+'])},
    estimated_completion:{count:estimatedTimes.length,mean_seconds:dashboardMean_(estimatedTimes),median_seconds:dashboardMedian_(estimatedTimes)},
    checkpoint_intervals:Array.from(intervals.values()).map(item=>({from:item.from,to:item.to,
      passed:item.durations.length+item.unverified,sample_count:item.durations.length,unverified:item.unverified,
      mean_seconds:dashboardMean_(item.durations)})),
    unpassed_intervals:Array.from(unpassed,([from,count])=>({from:from,count:count})),unverified_intervals:unverifiedIntervals
  };
}

// Only explicit, source-verified release bindings may provide backgrounds for v1 data.
// Filled by tests/import-release-maps.py; never use the current map as a fallback.
function dashboardReleaseBuilds_() {
  const releases = {"beta-0.1.0":{"included_scenes":["IntroBox","IntroBubble","IntroBouncyBall","Level01","IntroSpider","FanTutorial","Level02"],"tracked_scenes":["Level01","Level02"]},"alpha-0.1.2":{"included_scenes":["IntroBox","IntroBubble","Level01","Level02"],"tracked_scenes":["Level01","Level02"]},"alpha-0.1.1":{"included_scenes":["IntroBox","IntroBubble","Level01","Level02"],"tracked_scenes":["Level01","Level02"]},"alpha-0.1.0":{"included_scenes":["IntroBox","IntroBubble","Level01","Level02"],"tracked_scenes":["Level01","Level02"]},"beta-0.1.1":{"included_scenes":["IntroBox","IntroBubble","IntroBouncyBall","Level01","IntroSpider","FanTutorial","Level02"],"tracked_scenes":["IntroBox","IntroBubble","IntroBouncyBall","Level01","IntroSpider","FanTutorial","Level02"]},"beta-0.1.2":{"included_scenes":["IntroBox","IntroBubble","IntroBouncyBall","Level01","IntroSpider","IntroFan","Level02"],"tracked_scenes":["IntroBox","IntroBubble","IntroBouncyBall","Level01","IntroSpider","IntroFan","Level02"]},"beta-0.1.3":{"included_scenes":["IntroBox","IntroBubble","IntroBouncyBall","Level01","IntroSpider","IntroFan","Level02"],"tracked_scenes":["IntroBox","IntroBubble","IntroBouncyBall","Level01","IntroSpider","IntroFan","Level02"]},"beta-0.1.4":{"included_scenes":["IntroBox","IntroBubble","IntroBouncyBall","Level01","IntroSpider","IntroFan","Level02"],"tracked_scenes":["IntroBox","IntroBubble","IntroBouncyBall","Level01","IntroSpider","IntroFan","Level02"]},"gold-0.1.1":{"included_scenes":["IntroBox","IntroBubble","IntroBouncyBall","Level01","IntroSpider","IntroFan","Level02","Level03-water","Level03-carrier","Level03-fire-rope","Level03-UCLA"],"tracked_scenes":["IntroBox","IntroBubble","IntroBouncyBall","Level01","IntroSpider","IntroFan","Level02"],"latest_map_versions":{"IntroBox":"map-c17ba9d249b3-97c492b5bafb","IntroBubble":"map-cd218b8e2236-09c8ce40b9ff","IntroBouncyBall":"map-55bc5f47d366-ca7bcc085f6c","Level01":"map-4edea7a04d70-f7d492e12018","IntroSpider":"map-4962d9068924-ce309add39e0","IntroFan":"map-8a5389c00caf-119e2f9f0235","Level02":"map-523c2c216464-929501df3c86","Level03-water":"legacy","Level03-carrier":"legacy","Level03-fire-rope":"legacy","Level03-UCLA":"legacy"}},"gold-0.1.0":{"included_scenes":["IntroBox","IntroBubble","IntroBouncyBall","Level01","IntroSpider","IntroFan","Level02"],"tracked_scenes":["IntroBox","IntroBubble","IntroBouncyBall","Level01","IntroSpider","IntroFan","Level02"]},"X-MAGIC":{"included_scenes":["IntroBox","IntroBubble","IntroBouncyBall","Level01","IntroSpider","IntroFan","Level02","Level03-water","Level03-carrier","Level03-fire-rope","Level03-UCLA"],"tracked_scenes":["IntroBox","IntroBubble","IntroBouncyBall","Level01","IntroSpider","IntroFan","Level02"],"publishing_commit":"24a450484f076ee703865eefdc19548f6a3b71f6"},"gold-0.1.1-analytics.1":{"included_scenes":["IntroBox","IntroBubble","IntroBouncyBall","Level01","IntroSpider","IntroFan","Level02","Level03-water","Level03-carrier","Level03-fire-rope","Level03-UCLA"],"tracked_scenes":["IntroBox","IntroBubble","IntroBouncyBall","Level01","IntroSpider","IntroFan","Level02","Level03-water","Level03-carrier","Level03-fire-rope","Level03-UCLA"],"uses_current_catalog":true}}; // RELEASE_BUILD_METADATA
  return releases;
}
function dashboardLegacyMapBinding_(build,level) {
  const bindings = {"beta-0.1.0":{"IntroBox":{"map_version":"map-33c2d4635eeb-d519bf3343b6","source_commit":"3a693ca067a4898c97935262ee731fe1ecf69d33"},"IntroBubble":{"map_version":"map-33d3f8f7fde4-13d9a8802c64","source_commit":"3a693ca067a4898c97935262ee731fe1ecf69d33"},"IntroBouncyBall":{"map_version":"map-1588010abde6-da8fbd61d819","source_commit":"3a693ca067a4898c97935262ee731fe1ecf69d33"},"Level01":{"map_version":"map-990d365e2ac4-86300a7d6f63","source_commit":"3a693ca067a4898c97935262ee731fe1ecf69d33"},"IntroSpider":{"map_version":"map-5624518b9147-7bf73f4ea763","source_commit":"3a693ca067a4898c97935262ee731fe1ecf69d33"},"FanTutorial":{"map_version":"map-6d73edb4b525-50d97a7e8708","source_commit":"3a693ca067a4898c97935262ee731fe1ecf69d33"},"Level02":{"map_version":"map-016d66aa0cbc-63f786c65786","source_commit":"3a693ca067a4898c97935262ee731fe1ecf69d33"}},"alpha-0.1.2":{"IntroBox":{"map_version":"map-2570abb231d0-d519bf3343b6","source_commit":"565025022cef23045ba512bd198603fdc5a573d6"},"IntroBubble":{"map_version":"map-6d3f9748cb44-4a7f9adee971","source_commit":"565025022cef23045ba512bd198603fdc5a573d6"},"Level01":{"map_version":"map-9302e1e3b52c-8f7632e0a1c6","source_commit":"565025022cef23045ba512bd198603fdc5a573d6"},"Level02":{"map_version":"map-263b146d82dc-63f786c65786","source_commit":"565025022cef23045ba512bd198603fdc5a573d6"}},"alpha-0.1.1":{"IntroBox":{"map_version":"map-04e326683230-d519bf3343b6","source_commit":"765a1ea67481a0800f7ce6e9a9b15fc78d3f686c"},"IntroBubble":{"map_version":"map-8508f5ac4b92-4a7f9adee971","source_commit":"765a1ea67481a0800f7ce6e9a9b15fc78d3f686c"},"Level01":{"map_version":"map-0e1a70c0a3a3-8f7632e0a1c6","source_commit":"765a1ea67481a0800f7ce6e9a9b15fc78d3f686c"},"Level02":{"map_version":"map-263b146d82dc-63f786c65786","source_commit":"765a1ea67481a0800f7ce6e9a9b15fc78d3f686c"}},"alpha-0.1.0":{"IntroBox":{"map_version":"map-04e326683230-d519bf3343b6","source_commit":"994a0146c0ee8979838d45e5f05bc6d9f8d8fa6f"},"IntroBubble":{"map_version":"map-8508f5ac4b92-4a7f9adee971","source_commit":"994a0146c0ee8979838d45e5f05bc6d9f8d8fa6f"},"Level01":{"map_version":"map-0e1a70c0a3a3-8f7632e0a1c6","source_commit":"994a0146c0ee8979838d45e5f05bc6d9f8d8fa6f"},"Level02":{"map_version":"map-0f40718dfbdf-63f786c65786","source_commit":"994a0146c0ee8979838d45e5f05bc6d9f8d8fa6f"}},"beta-0.1.1":{"IntroBox":{"map_version":"map-33c2d4635eeb-d519bf3343b6","source_commit":"2d8738db2a3f5d8f0fc89d9fbc07644a0ff253ee","reported_map_versions":["map-33c2d4635eeb-d519bf3343b6"]},"IntroBubble":{"map_version":"map-33d3f8f7fde4-13d9a8802c64","source_commit":"2d8738db2a3f5d8f0fc89d9fbc07644a0ff253ee","reported_map_versions":["map-33d3f8f7fde4-13d9a8802c64"]},"IntroBouncyBall":{"map_version":"map-1588010abde6-da8fbd61d819","source_commit":"2d8738db2a3f5d8f0fc89d9fbc07644a0ff253ee","reported_map_versions":["map-1588010abde6-da8fbd61d819"]},"Level01":{"map_version":"map-ec5a5c1ef4ca-86300a7d6f63","source_commit":"2d8738db2a3f5d8f0fc89d9fbc07644a0ff253ee","reported_map_versions":["map-ec5a5c1ef4ca-86300a7d6f63"]},"IntroSpider":{"map_version":"map-5624518b9147-c5f8c1c997af","source_commit":"2d8738db2a3f5d8f0fc89d9fbc07644a0ff253ee","reported_map_versions":["map-5624518b9147-c5f8c1c997af"]},"FanTutorial":{"map_version":"map-6d73edb4b525-50d97a7e8708","source_commit":"2d8738db2a3f5d8f0fc89d9fbc07644a0ff253ee","reported_map_versions":["map-6d73edb4b525-50d97a7e8708"]},"Level02":{"map_version":"map-016d66aa0cbc-48b68c1b1ea2","source_commit":"2d8738db2a3f5d8f0fc89d9fbc07644a0ff253ee","reported_map_versions":["map-016d66aa0cbc-38a650ce6470"]}},"beta-0.1.2":{"IntroBox":{"map_version":"map-fc4249895911-d519bf3343b6","source_commit":"b93768ff5f4265e55c36c37928779009d0d8fbbf","reported_map_versions":["map-33c2d4635eeb-d519bf3343b6"]},"IntroBubble":{"map_version":"map-57a7d696009a-13d9a8802c64","source_commit":"b93768ff5f4265e55c36c37928779009d0d8fbbf","reported_map_versions":["map-33d3f8f7fde4-13d9a8802c64"]},"IntroBouncyBall":{"map_version":"map-e5f9ef290940-da8fbd61d819","source_commit":"b93768ff5f4265e55c36c37928779009d0d8fbbf","reported_map_versions":["map-1588010abde6-da8fbd61d819"]},"Level01":{"map_version":"map-99feeccdb9c3-d18af782d070","source_commit":"b93768ff5f4265e55c36c37928779009d0d8fbbf","reported_map_versions":["map-ec5a5c1ef4ca-86300a7d6f63"]},"IntroSpider":{"map_version":"map-8bb7e0dc8bfd-ab830569fd76","source_commit":"b93768ff5f4265e55c36c37928779009d0d8fbbf","reported_map_versions":["map-5624518b9147-c5f8c1c997af"]},"IntroFan":{"map_version":"map-7b3a2375f10c-50d97a7e8708","source_commit":"b93768ff5f4265e55c36c37928779009d0d8fbbf","reported_map_versions":["map-6d73edb4b525-50d97a7e8708"]},"Level02":{"map_version":"map-d3c693315355-48b68c1b1ea2","source_commit":"b93768ff5f4265e55c36c37928779009d0d8fbbf","reported_map_versions":["map-016d66aa0cbc-38a650ce6470"]}},"beta-0.1.3":{"IntroBox":{"map_version":"map-5d8b3e41e885-986d147b20f4","source_commit":"538cf4cfbac33c22268100b6fb2c94a5578eb6ff","reported_map_versions":["map-5d8b3e41e885-986d147b20f4"]},"IntroBubble":{"map_version":"map-a687d4c85f87-d59cf6d4c81b","source_commit":"538cf4cfbac33c22268100b6fb2c94a5578eb6ff","reported_map_versions":["map-a687d4c85f87-d59cf6d4c81b"]},"IntroBouncyBall":{"map_version":"map-766f0f367c4f-ad56bf40754b","source_commit":"538cf4cfbac33c22268100b6fb2c94a5578eb6ff","reported_map_versions":["map-766f0f367c4f-ad56bf40754b"]},"Level01":{"map_version":"map-cc32b88d66f8-003e13417d1a","source_commit":"538cf4cfbac33c22268100b6fb2c94a5578eb6ff","reported_map_versions":["map-cc32b88d66f8-003e13417d1a"]},"IntroSpider":{"map_version":"map-8ea44a20a9ec-4debb1d3df53","source_commit":"538cf4cfbac33c22268100b6fb2c94a5578eb6ff","reported_map_versions":["map-8ea44a20a9ec-4debb1d3df53"]},"IntroFan":{"map_version":"map-36d91f3c60eb-e75e1c51c20b","source_commit":"538cf4cfbac33c22268100b6fb2c94a5578eb6ff","reported_map_versions":["map-36d91f3c60eb-e75e1c51c20b"]},"Level02":{"map_version":"map-9bdd1ef5f7db-ac006d87430a","source_commit":"538cf4cfbac33c22268100b6fb2c94a5578eb6ff","reported_map_versions":["map-9bdd1ef5f7db-ac006d87430a"]}},"beta-0.1.4":{"IntroBox":{"map_version":"map-fc4249895911-d519bf3343b6","source_commit":"002ecc002180f23a84aceebd1b7e527e167f73d4","reported_map_versions":["map-fc4249895911-d519bf3343b6"]},"IntroBubble":{"map_version":"map-57a7d696009a-13d9a8802c64","source_commit":"002ecc002180f23a84aceebd1b7e527e167f73d4","reported_map_versions":["map-57a7d696009a-13d9a8802c64"]},"IntroBouncyBall":{"map_version":"map-e5f9ef290940-da8fbd61d819","source_commit":"002ecc002180f23a84aceebd1b7e527e167f73d4","reported_map_versions":["map-e5f9ef290940-da8fbd61d819"]},"Level01":{"map_version":"map-99feeccdb9c3-d18af782d070","source_commit":"002ecc002180f23a84aceebd1b7e527e167f73d4","reported_map_versions":["map-99feeccdb9c3-d18af782d070"]},"IntroSpider":{"map_version":"map-8bb7e0dc8bfd-ab830569fd76","source_commit":"002ecc002180f23a84aceebd1b7e527e167f73d4","reported_map_versions":["map-8bb7e0dc8bfd-ab830569fd76"]},"IntroFan":{"map_version":"map-7b3a2375f10c-50d97a7e8708","source_commit":"002ecc002180f23a84aceebd1b7e527e167f73d4","reported_map_versions":["map-7b3a2375f10c-50d97a7e8708"]},"Level02":{"map_version":"map-525b5a0e844a-c2abc4393a26","source_commit":"002ecc002180f23a84aceebd1b7e527e167f73d4","reported_map_versions":["map-525b5a0e844a-c2abc4393a26"]}},"gold-0.1.1":{"IntroBox":{"map_version":"map-fd55440afa46-5e008d506f0d","source_commit":"5b55b50f21ca4638fb8a3b6ff4987ed3e0c459ae","reported_map_versions":["map-fd55440afa46-0b7d1bcf3f7a"]},"IntroBubble":{"map_version":"map-df3793b38926-c02eed5f3853","source_commit":"5b55b50f21ca4638fb8a3b6ff4987ed3e0c459ae","reported_map_versions":["map-df3793b38926-f8a4caa91ea5"]},"IntroBouncyBall":{"map_version":"map-2f3e7a588f7b-03de0afc3cd4","source_commit":"5b55b50f21ca4638fb8a3b6ff4987ed3e0c459ae","reported_map_versions":["map-2f3e7a588f7b-e4227db84fb1"]},"Level01":{"map_version":"map-21dec7cc34c1-48a27f3fd930","source_commit":"5b55b50f21ca4638fb8a3b6ff4987ed3e0c459ae","reported_map_versions":["map-21dec7cc34c1-c746ef5ee558"]},"IntroSpider":{"map_version":"map-0b9faba07f73-ede16a3f8b45","source_commit":"5b55b50f21ca4638fb8a3b6ff4987ed3e0c459ae","reported_map_versions":["map-0b9faba07f73-f7cb950fb937"]},"IntroFan":{"map_version":"map-4465d855b1c4-69414e5714d2","source_commit":"5b55b50f21ca4638fb8a3b6ff4987ed3e0c459ae","reported_map_versions":["map-4465d855b1c4-ce72ea669935"]},"Level02":{"map_version":"map-e8dd07ebe735-577d3b4bc41a","source_commit":"5b55b50f21ca4638fb8a3b6ff4987ed3e0c459ae","reported_map_versions":["map-e8dd07ebe735-908cd630ace5"]}},"gold-0.1.0":{"IntroBox":{"map_version":"map-43766553e2f7-d519bf3343b6","source_commit":"6de94f72406d9e14f2c7b89f78350a472b43e986","reported_map_versions":["map-43766553e2f7-d519bf3343b6"]},"IntroBubble":{"map_version":"map-2f0302a2a51b-13d9a8802c64","source_commit":"6de94f72406d9e14f2c7b89f78350a472b43e986","reported_map_versions":["map-2f0302a2a51b-13d9a8802c64"]},"IntroBouncyBall":{"map_version":"map-8c4a71ae06b7-da8fbd61d819","source_commit":"6de94f72406d9e14f2c7b89f78350a472b43e986","reported_map_versions":["map-8c4a71ae06b7-da8fbd61d819"]},"Level01":{"map_version":"map-064ed026490a-d18af782d070","source_commit":"6de94f72406d9e14f2c7b89f78350a472b43e986","reported_map_versions":["map-064ed026490a-d18af782d070"]},"IntroSpider":{"map_version":"map-18cf8169a076-ab830569fd76","source_commit":"6de94f72406d9e14f2c7b89f78350a472b43e986","reported_map_versions":["map-18cf8169a076-ab830569fd76"]},"IntroFan":{"map_version":"map-65610b04064b-50d97a7e8708","source_commit":"6de94f72406d9e14f2c7b89f78350a472b43e986","reported_map_versions":["map-65610b04064b-50d97a7e8708"]},"Level02":{"map_version":"map-1f48a1c3c887-c2abc4393a26","source_commit":"6de94f72406d9e14f2c7b89f78350a472b43e986","reported_map_versions":["map-1f48a1c3c887-c2abc4393a26"]}},"X-MAGIC":{"IntroBox":{"map_version":"map-xmagic-introbox-248299477869","source_commit":"24a450484f076ee703865eefdc19548f6a3b71f6","source_commit_role":"published-build","resource":"MapCatalogXMagicCore","reported_map_versions":["map-c17ba9d249b3-97c492b5bafb"]},"IntroBubble":{"map_version":"map-xmagic-introbubble-3d60bd17d7cb","source_commit":"24a450484f076ee703865eefdc19548f6a3b71f6","source_commit_role":"published-build","resource":"MapCatalogXMagicCore","reported_map_versions":["map-cd218b8e2236-09c8ce40b9ff"]},"IntroBouncyBall":{"map_version":"map-xmagic-introbouncyball-051c57f2c1f7","source_commit":"24a450484f076ee703865eefdc19548f6a3b71f6","source_commit_role":"published-build","resource":"MapCatalogXMagicCore","reported_map_versions":["map-55bc5f47d366-ca7bcc085f6c"]},"Level01":{"map_version":"map-xmagic-level01-20811d1bfd36","source_commit":"24a450484f076ee703865eefdc19548f6a3b71f6","source_commit_role":"published-build","resource":"MapCatalogXMagicCore","reported_map_versions":["map-4edea7a04d70-f7d492e12018"]},"IntroSpider":{"map_version":"map-xmagic-introspider-27cdb617171d","source_commit":"24a450484f076ee703865eefdc19548f6a3b71f6","source_commit_role":"published-build","resource":"MapCatalogXMagicCore","reported_map_versions":["map-4962d9068924-2f5309453219"]},"IntroFan":{"map_version":"map-xmagic-introfan-0202364d3c07","source_commit":"24a450484f076ee703865eefdc19548f6a3b71f6","source_commit_role":"published-build","resource":"MapCatalogXMagicCore","reported_map_versions":["map-8a5389c00caf-119e2f9f0235"]},"Level02":{"map_version":"map-xmagic-level02-eb8b86b7fffc","source_commit":"24a450484f076ee703865eefdc19548f6a3b71f6","source_commit_role":"published-build","resource":"MapCatalogXMagicCore","reported_map_versions":["map-523c2c216464-25d6980e6928"]},"Level03-water":{"map_version":"map-xmagic-l3-water-80e4c2b979cc","source_commit":"24a450484f076ee703865eefdc19548f6a3b71f6","source_commit_role":"published-build","resource":"MapCatalogXMagicLevel3A"},"Level03-carrier":{"map_version":"map-xmagic-l3-carrier-89edc8d6ed32","source_commit":"24a450484f076ee703865eefdc19548f6a3b71f6","source_commit_role":"published-build","resource":"MapCatalogXMagicLevel3A"},"Level03-fire-rope":{"map_version":"map-xmagic-l3-fire-rope-b877620e4bdb","source_commit":"24a450484f076ee703865eefdc19548f6a3b71f6","source_commit_role":"published-build","resource":"MapCatalogXMagicLevel3B"},"Level03-UCLA":{"map_version":"map-xmagic-l3-ucla-7cd10f425b34","source_commit":"24a450484f076ee703865eefdc19548f6a3b71f6","source_commit_role":"published-build","resource":"MapCatalogXMagicLevel3B"}},"gold-0.1.1-analytics.1":{"IntroBox":{"map_version":"map-c17ba9d249b3-3650a493120b","resource":"MapCatalogGoldLatestCore","source_commit":"0486e3c0a0f5116e16b21e5d3008c3fc611700a0"},"IntroBubble":{"map_version":"map-cd218b8e2236-09c8ce40b9ff","resource":"MapCatalogGoldLatestCore","source_commit":"0486e3c0a0f5116e16b21e5d3008c3fc611700a0"},"IntroBouncyBall":{"map_version":"map-55bc5f47d366-ca7bcc085f6c","resource":"MapCatalogGoldLatestCore","source_commit":"0486e3c0a0f5116e16b21e5d3008c3fc611700a0"},"Level01":{"map_version":"map-4edea7a04d70-f7d492e12018","resource":"MapCatalogGoldLatestCore","source_commit":"0486e3c0a0f5116e16b21e5d3008c3fc611700a0"},"IntroSpider":{"map_version":"map-4962d9068924-ce309add39e0","resource":"MapCatalogGoldLatestCore","source_commit":"0486e3c0a0f5116e16b21e5d3008c3fc611700a0"},"IntroFan":{"map_version":"map-8a5389c00caf-119e2f9f0235","resource":"MapCatalogGoldLatestCore","source_commit":"0486e3c0a0f5116e16b21e5d3008c3fc611700a0"},"Level02":{"map_version":"map-523c2c216464-4654a4851fa8","resource":"MapCatalogGoldLatestCore","source_commit":"0486e3c0a0f5116e16b21e5d3008c3fc611700a0"},"Level03-water":{"map_version":"map-1b51109287d4-949051f4b171","resource":"MapCatalogGoldLatest3A","source_commit":"0486e3c0a0f5116e16b21e5d3008c3fc611700a0"},"Level03-carrier":{"map_version":"map-7a87d1120494-e999c98aeed0","resource":"MapCatalogGoldLatest3B","source_commit":"0486e3c0a0f5116e16b21e5d3008c3fc611700a0"},"Level03-fire-rope":{"map_version":"map-b02a823f6530-40eacb3d4b13","resource":"MapCatalogGoldLatest3A","source_commit":"0486e3c0a0f5116e16b21e5d3008c3fc611700a0"},"Level03-UCLA":{"map_version":"map-eb7ee8990c03-b549f3747bc7","resource":"MapCatalogGoldLatest3B","source_commit":"0486e3c0a0f5116e16b21e5d3008c3fc611700a0"}}}; // RELEASE_MAP_BINDINGS
  return (bindings[build]||{})[level]||null;
}
function dashboardCurrentMapBinding_(build,level) {
  const current = {"gold-0.1.1":{"IntroBox":{"map_version":"map-c17ba9d249b3-3650a493120b","resource":"MapCatalogGoldLatestCore","source_commit":"0486e3c0a0f5116e16b21e5d3008c3fc611700a0","reported_map_versions":["map-c17ba9d249b3-97c492b5bafb"]},"IntroBubble":{"map_version":"map-cd218b8e2236-09c8ce40b9ff","resource":"MapCatalogGoldLatestCore","source_commit":"0486e3c0a0f5116e16b21e5d3008c3fc611700a0","reported_map_versions":["map-cd218b8e2236-09c8ce40b9ff"]},"IntroBouncyBall":{"map_version":"map-55bc5f47d366-ca7bcc085f6c","resource":"MapCatalogGoldLatestCore","source_commit":"0486e3c0a0f5116e16b21e5d3008c3fc611700a0","reported_map_versions":["map-55bc5f47d366-ca7bcc085f6c"]},"Level01":{"map_version":"map-4edea7a04d70-f7d492e12018","resource":"MapCatalogGoldLatestCore","source_commit":"0486e3c0a0f5116e16b21e5d3008c3fc611700a0","reported_map_versions":["map-4edea7a04d70-f7d492e12018"]},"IntroSpider":{"map_version":"map-4962d9068924-ce309add39e0","resource":"MapCatalogGoldLatestCore","source_commit":"0486e3c0a0f5116e16b21e5d3008c3fc611700a0","reported_map_versions":["map-4962d9068924-ce309add39e0"]},"IntroFan":{"map_version":"map-8a5389c00caf-119e2f9f0235","resource":"MapCatalogGoldLatestCore","source_commit":"0486e3c0a0f5116e16b21e5d3008c3fc611700a0","reported_map_versions":["map-8a5389c00caf-119e2f9f0235"]},"Level02":{"map_version":"map-523c2c216464-4654a4851fa8","resource":"MapCatalogGoldLatestCore","source_commit":"0486e3c0a0f5116e16b21e5d3008c3fc611700a0","reported_map_versions":["map-523c2c216464-929501df3c86"]},"Level03-water":{"map_version":"map-1b51109287d4-949051f4b171","resource":"MapCatalogGoldLatest3A","source_commit":"0486e3c0a0f5116e16b21e5d3008c3fc611700a0"},"Level03-carrier":{"map_version":"map-7a87d1120494-e999c98aeed0","resource":"MapCatalogGoldLatest3B","source_commit":"0486e3c0a0f5116e16b21e5d3008c3fc611700a0"},"Level03-fire-rope":{"map_version":"map-b02a823f6530-40eacb3d4b13","resource":"MapCatalogGoldLatest3A","source_commit":"0486e3c0a0f5116e16b21e5d3008c3fc611700a0"},"Level03-UCLA":{"map_version":"map-eb7ee8990c03-b549f3747bc7","resource":"MapCatalogGoldLatest3B","source_commit":"0486e3c0a0f5116e16b21e5d3008c3fc611700a0"}}};
  return current[build] && current[build][level] || null;
}
function getDashboardMap(level,mapVersion,build) {
  if (ANALYTICS_LEVELS.indexOf(level)===-1||typeof mapVersion!=='string'||mapVersion.length>128)return null;
  const combined=dashboardCombinedBuild_();
  if(build===combined.id) {
    const reference=dashboardLegacyMapBinding_(combined.reference_build,level);
    if(!reference||mapVersion!==reference.map_version)return null;
    const map=getDashboardMap(level,reference.map_version,combined.reference_build);
    return map?Object.assign({},map,{combined_builds:combined.builds,reference_build:combined.reference_build,
      map_resolution:'combined-reference'}):null;
  }
  let binding=null;
  const reportedVersion=mapVersion,legacyRelease=dashboardLegacyMapBinding_(String(build||''),level);
  const current=dashboardCurrentMapBinding_(String(build||''),level);
  const release=current&&((mapVersion==='legacy'&&!legacyRelease)||current.map_version===mapVersion||(current.reported_map_versions||[]).indexOf(mapVersion)!==-1)?current:legacyRelease;
  if(mapVersion==='legacy') {
    binding=release;
    if(!binding)return null;
    mapVersion=binding.map_version;
  } else if(release&&(release.reported_map_versions||[]).indexOf(mapVersion)!==-1) {
    // A published game can carry a stale map ID. Only an explicit build + scene +
    // reported-ID binding may reconstruct its release layout; never relabel rows.
    binding=release;
    mapVersion=binding.map_version;
  }
  if(!mapVersion||mapVersion==='unmapped')return null;
  try {
    const gold010=dashboardLegacyMapBinding_('gold-0.1.0',level);
    const gold011=dashboardLegacyMapBinding_('gold-0.1.1',level);
    const resource=release&&release.resource&&release.map_version===mapVersion?release.resource:
      gold010&&gold010.map_version===mapVersion?'MapCatalogGold010':
      gold011&&gold011.map_version===mapVersion?'MapCatalogGold011':'MapCatalog';
    const catalog=JSON.parse(HtmlService.createHtmlOutputFromFile(resource).getContent());
    const maps=catalog.maps||[];
    // The renamed scene keeps its geometry; reuse the exact historical map version until re-exported.
    const map=maps.find(map=>map.level_name===level&&map.map_version===mapVersion)||
      (level==='IntroFan'?maps.find(map=>map.level_name==='FanTutorial'&&map.map_version===mapVersion):null);
    return map?Object.assign({},map,{level_name:level},binding?{
      historical_build:build,source_commit:binding.source_commit,
      reported_map_version:reportedVersion,
      map_resolution:reportedVersion!=='legacy'&&reportedVersion!==mapVersion?'release-reconstruction':'release-exact'
    }:{}):null;
  } catch(error) {console.warn('Map catalog unavailable: '+error.message);return null;}
}
function dashboardHasPosition_(row) {
  return (row.has_position===true||row.has_position==='TRUE')&&row.position_x!==''&&row.position_y!==''&&
    Number.isFinite(Number(row.position_x))&&Number.isFinite(Number(row.position_y));
}
function dashboardNumber_(value) {const number=Number(value);return Number.isFinite(number)?number:0;}
function dashboardTimestamp_(value) {return value instanceof Date?value.toISOString():String(value||'');}
function dashboardMedian_(values) {
  if(!values.length)return null;
  const sorted=values.slice().sort((a,b)=>a-b),middle=Math.floor(sorted.length/2);
  return sorted.length%2?sorted[middle]:(sorted[middle-1]+sorted[middle])/2;
}

// Read-only cloud smoke check; logs summaries, never rows or identities.
function verifyAggregateDashboard() {
  const result={dashboard_schema:4,sources:{},historical_maps:[]};
  ['production','test'].forEach(environment=>{
    const data=getDashboardData({environment:environment});
    if(data.players!==undefined)throw new Error('Player filtering is still exposed');
    if(!Array.isArray(data.view.completion_runs)||data.view.completion_runs.some(run=>Object.keys(run).some(key=>!['player_label','run_number','seconds','deaths','completion_basis'].includes(key))))throw new Error('Invalid anonymous completion data');
    if(!data.view.completion||!data.view.checkpoint_intervals)throw new Error('Aggregate metrics missing');
    const map=getDashboardMap(data.selected_level,data.selected_map_version,data.selected_build);
    result.sources[environment]={build:data.selected_build,level:data.selected_level,events:data.view.event_count,runs:data.view.runs,
      completions:data.view.completes,deaths:data.view.deaths,intervals:data.view.checkpoint_intervals.length,checkpoint_times:data.view.checkpoint_intervals.map(item=>({from:item.from,to:item.to,mean_seconds:item.mean_seconds,samples:item.sample_count})),map_matched:!!map};
  });
  const releases=dashboardReleaseBuilds_();
  Object.keys(releases).forEach(build=>{
    releases[build].included_scenes.forEach(level=>{
      const data=getDashboardData({environment:'production',build:build,level:level});
      const map=getDashboardMap(level,data.selected_map_version||'legacy',build);
      if(!map)throw new Error('Missing release map: '+build+' '+level);
      result.historical_maps.push({build:build,level:level,map_version:map.map_version,events:data.view.event_count});
    });
  });
  console.log(JSON.stringify(result));return result;
}

// Base64 shards respect the byte limit even with non-ASCII labels. Evicted
// shards are a cache miss, never a partially returned dashboard.
function dashboardCacheKey_(key) {
  return 'dashboard-v16-gold-level3-entry-20261130-' + Utilities.base64EncodeWebSafe(Utilities.computeDigest(Utilities.DigestAlgorithm.SHA_256,key)).slice(0,40);
}
function dashboardCacheGet_(key) {
  const cache=CacheService.getScriptCache(), prefix=dashboardCacheKey_(key), index=cache.get(prefix);
  if (!index) return null;
  try {
    const info=JSON.parse(index), names=[];
    for(let i=0;i<info.count;i++) names.push(prefix+'-'+info.generation+'-'+i);
    const parts=cache.getAll(names);
    if (names.some(name=>!parts[name])) return null;
    const json=Utilities.newBlob(Utilities.base64DecodeWebSafe(names.map(name=>parts[name]).join(''))).getDataAsString('UTF-8');
    return JSON.parse(json);
  } catch(error) {return null;}
}
function dashboardCachePut_(key,value) {
  try {
    const cache=CacheService.getScriptCache(), prefix=dashboardCacheKey_(key);
    const encoded=Utilities.base64EncodeWebSafe(JSON.stringify(value),Utilities.Charset.UTF_8);
    const count=Math.ceil(encoded.length/60000), generation=Utilities.getUuid(), parts={};
    if(count>20) return;
    for(let i=0;i<count;i++) parts[prefix+'-'+generation+'-'+i]=encoded.slice(i*60000,(i+1)*60000);
    cache.putAll(parts,DASHBOARD_CACHE_SECONDS);
    cache.put(prefix,JSON.stringify({count:count,generation:generation}),DASHBOARD_CACHE_SECONDS);
  } catch(error) {console.warn('Dashboard cache skipped: '+error.message);}
}

// Read-only release acceptance: verifies actual source rows and all seven map bindings.
function verifyGold011Dashboard() {
  const result={backend_revision:ANALYTICS_BACKEND_REVISION,build:'gold-0.1.1',sources:{},maps:[]};
  ['production','test'].forEach(environment=>{
    const rows=readDashboardRows_(environment);
    const selected=rows.filter(row=>row.build_version===result.build);
    result.sources[environment]={events:selected.length,level_names:[...new Set(selected.map(row=>row.level_name).filter(Boolean))],
      latest_event:selected.map(row=>dashboardTimestamp_(row.server_timestamp)).sort().pop()||null};
  });
  dashboardReleaseBuilds_()[result.build].included_scenes.forEach(level=>{
    const data=getDashboardData({environment:'production',build:result.build,level:level});
    const map=getDashboardMap(level,data.selected_map_version,result.build);
    if(!map||!map.image_data_url||!map.image_data_url.startsWith('data:image/png;base64,'))
      throw new Error('Gold 0.1.1 map missing: '+level);
    result.maps.push({level:level,map_version:data.selected_map_version,resolved_map:map.map_version,
      width:map.width,height:map.height,events:data.view.event_count,deaths:data.view.deaths,
      runs:data.view.runs,completions:data.view.completes,timed_completions:data.view.completion.count,
      intervals:data.view.checkpoint_intervals.length,forms:Object.keys(data.view.form_durations)});
  });
  console.log(JSON.stringify(result));return result;
}

// A small read-only source check, independent of spreadsheet scans.
function verifyGold011Resources() {
  const files={};
  ['Dashboard','MapCatalog','MapCatalogGold010','MapCatalogGold011'].forEach(name=>{
    const content=HtmlService.createHtmlOutputFromFile(name).getContent();
    const bytes=Utilities.computeDigest(Utilities.DigestAlgorithm.SHA_256,content,Utilities.Charset.UTF_8);
    files[name]=bytes.map(value=>('0'+((value+256)%256).toString(16)).slice(-2)).join('');
    console.log(name+': '+files[name]);
  });
  return files;
}

// Read-only acceptance for the separately published X-MAGIC chapter.
// Does not emit test events or mutate either source Sheet.
function verifyXMagicDashboard() {
  const build='X-MAGIC',release=dashboardReleaseBuilds_()[build];
  const raw=readDashboardRows_('production').filter(row=>row.build_version===build);
  const results=release.included_scenes.map(level=>{
    const data=getDashboardData({environment:'production',build:build,level:level});
    const map=getDashboardMap(level,data.selected_map_version,build);
    if(!map||!map.image_data_url||!(map.max_x>map.min_x&&map.max_y>map.min_y))
      throw new Error('Missing X-MAGIC background: '+level);
    const result={level:level,map:map.map_version,events:data.view.event_count,
      deaths:data.view.deaths,collects_in_published_game:data.release_collects_level};
    console.log(JSON.stringify(result));return result;
  });
  console.log(JSON.stringify({revision:ANALYTICS_BACKEND_REVISION,build:build,
    source_events:raw.length,verified_layouts:results.length,
    chapter_game_update_required:release.included_scenes.filter(level=>release.tracked_scenes.indexOf(level)===-1)}));
  return {build:build,source_events:raw.length,maps:results};
}

// Read-only acceptance; no synthetic events are posted and source rows are not edited.
function verifyGoldLatestDashboard() {
  const result={backend_revision:ANALYTICS_BACKEND_REVISION,builds:[]};
  ['gold-0.1.1','gold-0.1.1-analytics.1','X-MAGIC'].forEach(build=>{
    const release=dashboardReleaseBuilds_()[build],scenes=[];
    release.included_scenes.forEach(level=>{
      const data=getDashboardData({build:build,level:level});
      const map=getDashboardMap(level,data.selected_map_version,build);
      if(!map)throw new Error('Missing map: '+build+' / '+level+' / '+data.selected_map_version);
      scenes.push({level:level,map_version:data.selected_map_version,events:data.view.event_count,deaths:data.view.deaths,
        collects_in_game:data.release_collects_level,image_loaded:!!map.image_data_url});
    });
    scenes.forEach(scene=>console.log(JSON.stringify(Object.assign({build:build},scene))));
    result.builds.push({build:build,scenes:scenes});
  });
  console.log('PASS: all 33 build/scene references resolved.');return result;
}

// Read-only checksums prove that large resource pastes were saved completely.
function verifyGoldLatestResources() {
  const names=['MapCatalog','MapCatalogXMagicCore','MapCatalogXMagicLevel3A','MapCatalogXMagicLevel3B',
    'MapCatalogGoldLatestCore','MapCatalogGoldLatest3A','MapCatalogGoldLatest3B'];
  const result=names.map(name=>{
    const text=HtmlService.createHtmlOutputFromFile(name).getContent();
    const maps=JSON.parse(text).maps;
    const hash=Utilities.computeDigest(Utilities.DigestAlgorithm.SHA_256,text,Utilities.Charset.UTF_8)
      .map(b=>('0'+((b+256)%256).toString(16)).slice(-2)).join('');
    return {resource:name,characters:text.length,sha256:hash,maps:maps.length};
  });
  result.forEach(item=>console.log(JSON.stringify(item)));return result;
}
