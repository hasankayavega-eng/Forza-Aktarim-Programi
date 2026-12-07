using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TrendyolProduct
{
    class ProductSeriNo
    {
        public class ProductSeriNoRoot
        {
            public List<SeriNo> SeriNo { get; set; }
        }

        public class SeriNo
        {
            public int KS { get; set; }
            public string STOKKODU { get; set; }
            public string SERINO { get; set; }
            public string DEPOKODU { get; set; }
            public string DEPOADI { get; set; }
            public int STATUS { get; set; }
            public string ACIKLAMA { get; set; }
            public int STOKNO { get; set; }
        }


    }
}
