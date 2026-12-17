using UnityEngine;
using UnityEngine.UI;
using ZarDuello.Core;

namespace ZarDuello.Game
{
    /// <summary>
    /// Kahramanların görsel bilgileri. Portre görselleri henüz yok: şimdilik her kahramanın
    /// kendi renginde, baş harfleri yazan yer tutucu kullanılır.
    /// </summary>
    public static class HeroVisuals
    {
        public static Color Color(HeroDef hero)
        {
            switch (hero?.Id)
            {
                case "kizil_akinci": return new Color(0.62f, 0.16f, 0.14f);
                case "col_tuccari": return new Color(0.72f, 0.55f, 0.25f);
                case "bataklik_cadisi": return new Color(0.22f, 0.45f, 0.24f);
                default: return new Color(0.2f, 0.32f, 0.55f); // bilinmeyen kahraman
            }
        }

        /// <summary>Kahramanın zar atlası: kendi zarı varsa onun, yoksa ortak 6 yüzlü zar.</summary>
        public static Texture DiceAtlas(GameAssets a, HeroDef hero)
        {
            if (hero?.Dice != null && hero.Id == "kizil_akinci" && a.diceAtlasKizilAkinci != null) return a.diceAtlasKizilAkinci;
            if (hero?.Dice != null && hero.Id == "bataklik_cadisi" && a.diceAtlasBataklikCadisi != null) return a.diceAtlasBataklikCadisi;
            if (hero?.Dice != null && hero.Id == "col_tuccari" && a.diceAtlasColTuccari != null) return a.diceAtlasColTuccari;
            return a.diceAtlas;
        }

        /// <summary>Oyuncunun masa yarısına serilen kahraman zemini (yoksa null: yeşil keçe kalır).</summary>
        public static Texture2D Zone(GameAssets a, HeroDef hero)
        {
            switch (hero?.Id)
            {
                case "bataklik_cadisi": return a.zoneBuyucu;
                case "kizil_akinci": return a.zoneKizilAkinci;
                case "col_tuccari": return a.zoneColTuccari;
                default: return null;
            }
        }

        /// <summary>Oyuncu panosunda yetenek kutularının arkasına serilen kahraman görseli (yoksa null).</summary>
        public static Texture2D BoardArt(GameAssets a, HeroDef hero)
        {
            switch (hero?.Id)
            {
                case "bataklik_cadisi": return a.boardArtKaraBuyucu;
                case "kizil_akinci": return a.boardArtAdaletSovalyesi;
                case "col_tuccari": return a.boardArtColTuccari;
                default: return null;
            }
        }

        /// <summary>Görselli panoda cam kutuların dolgu tonu: kahramanın görseline uyan koyu, saydam renk.</summary>
        public static Color GlassTint(HeroDef hero)
        {
            switch (hero?.Id)
            {
                // Adalet Şövalyesi görseli daha parlak (şimşek, gümüş zırh): biraz daha koyu, kırmızı ton.
                case "kizil_akinci": return new Color(0.16f, 0.03f, 0.04f, 0.30f);
                // Çöl Tüccarı: sıcak, koyu kum/kahverengi (görselde parlak kum girdapları var).
                case "col_tuccari": return new Color(0.16f, 0.11f, 0.05f, 0.28f);
                default: return new Color(0.08f, 0.06f, 0.14f, 0.22f); // koyu mor (Kara Büyücü)
            }
        }

        /// <summary>Yer tutucu portrede görünen baş harfler (ör. "SB").</summary>
        public static string Initials(HeroDef hero)
        {
            if (hero == null) return "?";
            string s = "";
            foreach (var word in hero.Name.Split(' ')) if (word.Length > 0) s += char.ToUpperInvariant(word[0]);
            return s;
        }

        /// <summary>Renkli yer tutucu portre (dolgu + baş harfler).</summary>
        public static RectTransform Portrait(Transform parent, HeroDef hero, int fontSize)
        {
            var bg = Ui.Image("Portre", parent, Color(hero));
            bg.raycastTarget = false;
            var frame = bg.gameObject.AddComponent<Outline>();
            frame.effectColor = Ui.Gold;
            frame.effectDistance = new Vector2(3, -3);
            var t = Ui.Text("Baş Harfler", bg.transform, Initials(hero), fontSize, new UnityEngine.Color(1, 1, 1, 0.85f),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            t.rectTransform.Stretch();
            return bg.rectTransform;
        }
    }
}
