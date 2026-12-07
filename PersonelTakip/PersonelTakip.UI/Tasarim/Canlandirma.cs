namespace PersonelTakip.UI.Tasarim;

/// <summary>
/// 0 ile 1 arasında yumuşak geçiş (ease-in-out). Yarıda yön değiştirebilir:
/// fare karttan erken ayrılırsa geçiş kaldığı yerden geri döner.
/// </summary>
sealed class Canlandirma : IDisposable
{
    private readonly System.Windows.Forms.Timer _zaman = new() { Interval = 15 };
    private readonly Action<double> _adim;
    private readonly int _sure;
    private double _ilerleme;
    private double _hedef;
    private long _son;

    public Canlandirma(Action<double> adim, int sure = Tema.GecisSuresi)
    {
        _adim = adim;
        _sure = sure;
        _zaman.Tick += (_, _) => Ilerle();
    }

    public double Deger => _ilerleme * _ilerleme * (3 - 2 * _ilerleme);

    public void Git(double hedef)
    {
        _hedef = hedef;
        if (_ilerleme == hedef) return;
        if (!Tema.Hareketli)
        {
            _ilerleme = hedef;
            _adim(Deger);
            return;
        }
        _son = Environment.TickCount64;
        _zaman.Start();
    }

    /// <summary>Verilen değerden başlayıp hedefe gider.</summary>
    public void Bastan(double baslangic, double hedef)
    {
        _ilerleme = baslangic;
        Git(hedef);
    }

    public void Dispose() => _zaman.Dispose();

    private void Ilerle()
    {
        var simdi = Environment.TickCount64;
        var pay = (double)(simdi - _son) / _sure;
        _son = simdi;
        _ilerleme = _hedef > _ilerleme ? Math.Min(_hedef, _ilerleme + pay) : Math.Max(_hedef, _ilerleme - pay);
        if (_ilerleme == _hedef) _zaman.Stop();
        _adim(Deger);
    }
}
