namespace PersonelTakip.Core;

public class Departman : Varlik
{
    private string _ad = "";

    public string Ad
    {
        get => _ad;
        set => _ad = string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("Departman adı boş olamaz.")
            : value.Trim();
    }

    public override string ToString() => Ad;
}
