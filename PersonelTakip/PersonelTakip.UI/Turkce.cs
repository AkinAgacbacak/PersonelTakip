using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Localization;

namespace PersonelTakip.UI;

/// <summary>DevExpress'in kendi metinlerinden sık görünenleri Türkçeleştirir.</summary>
static class Turkce
{
    public static void Uygula()
    {
        Localizer.Active = new TurkceEditor();
        GridLocalizer.Active = new TurkceTablo();
    }

    private class TurkceEditor : Localizer
    {
        public override string GetLocalizedString(StringId id) => id switch
        {
            StringId.XtraMessageBoxYesButtonText => "Evet",
            StringId.XtraMessageBoxNoButtonText => "Hayır",
            StringId.XtraMessageBoxOkButtonText => "Tamam",
            StringId.XtraMessageBoxCancelButtonText => "İptal",
            StringId.DateEditToday => "Bugün",
            StringId.DateEditClear => "Temizle",
            _ => base.GetLocalizedString(id)
        };
    }

    private class TurkceTablo : GridLocalizer
    {
        public override string GetLocalizedString(GridStringId id) => id switch
        {
            GridStringId.FindControlFindButton => "Ara",
            GridStringId.FindControlClearButton => "Temizle",
            GridStringId.FindNullPrompt => "Aramak için yazın...",
            _ => base.GetLocalizedString(id)
        };
    }
}
