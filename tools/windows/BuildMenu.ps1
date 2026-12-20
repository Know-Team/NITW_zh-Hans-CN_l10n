#requires -Version 7.0
param(
    [Parameter(Mandatory)][string]$OriginalDll,
    [Parameter(Mandatory)][string]$ManagedDir,
    [Parameter(Mandatory)][string]$ILLinkTools,
    [Parameter(Mandatory)][string]$OutputDir
)
$ErrorActionPreference='Stop'
$src=$PSScriptRoot
$original=(Resolve-Path -LiteralPath $OriginalDll).Path
$managed=(Resolve-Path -LiteralPath $ManagedDir).Path
$tools=(Resolve-Path -LiteralPath $ILLinkTools).Path
if(Test-Path -LiteralPath $OutputDir){throw 'Choose a new build directory'}
$build=(New-Item -ItemType Directory -Path $OutputDir).FullName
$null=New-Item -ItemType Directory -Path "$build\ref","$build\out"
Add-Type -Path "$tools\net8.0\Mono.Cecil.dll"
$csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /utf8output "/out:$build\MouseTests.exe" "$src\PersonalMenu.cs" "$src\MouseTests.cs"
if($LASTEXITCODE){throw 'compile tests'}
& "$build\MouseTests.exe"
if($LASTEXITCODE){throw 'mouse tests'}
if((Get-FileHash -LiteralPath $original).Hash -ne '99DDAF848C05B3F1B355C0D4F0234A5DED6982C5C41672F9867E84C2A6C1758F'){throw 'Wrong base'}
$resolver=[Mono.Cecil.DefaultAssemblyResolver]::new()
$resolver.AddSearchDirectory($managed)
$reader=[Mono.Cecil.ReaderParameters]::new()
$reader.AssemblyResolver=$resolver
$asm=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($original,$reader)
$m=$asm.MainModule
$op=[Mono.Cecil.Cil.OpCodes]
function Find-Method($type,$method){
    $matchesFound=@($m.GetType($type).Methods|Where-Object Name -eq $method)
    if($matchesFound.Count -ne 1){throw "method $type $method"}
    return $matchesFound[0]
}
$fields=@('TitleBrain.selectedMenuItem','TitleBrain.hasFocus','ExtrasMenu.selectedIndex','OptionsMenuItem.index','OptionsMenuItem.percent','OptionsMenuItem.holdingButtonDown','OptionsMenuItem.holdingButtonTimer')
foreach($entry in $fields){
    $type,$field=$entry.Split('.')
    ($m.GetType($type).Fields|Where-Object Name -eq $field).IsPublic=$true
}
(Find-Method OptionsMenu SelectMenuItem).IsPublic=$true
(Find-Method OptionsMenuItem Adjust).IsPublic=$true
$asm.Write("$build\ref\Assembly-CSharp.dll")
& $csc /nologo /noconfig /nostdlib /target:library /optimize+ "/r:$managed\mscorlib.dll" "/r:$managed\System.dll" "/r:$managed\UnityEngine.dll" "/r:$build\ref\Assembly-CSharp.dll" "/out:$build\out\PersonalMenu.dll" "$src\PersonalMenu.cs"
if($LASTEXITCODE){throw 'compile'}
$asm.Dispose()
$cecil="$tools\net472\Mono.Cecil.dll"
Copy-Item -LiteralPath $cecil -Destination "$build\Mono.Cecil.dll" -Force
& $csc /nologo /utf8output "/r:$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\netstandard.dll" "/r:$cecil" "/out:$build\Link.exe" "$src\Link.cs"
if($LASTEXITCODE){throw 'compile linker'}
& "$build\Link.exe" "$build\ref\Assembly-CSharp.dll" "$build\out\PersonalMenu.dll" "$build\linked.dll"
if($LASTEXITCODE){throw 'link'}
$asm=[Mono.Cecil.AssemblyDefinition]::ReadAssembly("$build\linked.dll",$reader)
$m=$asm.MainModule
# Only the compile-time reference exposed these fields publicly. Keep them
# nonpublic in the game so Unity does not treat them as new serialized fields.
foreach($entry in $fields){
    $type,$field=$entry.Split('.')
    ($m.GetType($type).Fields|Where-Object Name -eq $field).IsAssembly=$true
}
(Find-Method OptionsMenu SelectMenuItem).IsAssembly=$true
(Find-Method OptionsMenuItem Adjust).IsAssembly=$true
function Import-MenuMethod($name){
    Find-Method PersonalMenu $name
}
function Insert-First($method,$name,$mode){
    $il=$method.Body.GetILProcessor()
    $head=$method.Body.Instructions[0]
    if($mode -ne 'always'){$il.InsertBefore($head,$il.Create($op::Ldarg_0))}
    $il.InsertBefore($head,$il.Create($op::Call,(Import-MenuMethod $name)))
    if($mode -ne 'always'){
        $il.InsertBefore($head,$il.Create($op::Brfalse,$head))
        if($mode -eq 'true'){$il.InsertBefore($head,$il.Create($op::Ldc_I4_1))}
        $il.InsertBefore($head,$il.Create($op::Ret))
    }
}
function Add-MouseAlternative($method,$offset,$expected,$name){
    $at=($method.Body.Instructions|Where-Object Offset -eq $offset)
    if($at.Operand.Name -ne $expected){throw "missing $expected"}
    $il=$method.Body.GetILProcessor()
    $next=$at.Next
    if($name -ne 'ExtraBack'){$il.InsertBefore($next,$il.Create($op::Ldarg_0))}
    $il.InsertBefore($next,$il.Create($op::Call,(Import-MenuMethod $name)))
    $il.InsertBefore($next,$il.Create($op::Or))
}
Insert-First (Find-Method TitleBrain Update) Visible always
Insert-First (Find-Method TitleBrain GetAdvanceDown) Title true
Insert-First (Find-Method OptionsMenu Update) Options void
Add-MouseAlternative (Find-Method ExtrasMenu Update) 0x8d IsConfirmOrInteractDown Extra
Add-MouseAlternative (Find-Method ExtrasMenu Update) 0xb0 IsCancelInputDown ExtraBack
Add-MouseAlternative (Find-Method OptionsMenuItem Update) 0x399 IsConfirmOrInteract Hold
$leave=[Mono.Cecil.MethodDefinition]::new('OnDisable',[Mono.Cecil.MethodAttributes]::Private -bor [Mono.Cecil.MethodAttributes]::HideBySig,$m.TypeSystem.Void)
$m.GetType('TitleBrain').Methods.Add($leave)
$il=$leave.Body.GetILProcessor()
$il.Emit($op::Call,(Import-MenuMethod 'Leave'))
$il.Emit($op::Ret)
$asm.Write("$build\out\Assembly-CSharp.dll")
$asm.Dispose()
$verify=[Mono.Cecil.AssemblyDefinition]::ReadAssembly("$build\out\Assembly-CSharp.dll",$reader)
$m=$verify.MainModule
$originalAsm=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($original,$reader)
if(Compare-Object $originalAsm.MainModule.AssemblyReferences.FullName $m.AssemblyReferences.FullName){throw 'dependency drift'}
if($m.Types.Count -ne $originalAsm.MainModule.Types.Count+1 -or !$m.GetType('PersonalMenu')){throw 'unexpected types'}
$routes=@()
foreach($n in 'TitleBrain','OptionsMenu','OptionsMenuItem','ExtrasMenu','PersonalMenu'){
    $t=$m.GetType($n)
    if($n -ne 'PersonalMenu'){
        $before=$originalAsm.MainModule.GetType($n)
        if(Compare-Object @($before.Fields|Where-Object IsPublic|ForEach-Object FullName) @($t.Fields|Where-Object IsPublic|ForEach-Object FullName)){throw 'serialization drift'}
    }
    foreach($method in $t.Methods){
        foreach($ins in $method.Body.Instructions){
            if($ins.OpCode.OperandType -eq 'ShortInlineBrTarget' -and [Math]::Abs($ins.Operand.Offset-$ins.Next.Offset) -gt 127){throw 'bad jump'}
            if($ins.Operand -is [Mono.Cecil.MethodReference] -or $ins.Operand -is [Mono.Cecil.FieldReference]){
                if($n -eq 'PersonalMenu'){
                    $resolved=$ins.Operand.Resolve()
                    if(!$resolved){throw "missing $ins"}
                    if($resolved.DeclaringType.Name -ne 'PersonalMenu' -and !$resolved.IsAssembly -and !$resolved.IsPublic){throw "inaccessible $ins"}
                }elseif($ins.Operand.DeclaringType.Name -eq 'PersonalMenu'){
                    $routes+=($n+'.'+$method.Name+' -> '+$ins.Operand.Name)
                }
            }
        }
    }
}
$routes
if($routes.Count -ne 7){throw 'unexpected hook count'}
$verify.Dispose()
$originalAsm.Dispose()
Get-FileHash "$build\out\Assembly-CSharp.dll" |Format-List Path,Hash
