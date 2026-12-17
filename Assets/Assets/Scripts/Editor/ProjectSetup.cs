using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using ZarDuello.Game;

namespace ZarDuello.EditorTools
{
    /// <summary>
    /// Malzemeleri, GameAssets'i ve sahneleri mevcut asset'lerden yeniden kurar.
    /// Menü: ZarDuello > Asset ve Sahneleri Kur
    /// </summary>
    public static class ProjectSetup
    {
        private const string Root = "Assets/Assets";
        private const string Art = Root + "/Art";
        private const string MatDir = Root + "/Materials";
        private const string DataDir = Root + "/Data";
        private const string SceneDir = Root + "/Scenes";
        public const string GameScene = SceneDir + "/Oyun.unity";
        public const string MenuScene = SceneDir + "/AnaMenu.unity";

        [MenuItem("ZarDuello/Asset ve Sahneleri Kur")]
        public static void SetupAll()
        {
            var assets = SetupAssets();
            CreateScene(GameScene, "GameBootstrap", assets);
            CreateScene(MenuScene, "MainMenuBootstrap", assets);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuScene, true),
                new EditorBuildSettingsScene(GameScene, true)
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[ZarDuello] Asset'ler ve sahneler kuruldu.");
        }

        public static GameAssets SetupAssets()
        {
            ConfigureTexture($"{Art}/Dice/dice_face_atlas.png", TextureWrapMode.Clamp);
            ConfigureTexture($"{Art}/Board/table_felt.png", TextureWrapMode.Repeat);
            ConfigureTexture($"{Art}/Board/table_wood_edge.png", TextureWrapMode.Repeat);
            ConfigureTexture($"{Art}/Board/player_board.png", TextureWrapMode.Clamp);
            ConfigureTexture($"{Art}/Board/board_art_kara_buyucu.png", TextureWrapMode.Clamp);
            ConfigureTexture($"{Art}/Board/board_art_adalet_sovalyesi.png", TextureWrapMode.Clamp);
            ConfigureTexture($"{Art}/Board/board_art_col_tuccari.png", TextureWrapMode.Clamp);
            ConfigureTexture($"{Art}/Cards/card_back.png", TextureWrapMode.Clamp);

            var assets = LoadOrCreate<GameAssets>($"{DataDir}/GameAssets.asset");
            assets.diceMaterial = MakeMaterial("Zar", Tex("Dice/dice_face_atlas.png"), Vector2.one, 0.45f, false);
            assets.feltMaterial = MakeMaterial("MasaKecesi", Tex("Board/table_felt.png"), new Vector2(6, 4), 0.05f, false);
            assets.woodMaterial = MakeMaterial("Ahsap", Tex("Board/table_wood_edge.png"), new Vector2(4, 1), 0.3f, false);

            assets.cardBack = Tex("Cards/card_back.png");
            assets.frameAttack = Tex("Cards/card_frame_attack.png");
            assets.frameDefense = Tex("Cards/card_frame_defense.png");
            assets.frameUtility = Tex("Cards/card_frame_utility.png");
            assets.frameWhite = Tex("Cards/card_frame_white.png");
            assets.iconPoison = Tex("Icons/icon_drop.png");
            assets.iconStun = Tex("Icons/icon_spiral.png");
            assets.iconShield = Tex("Icons/icon_shield.png");
            assets.iconEnergy = Tex("Icons/icon_gem.png");
            assets.iconFullscreen = Tex("Icons/icon_fullscreen.png");
            assets.iconSoundOn = Tex("Icons/icon_sound_on.png");
            assets.iconSoundOff = Tex("Icons/icon_sound_off.png");
            assets.tokenKoruma = Tex("Icons/token_koruma.png");
            assets.tokenAtes = Tex("Icons/token_ates.png");
            assets.tokenBuyuCemberi = Tex("Icons/token_buyu_cemberi.png");
            assets.tokenKervan = Tex("Icons/token_kervan.png");
            assets.tokenSu = Tex("Icons/token_su.png");
            assets.tokenKasirga = Tex("Icons/token_kasirga.png");
            assets.menuFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Assets/Art/Fonts/ZarGotik-Regular.ttf");
            assets.menuPanel = Tex("UI/menu_panel.png");
            assets.menuButton = Tex("UI/menu_button.png");
            assets.menuOrnament = Tex("UI/menu_ornament.png");
            assets.menuTip = Tex("UI/menu_tip.png");
            assets.gamePanel = Tex("UI/game_panel.png");
            assets.gameButton = Tex("UI/game_button.png");
            assets.gameBanner = Tex("UI/game_banner.png");
            assets.zoneBuyucu = Tex("Board/zone_buyucu.png");
            assets.zoneKizilAkinci = Tex("Board/zone_kizil_akinci.png");
            assets.zoneColTuccari = Tex("Board/zone_col_tuccari.png");
            assets.boardArtKaraBuyucu = Tex("Board/board_art_kara_buyucu.png");
            assets.boardArtAdaletSovalyesi = Tex("Board/board_art_adalet_sovalyesi.png");
            assets.boardArtColTuccari = Tex("Board/board_art_col_tuccari.png");
            assets.iconSword = Tex("Icons/icon_sword.png");
            assets.iconStar = Tex("Icons/icon_star.png");
            assets.playerBoard = Tex("Board/player_board.png");
            assets.diceAtlas = Tex("Dice/dice_face_atlas.png");
            assets.diceAtlasKizilAkinci = Tex("Dice/dice_atlas_kizil_akinci.png");
            assets.diceAtlasBataklikCadisi = Tex("Dice/dice_atlas_bataklik_cadisi.png");
            assets.diceAtlasColTuccari = Tex("Dice/dice_atlas_col_tuccari.png");

            assets.diceThrow = Clips("dieThrow");
            assets.cardPlace = Clips("cardPlace");
            assets.cardSlide = Clips("cardSlide");
            assets.chips = Clips("chipsCollide");

            AssignGeneratedAudio(assets);
            EditorUtility.SetDirty(assets);
            AssetDatabase.SaveAssets();
            return assets;
        }

        /// <summary>Tools~/gen_audio.py ile üretilen sesleri ve müzikleri bağlar.</summary>
        public static void AssignGeneratedAudio(GameAssets a)
        {
            AudioClip C(string rel) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/Audio/{rel}");
            a.musicMenu = C("Music/music_menu.wav");
            a.musicMatch = C("Music/music_match.wav");
            a.sfxClick = C("SFX/ui_click.wav");
            a.sfxTurnAlert = C("SFX/turn_alert.wav");
            a.sfxWin = C("SFX/match_win.wav");
            a.sfxLose = C("SFX/match_lose.wav");
            a.sfxHit = C("SFX/hit.wav");
            a.sfxHitBig = C("SFX/hit_big.wav");
            a.sfxHeal = C("SFX/heal.wav");
            a.sfxAbility = C("SFX/ability.wav");
            a.sfxTokenGain = C("SFX/token_gain.wav");
            a.sfxTokenSpend = C("SFX/token_spend.wav");
        }

        private static Texture2D Tex(string rel) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Art}/{rel}");

        private static AudioClip[] Clips(string prefix)
        {
            var list = new List<AudioClip>();
            foreach (var guid in AssetDatabase.FindAssets($"{prefix} t:AudioClip", new[] { Root + "/Audio/SFX" }))
                list.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid)));
            return list.OrderBy(c => c.name).ToArray();
        }

        private static void ConfigureTexture(string path, TextureWrapMode wrap)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;
            bool dirty = false;
            if (imp.wrapMode != wrap) { imp.wrapMode = wrap; dirty = true; }
            if (imp.mipmapEnabled == false) { imp.mipmapEnabled = true; dirty = true; }
            if (imp.anisoLevel < 4) { imp.anisoLevel = 4; dirty = true; }
            if (dirty) imp.SaveAndReimport();
        }

        private static Material MakeMaterial(string name, Texture2D tex, Vector2 tiling, float smoothness, bool emission)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetTexture("_BaseMap", tex);
            mat.SetTextureScale("_BaseMap", tiling);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", smoothness);
            if (emission)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        private static void CreateScene(string path, string bootstrapType, GameAssets assets)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Yeni sahne açılınca bellekteki referans boşalabiliyor; asset'i diskten yeniden yükle.
            assets = AssetDatabase.LoadAssetAtPath<GameAssets>($"{DataDir}/GameAssets.asset");
            var type = typeof(GameAssets).Assembly.GetType("ZarDuello.Game." + bootstrapType);
            var go = new GameObject("Bootstrap");
            if (type != null)
            {
                var comp = go.AddComponent(type);
                var so = new SerializedObject(comp);
                var prop = so.FindProperty("assets");
                if (prop != null) { prop.objectReferenceValue = assets; so.ApplyModifiedPropertiesWithoutUndo(); }
            }
            else Debug.LogWarning($"[ZarDuello] {bootstrapType} bulunamadı, sahne boş bootstrap ile kaydedildi.");

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.52f, 0.5f);
            RenderSettings.ambientEquatorColor = new Color(0.35f, 0.32f, 0.3f);
            RenderSettings.ambientGroundColor = new Color(0.15f, 0.13f, 0.12f);
            EditorSceneManager.SaveScene(scene, path);
        }
    }
}
