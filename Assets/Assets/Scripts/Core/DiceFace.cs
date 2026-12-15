namespace ZarDuello.Core
{
    /// <summary>Zar yüzleri. Sayısal değer seri (straight) hesabında kullanılır.</summary>
    public enum DiceFace
    {
        Kilic = 1,
        Kalkan = 2,
        Kalp = 3,
        Yildiz = 4,
        Simsek = 5,
        Kurukafa = 6
    }

    public static class DiceFaceInfo
    {
        public static string Name(DiceFace face)
        {
            switch (face)
            {
                case DiceFace.Kilic: return "Kılıç";
                case DiceFace.Kalkan: return "Kalkan";
                case DiceFace.Kalp: return "Kalp";
                case DiceFace.Yildiz: return "Yıldız";
                case DiceFace.Simsek: return "Şimşek";
                case DiceFace.Kurukafa: return "Kurukafa";
                default: return face.ToString();
            }
        }
    }
}
