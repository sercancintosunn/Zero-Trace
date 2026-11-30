/// <summary>Oyuncuyu fark edebilen şeyler (muhafız, ileride güvenlik kamerası).</summary>
public interface IDetector
{
    /// <summary>0 ile 1 arası tespit doluluğu.</summary>
    float Detection { get; }

    /// <summary>Tamamen alarm durumunda mı (kovalama gibi).</summary>
    bool IsAlerted { get; }

    /// <summary>Oyuncuyu kaybetmiş ve arıyor mu.</summary>
    bool IsSearching { get; }
}
