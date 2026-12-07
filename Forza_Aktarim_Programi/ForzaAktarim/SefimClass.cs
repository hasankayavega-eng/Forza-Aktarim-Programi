using System;
using System.Collections.Generic;

namespace TrendyolProduct
{
    public class SefimClass
    {
        public class SefimClassRoot
        {
            public List<Succe> Succes { get; set; }
        }

        public class Succe
        {
            public int? Id { get; set; }
            public decimal? Price { get; set; }
            public decimal? VatRate { get; set; }
            public string ProductName { get; set; }
            public string AnaId { get; set; }
            public string AnaUrun { get; set; }
            public string ProductGroup { get; set; }
            public string c2name { get; set; }
        }
    }
}
