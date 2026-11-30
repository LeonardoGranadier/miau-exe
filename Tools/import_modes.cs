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
    if (p.Contains("/Prop_Robot_"))
    {
        // Same canvas and pivot as Guard_0..5 (bottom), so the painted robots stand on the floor like the classic guard.
        var g = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath("Assets/_Game/Art/Guard_0.png");
        var gs = new UnityEditor.TextureImporterSettings(); g.ReadTextureSettings(gs);
        var ts = new UnityEditor.TextureImporterSettings(); ti.ReadTextureSettings(ts);
        ts.spriteAlignment = gs.spriteAlignment; ts.spritePivot = gs.spritePivot; ts.spritePixelsPerUnit = gs.spritePixelsPerUnit;
        ti.SetTextureSettings(ts);
    }
    ti.SaveAndReimport();
    n++;
}
return $"imported {n}";
