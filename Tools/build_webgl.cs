// WebGL build for itch.io: gzip with decompression fallback (works on any static host), all scenes in build order.
UnityEditor.PlayerSettings.WebGL.compressionFormat = UnityEditor.WebGLCompressionFormat.Gzip;
UnityEditor.PlayerSettings.WebGL.decompressionFallback = true;
UnityEditor.PlayerSettings.WebGL.dataCaching = true;
UnityEditor.PlayerSettings.WebGL.template = "APPLICATION:Default";
UnityEditor.PlayerSettings.defaultWebScreenWidth = 1280;
UnityEditor.PlayerSettings.defaultWebScreenHeight = 720;
UnityEditor.PlayerSettings.runInBackground = false;
var scenes = new System.Collections.Generic.List<string>();
foreach (var s in UnityEditor.EditorBuildSettings.scenes) if (s.enabled) scenes.Add(s.path);
var opts = new UnityEditor.BuildPlayerOptions { scenes = scenes.ToArray(), locationPathName = "Builds/WebGL", target = UnityEditor.BuildTarget.WebGL, options = UnityEditor.BuildOptions.None };
var report = UnityEditor.BuildPipeline.BuildPlayer(opts);
var sm = report.summary;
// Back to the PC platform so the Editor keeps full-quality textures (the web build uses smaller ones).
UnityEditor.EditorUserBuildSettings.SwitchActiveBuildTarget(UnityEditor.BuildTargetGroup.Standalone, UnityEditor.BuildTarget.StandaloneLinux64);
return $"{sm.result} · {sm.totalSize / 1048576f:0.0} MB · {sm.totalTime.TotalMinutes:0.0} min · erros {sm.totalErrors} · cenas {scenes.Count}";
