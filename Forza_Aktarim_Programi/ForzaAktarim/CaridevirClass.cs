using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TrendyolProduct
{
    class CaridevirClass
    {
        public class CariDevirRoot
        {
            public List<Succe> Succes { get; set; }
        }

        public class Succe
        {
            public string KOD { get; set; }
            public double BAKIYE { get; set; }
            public double KBAKIYE { get; set; }
            public decimal KUR { get; set; }
            public double GBAKIYE { get; set; }
            public double KURGBAKIYE { get; set; }
            public string PARABIRIMI { get; set; }
            public string FIRMAADI { get; set; }
        }


    }
}
