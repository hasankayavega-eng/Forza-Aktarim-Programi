using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TrendyolProduct
{
    class TanimClass
    {
        public class TanimRoot
        {
            public List<Succe> Succes { get; set; }
        }

        public class Succe
        {
            public string KOD { get; set; }
            public string DEPOADI { get; set; }
            public int STATUS { get; set; }
        }
    }
}
