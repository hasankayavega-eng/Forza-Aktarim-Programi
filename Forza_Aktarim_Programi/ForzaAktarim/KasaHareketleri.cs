using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TrendyolProduct
{
    class KasaHareketleri
    {
        public class KasaHareketleriRoot
        {
            public List<Succe> Succes { get; set; }
        }

        public class Succe
        {
            public int IND { get; set; }
            public DateTime? TARIH { get; set; }
            public int? ISLEM { get; set; }
            public double? GELIR { get; set; }
            public double? GIDER { get; set; }
            public string PARABIRIMI { get; set; }
            public double? KUR { get; set; }
            public object KASAMUHASEBEKODU { get; set; }
            public object HEDEFMUHASEBEKODU { get; set; }
            public object BORDRONO { get; set; }
            public object TRANSFER { get; set; }
            public object SELECTED { get; set; }
            public string ACIKLAMA { get; set; }
            public int? BELGELINK { get; set; }
            public int? BELGEIZAHAT { get; set; }
            public int? LINELINK { get; set; }
            public int? USERNO { get; set; }
            public int? ISLEMTIPI { get; set; }
            public DateTime? ISLEMTARIHI { get; set; }
            public object KDVDAHIL { get; set; }
            public string SUBEADI { get; set; }
            public string KASAADI { get; set; }
            public object ENTEGRE { get; set; }
            public object ISLEMMUHHESAPKODU { get; set; }
            public object KDVMUHHESAPKODU { get; set; }
            public object KASAMUHHESAPKODU { get; set; }
            public object KAYNAKTRANSFERIND { get; set; }
            public object EVRAKNO { get; set; }
            public string MUSTERITEM { get; set; }
            public string BELGENEVI { get; set; }
            public string ALTHESAP { get; set; }
            public object FORZA { get; set; }
        }
    }
}
