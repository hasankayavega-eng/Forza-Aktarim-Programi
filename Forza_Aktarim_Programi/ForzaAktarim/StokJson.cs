using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TrendyolProduct
{
    class StokJson
    {
        public class Barcode
        {
            public string barcode { get; set; }
            public string unitCode { get; set; }
            public int priceId { get; set; }
            public int quantity { get; set; }
         
        }

        public class CounrtyVatList
        {
            public int countryId { get; set; }
            public string countryCode { get; set; }
            public int percent { get; set; }
        }

        public class GroupPrice
        {
            public long groupId { get; set; }
            public int priceId { get; set; }
            public Decimal price { get; set; }
            public int price2 { get; set; }
            public int price3 { get; set; }
            public int price4 { get; set; }
            public int price5 { get; set; }
        }

        public class Price
        {
            public string storeCode { get; set; }
            public int priceId { get; set; }
            public Decimal price { get; set; }
            public int price2 { get; set; }
            public Decimal price3 { get; set; }
            public int price4 { get; set; }
            public int price5 { get; set; }
            public bool isActive { get; set; }
        }

        public class RootAktarimVeri
        {
            public int id { get; set; }
            public string code { get; set; }
            public bool isActive { get; set; }
            public bool iLunchWoucher { get; set; }
            public string shortName { get; set; }
            public string name { get; set; }
            public string unitCode { get; set; }
            public int returnType { get; set; }
            public int vatPercent { get; set; }
            public int currneysTypeId { get; set; }
            public int scaleType { get; set; }
            public int MaxQuantity { get; set; }
            public int discountType { get; set; }
            public List<Barcode> barcodes { get; set; }            
            public List<Price> prices { get; set; }
            
            
            
            
            
        }

    }
}
