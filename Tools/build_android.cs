// Android APK for sideloading (debug signature): landscape both ways, all scenes; switches back to PC at the end.
UnityEditor.PlayerSettings.defaultInterfaceOrientation = UnityEditor.UIOrientation.AutoRotation;
UnityEditor.PlayerSettings.allowedAutorotateToLandscapeLeft = true;
UnityEditor.PlayerSettings.allowedAutorotateToLandscapeRight = true;
UnityEditor.PlayerSettings.allowedAutorotateToPortrait = false;
UnityEditor.PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
UnityEditor.EditorUserBuildSettings.buildAppBundle = false;
UnityEditor.EditorUserBuildSettings.androidBuildSystem = UnityEditor.AndroidBuildSystem.Gradle;
var scenes = new System.Collections.Generic.List<string>();
foreach (var s in UnityEditor.EditorBuildSettings.scenes) if (s.enabled) scenes.Add(s.path);
System.IO.Directory.CreateDirectory("Builds");
var opts = new UnityEditor.BuildPlayerOptions { scenes = scenes.ToArray(), locationPathName = "Builds/MIAU_EXE.apk", target = UnityEditor.BuildTarget.Android, targetGroup = UnityEditor.BuildTargetGroup.Android, options = UnityEditor.BuildOptions.None };
var report = UnityEditor.BuildPipeline.BuildPlayer(opts);
var sm = report.summary;
string errs = "";
foreach (var st in report.steps) foreach (var m in st.messages) if (m.type == UnityEngine.LogType.Error && errs.Length < 600) errs += m.content.Split('\n')[0] + " | ";
UnityEditor.EditorUserBuildSettings.SwitchActiveBuildTarget(UnityEditor.BuildTargetGroup.Standalone, UnityEditor.BuildTarget.StandaloneLinux64);
return $"{sm.result} · {sm.totalSize / 1048576f:0.0} MB · {sm.totalTime.TotalMinutes:0.0} min · erros {sm.totalErrors} {errs}";
