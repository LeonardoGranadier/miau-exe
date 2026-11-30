// Import settings for the wardrobe art (Resources/Outfit) and the preview poses on the main menu.
foreach (var path in UnityEditor.AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Game/Resources/Outfit" }))
{
    var p = UnityEditor.AssetDatabase.GUIDToAssetPath(path);
    var ti = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(p);
    ti.textureType = UnityEditor.TextureImporterType.Sprite;
    ti.spriteImportMode = UnityEditor.SpriteImportMode.Single;
    ti.spritePixelsPerUnit = 100;
    ti.mipmapEnabled = false;
    ti.alphaIsTransparency = true;
    ti.maxTextureSize = p.Contains("Room_") ? 2048 : 512;
    ti.SaveAndReimport();
}
var scenePath = "Assets/_Game/Scenes/MainMenu.unity";
var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath);
var menu = UnityEngine.Object.FindFirstObjectByType<ElGato.MainMenuDirector>();
var so = new UnityEditor.SerializedObject(menu);
var arr = so.FindProperty("wardrobePoses");
string[] poses = { "Idle", "Happy", "Victory", "Typing", "Money", "Angry" };
arr.arraySize = poses.Length;
for (int i = 0; i < poses.Length; i++)
    arr.GetArrayElementAtIndex(i).objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>($"Assets/_Game/Art/ElGato_{poses[i]}.png");
so.ApplyModifiedProperties();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
return $"ok {arr.arraySize} {arr.GetArrayElementAtIndex(0).objectReferenceValue}";
