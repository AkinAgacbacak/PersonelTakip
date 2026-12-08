using DevExpress.Utils;

namespace PersonelTakip.UI;

/// <summary>Fare üstüne gelince çıkan kısa açıklama (DevExpress araç ipucu; tema renklerini kullanır).</summary>
static class Ipucu
{
    public static void Ver(Control kontrol, string metin) => ToolTipController.DefaultController.SetToolTip(kontrol, metin);
}
