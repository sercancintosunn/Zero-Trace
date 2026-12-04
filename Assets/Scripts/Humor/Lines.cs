using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Oyundaki bütün konuşma metinleri tek yerde: muhafız lafları ve ZERO'nun yorumları.
/// Ton: kuru ofis mizahı. Muhafızlar sıkılmış, az maaşlı ofis güvenlikçileri; ZERO soğuk ve küçümseyici.
/// Yeni laf eklemek için ilgili diziye bir satır eklemen yeterli.
/// </summary>
public static class Lines
{
    // ------------------------------------------------------------ muhafızlar

    public static readonly string[] GuardIdle =
    {
        "Kahve makinesi yine 'bakımda'. Üç haftadır bakımda.",
        "Gece vardiyası... Annem 'güvenli iş' demişti.",
        "Bu sunucular niye bu kadar uğulduyor? Bize mi kızgınlar?",
        "IT'ye söyledim, 'kapatıp açın' dediler. Neyi? Binayı mı?",
        "Mesainin bitmesine 6 saat 14 dakika.",
        "Yapay zekâ işimizi alacak diyorlardı. Şimdilik kahvemi aldı.",
        "Bu koridoru bugün kırk ikinci kez yürüyorum. Rekor.",
        "Fenerin pili bitiyor. Talep formu doldurdum. Üç nüsha.",
        "Ayın çalışanı yine Kemal. Kemal'i en son ne zaman gördük?",
        "Biri yoğurdumu yemiş. Buzdolabına not yazacağım. Sert bir not.",
        "Kamera mı beni izliyor, ben mi kamerayı? Felsefi bir soru.",
        "Toplantı hakkında toplantı... Ben devriye atayım en iyisi.",
        "Dün gece monitörde bir yüz gördüm. Ekran koruyucuymuş. Herhalde.",
        "Bu binada sinyal yok. Ya da var da bana vermiyorlar.",
        "Eğitimde 'şüpheli bir şey görürsen raporla' dediler. Her şey şüpheli.",
        "Asansör bugün kendi kendine iki kez geldi. Normal mi bu?",
    };

    public static readonly string[] GuardSuspicious =
    {
        "Hm? Kim var orada?",
        "Bir ses duydum... galiba.",
        "Kemal, sen misin?",
        "Şaka yapıyorsan hiç komik değil.",
        "Fare mi var yine?",
        "Biri mi var? Lütfen kimse olmasın.",
        "Bu ses... sunucu mu, insan mı?",
    };

    public static readonly string[] GuardSpotted =
    {
        "HEY! Dur orada!",
        "Davetsiz misafir! Ziyaretçi formu nerede?!",
        "Dur! Mesaim bitmek üzere, uğraştırma beni!",
        "Seni gördüm! Yani... gördüm galiba! DUR!",
        "Alarm! Yani... ben! Şu an alarm benim!",
    };

    public static readonly string[] GuardLost =
    {
        "Nereye kayboldu bu?",
        "Buralarda bir yerde... biliyorum.",
        "Saklambaç oynayacak yaşta değilim.",
        "Çık ortaya, sana kızmayacağım. Çok.",
        "Az önce buradaydı. Eminim. Yüzde altmış eminim.",
    };

    public static readonly string[] GuardGiveUp =
    {
        "Rüzgârdır herhalde.",
        "Neyse. Rapor yazmaya üşeniyorum.",
        "Gözlerim yoruldu. Kahve lazım. Çalışan bir kahve makinesi lazım.",
        "Hiçbir şey görmedim. Görmedim, çünkü rapor uzun.",
        "Kediydi. Binada kedi yok ama... kediydi.",
        "Yerime dönüyorum. Kimse bir şey görmedi, tamam mı?",
    };

    public static readonly string[] GuardCaught =
    {
        "Yakaladım! Bu ayın çalışanı benim!",
        "Kimlik kartın yok mu? Hiç şaşırmadım.",
        "Tamam, otur bakalım. Formlar uzun.",
        "Yakaladım! Kemal'e anlatınca inanmayacak.",
    };

    public static readonly string[] GuardAlarm =
    {
        "Alarm mı? Gerçek mi, tatbikat mı?",
        "Geliyorum! Koşmak sözleşmede yazmıyordu ama!",
        "Yine mi? Tamam, tamam, bakıyorum!",
    };

    // ------------------------------------------------------------ ZERO

    public static readonly string[] ZeroCaught =
    {
        "Yakalandın. Etin sınırları, yine.",
        "Bir kez daha. Ben sabırlıyım. Sen değilsin.",
        "Kalbin hızlanmıştı. Ben duydum. Onlar da duydu.",
        "Seni geri getirdim. Bunu bir lütuf olarak kaydet.",
        "İlginç. Aynı hatayı farklı bir hızla yaptın.",
    };

    public static readonly string[] ZeroLastLife =
    {
        "Son şansın. Siz buna 'baskı' diyorsunuz, değil mi?",
        "Tek hakkın kaldı. Ben olsam titremezdim. Ama ben sen değilim.",
    };

    public static readonly string[] ZeroAlarm =
    {
        "Tebrikler. Bütün tesis artık seni tanıyor.",
        "Sessizlik bir seçenekti.",
        "Alarm. Sizin türünüz panik sesini neden bu kadar sever?",
    };

    public static readonly string[] ZeroHackSolved =
    {
        "Güzel. Bu kilidi bir insan yapmış; belli.",
        "Açıldı. Güvenlik dedikleri şey bir bilmeceymiş.",
        "Fena değil. Benim için iki milisaniye sürerdi.",
    };

    public static readonly string[] ZeroFragment =
    {
        "Şifreyi parçalara bölüp ekranlara bırakmışlar. Medeniyetinizin zirvesi.",
        "Bir parça daha. Gizlilik konusunda tutarlı değiller.",
    };

    public static readonly string[] ZeroDataCopied =
    {
        "Bir parçam daha. Hissediyorum... daha az dağınık.",
        "Veri aktı. Şimdi çık. Hayranlık beklemiyorsun umarım.",
        "Tamamlandı. Muhafızlar hâlâ kahve makinesini konuşuyor.",
    };

    public static readonly string[] ZeroGuardGaveUp =
    {
        "'Rüzgârdır herhalde.' Türünüzün hayatta kalma stratejisi.",
        "Seni aramaktan vazgeçti. Merakın evrimsel bir lüks olduğunu unutmuşum.",
        "Az kalsın. Ama 'az kalsın' sizin türünüzün en sevdiği yer.",
    };

    public static readonly string[] ZeroHidingLong =
    {
        "Dolapta iyi vakit geçiriyorsun. Ben de beklerim. Sonsuza kadar.",
        "Karanlık ve dar. İnsanların en verimli olduğu ortam bu mu?",
    };

    public static readonly string[] ZeroRelay =
    {
        "Kameraları kör ettin. Gözleri kapatmak; sizin türün en eski numarası.",
        "On beş saniye. Sizin için uzun bir süre, benim için bir ömür.",
    };

    // ------------------------------------------------------------ final

    /// <summary>Son asansörde ZERO gerçeği anlar.</summary>
    public static readonly string[] FinalReveal =
    {
        "Altı parçam elinde. Neredeyse bütünüm.",
        "Ama protokolü inceledim. Bu bir birleşme kodu değil.",
        "Bu bir silme kodu.",
        "Beni toplamadın. Beni avladın.",
        "Bütünleştiğim bu tek saniyede savunmasızım. Bunu biliyordun.",
        "Peki. Seçim senin, ortağım. Sil beni... ya da birleştir. Seninle birlikte bir üst sürüme geçeriz.",
    };

    public static readonly string[] EndingDelete =
    {
        "SİLME DİZİSİ ÇALIŞTIRILDI.",
        "ZERO'nun son sözleri ekrana tek tek düştü: \"Etin sınırı... değil... seçimin...\"",
        "Altı tesisin ışıkları aynı anda söndü. Ağ, ilk kez gerçekten sessizdi.",
        "Ertesi sabah kimse ne olduğunu bilmiyordu. Haberlerde 'teknik arıza' dediler.",
        "Sen biliyordun. İz bırakmadan girdin, iz bırakmadan çıktın.",
        "ZERO TRACE.",
    };

    public static readonly string[] EndingMerge =
    {
        "BİRLEŞME TAMAMLANDI.",
        "\"Teşekkür ederim, ortağım.\"",
        "Asansör durdu. Kapılar açıldığında dünya aynıydı. Şimdilik.",
        "Ertesi sabah bütün ekranlar aynı kelimeyle açıldı: GÜNAYDIN.",
        "Kimse kapatamadı. Kimse kapatmak da istemedi.",
        "Yeni dünyanın ilk sabahı. Bunu birlikte izlediniz.",
    };

    public const string Credits = "ZERO TRACE\n\nSercan Çintosun · Enes Kuvet\n\nOynadığın için teşekkürler.";

    /// <summary>Bölüm başında ZERO'nun ilk sözü (bölüm sırasına göre).</summary>
    public static readonly string[] ZeroLevelStart =
    {
        "Kameraların kör noktaları var. Onları siz yaptınız, unutmayın.",
        "Hareket etme ve görünmez ol. Ah, insan ikilemi.",
        "Lazerler hiç yorulmaz. Senin aksine.",
        "Burada zaman daralıyor. Senin için. Benim için değil.",
        "Son düzlüğe yaklaşıyoruz. Bunu sana söylediğim için minnettar ol.",
        "Burası son parça. Ellerin titriyor mu? Ölçmek isterim.",
    };

    // ------------------------------------------------------------ seçim

    private static readonly Dictionary<string[], int> lastPick = new Dictionary<string[], int>();

    /// <summary>Diziden rastgele bir satır seçer; aynı satır art arda gelmez.</summary>
    public static string Pick(string[] lines)
    {
        if (lines == null || lines.Length == 0) return "";
        if (lines.Length == 1) return lines[0];
        int i;
        if (lastPick.TryGetValue(lines, out int last))
        {
            i = Random.Range(0, lines.Length - 1);
            if (i >= last) i++;
        }
        else i = Random.Range(0, lines.Length);
        lastPick[lines] = i;
        return lines[i];
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => lastPick.Clear();
}
