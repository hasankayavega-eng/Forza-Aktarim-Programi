using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace TrendyolProduct.Models
{
    #region Ortak Sayfalama ve Filtreleme Modelleri

    public class ForzaFilterCondition
    {
        [JsonProperty("ColumnName")]
        public string ColumnName { get; set; }

        [JsonProperty("Operator")]
        public string Operator { get; set; }

        [JsonProperty("Value")]
        public List<object> Value { get; set; }

        [JsonProperty("AndOp")]
        public List<ForzaFilterCondition> AndOp { get; set; }

        [JsonProperty("OrOp")]
        public List<ForzaFilterCondition> OrOp { get; set; }

        public ForzaFilterCondition()
        {
            Value = new List<object>();
            AndOp = new List<ForzaFilterCondition>();
            OrOp = new List<ForzaFilterCondition>();
        }
    }

    public class ForzaFilterParameters
    {
        [JsonProperty("AndOp")]
        public List<ForzaFilterCondition> AndOp { get; set; }

        [JsonProperty("OrOp")]
        public List<ForzaFilterCondition> OrOp { get; set; }

        public ForzaFilterParameters()
        {
            AndOp = new List<ForzaFilterCondition>();
            OrOp = new List<ForzaFilterCondition>();
        }
    }

    public class ForzaOrderParameter
    {
        [JsonProperty("ColumnName")]
        public string ColumnName { get; set; }

        [JsonProperty("OrderType")]
        public string OrderType { get; set; } // "Asc" veya "Desc"
    }

    #endregion

    #region 1. Cari (Customer) Modelleri

    public class ForzaCustomerListResponse
    {
        [JsonProperty("rowCount")]
        public int RowCount { get; set; }

        [JsonProperty("customerList")]
        public List<ForzaCustomerDto> CustomerList { get; set; }

        public ForzaCustomerListResponse()
        {
            CustomerList = new List<ForzaCustomerDto>();
        }
    }

    public class ForzaCustomerDto
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("customerNumber")]
        public string CustomerNumber { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("shortName")]
        public string ShortName { get; set; }

        [JsonProperty("companyName")]
        public string CompanyName { get; set; }

        [JsonProperty("isCompany")]
        public bool IsCompany { get; set; }

        [JsonProperty("vkn")]
        public string Vkn { get; set; }

        [JsonProperty("tckn")]
        public string Tckn { get; set; }

        [JsonProperty("taxOffice")]
        public string TaxOffice { get; set; }

        [JsonProperty("email")]
        public string Email { get; set; }

        [JsonProperty("phone")]
        public string Phone { get; set; }

        [JsonProperty("mobile")]
        public string Mobile { get; set; }

        [JsonProperty("fax")]
        public string Fax { get; set; }

        [JsonProperty("isEBill")]
        public bool IsEBill { get; set; }

        [JsonProperty("isEWaybill")]
        public bool IsEWaybill { get; set; }

        [JsonProperty("scenario")]
        public string Scenario { get; set; }

        [JsonProperty("currencyUnitId")]
        public string CurrencyUnitId { get; set; }

        [JsonProperty("status")]
        public bool Status { get; set; }
    }

    public class ForzaCustomerAddOrUpdateRequest
    {
        [JsonProperty("id", NullValueHandling = NullValueHandling.Ignore)]
        public string Id { get; set; }

        [JsonProperty("customerNumber")]
        public string CustomerNumber { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("shortName")]
        public string ShortName { get; set; }

        [JsonProperty("companyName")]
        public string CompanyName { get; set; }

        [JsonProperty("isCompany")]
        public bool IsCompany { get; set; }

        [JsonProperty("vkn")]
        public string Vkn { get; set; }

        [JsonProperty("tckn")]
        public string Tckn { get; set; }

        [JsonProperty("taxOffice")]
        public string TaxOffice { get; set; }

        [JsonProperty("email")]
        public string Email { get; set; }

        [JsonProperty("phone")]
        public string Phone { get; set; }

        [JsonProperty("mobile")]
        public string Mobile { get; set; }

        [JsonProperty("fax")]
        public string Fax { get; set; }

        [JsonProperty("isEBill")]
        public bool IsEBill { get; set; }

        [JsonProperty("isEWaybill")]
        public bool IsEWaybill { get; set; }

        [JsonProperty("scenario")]
        public string Scenario { get; set; }

        [JsonProperty("eArchiveDeliveryType")]
        public string EArchiveDeliveryType { get; set; }

        [JsonProperty("customerType")]
        public int CustomerType { get; set; }

        [JsonProperty("currencyUnitId", NullValueHandling = NullValueHandling.Ignore)]
        public string CurrencyUnitId { get; set; }

        [JsonProperty("integrationType")]
        public int IntegrationType { get; set; }

        public ForzaCustomerAddOrUpdateRequest()
        {
            IsCompany = true;
            CustomerType = 0;
            IntegrationType = 1;
            Scenario = "Temel Fatura";
            EArchiveDeliveryType = "Elektronik";
        }
    }

    #endregion

    #region 2. Stok (Product) Modelleri

    public class ForzaProductListResponse
    {
        [JsonProperty("rowCount")]
        public int RowCount { get; set; }

        [JsonProperty("productList")]
        public List<ForzaProductDto> ProductList { get; set; }

        public ForzaProductListResponse()
        {
            ProductList = new List<ForzaProductDto>();
        }
    }

    public class ForzaProductDto
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("code")]
        public string Code { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("shortName")]
        public string ShortName { get; set; }

        [JsonProperty("typeNo")]
        public int TypeNo { get; set; }

        [JsonProperty("kindNo")]
        public int KindNo { get; set; }

        [JsonProperty("isInventoryTrack")]
        public bool IsInventoryTrack { get; set; }

        [JsonProperty("valueAddedTaxRate")]
        public double ValueAddedTaxRate { get; set; }

        [JsonProperty("valueAddedTaxRateForWholesale")]
        public double ValueAddedTaxRateForWholesale { get; set; }

        [JsonProperty("purchaseValueAddedTaxRate")]
        public double PurchaseValueAddedTaxRate { get; set; }

        [JsonProperty("specialCommunicationTaxRate")]
        public double SpecialCommunicationTaxRate { get; set; }

        [JsonProperty("exciseTaxRate")]
        public double ExciseTaxRate { get; set; }

        [JsonProperty("gtip")]
        public string Gtip { get; set; }

        [JsonProperty("status")]
        public bool Status { get; set; }
    }

    public class ForzaProductAddOrUpdateRequest
    {
        [JsonProperty("id", NullValueHandling = NullValueHandling.Ignore)]
        public string Id { get; set; }

        [JsonProperty("parentId")]
        public string ParentId { get; set; }

        [JsonProperty("code")]
        public string Code { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("shortName")]
        public string ShortName { get; set; }

        [JsonProperty("typeNo")]
        public int TypeNo { get; set; }

        [JsonProperty("kindNo")]
        public int KindNo { get; set; }

        [JsonProperty("isInventoryTrack")]
        public bool IsInventoryTrack { get; set; }

        [JsonProperty("valueAddedTaxRate")]
        public double ValueAddedTaxRate { get; set; }

        [JsonProperty("valueAddedTaxRateForWholesale")]
        public double ValueAddedTaxRateForWholesale { get; set; }

        [JsonProperty("purchaseValueAddedTaxRate")]
        public double PurchaseValueAddedTaxRate { get; set; }

        [JsonProperty("specialCommunicationTaxRate")]
        public double SpecialCommunicationTaxRate { get; set; }

        [JsonProperty("exciseTaxRate")]
        public double ExciseTaxRate { get; set; }

        [JsonProperty("gtip")]
        public string Gtip { get; set; }

        [JsonProperty("eCommerce")]
        public bool ECommerce { get; set; }

        [JsonProperty("integrationType")]
        public int IntegrationType { get; set; }

        public ForzaProductAddOrUpdateRequest()
        {
            ParentId = "00000000-0000-0000-0000-000000000000";
            TypeNo = 1;
            KindNo = 1;
            IsInventoryTrack = true;
            ValueAddedTaxRate = 20.0;
            ValueAddedTaxRateForWholesale = 20.0;
            PurchaseValueAddedTaxRate = 20.0;
            ECommerce = false;
            IntegrationType = 0;
        }
    }

    #endregion

    #region 3. Banka (BankAccounts) Modelleri

    public class ForzaBankAccountDto
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("customerId")]
        public string CustomerId { get; set; }

        [JsonProperty("businessId")]
        public string BusinessId { get; set; }

        [JsonProperty("currencyUnitId")]
        public string CurrencyUnitId { get; set; }

        [JsonProperty("bankBranchId")]
        public string BankBranchId { get; set; }

        [JsonProperty("iban")]
        public string Iban { get; set; }

        [JsonProperty("accountNumber")]
        public string AccountNumber { get; set; }

        [JsonProperty("bankAccountName")]
        public string BankAccountName { get; set; }

        [JsonProperty("openDate")]
        public DateTime? OpenDate { get; set; }

        [JsonProperty("totalBalance")]
        public decimal TotalBalance { get; set; }

        [JsonProperty("totalCreditBalance")]
        public decimal TotalCreditBalance { get; set; }

        [JsonProperty("bankAccountTypeId")]
        public string BankAccountTypeId { get; set; }

        [JsonProperty("status")]
        public bool Status { get; set; }
    }

    public class ForzaBankAccountAddOrUpdateRequest
    {
        [JsonProperty("id", NullValueHandling = NullValueHandling.Ignore)]
        public string Id { get; set; }

        [JsonProperty("customerId", NullValueHandling = NullValueHandling.Ignore)]
        public string CustomerId { get; set; }

        [JsonProperty("businessId")]
        public string BusinessId { get; set; }

        [JsonProperty("currencyUnitId")]
        public string CurrencyUnitId { get; set; }

        [JsonProperty("bankBranchId")]
        public string BankBranchId { get; set; }

        [JsonProperty("iban")]
        public string Iban { get; set; }

        [JsonProperty("accountNumber")]
        public string AccountNumber { get; set; }

        [JsonProperty("bankAccountName")]
        public string BankAccountName { get; set; }

        [JsonProperty("openDate")]
        public string OpenDate { get; set; }

        [JsonProperty("totalBalance")]
        public decimal TotalBalance { get; set; }

        [JsonProperty("totalCreditBalance")]
        public decimal TotalCreditBalance { get; set; }

        [JsonProperty("bankAccountTypeId")]
        public string BankAccountTypeId { get; set; }
    }

    #endregion

    #region 4. Kasa (Cashiers) Modelleri

    public class ForzaCashierDto
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("createdUserId")]
        public string CreatedUserId { get; set; }

        [JsonProperty("createdAt")]
        public DateTime? CreatedAt { get; set; }

        [JsonProperty("status")]
        public bool Status { get; set; }
    }

    public class ForzaCashierAddOrUpdateRequest
    {
        [JsonProperty("id", NullValueHandling = NullValueHandling.Ignore)]
        public string Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }
    }

    #endregion

    #region 5. Şube (Branches) Modelleri

    public class ForzaBranchDetailDto
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("groupCode")]
        public string GroupCode { get; set; }

        [JsonProperty("cityId")]
        public string CityId { get; set; }

        [JsonProperty("townId")]
        public string TownId { get; set; }

        [JsonProperty("districtId")]
        public string DistrictId { get; set; }

        [JsonProperty("neighbourhoodId")]
        public string NeighbourhoodId { get; set; }

        [JsonProperty("address")]
        public string Address { get; set; }

        [JsonProperty("postCode")]
        public string PostCode { get; set; }

        [JsonProperty("buildingName")]
        public string BuildingName { get; set; }

        [JsonProperty("doorNumber")]
        public string DoorNumber { get; set; }

        [JsonProperty("buildingNumber")]
        public string BuildingNumber { get; set; }

        [JsonProperty("eBillPk")]
        public string EBillPk { get; set; }

        [JsonProperty("eBillGb")]
        public string EBillGb { get; set; }

        [JsonProperty("eWaybillPk")]
        public string EWaybillPk { get; set; }

        [JsonProperty("eWaybillGb")]
        public string EWaybillGb { get; set; }

        [JsonProperty("status")]
        public bool Status { get; set; }
    }

    public class ForzaBranchAddOrUpdateRequest
    {
        [JsonProperty("id", NullValueHandling = NullValueHandling.Ignore)]
        public string Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("groupCode")]
        public string GroupCode { get; set; }

        [JsonProperty("cityId")]
        public string CityId { get; set; }

        [JsonProperty("townId")]
        public string TownId { get; set; }

        [JsonProperty("districtId")]
        public string DistrictId { get; set; }

        [JsonProperty("neighbourhoodId")]
        public string NeighbourhoodId { get; set; }

        [JsonProperty("address")]
        public string Address { get; set; }

        [JsonProperty("postCode")]
        public string PostCode { get; set; }

        [JsonProperty("eBillPk")]
        public string EBillPk { get; set; }

        [JsonProperty("eBillGb")]
        public string EBillGb { get; set; }

        [JsonProperty("eWaybillPk")]
        public string EWaybillPk { get; set; }

        [JsonProperty("eWaybillGb")]
        public string EWaybillGb { get; set; }
    }

    #endregion

    #region 6. Belgeler (Documents) Modelleri

    public class ForzaDocumentListResponse
    {
        [JsonProperty("rowCount")]
        public int RowCount { get; set; }

        [JsonProperty("documents")]
        public List<ForzaDocumentDto> Documents { get; set; }

        public ForzaDocumentListResponse()
        {
            Documents = new List<ForzaDocumentDto>();
        }
    }

    public class ForzaDocumentDto
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("documentTypeId")]
        public string DocumentTypeId { get; set; }

        [JsonProperty("documentTypesName")]
        public string DocumentTypesName { get; set; }

        [JsonProperty("joinType")]
        public int JoinType { get; set; }

        [JsonProperty("isInput")]
        public bool IsInput { get; set; }

        [JsonProperty("isReturn")]
        public bool IsReturn { get; set; }

        [JsonProperty("number")]
        public string Number { get; set; }

        [JsonProperty("date")]
        public DateTime? Date { get; set; }

        [JsonProperty("customerId")]
        public string CustomerId { get; set; }

        [JsonProperty("customerName")]
        public string CustomerName { get; set; }

        [JsonProperty("customerNumber")]
        public string CustomerNumber { get; set; }

        [JsonProperty("branchName")]
        public string BranchName { get; set; }

        [JsonProperty("businessName")]
        public string BusinessName { get; set; }

        [JsonProperty("grandTotal")]
        public decimal GrandTotal { get; set; }
    }

    public class ForzaDocumentAddOrUpdateRequest
    {
        [JsonProperty("id", NullValueHandling = NullValueHandling.Ignore)]
        public string Id { get; set; }

        [JsonProperty("documentTypeId")]
        public string DocumentTypeId { get; set; }

        [JsonProperty("number")]
        public string Number { get; set; }

        [JsonProperty("date")]
        public string Date { get; set; }

        [JsonProperty("customerId")]
        public string CustomerId { get; set; }

        [JsonProperty("customerAddressId")]
        public string CustomerAddressId { get; set; }

        [JsonProperty("customerName")]
        public string CustomerName { get; set; }

        [JsonProperty("branchId")]
        public string BranchId { get; set; }

        [JsonProperty("cashierId")]
        public string CashierId { get; set; }

        [JsonProperty("warehouseId")]
        public string WarehouseId { get; set; }

        [JsonProperty("businessId")]
        public string BusinessId { get; set; }

        [JsonProperty("subTotal")]
        public decimal SubTotal { get; set; }

        [JsonProperty("discountTotal")]
        public decimal DiscountTotal { get; set; }

        [JsonProperty("valueAddedTaxTotal")]
        public decimal ValueAddedTaxTotal { get; set; }

        [JsonProperty("grandTotal")]
        public decimal GrandTotal { get; set; }

        [JsonProperty("isEBill")]
        public bool IsEBill { get; set; }

        [JsonProperty("isEWaybill")]
        public bool IsEWaybill { get; set; }

        [JsonProperty("documentDescription")]
        public string DocumentDescription { get; set; }

        [JsonProperty("currencyUnitId", NullValueHandling = NullValueHandling.Ignore)]
        public string CurrencyUnitId { get; set; }

        public ForzaDocumentAddOrUpdateRequest()
        {
            Date = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss");
        }
    }

    #endregion

    #region 7. Ödeme ve Tahsilat (Payments) Modelleri

    public class ForzaPaymentListResponse
    {
        [JsonProperty("rowCount")]
        public int RowCount { get; set; }

        [JsonProperty("payments")]
        public List<ForzaPaymentDto> Payments { get; set; }

        public ForzaPaymentListResponse()
        {
            Payments = new List<ForzaPaymentDto>();
        }
    }

    public class ForzaPaymentDto
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("documentTypeId")]
        public string DocumentTypeId { get; set; }

        [JsonProperty("documentTypeName")]
        public string DocumentTypeName { get; set; }

        [JsonProperty("payNumber")]
        public string PayNumber { get; set; }

        [JsonProperty("date")]
        public DateTime? Date { get; set; }

        [JsonProperty("customerId")]
        public string CustomerId { get; set; }

        [JsonProperty("customerName")]
        public string CustomerName { get; set; }

        [JsonProperty("bankAccountId")]
        public string BankAccountId { get; set; }

        [JsonProperty("bankAccountName")]
        public string BankAccountName { get; set; }

        [JsonProperty("branchName")]
        public string BranchName { get; set; }

        [JsonProperty("businessName")]
        public string BusinessName { get; set; }

        [JsonProperty("joinType")]
        public int JoinType { get; set; }

        [JsonProperty("isInput")]
        public bool IsInput { get; set; }

        [JsonProperty("isReturn")]
        public bool IsReturn { get; set; }

        [JsonProperty("grandTotal")]
        public decimal GrandTotal { get; set; }
    }

    public class ForzaPaymentAddOrUpdateRequest
    {
        [JsonProperty("id", NullValueHandling = NullValueHandling.Ignore)]
        public string Id { get; set; }

        [JsonProperty("documentTypeId")]
        public string DocumentTypeId { get; set; }

        [JsonProperty("payNumber")]
        public string PayNumber { get; set; }

        [JsonProperty("date")]
        public string Date { get; set; }

        [JsonProperty("documentKindId", NullValueHandling = NullValueHandling.Ignore)]
        public string DocumentKindId { get; set; }

        [JsonProperty("businessId")]
        public string BusinessId { get; set; }

        [JsonProperty("branchId")]
        public string BranchId { get; set; }

        [JsonProperty("customerId", NullValueHandling = NullValueHandling.Ignore)]
        public string CustomerId { get; set; }

        [JsonProperty("bankAccountId", NullValueHandling = NullValueHandling.Ignore)]
        public string BankAccountId { get; set; }

        [JsonProperty("grandTotal")]
        public decimal GrandTotal { get; set; }

        [JsonProperty("currencyUnitId", NullValueHandling = NullValueHandling.Ignore)]
        public string CurrencyUnitId { get; set; }

        [JsonProperty("currencyUnitAmount")]
        public decimal CurrencyUnitAmount { get; set; }

        [JsonProperty("currencyUnitRate")]
        public decimal CurrencyUnitRate { get; set; }

        [JsonProperty("documentId", NullValueHandling = NullValueHandling.Ignore)]
        public string DocumentId { get; set; }

        [JsonProperty("isWriteToCustomer")]
        public bool IsWriteToCustomer { get; set; }

        [JsonProperty("specialCode1")]
        public string SpecialCode1 { get; set; }

        public ForzaPaymentAddOrUpdateRequest()
        {
            Date = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss");
            CurrencyUnitRate = 1.0m;
            IsWriteToCustomer = true;
        }
    }

    #endregion

    #region 5. Forza - Vepos Ürün Eşleştirme Modelleri

    public class VeposMappingModel
    {
        public int SiraNo { get; set; }
        public string Durum { get; set; }
        public string ProductCode { get; set; }
        public string ForzaProductName { get; set; }
        public string VeposProductName { get; set; }
        public Guid ForzaProductId { get; set; }
        public Guid VeposStockId { get; set; }
        public string MappingId { get; set; }
        public DateTime? KayitTarihi { get; set; }
        public bool KayitliMi { get; set; }
        public bool IsOrtak { get; set; }
        public bool SadeceForza { get; set; }
        public bool SadeceVepos { get; set; }
        public bool IsIdEsit
        {
            get { return IsOrtak && ForzaProductId != Guid.Empty && ForzaProductId == VeposStockId; }
        }

        public string IdDurumu
        {
            get
            {
                if (SadeceForza) return "🔴 Vepos'ta Yok";
                if (SadeceVepos) return "🟠 Forza'da Yok";
                return IsIdEsit ? "🟢 Güncellendi (Eşit)" : "⏳ Farklı ID (Güncelleme Bekliyor)";
            }
        }
        public Guid? OldProductId { get; set; }
        public bool IsSwapped { get; set; }
        public DateTime? SwappedAt { get; set; }
    }

    public class VeposSwapLogModel
    {
        public int SiraNo { get; set; }
        public Guid Id { get; set; }
        public Guid BatchId { get; set; }
        public DateTime SwapDate { get; set; }
        public string SwapDateStr
        {
            get { return SwapDate.ToString("yyyy-MM-dd HH:mm:ss"); }
        }
        public string ProductCode { get; set; }
        public string ProductName { get; set; }
        public Guid OldProductId { get; set; }
        public Guid NewVeposStockId { get; set; }
        public string AffectedTables { get; set; }
        public int UnitsCount { get; set; }
        public int BarcodesCount { get; set; }
        public int PricesCount { get; set; }
        public int CategoriesCount { get; set; }
        public int DocumentsCount { get; set; }
        public int InventoriesCount { get; set; }
        public int UnitCostsCount { get; set; }
        public string MachineName { get; set; }
        public string UserName { get; set; }
        public string UserPc
        {
            get
            {
                if (!string.IsNullOrEmpty(UserName) && !string.IsNullOrEmpty(MachineName))
                    return UserName + " (" + MachineName + ")";
                return UserName ?? MachineName ?? "";
            }
        }
        public string DatabaseName { get; set; }
        public string VeposDbName { get; set; }
        public string Status { get; set; }
        public string DurumGorunum
        {
            get { return Status == "SUCCESS" ? "✅ Başarılı" : Status; }
        }
        public string Notes { get; set; }

        public string DetayOzeti
        {
            get
            {
                return string.Format("Fiyat: {0}, Birim: {1}, Barkod: {2}, Kat: {3}, Belge: {4}, Stok: {5}",
                    PricesCount, UnitsCount, BarcodesCount, CategoriesCount, DocumentsCount, InventoriesCount);
            }
        }
    }

    public class VeposCustomerMappingModel
    {
        public int SiraNo { get; set; }
        public string Durum { get; set; }
        public string CustomerCode { get; set; }
        public string ForzaCustomerName { get; set; }
        public string VeposCustomerName { get; set; }
        public Guid ForzaCustomerId { get; set; }
        public Guid VeposCustomerId { get; set; }
        public string MappingId { get; set; }
        public DateTime? KayitTarihi { get; set; }
        public bool KayitliMi { get; set; }
        public bool IsOrtak { get; set; }
        public bool SadeceForza { get; set; }
        public bool SadeceVepos { get; set; }
        public bool IsIdEsit
        {
            get { return IsOrtak && ForzaCustomerId != Guid.Empty && ForzaCustomerId == VeposCustomerId; }
        }

        public string IdDurumu
        {
            get
            {
                if (SadeceForza) return "🔴 Vepos'ta Yok";
                if (SadeceVepos) return "🟠 Forza'da Yok";
                return IsIdEsit ? "🟢 Güncellendi (Eşit)" : "⏳ Farklı ID (Güncelleme Bekliyor)";
            }
        }
        public Guid? OldCustomerId { get; set; }
        public bool IsSwapped { get; set; }
        public DateTime? SwappedAt { get; set; }
    }

    public class VeposCustomerSwapLogModel
    {
        public int SiraNo { get; set; }
        public Guid Id { get; set; }
        public Guid BatchId { get; set; }
        public DateTime SwapDate { get; set; }
        public string SwapDateStr
        {
            get { return SwapDate.ToString("yyyy-MM-dd HH:mm:ss"); }
        }
        public string CustomerCode { get; set; }
        public string CustomerName { get; set; }
        public Guid OldCustomerId { get; set; }
        public Guid NewVeposCustomerId { get; set; }
        public string AffectedTables { get; set; }
        public int DocumentsCount { get; set; }
        public int OrdersCount { get; set; }
        public int AddressesCount { get; set; }
        public int CategoriesCount { get; set; }
        public int BankAccountsCount { get; set; }
        public int PaymentsCount { get; set; }
        public string MachineName { get; set; }
        public string UserName { get; set; }
        public string UserPc
        {
            get
            {
                if (!string.IsNullOrEmpty(UserName) && !string.IsNullOrEmpty(MachineName))
                    return UserName + " (" + MachineName + ")";
                return UserName ?? MachineName ?? "";
            }
        }
        public string DatabaseName { get; set; }
        public string VeposDbName { get; set; }
        public string Status { get; set; }
        public string DurumGorunum
        {
            get { return Status == "SUCCESS" ? "✅ Başarılı" : Status; }
        }
        public string Notes { get; set; }

        public string DetayOzeti
        {
            get
            {
                return string.Format("Belge: {0}, Sipariş: {1}, Adres: {2}, Kategori: {3}, Banka: {4}",
                    DocumentsCount, OrdersCount, AddressesCount, CategoriesCount, BankAccountsCount);
            }
        }
    }

    #endregion
}

