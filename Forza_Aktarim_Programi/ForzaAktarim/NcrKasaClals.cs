using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TrendyolProduct
{
    class NcrKasaClals
    {
        public class KasaNo
        {
            public int IND { get; set; }
            public string KASANO { get; set; }
            public string OZELKOD1 { get; set; }
        }

        public class NcrKasaRoot
        {
            public List<KasaNo> KasaNo { get; set; }
        }

    }
}
