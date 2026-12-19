import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import process from 'node:process';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const specRel = 'config/world-design/generated/rain-fabric-courtyard-v0.json';
const schemaRel = 'config/world-design/world-design-spec.schema.json';
const courtyardCodeDir = path.join(root, 'Assets', 'KafkaMade', 'VRMine', 'Courtyard');

const SDK310_FORBIDDEN_PATTERNS = [
  { id: 'VRCPhysBone', regex: /\bVRCPhysBone\b/ },
  { id: 'VRCContactReceiver', regex: /\bVRCContactReceiver\b/ },
  { id: 'VRCContactSender', regex: /\bVRCContactSender\b/ },
  { id: 'OnPhysBoneGrabbed', regex: /\bOnPhysBoneGrabbed\b/ },
  { id: 'OnContactEnter', regex: /\bOnContactEnter\b/ },
  { id: 'VRCTween', regex: /\bVRCTween\b/ },
  { id: 'WorldQualitySettings', regex: /\bWorldQualitySettings\b/ },
  { id: 'VRCBillboard', regex: /\bVRCBillboard\b/ },
  { id: 'VRCVelocityTracker', regex: /\bVRCVelocityTracker\b/ },
  { id: 'VRCPlacementZone', regex: /\bVRCPlacementZone\b/ },
  { id: 'UnityEngine.Cloth', regex: /\b(?:UnityEngine\.)?Cloth\b/ },
  { id: 'EventTiming.FixedUpdate', regex: /\bEventTiming\.FixedUpdate\b/ },
  { id: 'EventTiming.PostLateUpdate', regex: /\bEventTiming\.PostLateUpdate\b/ },
  { id: 'AutoHold.AutoDetect', regex: /\bAutoHold\.AutoDetect\b/ },
];

const UDON_ALLOWED_PUBLIC_LIFECYCLE = new Set([
  'Interact',
  'OnPickup',
  'OnDrop',
  'OnPickupUseDown',
  'OnPickupUseUp',
  'OnDeserialization',
  'OnPreSerialization',
  'OnPostSerialization',
  'OnOwnershipTransferred',
  'OnOwnershipRequest',
  'OnPlayerJoined',
  'OnPlayerLeft',
  'OnPlayerTriggerEnter',
  'OnPlayerTriggerExit',
]);

export function scanUdonSourceForSdk39Violations(sourceText, fileLabel = '<memory>') {
  const violations = [];
  for (const rule of SDK310_FORBIDDEN_PATTERNS) {
    if (rule.regex.test(sourceText)) {
      violations.push(`${fileLabel}: forbidden SDK 3.10+/Quest-incompatible API '${rule.id}'`);
    }
  }

  // Enforce Udon network surface hygiene on UdonSharpBehaviour files:
  // public methods without [NetworkCallable] or override lifecycle must start with '_'
  if (/\bUdonSharpBehaviour\b/.test(sourceText)) {
    const lines = sourceText.split(/\r?\n/);
    for (let i = 0; i < lines.length; i += 1) {
      const m = lines[i].match(/^\s*public\s+(?:(override)\s+)?(?:void|bool|int|float|byte|string)\s+([A-Za-z0-9_]+)\s*\(/);
      if (!m) continue;
      const isOverride = Boolean(m[1]);
      const name = m[2];
      if (isOverride && UDON_ALLOWED_PUBLIC_LIFECYCLE.has(name)) continue;
      const prevLine = i > 0 ? lines[i - 1] : '';
      if (/\[NetworkCallable\b/.test(prevLine)) continue;
      if (!name.startsWith('_')) {
        violations.push(`${fileLabel}:${i + 1}: public Udon method '${name}' must start with '_' or be marked [NetworkCallable]`);
      }
    }
  }
  return violations;
}

export function scanQuestShaderForViolations(shaderText, fileLabel = '<memory>') {
  const violations = [];
  if (/\bGrabPass\b/.test(shaderText)) {
    violations.push(`${fileLabel}: GrabPass is forbidden on Quest-first shaders`);
  }
  if (/\b_CameraDepthTexture\b/.test(shaderText)) {
    violations.push(`${fileLabel}: _CameraDepthTexture is forbidden on Quest-first shaders`);
  }
  if (!/\bUNITY_VERTEX_OUTPUT_STEREO\b/.test(shaderText)) {
    violations.push(`${fileLabel}: missing UNITY_VERTEX_OUTPUT_STEREO for Single-Pass Instanced VR`);
  }
  return violations;
}

export function validateCourtyardSpec(spec, schema) {
  const errors = [];
  if (!spec || typeof spec !== 'object') {
    return ['spec is missing or not an object'];
  }
  for (const key of schema.required || []) {
    if (!(key in spec)) errors.push(`missing required top-level key: ${key}`);
  }
  if (spec.meta?.platform_target !== 'CROSS_PLATFORM_QUEST') {
    errors.push(`platform_target must be CROSS_PLATFORM_QUEST, got ${spec.meta?.platform_target}`);
  }
  if (spec.meta?.zero_text_discovery !== true) {
    errors.push('meta.zero_text_discovery must be true');
  }
  if (typeof spec.meta?.first_touch_target_sec !== 'number' || spec.meta.first_touch_target_sec > 10) {
    errors.push('meta.first_touch_target_sec must be <= 10');
  }
  if (spec.media_governance?.text_signage_count !== 0) {
    errors.push('media_governance.text_signage_count must be 0');
  }
  if (spec.runtime_budget?.realtime_light_count !== 0) {
    errors.push('runtime_budget.realtime_light_count must be 0');
  }
  if (spec.runtime_budget?.post_processing_on_quest !== false) {
    errors.push('runtime_budget.post_processing_on_quest must be false');
  }
  if (typeof spec.runtime_budget?.max_size_quest_mb !== 'number' || spec.runtime_budget.max_size_quest_mb > 28) {
    errors.push('runtime_budget.max_size_quest_mb must be <= 28');
  }
  if (typeof spec.runtime_budget?.max_triangles_quest !== 'number' || spec.runtime_budget.max_triangles_quest > 60000) {
    errors.push('runtime_budget.max_triangles_quest must be <= 60000');
  }
  if (typeof spec.runtime_budget?.max_draw_calls_quest !== 'number' || spec.runtime_budget.max_draw_calls_quest > 80) {
    errors.push('runtime_budget.max_draw_calls_quest must be <= 80');
  }
  if (typeof spec.runtime_budget?.max_materials_quest !== 'number' || spec.runtime_budget.max_materials_quest > 15) {
    errors.push('runtime_budget.max_materials_quest must be <= 15');
  }
  if (typeof spec.runtime_budget?.max_concurrent_audio_voices !== 'number' || spec.runtime_budget.max_concurrent_audio_voices > 8) {
    errors.push('runtime_budget.max_concurrent_audio_voices must be <= 8');
  }
  if (typeof spec.runtime_budget?.max_manual_sync_bytes !== 'number' || spec.runtime_budget.max_manual_sync_bytes > 40) {
    errors.push('runtime_budget.max_manual_sync_bytes must be <= 40');
  }
  if ((spec.spatial_geometry?.corridor_clearance_m ?? 0) < 1.0) {
    errors.push('DRC-01 violated: corridor_clearance_m must be >= 1.0');
  }
  if ((spec.retreat_protocol?.visual_shield_angle_deg ?? 0) < 90) {
    errors.push('DRC-02 violated: visual_shield_angle_deg must be >= 90');
  }
  if ((spec.retreat_protocol?.acoustic_attenuation_db ?? 0) > -12) {
    errors.push('DRC-02 violated: acoustic_attenuation_db must be <= -12');
  }
  if ((spec.runtime_budget?.background_max_distance_m ?? Infinity) > 150) {
    errors.push('DRC-05 violated: background_max_distance_m must be <= 150');
  }
  if (!Array.isArray(spec.tactile_toys) || spec.tactile_toys.length !== 4) {
    errors.push('tactile_toys must define exactly 4 core toys');
  } else {
    const totalManualBytes = spec.tactile_toys.reduce((sum, toy) => sum + (Number(toy.sync_bytes) || 0), 0);
    if (totalManualBytes > spec.runtime_budget.max_manual_sync_bytes) {
      errors.push(`sum of tactile_toys sync_bytes (${totalManualBytes}) exceeds budget (${spec.runtime_budget.max_manual_sync_bytes})`);
    }
  }
  if (!Array.isArray(spec.benchmarks) || spec.benchmarks.length < 5) {
    errors.push('benchmarks must define at least 5 acceptance cases (BM-01..BM-05)');
  } else {
    const benchmarksById = new Map();
    for (const bm of spec.benchmarks) {
      if (!bm.id || !bm.player_action || !bm.visible_state_change || !bm.metrics || !bm.required_evidence?.length) {
        errors.push(`incomplete benchmark definition: ${bm.id ?? '(unnamed)'}`);
      }
      if (bm.id && benchmarksById.has(bm.id)) errors.push(`duplicate benchmark id: ${bm.id}`);
      if (bm.id) benchmarksById.set(bm.id, bm);
    }

    const acceptance = {
      'BM-01': {
        metrics: { time_to_first_tactile_response_sec_max: ['max', 10], local_feedback_latency_ms_max: ['max', 50], text_signage_count_exact: ['exact', 0] },
        evidence: ['pc_client_capture', 'quest_client_capture'],
      },
      'BM-02': {
        metrics: { max_anchor_deviation_m_max: ['max', 0.95], return_to_rest_sec_max: ['max', 2], residual_offset_m_max: ['max', 0.02], stone_respawn_sec_max: ['max', 1] },
        evidence: ['clientsim_log', 'pc_client_capture', 'quest_client_capture'],
      },
      'BM-03': {
        metrics: { sync_convergence_ms_max: ['max', 500], late_join_state_mismatch_exact: ['exact', 0], late_join_phantom_sfx_exact: ['exact', 0], manual_payload_bytes_max: ['max', 40] },
        evidence: ['two_plus_one_client_log', 'two_plus_one_client_capture'],
      },
      'BM-04': {
        metrics: { quest_bundle_size_mb_max: ['max', 28], total_triangles_max: ['max', 60000], draw_calls_max: ['max', 80], realtime_lights_exact: ['exact', 0], quest_fps_avg_min: ['min', 72], quest_frame_time_p95_ms_max: ['max', 14.5] },
        evidence: ['courtyard_measure_quest_json', 'quest_perf_capture'],
      },
      'BM-05': {
        metrics: { compile_errors_exact: ['exact', 0], missing_refs_exact: ['exact', 0], sdk_blocking_validations_exact: ['exact', 0], sdk_310_only_api_hits_exact: ['exact', 0], bare_audio_sources_exact: ['exact', 0] },
        evidence: ['task_check_log', 'unity_sdk_verify_json'],
      },
    };

    for (const [id, requirements] of Object.entries(acceptance)) {
      const benchmark = benchmarksById.get(id);
      if (!benchmark) {
        errors.push(`missing required benchmark: ${id}`);
        continue;
      }
      for (const [metric, [comparison, limit]] of Object.entries(requirements.metrics)) {
        const actual = benchmark.metrics?.[metric];
        const satisfies = typeof actual === 'number' && (comparison === 'max' ? actual <= limit : comparison === 'min' ? actual >= limit : actual === limit);
        if (!satisfies) errors.push(`${id}.metrics.${metric} must satisfy ${comparison} ${limit}`);
      }
      for (const evidence of requirements.evidence) {
        if (!benchmark.required_evidence?.includes(evidence)) errors.push(`${id}.required_evidence must include ${evidence}`);
      }
    }
  }
  return errors;
}

function runScorerSelfCheck(validSpec, schema) {
  assert.deepEqual(validateCourtyardSpec(validSpec, schema), [], 'self-check: known-good spec must pass');
  assert.deepEqual(
    scanUdonSourceForSdk39Violations('public class Ok : UdonSharpBehaviour {\n  public void _OnLocalTouch() {}\n}', 'good.cs'),
    [],
    'self-check: clean SDK 3.9.0 Udon source must pass',
  );
  assert.deepEqual(
    scanUdonSourceForSdk39Violations('public class Retreat : UdonSharpBehaviour {\n  public override void OnPlayerTriggerEnter(VRCPlayerApi player) {}\n}', 'retreat.cs'),
    [],
    'self-check: allowed player trigger lifecycle must pass',
  );
  assert.deepEqual(
    scanQuestShaderForViolations('struct v2f { UNITY_VERTEX_OUTPUT_STEREO };', 'good.shader'),
    [],
    'self-check: clean Quest stereo shader must pass',
  );

  const badRealtime = structuredClone(validSpec);
  badRealtime.runtime_budget.realtime_light_count = 1;
  assert.ok(validateCourtyardSpec(badRealtime, schema).length > 0, 'self-check: realtime light defect must fail');

  const overBudget = structuredClone(validSpec);
  overBudget.runtime_budget.max_draw_calls_quest = 81;
  assert.ok(validateCourtyardSpec(overBudget, schema).some((error) => error.includes('max_draw_calls_quest')), 'self-check: Quest draw-call budget defect must fail');

  const weakQuestPerformance = structuredClone(validSpec);
  weakQuestPerformance.benchmarks.find((benchmark) => benchmark.id === 'BM-04').metrics.quest_fps_avg_min = 71;
  assert.ok(validateCourtyardSpec(weakQuestPerformance, schema).some((error) => error.includes('quest_fps_avg_min')), 'self-check: Quest FPS acceptance defect must fail');

  const missingLateJoinEvidence = structuredClone(validSpec);
  missingLateJoinEvidence.benchmarks.find((benchmark) => benchmark.id === 'BM-03').required_evidence = ['two_plus_one_client_log'];
  assert.ok(validateCourtyardSpec(missingLateJoinEvidence, schema).some((error) => error.includes('two_plus_one_client_capture')), 'self-check: incomplete late-join evidence must fail');

  const badSdkSource = 'public class Bad : UdonSharpBehaviour {\n  VRCPhysBone bone;\n  public void UnsafeOpen() { VRCTween.Move(); }\n}';
  const sdkHits = scanUdonSourceForSdk39Violations(badSdkSource, 'defect.cs');
  assert.equal(sdkHits.length, 3, 'self-check: defect must flag VRCPhysBone, VRCTween, and unprefixed public method');

  const badShader = 'Shader "Bad" { SubShader { GrabPass {} Pass { sampler2D _CameraDepthTexture; } } }';
  assert.equal(scanQuestShaderForViolations(badShader, 'bad.shader').length, 3, 'self-check: bad shader must flag GrabPass, depth, and missing stereo');

  const missingEvidence = structuredClone(validSpec);
  missingEvidence.benchmarks[0].required_evidence = [];
  assert.ok(validateCourtyardSpec(missingEvidence, schema).length > 0, 'self-check: missing evidence must fail');
}

function collectFiles(dir, ext) {
  if (!fs.existsSync(dir)) return [];
  const out = [];
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    const full = path.join(dir, entry.name);
    if (entry.isDirectory()) out.push(...collectFiles(full, ext));
    else if (entry.name.endsWith(ext)) out.push(full);
  }
  return out;
}

function main() {
  const spec = JSON.parse(fs.readFileSync(path.join(root, specRel), 'utf8'));
  const schema = JSON.parse(fs.readFileSync(path.join(root, schemaRel), 'utf8'));

  runScorerSelfCheck(spec, schema);

  const specErrors = validateCourtyardSpec(spec, schema);
  if (specErrors.length > 0) {
    throw new Error(`Courtyard spec FAIL:\n- ${specErrors.join('\n- ')}`);
  }

  const csFiles = collectFiles(courtyardCodeDir, '.cs');
  const shaderFiles = collectFiles(courtyardCodeDir, '.shader');
  const codeViolations = [];
  for (const file of csFiles) {
    const rel = path.relative(root, file).replaceAll('\\', '/');
    codeViolations.push(...scanUdonSourceForSdk39Violations(fs.readFileSync(file, 'utf8'), rel));
  }
  for (const file of shaderFiles) {
    const rel = path.relative(root, file).replaceAll('\\', '/');
    codeViolations.push(...scanQuestShaderForViolations(fs.readFileSync(file, 'utf8'), rel));
  }
  if (codeViolations.length > 0) {
    throw new Error(`Courtyard SDK 3.9.0 / Quest static gate FAIL:\n- ${codeViolations.join('\n- ')}`);
  }

  console.log(JSON.stringify({
    status: 'PASS',
    spec: specRel,
    world_id: spec.meta.world_id,
    theme_name: spec.meta.theme_name,
    platform_target: spec.meta.platform_target,
    tactile_toys: spec.tactile_toys.length,
    benchmarks: spec.benchmarks.length,
    scanned_cs_files: csFiles.length,
    scanned_shader_files: shaderFiles.length,
    sdk310_forbidden_hits: 0,
    scorer_self_check: 'PASS',
  }, null, 2));
}

try {
  main();
} catch (err) {
  console.error(err.message);
  process.exitCode = 1;
}
