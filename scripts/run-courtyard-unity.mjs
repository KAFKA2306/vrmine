import { spawnSync } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const mode = process.argv[2] ?? 'build';
const methods = {
  build: 'VRMine.Courtyard.Editor.RainFabricCourtyardBuilder.BuildAndVerifyBatch',
  verify: 'VRMine.Courtyard.Editor.RainFabricCourtyardBuilder.VerifyBatch',
};
const method = methods[mode];
if (!method) {
  throw new Error(`Unknown courtyard mode ${JSON.stringify(mode)}; expected one of: ${Object.keys(methods).join(', ')}`);
}

const projectRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const projectVersionPath = path.join(projectRoot, 'ProjectSettings', 'ProjectVersion.txt');
const projectVersion = fs.readFileSync(projectVersionPath, 'utf8').match(/^m_EditorVersion:\s*(.+)$/m)?.[1]?.trim();
if (projectVersion !== '2022.3.22f1') {
  throw new Error(`Courtyard requires Unity 2022.3.22f1; project declares ${projectVersion ?? 'UNKNOWN'}`);
}

let unityPath = process.env.UNITY_EXE;
if (!unityPath && process.platform === 'win32') {
  const programFiles = process.env.ProgramFiles ?? process.env.PROGRAMFILES ?? 'C:\\Program Files';
  const hubPath = path.join(programFiles, 'Unity', 'Hub', 'Editor', projectVersion, 'Editor', 'Unity.exe');
  if (fs.existsSync(hubPath)) unityPath = hubPath;
}
if (!unityPath || !fs.existsSync(unityPath)) {
  throw new Error(`Unity ${projectVersion} was not found. Set UNITY_EXE to the exact Unity executable path.`);
}

const evidenceDir = path.resolve(process.env.VRMINE_EVIDENCE_DIR ?? path.join(projectRoot, 'Library', 'VRMine'));
fs.mkdirSync(evidenceDir, { recursive: true });
const stamp = new Date().toISOString().replaceAll(':', '').replaceAll('-', '').replace(/\.\d{3}Z$/, 'Z');
const logPath = path.join(evidenceDir, `courtyard-${mode}-${stamp}.log`);

const run = spawnSync(unityPath, [
  '-batchmode',
  '-projectPath', projectRoot,
  '-executeMethod', method,
  '-logFile', logPath,
], { cwd: projectRoot, env: { ...process.env, UNITY_MCP_AUTOCONSENT: '1' }, stdio: 'inherit' });

if (run.error) throw run.error;
if (run.status !== 0) {
  throw new Error(`Courtyard Unity ${mode} failed with exit code ${run.status}. See ${logPath}`);
}
if (!fs.existsSync(logPath)) {
  throw new Error(`Courtyard Unity ${mode} returned success without producing its log. Expected ${logPath}`);
}
const logText = fs.readFileSync(logPath, 'utf8');
const successMarker = mode === 'build'
  ? 'RainFabricCourtyard batch build and verification PASS'
  : 'RainFabricCourtyard batch verification PASS';
if (!logText.includes(successMarker)) {
  throw new Error(`Courtyard Unity ${mode} returned success without the verification marker '${successMarker}'. See ${logPath}`);
}
const scenePath = path.join(projectRoot, 'Assets', 'KafkaMade', 'VRMine', 'Scenes', 'RainFabricCourtyard.unity');
if (mode === 'build' && !fs.existsSync(scenePath)) {
  throw new Error(`Courtyard Unity build logged success but did not create the expected scene: ${scenePath}`);
}
console.log(`PASS: Courtyard Unity ${mode} succeeded. Log: ${logPath}`);
