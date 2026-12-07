using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TrendyolProduct
{
    class BelgeClasss
    {
        public class RootBelge
        {
            public List<Succe> Succes { get; set; }
        }

        public class Succe
        {
            public int IND { get; set; }
            public string FIRMAKODU { get; set; }
            public string DEPOKODU { get; set; }
            public DateTime TARIH { get; set; }
            public DateTime CREDATE { get; set; }
            public string BELGENO { get; set; }
            public int BELGETIPI { get; set; }
            public string ACIKLAMA { get; set; }
            public string OZELKOD1 { get; set; }
            public string OZELKOD2 { get; set; }
            public string OZELKOD3 { get; set; }
            public string OZELKOD4 { get; set; }
            public string OZELKOD5 { get; set; }
            public string OZELKOD6 { get; set; }
            public string OZELKOD7 { get; set; }
            public string OZELKOD8 { get; set; }
            public bool IADE { get; set; }
            public bool KDV { get; set; }
            public bool CONVERTED { get; set; }
            
            public string PARABIRIMI { get; set; }
            public decimal KUR { get; set; }
            public double TUTAR { get; set; }
            public double DTUTAR { get; set; }
            public double ALT1 { get; set; }
            public double ALT2 { get; set; }
            public double ALT3 { get; set; }
            public double ALT4 { get; set; }
            public decimal ALT1ISKORANI { get; set; }
            public decimal ALT2ISKORANI { get; set; }
            public decimal ALT3ISKORANI { get; set; }
            public decimal ALT4ISKORANI { get; set; }
            public decimal KDVISK { get; set; }
            public double TOPLAMISKONTO { get; set; }
            public double ARATOPLAM { get; set; }
            public double GT { get; set; }
            public double GT1 { get; set; }
            public double TOPKDV { get; set; }
            public double KISKONTO { get; set; }
            public double HISKONTO { get; set; }
            public string TEKIL { get; set; }           
           public int STOKHAREKETEYAZ { get; set; }
            public int CARIHAREKETEYAZ { get; set; }
        }


    }
}
