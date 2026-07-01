using UnityEngine;
using KaziCevheri.Grid;

namespace KaziCevheri.Generation
{
    /// <summary>
    /// Hand-crafted level layouts for levels 1-50.
    /// Each level teaches exactly one new concept following Teach → Test → Twist.
    /// Levels scale from 12 rows (early) to 20 rows (late) for proper puzzle depth.
    ///
    /// Legend:
    ///   P = PlayerStart   D = Dirt     B = Boulder   * = Diamond
    ///   W = Wall           E = Exit    T = TNT       k = Key
    ///   d = Door           I = Ice     C = Crystal   M = Magnet
    ///   m = MetalDoor      L = Lava    S = CoolingStone
    ///   O = Portal         V = VaultKey  . = Empty   b = Boulder (alias)
    /// </summary>
    public static class CustomLevelDatabase
    {
        // ─────────────────────────────────────────────────
        //  BÖLÜM 1 — İLK KAZI (Level 1-10)
        //  Mekanikler: Dirt, Diamond, Boulder, Wall, Exit
        // ─────────────────────────────────────────────────

        // Level 1: Dirt & Diamond — tek doğrusal yol, 3 diamond
        private const string L01 = @"
...P...
DDDDDDD
DDD*DDD
DDDDDDD
D.DDD.D
DDDDDDD
DDD*DDD
DDDDDDD
D.DDD.D
DDD*DDD
D.....D
...E...";

        // Level 2: Boulder tanıtım — boulder düşürme, güvenli gözlemleme
        private const string L02 = @"
...P...
DDDDDDD
DD.B.DD
DDD.DDD
DDD*DDD
DDDDDDD
D.DDD.D
DDD*DDD
DDDDDDD
DD.*.DD
D.....D
...E...";

        // Level 3: İki boulder zinciri — art arda düşüş
        private const string L03 = @"
...P...
DDDDDDD
DD.B.DD
DDD.DDD
DD.B.DD
DDD.DDD
DDD*DDD
DDDDDDD
DD.*.DD
DDDDDDD
D.....D
...E...";

        // Level 4: Boulder tehlikesi — doğru yoldan git
        private const string L04 = @"
...P...
.DDDDD.
.BD.BD.
.DDDDD.
.D.*.D.
.DDDDD.
.D.D.D.
.D.B.D.
.D.*.D.
.DDDDD.
.D...D.
...E...";

        // Level 5: 3-chain combo — büyük zincir reaksiyon
        private const string L05 = @"
...P...
DDDDDDD
DDB.BDD
DDD.DDD
DD.*.DD
DDDDDDD
DDB.BDD
DDD.DDD
DD.*.DD
DDDDDDD
DD.B.DD
DD.*.DD
D.....D
...E...";

        // Level 6: Wall labirent — duvarlar yönlendirme yapar
        private const string L06 = @"
...P...
DDDDDDD
DWDDDWD
D.DDD.D
D.D*D.D
DDDWDDD
DDD.DDD
D.D*D.D
DWDDDWD
DDDDDDD
DD.*.DD
D.....D
...E...";

        // Level 7: Yatay düşünme — sol/sağ dallanma
        private const string L07 = @"
...P...
DDDDDDD
*DDDDD*
DDDDDDD
DWWDWWD
D.DDD.D
DDDDDDD
DD*D*DD
DDDDDDD
D.DDD.D
D.....D
...E...";

        // Level 8: Yanlış kazı — bir yol kapanır, backtrack gerekir
        private const string L08 = @"
...P...
DDDDDDD
DDB.DDD
DDD.DDD
DD.*.DD
WWWDWWW
WW.D.WW
WW.D.WW
DD.*.DD
DDD.DDD
WW...WW
WW.E.WW";

        // Level 9: Boulder yakın — hızlı tepki + geri dönüş
        private const string L09 = @"
...P...
.DDDDD.
.DDBDD.
.DDDDD.
.D.*.D.
.DDDDD.
.D.D.D.
.D.*.D.
.DDDDD.
.DDBDD.
.DD*DD.
.D...D.
...E...";

        // Level 10: Boss — çoklu diamond toplama, wall labirenti
        private const string L10 = @"
...P...
DDDDDDD
D*DDD*D
DDDDDDD
DWDWDWD
D.D.D.D
DDDDDDD
DD*D*DD
DDDDDDD
D.DDD.D
DD*D*DD
D.....D
...E...";

        // ─────────────────────────────────────────────────
        //  BÖLÜM 2 — PATLAMA DÖNEMİ (Level 11-20)
        //  Mekanikler: TNT, Key, Door + öncekiler combo
        // ─────────────────────────────────────────────────

        // Level 11: TNT tanıtım — boulder TNT'ye düşer, etrafı temizler
        private const string L11 = @"
...P...
.DDDDD.
.DD.DD.
.DDBDD.
.DDTDD.
.DD.DD.
.DD*DD.
.DDDDD.
.DDDDD.
.DDBDD.
.DDTDD.
.DD*DD.
.D...D.
...E...";

        // Level 12: TNT zincir — art arda 2 TNT patlaması
        private const string L12 = @"
...P...
DDDDDDD
DDD.DDD
DDDBDDD
DDDTDDD
DDD.DDD
DDDBDDD
DDDTDDD
DDD.DDD
DDD*DDD
DDDDDDD
DD.*.DD
D.....D
...E...";

        // Level 13: Stratejik TNT — hangi TNT'yi patlatacağını seç
        private const string L13 = @"
...P...
.DDDDD.
.TD.DT.
.DDBDD.
.DD*DD.
.DDDDD.
.D.D.D.
.DDDDD.
.DDBDD.
.DD*DD.
.D.*.D.
.DDDDD.
.D...D.
...E...";

        // Level 14: TNT + boulder tehlikesi — dikkatli kaz
        private const string L14 = @"
...P...
DDDDDDD
DDD.DDD
DDB.BDD
DDTDTDD
DDD.DDD
DDDDDDD
DD.*.DD
DDDDDDD
DDD*DDD
D.DDD.D
DD.*.DD
D.....D
...E...";

        // Level 15: Key & Door tanıtım — anahtar al, kapı aç
        private const string L15 = @"
...P...
.DDDDD.
.DDkDD.
.DDDDD.
.DDdDD.
.DD.DD.
.DD*DD.
.DDDDD.
.DDDDD.
.DD*DD.
.DDDDD.
.DD*DD.
.D...D.
...E...";

        // Level 16: Çoklu anahtar — 2 anahtar, hangi kapıyı açacağını seç
        private const string L16 = @"
...P...
.DDDDD.
.DkDkD.
.DDDDD.
.dD.Dd.
.DDDDD.
.DD*DD.
.DDDDD.
.DkDDD.
.DDDDD.
.DDdDD.
.DDDDD.
.DDCDD.
.D...D.
...E...";

        // Level 17: Key + TNT puzzle — anahtar yolunda TNT var
        private const string L17 = @"
...P...
DDDDDDD
DD.k.DD
DDDDDDD
DDBDDDD
DDTDDDD
DDD.DDD
DDDdDDD
DDD.DDD
DDD*DDD
DDDDDDD
DD.*.DD
D.....D
...E...";

        // Level 18: Boulder + Key combo — boulder düşür, anahtar aç
        private const string L18 = @"
...P...
.DDDDD.
.BD.DD.
.DDDDD.
.DDDDD.
.DkDDD.
.DDDDD.
.DdDDD.
.DD*DD.
.DDDDD.
.DD*DD.
.D.*.D.
.D...D.
...E...";

        // Level 19: Çoklu zincir — TNT + boulder + diamond birlikte
        private const string L19 = @"
...P...
DDDDDDD
DBD.DBD
DTD.DTD
DDD.DDD
DD.*.DD
DDDDDDD
DDD*DDD
DDDDDDD
DDB.BDD
DDD.DDD
DD.*.DD
D.....D
...E...";

        // Level 20: Boss — 3 anahtar, 3 kapı, TNT yardımı
        private const string L20 = @"
...P...
DDDDDDD
DkDDDkD
DDDDDDD
DdDDDdD
DDD*DDD
DDDDDDD
DDDBDDD
DDDTDDD
DDD.DDD
DDDkDDD
DDDdDDD
DDD*DDD
DDDCDDD
D.....D
...E...";

        // ─────────────────────────────────────────────────
        //  BÖLÜM 3 — KRİSTAL MAĞARA (Level 21-30)
        //  Mekanikler: Ice, Crystal + öncekiler combo
        // ─────────────────────────────────────────────────

        // Level 21: Ice tanıtım — buz kazılamaz, etrafından dolan
        private const string L21 = @"
...P...
.DDDDD.
.DDIDD.
.DD.DD.
.DD*DD.
.DDDDD.
.DDDDD.
.DDIDD.
.DD.DD.
.DD*DD.
.DDDDD.
.DD*DD.
.D...D.
...E...";

        // Level 22: Ice + TNT — buzu kırmak için TNT kullan
        private const string L22 = @"
...P...
DDDDDDD
DDDIDDD
DDDDDDD
DDBDDDD
DDTDDDD
DDD.DDD
DDD*DDD
DDDDDDD
DDDIDDD
DDTDDDD
DDD*DDD
DDDDDDD
D.....D
...E...";

        // Level 23: Buz labirenti — TNT yolunu doğru seç
        private const string L23 = @"
...P...
.DDDDD.
.IDDDI.
.DDDDD.
.TDDDT.
.DDDDD.
.DD*DD.
.DDDDD.
.IDDDI.
.DDDDD.
.DD*DD.
.D.D.D.
.D...D.
...E...";

        // Level 24: Crystal tanıtım — 2x diamond değeri
        private const string L24 = @"
...P...
DDDDDDD
DDD*DDD
DDDDDDD
DDD.DDD
DDDDDDD
DDDCDDD
DDDDDDD
DDD*DDD
DDDDDDD
DDDCDDD
DDDDDDD
DD.*.DD
D.....D
...E...";

        // Level 25: Crystal + Ice puzzle — crystal'e ulaşmak için ice kır
        private const string L25 = @"
...P...
.DDDDD.
.DDIDD.
.DD*DD.
.DDDDD.
.TDDDT.
.DDIDD.
.DDCDD.
.DDDDD.
.DDIDD.
.DD*DD.
.DDDDD.
.TDDDD.
.DD*DD.
.D...D.
...E...";

        // Level 26: Risk ödülü — tehlikeli yolda crystal, güvenli yolda diamond
        private const string L26 = @"
...P...
DDDDDDD
D*DDDCD
DDDDDDD
DBDDDBD
DDDDDDD
DD.D.DD
DDDDDDD
D*DDDCD
DDDDDDD
DBDDDBD
DDD.DDD
DD.*.DD
D.....D
...E...";

        // Level 27: Ice + Boulder — boulder buza takılır
        private const string L27 = @"
...P...
.DDDDD.
.IDIDI.
.DD*DD.
.DDDDD.
.DDBDD.
.IDDDI.
.DD*DD.
.DDDDD.
.DDBDD.
.DDDDD.
.DD*DD.
.D.D.D.
.D...D.
...E...";

        // Level 28: Full mix — Boulder + TNT + Ice combo
        private const string L28 = @"
...P...
DDDDDDD
DBDTDID
DDDDDDD
DDD*DDD
DDDDDDD
DDBDDID
DDDDDDD
DDDCDDD
DDDDDDD
DDBDDDD
DDD*DDD
D.DDD.D
D.....D
...E...";

        // Level 29: Boulderları düşürme — dikkatli kazı
        private const string L29 = @"
...P...
DDDDDDD
D.DDD.D
D.D*D.D
DDDDDDD
D.DDD.D
D.D*D.D
DDDDDDD
D.DDD.D
D.D*D.D
DDDDDDD
BBBBBBB
D.....D
...E...";

        // Level 30: Boss — Kristal oda, ice duvarları, TNT yardımı
        private const string L30 = @"
...P...
DDDDDDD
DDDCDDD
DDDDDDD
DIDIDD.
DDDDDDD
DDDTDDD
DDDDDDD
DDDCDDD
DDDDDDD
D.DDIDD
DDDDDDD
DDDTDDD
DDD.DDD
DDDCDDD
D.....D
...E...";

        // ─────────────────────────────────────────────────
        //  BÖLÜM 4 — MANYETİK MADEN (Level 31-40)
        //  Mekanikler: Magnet, MetalDoor + öncekiler combo
        // ─────────────────────────────────────────────────

        // Level 31: Magnet tanıtım — magnet boulder çeker
        private const string L31 = @"
...P...
DDDDDDD
DDDMDDD
DDDDDDD
DDDBDDD
DDDDDDD
DDD*DDD
DDDDDDD
DD.D.DD
DDDDDDD
DDD*DDD
DDDDDDD
D.DDD.D
DD.*.DD
D.....D
...E...";

        // Level 32: Magnet + boulder yol açma
        private const string L32 = @"
...P...
DDDDDDD
DBDMDBD
DDDDDDD
DDD*DDD
DDDDDDD
D.DDD.D
DDDDDDD
DDD*DDD
DDDDDDD
DDDMDDD
DDDDDDD
DDDBDDD
DDD*DDD
D.....D
...E...";

        // Level 33: Magnet'i doğru yöne çektir
        private const string L33 = @"
...P...
.DDDDD.
.DDMDD.
.DDDDD.
.BDDDB.
.DDDDD.
.DD*DD.
.DDDDD.
.DDMDD.
.DDDDD.
.BDDDD.
.DD*DD.
.DDDDD.
.DD*DD.
.D...D.
...E...";

        // Level 34: MetalDoor tanıtım — magnet ile boulder çek, metal kapı aç
        private const string L34 = @"
...P...
DDDDDDD
DDDMDDD
DDDDDDD
DDDBDDD
DDDmDDD
DDD.DDD
DDD*DDD
DDDDDDD
DDD*DDD
DDDDDDD
D.DDD.D
DD.*.DD
D.....D
...E...";

        // Level 35: Magnet puzzle — 2 magnet, doğru sırada kullan
        private const string L35 = @"
...P...
DDDDDDD
DDDDDMD
DDDDDDD
DDDDBDD
DDDDmDD
DDDD.DD
DDDD*DD
DDDDDDD
DMDDDDD
DDDDDDD
DDBDDDD
DDmDDDD
DD.DDDD
DD*DDDD
D.....D
...E...";

        // Level 36: Magnet + TNT combo
        private const string L36 = @"
...P...
.DDDDD.
.BDMDD.
.DDDDD.
.DDmDD.
.DD*DD.
.DDDDD.
.DDDDD.
.BDTDD.
.DDDDD.
.DDDDD.
.DD*DD.
.DDDDD.
.DDCDD.
.D...D.
...E...";

        // Level 37: Zor zincir — magnet + boulder + TNT zinciri
        private const string L37 = @"
...P...
DDDDDDD
DBDMDBD
DDDDDDD
DTDDDTD
DDDDDDD
DDD*DDD
DDDDDDD
DDD.DDD
DDDDDDD
DDDmDDD
DDD.DDD
DDD*DDD
DDDDDDD
D.DDD.D
DD.*.DD
D.....D
...E...";

        // Level 38: İki magnet puzzle
        private const string L38 = @"
...P...
DDDDDDD
DMDDDMD
DDDDDDD
DBDDDBD
DDDDDDD
DDD*DDD
DDDDDDD
DDmDmDD
DDD.DDD
DDD*DDD
DDDDDDD
D.DDD.D
DD.*.DD
D.....D
...E...";

        // Level 39: Magnet + Key + Door combo puzzle
        private const string L39 = @"
...P...
DDDDDDD
DDMDkDD
DDDDDDD
DDBDDDD
DDDDDDD
DDdDDDD
DDD*DDD
DDDDDDD
DDD.DDD
DDDMDDD
DDDDDDD
DDDBDDD
DDDmDDD
DDD*DDD
D.....D
...E...";

        // Level 40: Boss — Manyetik oda, çoklu magnet + metal kapı
        private const string L40 = @"
...P...
DDDDDDD
DMDDDMD
DDDDDDD
DDBDBDD
DDDDDDD
DDmDmDD
DDD.DDD
DDD*DDD
DDDDDDD
DDDMDDD
DDDDDDD
DDDDBDD
DDDDmDD
DDD.DDD
DDDCDDD
DDD*DDD
D.....D
...E...";

        // ─────────────────────────────────────────────────
        //  BÖLÜM 5 — DERİN MADEN (Level 41-50)
        //  Mekanikler: Lava, CoolingStone + tüm öncekiler
        // ─────────────────────────────────────────────────

        // Level 41: Lava tanıtım — lava yakın, uzak dur
        private const string L41 = @"
...P...
DDDDDDD
DDDDDDD
DDD.DDD
DDDLDDD
DDD.DDD
DDDDDDD
DDD*DDD
DDDDDDD
DD.D.DD
DDDDDDD
DDD*DDD
DDDDDDD
D.DDD.D
DD.*.DD
D.....D
...E...";

        // Level 42: Lava yayılır — hızlı kaç
        private const string L42 = @"
...P...
LDDDDDD
DDDDDDD
DDDDDDD
DDD*DDD
DDDDDDD
D.DDD.D
DDDDDDD
DDD*DDD
DDDDDDD
DDDDDDD
DD.*.DD
D.DDD.D
DD.*.DD
D.....D
...E...";

        // Level 43: Lava zaman baskısı — iki lava kaynağı
        private const string L43 = @"
L..P..L
DDDDDDD
DDDDDDD
DDD*DDD
DDDDDDD
D.DDD.D
DDDDDDD
DDD*DDD
DDDDDDD
D.D.D.D
DDDDDDD
DDD*DDD
DDDDDDD
D.DDD.D
DD.*.DD
D.....D
...E...";

        // Level 44: CoolingStone tanıtım — lava'yı dondur
        private const string L44 = @"
...P...
DDDDDDD
DDDDDDD
DDDSDDD
DDDDDDD
DDDLDDD
DDDDDDD
DDD*DDD
DDDDDDD
DDDSDDD
DDDDDDD
DDDLDDD
DDDDDDD
DDD*DDD
D.DDD.D
DD.*.DD
D.....D
...E...";

        // Level 45: Lava + Ice combo
        private const string L45 = @"
...P...
DDDDDDD
LDDDDDD
DDDIDDD
DDDDDDD
DSDDDDD
DDDDDDD
DDD*DDD
DDDDDDD
DDDDDDD
DDDIDDD
LDDDDDD
DSDDDDD
DDD*DDD
DDDDDDD
D.....D
...E...";

        // Level 46: Kaçış rotası — lava kovalıyor, crystal ödülü
        private const string L46 = @"
...P...
LLDDDDL
DDDDDDD
DDDDDDD
DDD*DDD
DDDDDDD
D.DDD.D
DDDCDDD
DDDDDDD
DDD*DDD
DDDDDDD
D.DDD.D
DDDDDDD
DD.*.DD
D.....D
...E...";

        // Level 47: CoolingStone + Magnet combo
        private const string L47 = @"
...P...
DDDDDDD
DDDMDDD
DDDDDDD
DDDBDDD
DDDDDDD
DDDLDDD
DDDSDDD
DDD*DDD
DDDDDDD
DDDDDDD
DDDLDDD
DDDSDDD
DDD*DDD
DDDDDDD
D.DDD.D
DD.*.DD
D.....D
...E...";

        // Level 48: Combo sınavı — boulder + TNT + lava + ice
        private const string L48 = @"
...P...
DDDDDDD
DLDDBDL
DDDDDDD
DDD*DDD
DDDDDDD
DDDTDDD
DDDDDDD
DDDIDDD
DDDDDDD
DSDDDSD
DDDDDDD
DDD*DDD
DDDDDDD
DDDBDDD
DDD*DDD
D.....D
...E...";

        // Level 49: Tüm mekanikler — son pratik
        private const string L49 = @"
...P...
DDDDDDD
DLDSDDD
DDDDDDD
DDDTDDD
DDDIDDD
DDD*DDD
DDDDDDD
DDDCDDD
DDDDDDD
DDDMDDD
DDDDDDD
DDDBDDD
DDDmDDD
DDD*DDD
DDDkDDD
DDDdDDD
DDD*DDD
D.....D
...E...";

        // Level 50: Büyük kasa — VaultKey + tüm mekanikler, final boss
        private const string L50 = @"
...P...
DDDDDDD
DVDDDVD
DDDDDDD
DDBDBDD
DDDTDDD
DDD.DDD
DDD*DDD
DDDDDDD
DDDIDDD
DDDDDDD
DDDCDDD
DDDDDDD
DDDLDSD
DDD.DDD
DVDDDVD
DDDDDDD
DDD*DDD
D.....D
...E...";

        // Level 51: Manyetik Çekim
        private const string L51 = @"
...P...
DDDDDDD
DDX.MDD
DDD.DDD
DDD*DDD
DDDDDDD
D.....D
...E...";

        // Level 52: Ters Kutup ve Altın
        private const string L52 = @"
...P...
DDDDDDD
DDY.QDD
DDD.DDD
DDD*DDD
DDDDDDD
D.....D
...E...";

        // Level 53: Demir Top İvmesi
        private const string L53 = @"
...P...
DDDDDDD
DDZ.MDD
DDD.DDD
DDD*DDD
DDDDDDD
D.....D
...E...";

        // Level 54: Ganimet Arayışı
        private const string L54 = @"
...P...
DDDDDDD
D$.N.?D
DDD.DDD
DDD*DDD
DDDDDDD
D.....D
...E...";

        // Level 55: Patlama Riski
        private const string L55 = @"
...P...
DDDDDDD
DD.U.DD
DDD.DDD
DDD*DDD
DDDDDDD
D.....D
...E...";

        // Level 56: Kırmızı Yıkım Lazeri
        private const string L56 = @"
...P...
DDD1DDD
DDD.DDD
DDD/DDD
DDD.DDD
D*..\.D
D.....D
...E...";

        // Level 57: Mavi Buz Lazeri
        private const string L57 = @"
...P...
DDHDDDD
DDD.DDD
DDDLDDD
DDD.DDD
D*..*D
D.....D
...E...";

        // Level 58: Yeşil Mutasyon Lazeri
        private const string L58 = @"
...P...
DDGDDDD
DDD.DDD
DDDCDDD
DDD.DDD
D*..*D
D.....D
...E...";

        // Level 59: Optik Labirent
        private const string L59 = @"
...P...
D1.a..D
DD/..DD
D...\.D
DD/..\D
D*...*D
D.....D
...E...";

        // Level 60: Nihai Sınav (Manyetik Lazer Odası)
        private const string L60 = @"
...P...
1.X.M.D
D/.DD.D
D\.U..D
D.Q.Y.D
D*...*D
D.....D
...E...";

        private static readonly string[] LevelLayouts = new string[]
        {
            L01, L02, L03, L04, L05, L06, L07, L08, L09, L10,
            L11, L12, L13, L14, L15, L16, L17, L18, L19, L20,
            L21, L22, L23, L24, L25, L26, L27, L28, L29, L30,
            L31, L32, L33, L34, L35, L36, L37, L38, L39, L40,
            L41, L42, L43, L44, L45, L46, L47, L48, L49, L50,
            L51, L52, L53, L54, L55, L56, L57, L58, L59, L60
        };

        /// <summary>
        /// Returns the region name for a given level index (1-based).
        /// </summary>
        public static string GetRegionName(int levelIndex)
        {
            if (levelIndex <= 0) return "Tutorial";
            if (levelIndex <= 10) return "İlk Kazı";
            if (levelIndex <= 20) return "Patlama Dönemi";
            if (levelIndex <= 30) return "Kristal Mağara";
            if (levelIndex <= 40) return "Manyetik Maden";
            if (levelIndex <= 50) return "Derin Maden";
            if (levelIndex <= 60) return "Teleport Mağarası";
            if (levelIndex <= 70) return "Hareketli Bloklar";
            if (levelIndex <= 80) return "Zehirli Gaz";
            if (levelIndex <= 90) return "Karanlık Mağara";
            return "Antik Maden";
        }

        public static Cell[,] GetLevel(int index, int cols)
        {
            if (index < 1 || index > 60)
            {
                return null;
            }

            string raw = LevelLayouts[index - 1].Trim('\r', '\n');
            string[] lines = raw.Split('\n');
            int rows = lines.Length;

            Cell[,] grid = new Cell[rows, cols];

            for (int r = 0; r < rows; r++)
            {
                string line = lines[r].Trim('\r', '\n');
                for (int c = 0; c < cols; c++)
                {
                    char ch = '.';
                    if (c < line.Length)
                    {
                        ch = line[c];
                    }

                    CellType type = CellType.Empty;
                    int gemVal = 0;

                    switch (ch)
                    {
                        case 'P': type = CellType.PlayerStart; break;
                        case 'D': type = CellType.Dirt; break;
                        case '2': type = CellType.Dirt2; break;
                        case '3': type = CellType.Dirt3; break;
                        case '4': type = CellType.Dirt4; break;
                        case '5': type = CellType.Dirt5; break;
                        case '6': type = CellType.Dirt6; break;
                        case '7': type = CellType.Dirt7; break;
                        case '8': type = CellType.Dirt8; break;
                        case '9': type = CellType.Dirt9; break;
                        case '0': type = CellType.Dirt10; break;

                        case 'B': case 'b': type = CellType.Boulder; break;
                        case '!': type = CellType.Boulder2; break;
                        case '@': type = CellType.Boulder3; break;
                        case '%': type = CellType.Boulder4; break;
                        case '&': type = CellType.Boulder5; break;
                        case '(': type = CellType.Boulder6; break;
                        case ')': type = CellType.Boulder7; break;
                        case '_': type = CellType.Boulder8; break;
                        case '+': type = CellType.Boulder9; break;
                        case '=': type = CellType.Boulder10; break;

                        case '*': type = CellType.Diamond; gemVal = 10; break;
                        case 'a': type = CellType.Diamond2; gemVal = 10; break;
                        case 's': type = CellType.Diamond3; gemVal = 10; break;
                        case 'f': type = CellType.Diamond4; gemVal = 10; break;
                        case 'g': type = CellType.Diamond5; gemVal = 10; break;
                        case 'h': type = CellType.Diamond6; gemVal = 10; break;
                        case 'j': type = CellType.Diamond7; gemVal = 10; break;
                        case 'x': type = CellType.Diamond8; gemVal = 10; break;
                        case 'c': type = CellType.Diamond9; gemVal = 10; break;
                        case 'z': type = CellType.Diamond10; gemVal = 10; break;

                        case 'W': type = CellType.Wall; break;
                        case 'q': type = CellType.Wall2; break;
                        case 'w': type = CellType.Wall3; break;
                        case 'e': type = CellType.Wall4; break;
                        case 'r': type = CellType.Wall5; break;
                        case 't': type = CellType.Wall6; break;
                        case 'y': type = CellType.Wall7; break;
                        case 'u': type = CellType.Wall8; break;
                        case 'i': type = CellType.Wall9; break;
                        case 'o': type = CellType.Wall10; break;

                        case 'E': type = CellType.Exit; break;
                        case 'V': type = CellType.VaultKey; break;
                        case 'T': type = CellType.TNT; break;
                        case 'k': type = CellType.Key; break;
                        case 'd': type = CellType.Door; break;
                        case 'I': type = CellType.Ice; break;
                        case 'C': type = CellType.Crystal; gemVal = 20; break;
                        case 'M': type = CellType.Magnet; break;
                        case 'm': type = CellType.MetalDoor; break;
                        case 'L': type = CellType.Lava; break;
                        case 'S': type = CellType.CoolingStone; break;
                        case 'O': type = CellType.Portal; break;
                        case 'R': type = CellType.PressurePlate; break;
                        case 'F': type = CellType.FallingFloor; break;
                        case 'v': type = CellType.OneWayGate; break; // down (0)
                        case '^': type = CellType.OneWayGate; break; // up (1)
                        case '<': type = CellType.OneWayGate; break; // left (2)
                        case '>': type = CellType.OneWayGate; break; // right (3)
                        case '#': type = CellType.TimedBlock; break; // metadata will hold countdown steps

                        case 'X': type = CellType.MetalBoulder; break;
                        case 'Z': type = CellType.IronBall; break;
                        case 'Y': type = CellType.Gold; break;
                        case '$': type = CellType.CrystalEnergy; break;
                        case 'N': type = CellType.AncientPart; break;
                        case '?': type = CellType.SecretCapsule; break;
                        case 'U': type = CellType.RadioactiveCrystal; break;
                        case '/': type = CellType.MirrorSlash; break;
                        case '\\': type = CellType.MirrorBackslash; break;
                        case 'Q': type = CellType.Magnet; break; // Red Magnet
                        
                        case '1': type = CellType.LaserSource; break;
                        case 'A': type = CellType.LaserSource; break;
                        case 'H': type = CellType.LaserSource; break;
                        case 'J': type = CellType.LaserSource; break;
                        case 'G': type = CellType.LaserSource; break;
                        case 'K': type = CellType.LaserSource; break;
                    }

                    int metadata = 0;
                    if (ch == 'v') metadata = 0;
                    else if (ch == '^') metadata = 1;
                    else if (ch == '<') metadata = 2;
                    else if (ch == '>') metadata = 3;
                    else if (ch == '#') metadata = 6; // default 6 steps for TimedBlock
                    else if (ch == 'Q') metadata = 1; // Red Magnet - Push
                    else if (ch == '1') metadata = 2 | (0 << 2); // Red Down
                    else if (ch == 'A') metadata = 1 | (0 << 2); // Red Right
                    else if (ch == 'H') metadata = 2 | (1 << 2); // Blue Down
                    else if (ch == 'J') metadata = 1 | (1 << 2); // Blue Right
                    else if (ch == 'G') metadata = 2 | (2 << 2); // Green Down
                    else if (ch == 'K') metadata = 1 | (2 << 2); // Green Right
                    else if (ch == 'U') metadata = 10;           // Radioactive Crystal 10s countdown

                    grid[r, c] = new Cell
                    {
                        type = type,
                        gemValue = gemVal,
                        isFalling = false,
                        gridPos = new Vector2Int(c, r),
                        metadata = metadata
                    };
                }
            }

            return grid;
        }
    }
}
