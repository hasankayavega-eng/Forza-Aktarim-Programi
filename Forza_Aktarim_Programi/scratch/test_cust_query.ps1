$fDb = 'FORZADB'
$vDb = 'vepos'
$q = @"
SELECT TOP 5 
    COALESCE(c.CustomerNumber, v.KODU) AS CustomerCode,
    ISNULL(c.Name, '-') AS ForzaCustomerName,
    ISNULL(COALESCE(v.FIRMAADI, v.ADI), '-') AS VeposCustomerName,
    ISNULL(c.Id, '00000000-0000-0000-0000-000000000000') AS ForzaCustomerId,
    ISNULL(v.IND, '00000000-0000-0000-0000-000000000000') AS VeposCustomerId,
    CASE 
        WHEN c.CustomerNumber IS NOT NULL AND v.KODU IS NOT NULL THEN 'Ortak'
        WHEN c.CustomerNumber IS NOT NULL THEN 'Forza'
        ELSE 'Vepos'
    END AS Durum
FROM [$fDb]..[Customers] c WITH (NOLOCK)
FULL OUTER JOIN [$vDb]..[TBLSPOSCARILER] v WITH (NOLOCK)
    ON LTRIM(RTRIM(c.CustomerNumber)) = LTRIM(RTRIM(v.KODU))
ORDER BY Durum, CustomerCode;
"@
$conn = New-Object System.Data.SqlClient.SqlConnection('Server=.;Database=FORZADB;User ID=sa;Password=vega1234;')
$conn.Open()
$cmd = New-Object System.Data.SqlClient.SqlCommand($q, $conn)
$da = New-Object System.Data.SqlClient.SqlDataAdapter($cmd)
$dt = New-Object System.Data.DataTable
$da.Fill($dt) | Out-Null
$conn.Close()
$dt | Format-Table -AutoSize
