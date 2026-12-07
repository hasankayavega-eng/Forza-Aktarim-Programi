using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TrendyolProduct
{
    class JsonEinvoceParcala
    {
        public class Einvoice
        {
            public string taxNumber { get; set; }
            public string name { get; set; }
            public string address { get; set; }
            public DateTime date { get; set; }
        }

        public class RootEinvoice
        {
            public List<Einvoice> Einvoice { get; set; }
        }
    }
}
