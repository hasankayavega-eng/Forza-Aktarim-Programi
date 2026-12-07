using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TrendyolProduct
{
    class CariBelgeDevir
    {
        public class CariBelgeDevirRoot
        {
            public List<Succe> Succes { get; set; }
        }

        public class Succe
        {
            public int IND { get; set; }
            public int STATUS { get; set; }
            public int BELGELINK { get; set; }
            public DateTime TARIH { get; set; }
            public DateTime VADE { get; set; }
            public string FIRMAADI { get; set; }
            public string KESIDEEDEN { get; set; }
            public string FIRMAKODU { get; set; }
            public string KOD { get; set; }
            public double TUTAR { get; set; }
            public double DTUTAR { get; set; }
            public decimal KUR { get; set; }
            public string PARABIRIMI { get; set; }
            public string BANKAHESAPNO { get; set; }
            public string KESIDEYERI { get; set; }
            public string BELGENO { get; set; }
            public string ACIKLAMA { get; set; }
            public string TAKIPNO { get; set; }
        }


    }
}
