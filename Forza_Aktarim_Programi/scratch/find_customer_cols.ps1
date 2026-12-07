$conn = New-Object System.Data.SqlClient.SqlConnection('Server=.;Database=FORZADB;User ID=sa;Password=vega1234;')
$conn.Open()
$q = @"
SELECT 
    t.name AS TableName, 
    c.name AS ColumnName,
    ty.name AS TypeName
FROM sys.tables t
INNER JOIN sys.columns c ON t.object_id = c.object_id
INNER JOIN sys.types ty ON c.user_type_id = ty.user_type_id
WHERE (c.name LIKE '%Customer%' OR c.name = 'CustomerId')
  AND ty.name = 'uniqueidentifier'
ORDER BY t.name, c.name;
"@
$cmd = New-Object System.Data.SqlClient.SqlCommand($q, $conn)
$da = New-Object System.Data.SqlClient.SqlDataAdapter($cmd)
$dt = New-Object System.Data.DataTable
$da.Fill($dt) | Out-Null
$conn.Close()
$dt | Format-Table -AutoSize
