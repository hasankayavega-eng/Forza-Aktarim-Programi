using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TrendyolProduct
{
    class JsonCariParcalama
    {
        public class Customer
        {
            public string code { get; set; }
            public string name { get; set; }
            public string cardNumber { get; set; }
            public string mobilePhone { get; set; }
            public string email { get; set; }
            public DateTime dateOfBirth { get; set; }
            public DateTime dateOfMarriage { get; set; }
            public DateTime dateOfBirthWife { get; set; }
            public string address { get; set; }
            public string cityName { get; set; }
            public string districtName { get; set; }
            public string taxOffice { get; set; }
            public string taxNumber { get; set; }
            public string identityNumber { get; set; }
            public bool allowPromotionEmail { get; set; }
            public bool allowPromotionSms { get; set; }
            public int accountType { get; set; }
        }

        public class RootCariJson
        {
            public List<Customer> Customer { get; set; }
        }
    }
}
