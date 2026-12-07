$asm = [Reflection.Assembly]::LoadFrom("D:\Basic Program\WebServis\Forzaktarim\Forza_Aktarim_Programi\ForzaAktarim\bin\Release\ForzaVegaSql.dll")
$t = $asm.GetType("VeriVegaBaglanti.VeriBaglayici")
$m = $t.GetMethod("ComboBoxDoldur")
$mod = $asm.GetModules()[0]
$body = $m.GetMethodBody()
$il = $body.GetILAsByteArray()

$i = 0
while ($i -lt $il.Length) {
    $op = $il[$i]
    $offset = $i
    $i++
    $str = ""
    if ($op -eq 0x72) {
        $tok = [BitConverter]::ToInt32($il, $i)
        $i += 4
        try { $str = "ldstr '$($mod.ResolveString($tok))'" } catch { $str = "ldstr (tok $tok)" }
    }
    elseif ($op -eq 0x28 -or $op -eq 0x6f) {
        $tok = [BitConverter]::ToInt32($il, $i)
        $i += 4
        try { 
            $member = $mod.ResolveMember($tok)
            $str = "call $($member.DeclaringType.Name)::$($member.Name)" 
        } catch { $str = "call (tok $tok)" }
    }
    else {
        $str = "0x{0:X2}" -f $op
    }
    Write-Host ("{0:X4} : {1}" -f $offset, $str)
}
