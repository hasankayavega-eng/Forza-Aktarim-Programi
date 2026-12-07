using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TrendyolProduct
{
    class BankaHareketleri
    {
        public class BankaHareketleriRoot
        {
            public List<Succe> Succes { get; set; }
        }

        public class Succe
        {
            public Int64 IND { get; set; }

            public Int64 BELGEIND { get; set; }
            
            public string KOD { get; set; }
            public string ADI { get; set; }
            public string BELGETIPIACIKLAMA { get; set; }
            public DateTime TARIH { get; set; }
            public double TUTAR { get; set; }
            public double DTUTAR { get; set; }
            public double BORC { get; set; }
            public double ALACAK{ get; set; }
            public int BELGEIZAHAT { get; set; }
            public int ISLEMIZAHAT { get; set; }
            public string EVRAKNO { get; set; }
            public string OZELKOD1 { get; set; }
            public string OZELKOD2 { get; set; }
            public string ACIKLAMA { get; set; }
            public string PARABIRIMI { get; set; }
            public double KUR { get; set; }
        }


    }
}
