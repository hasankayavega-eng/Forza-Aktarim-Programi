using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TrendyolProduct
{
    class CariBelgeHareketBelge
    {
        public class CariBelgeHareketBelgeRoot
        {
            public List<Succe> Succes { get; set; }
        }

        public class Succe
        {
            public int IND { get; set; }
            public int IZAHAT { get; set; }
        }


    }
}
