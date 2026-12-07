using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TrendyolProduct
{
    class JsonUrunParcala
    {
        public class Item
        {
            public string A { get; set; }
            public int IND { get; set; }
             public string BARCODE { get; set; }
            public string ACIKLAMA { get; set; }
            public decimal SFIYAT { get; set; }
            public decimal F3 { get; set; }
            public int DEP { get; set; }
            public int K3 { get; set; }
            public string BIRIMADI { get; set; }
            public int BARCODESTD { get; set; }
            public string TIP { get; set; }
            public DateTime FIYATDEGISMETARIHI1 { get; set; }
            public DateTime KARTINACILMATARIHI { get; set; }
            public string BACIKLAMA { get; set; }
            public double KDV { get; set; }
            public string KOD6 { get; set; }
            public DateTime FIYATDEGISMETARIHI2 { get; set; }
        }

        public class RootUrunJson
        {
            public List<Item> items { get; set; }
        }

       

    }
}
