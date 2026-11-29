UnityEditor.AssetDatabase.Refresh();
int n = 0;
foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Game/Resources/Regions" })) {
  var p = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
  var ti = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(p);
  ti.textureType = UnityEditor.TextureImporterType.Sprite; ti.spriteImportMode = UnityEditor.SpriteImportMode.Single;
  ti.mipmapEnabled = false; ti.alphaIsTransparency = true; ti.maxTextureSize = 2048; ti.spritePixelsPerUnit = 100;
  ti.textureCompression = UnityEditor.TextureImporterCompression.CompressedHQ;
  var ps = ti.GetPlatformTextureSettings("WebGL"); ps.overridden = true; ps.maxTextureSize = 1024; ps.format = UnityEditor.TextureImporterFormat.Automatic; ps.textureCompression = UnityEditor.TextureImporterCompression.CompressedHQ; ti.SetPlatformTextureSettings(ps);
  ti.SaveAndReimport(); n++;
}
return "imported " + n;
