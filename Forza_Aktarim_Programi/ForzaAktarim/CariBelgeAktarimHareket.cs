using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TrendyolProduct
{
    class CariBelgeAktarimHareket
    {
        public class CariBelgeAktarimHareketRoot
        {
            public List<Succe> Succes { get; set; }
        }

        public class Succe
        {
            public string FIRMAKODU { get; set; }
            public string FIRMAADI { get; set; }
            public int IND { get; set; }
            public int FIRMANO { get; set; }
            public string IZAHAT { get; set; }
            public string EVRAKNO { get; set; }
            public double TUTAR { get; set; }
            public double DTUTAR { get; set; }
            public double DBTUTAR { get; set; }
            public int LN { get; set; }
            public string PARABIRIMI { get; set; }
            public string BPARABIRIMI { get; set; }
            public decimal KUR { get; set; }
            public decimal BKUR { get; set; }
            public DateTime SIRALAMATARIHI { get; set; }
            public DateTime TARIH { get; set; }
            public string K1 { get; set; }
            public string K2 { get; set; }
            public string K3 { get; set; }
            public string K4 { get; set; }
            public string K5 { get; set; }
            public string K6 { get; set; }
            public string K7 { get; set; }
            public string K8 { get; set; }
            public string ALTNOT { get; set; }
        }
    }
}
