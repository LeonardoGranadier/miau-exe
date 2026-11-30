// Import settings for the extra-mode art: menu icons, tower rooms, mode openings and collectibles (all sprites).
UnityEditor.AssetDatabase.Refresh();
int n = 0;
foreach (var folder in new[] { "Assets/_Game/Resources/Icons", "Assets/_Game/Resources/Modes", "Assets/_Game/Resources/Outfit" })
foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
{
    var p = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
    var ti = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(p);
    ti.textureType = UnityEditor.TextureImporterType.Sprite;
    ti.spriteImportMode = UnityEditor.SpriteImportMode.Single;
    ti.spritePixelsPerUnit = 100;
    ti.mipmapEnabled = false;
    ti.alphaIsTransparency = true;
    bool big = p.Contains("/Room_") || p.Contains("/Open_");
    ti.maxTextureSize = big ? 2048 : p.Contains("/Icons/") ? 256 : 512;
    ti.SaveAndReimport();
    n++;
}
return $"imported {n}";
