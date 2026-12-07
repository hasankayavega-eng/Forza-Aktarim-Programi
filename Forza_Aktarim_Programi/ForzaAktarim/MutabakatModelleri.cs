using System;
using System.Collections.Generic;

namespace TrendyolProduct.Models
{
    public enum MutabakatDurumu
    {
        Esit,           // ✔ Uyuşuyor / Eşit
        FarkVar,        // ❌ Fark Var
        ForzadaYok,     // ⚠️ Forza'da Yok / Eksik
        VegadaYok       // ⚪ Vega'da Yok / Yalnızca Forza'da
    }

    /// <summary>
    /// Mutabakat ve Karşılaştırma Raporu Satır Modeli
    /// </summary>
    public class MutabakatSatirModel
    {
        public string Modul { get; set; }           // "Cari", "Stok", "Banka", "Kasa", "Belge"
        public string Kod { get; set; }             // Cari Kodu, Stok Kodu, Banka Kodu, Kasa Kodu, Evrak No
        public string Tanim { get; set; }           // Cari Ünvanı, Stok Adı, Banka Adı, Belge Türü
        public string EkBilgi { get; set; }         // Para Birimi, Depo Kodu, Tarih, VKN vb.
        public decimal VegaDeger { get; set; }      // Vega Bakiye, Vega Miktar veya Belge Tutarı
        public decimal ForzaDeger { get; set; }     // Forza Bakiye, Forza Miktar veya Belge Tutarı
        public decimal Fark { get; set; }           // VegaDeger - ForzaDeger
        public MutabakatDurumu Durum { get; set; }   // Esit, FarkVar, ForzadaYok, VegadaYok
        public string DurumMetni { get; set; }      // "✔ Uyuşuyor", "❌ Fark Var (150.00 ₺)", "⚠️ Forza'da Eksik"
    }

    /// <summary>
    /// Mutabakat ve Karşılaştırma Raporu Özet KPI Modeli
    /// </summary>
    public class MutabakatOzetModel
    {
        public string ModulAdi { get; set; }
        public int ToplamKayit { get; set; }
        public int EslesenSayisi { get; set; }
        public int FarkliSayisi { get; set; }
        public int EksikSayisi { get; set; }
        public int ForzadaEksikSayisi { get; set; }
        public int VegadaEksikSayisi { get; set; }
        public decimal ToplamVega { get; set; }
        public decimal ToplamForza { get; set; }
        public decimal ToplamFark { get; set; }

        public MutabakatOzetModel()
        {
            ModulAdi = "Genel";
        }
    }
}
