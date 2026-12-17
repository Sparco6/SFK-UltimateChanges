param([string]$GamePath='D:/Hry/SteamLibrary/steamapps/common/Super Fantasy Kingdom',[switch]$InspectSaves)
$ErrorActionPreference='Stop'
$g=$GamePath
$m="$g/Super Fantasy Kingdom_Data/Managed"
foreach($item in @("$g/BepInEx/core/0Harmony.dll","$g/BepInEx/core/BepInEx.dll","$m/UnityEngine.CoreModule.dll","$m/Newtonsoft.Json.dll","$m/Assembly-CSharp.dll")){[void][Reflection.Assembly]::LoadFrom($item)}
$assembly=[Reflection.Assembly]::LoadFrom((Join-Path $PSScriptRoot 'UltimateChanges.dll'))
$r=$assembly.GetType("CampaignRules")
$p=$assembly.GetType("CampaignProfile")
$flags=[Reflection.BindingFlags]'Static,NonPublic'
$rules=$r.GetField("Ordered",$flags).GetValue($null)

$instance=[Reflection.BindingFlags]'Instance,NonPublic'
$set=$p.GetMethod('Set',$instance)
$read=$p.GetMethod('Read',$instance)
$reset=$p.GetMethod('Reset',$instance)
$validate=$p.GetMethod('Validate',$instance)
$profile=[Activator]::CreateInstance($p)
$local=0
foreach($def in $rules){
    $fields=@{}
    foreach($field in $def.GetType().GetFields($instance)){$fields[$field.Name]=$field.GetValue($def)}
    $key=$fields.Key
    if($read.Invoke($profile,@($key,$null)) -ne $fields.Normal){throw "Wrong default $key"}
    $set.Invoke($profile,@($key,$fields.Max,$null))
    if($read.Invoke($profile,@($key,$null)) -ne $fields.Max){throw "Wrong maximum $key"}
    if($fields.Local){
        $local++
        $id='entity/example'
        $set.Invoke($profile,@($key,$fields.Min,$id))
        if($read.Invoke($profile,@($key,$id)) -ne $fields.Min){throw "Wrong override $key"}
        $reset.Invoke($profile,@($key,$id))
        if($read.Invoke($profile,@($key,$id)) -ne $fields.Max){throw "Inheritance failed for $key"}
    }
    $reset.Invoke($profile,@($key,$null))
    if($read.Invoke($profile,@($key,$null)) -ne $fields.Normal){throw "Reset failed $key"}
    foreach($bad in @([single]::NaN,[single]::PositiveInfinity,[single]($fields.Max+1),[single]($fields.Min-1))){
        $rejected=$false
        try{$set.Invoke($profile,@($key,$bad,$null))}catch{if($_.Exception.GetBaseException() -is [ArgumentOutOfRangeException]){$rejected=$true}else{throw}}
        if(!$rejected){throw "Accepted invalid $bad for $key"}
    }
}
$modes=$r.GetField('Modes',$flags).GetValue($null)
foreach($mode in $modes){
    $profile.Mode=$mode
    $validate.Invoke($profile,$null)
}
if($profile.Values.Count -or $profile.Overrides.Count){throw 'Residual settings'}
"Validated $($rules.Count) rules with $local local overrides and $($modes.Count) modes"
$settings=$r.GetField('Settings',$flags).GetValue($null)
$profile.ScoutType='entity/Archer'
$profile.Allowed.Add('entity/Slime')
$set.Invoke($profile,@('Units.damage',[single]1.25,'entity/Archer'))
$json=[Newtonsoft.Json.JsonConvert]::SerializeObject($profile,$settings)
$restored=[Newtonsoft.Json.JsonConvert]::DeserializeObject($json,$p,$settings)
$validate.Invoke($restored,$null)
if($read.Invoke($restored,@('Units.damage','entity/Archer')) -ne 1.25 -or $restored.ScoutType -ne 'entity/Archer' -or $restored.Allowed.Count -ne 1){throw 'Profile roundtrip failed'}
foreach($wrong in @($json.Replace('"Version":4','"Version":5'),$json.Replace('"Allowed"','"Illegal"'),$json.Replace('"Excluded":[]','"Excluded":["entity/Slime"]'),($json+'{}'))){
    $rejected=$false
    try{
        $invalid=[Newtonsoft.Json.JsonConvert]::DeserializeObject($wrong,$p,$settings)
        $validate.Invoke($invalid,$null)
    }catch{$rejected=$true}
    if(!$rejected){throw "Accepted invalid JSON $wrong"}
}
$exp=$assembly.GetType("Expedition")
$state=[Newtonsoft.Json.JsonConvert]::DeserializeObject('{"Run":"demo","BossWins":4,"BossClaims":3,"BossPicks":[1,1,1,0,0,0],"Veterans":{"11":{"Ranks":1,"Path":"Sniper","Experience":120}},"Allies":{"11":"entity/Slime"},"Pens":{"entity/Slime":{"Species":"Slime","Element":1,"Health":72,"Power":14,"Count":1,"Raised":1}},"Mutations":{"11":3},"Districts":{"Well@0,0":8,"Castle@0,1":9,"Wood@0,2":10,"Farm@0,3":11,"Bakery@0,4":12,"Well@0,5":13,"Tavern@0,6":14},"ExtraWeeks":1}',$exp,$settings)
$saved=[Newtonsoft.Json.JsonConvert]::SerializeObject($state,$settings)
$again=[Newtonsoft.Json.JsonConvert]::DeserializeObject($saved,$exp,$settings)
$reloaded=$again.Pens[$again.Allies[11]]
if($again.Mutations[11] -ne 3 -or $reloaded.Species -ne 'Slime' -or $reloaded.Element -ne 1 -or $reloaded.Health -ne 72 -or $reloaded.Power -ne 14){throw 'Companion roundtrip failed'}
foreach($id in 9..14){if(!$again.Districts.ContainsValue($id)){throw "Lost annex $id"}}
if($again.BossWins-$again.BossClaims -ne 1 -or $again.BossPicks[2] -ne 1 -or $again.Veterans[11].Path -ne 'Sniper' -or $again.Pens[$again.Allies[11]].Raised -ne 1 -or $again.Districts['Well@0,0'] -ne 8 -or $again.ExtraWeeks -ne 1){throw 'Expedition roundtrip failed'}
'Profile and expedition JSON roundtrip, invalid profile rejection passed'
$starKey=$r.GetMethod('StarKey',$flags)
$keys=@{}
foreach($slot in 0..4){
    foreach($race in 0..8){
        $id=$starKey.Invoke($null,@($slot,$race))
        if($keys.ContainsKey($id)){throw "Shared star key $id"}
        if($slot -eq 0 -and $id -ne "Kingdom$race"){throw "Legacy key changed"}
        $keys[$id]=$true
    }
}
"Validated $($keys.Count) unique star settings across 5 slots including legacy keys"

$checkRun=$r.GetMethod('ValidateRun',$flags)
$checkRun.Invoke($null,@($again,'demo'))
foreach($case in @('wrong slot','missing species','wrong reward count','negative captures','invalid district','missing picks','wrong creature','bad element','negative power','orphan evolution','missing fallen','wrong fallen species','fallen boss','fallen stock')){
    $badState=[Newtonsoft.Json.JsonConvert]::DeserializeObject($saved,$exp,$settings)
    switch($case){
        'wrong slot'{$badState.Run='other'}
        'missing fallen'{$badState.FallenKey='entity/Slime'}
        'wrong fallen species'{$badState.FallenKey='entity/Bat';$badState.Fallen=$badState.Pens['entity/Slime'];$badState.Fallen.Count=0;$badState.Fallen.Raised=0}
        'fallen boss'{$badState.FallenKey='entity/Slime';$badState.Fallen=$badState.Pens['entity/Slime'];$badState.Fallen.Count=0;$badState.Fallen.Raised=0;$badState.Fallen.Tier=2}
        'fallen stock'{$badState.FallenKey='entity/Slime';$badState.Fallen=$badState.Pens['entity/Slime']}
        'wrong creature'{$badState.Pens['entity/Slime'].Species='Bat'}
        'bad element'{$badState.Pens['entity/Slime'].Element=9999}
        'negative power'{$badState.Pens['entity/Slime'].Power=-1}
        'orphan evolution'{$badState.Allies.Clear()}
        'missing species'{$badState.Pens.Clear()}
        'wrong reward count'{$badState.BossClaims=4}
        'negative captures'{$badState.Pens['entity/Slime'].Count=-1}
        'invalid district'{$badState.Districts['Well@0,0']=99}
        'missing picks'{$badState.Picks=$null}
    }
    $rejected=$false
    try{$checkRun.Invoke($null,@($badState,'demo'))}catch{if($_.Exception.GetBaseException() -is [IO.InvalidDataException]){$rejected=$true}else{throw}}
    if(!$rejected){throw "Accepted expedition with $case"}
}
'Expedition identity and corruption checks passed'
$rare=$r.GetMethod('EffectiveChance',$flags)
$hire=$r.GetMethod('HirePrice',$flags)
$r.GetField('Run',$flags).SetValue($null,$again)
$active=$r.GetField('Current',$flags).GetValue($null)
$slime=$again.Pens['entity/Slime']
$slime.Raised=0
foreach($tier in 0..2){
    $slime.Tier=$tier
    foreach($rarity in 0..3){
        $set.Invoke($active,@('rarity',[single]$rarity,'entity/Slime'))
        if($rare.Invoke($null,@([single]60,$rarity)) -ne 60/(1+$rarity)){throw 'Capture scaling failed'}
        if($hire.Invoke($null,@('entity/Slime')) -ne 10*(1+$rarity)*(1+2*$tier)){throw 'Hire cost failed'}
    }
}
$slime.Raised=1
if($hire.Invoke($null,@('entity/Slime')) -ne 0){throw 'Tower revival was charged'}
'Validated rarity, price and tower revival for all three monster tiers'
Add-Type -AssemblyName System.IO.Compression
$writer=$assembly.GetType("EditorSession").GetMethod('ArchiveEntry',$flags)
$stream=[IO.MemoryStream]::new()
try{
    $zip=[IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Create,$true)
    try{$writer.Invoke($null,@($zip,$PSCommandPath))}finally{$zip.Dispose()}
    $stream.Position=0
    $zip=[IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Read)
    try{
        $entry=$zip.GetEntry([IO.Path]::GetFileName($PSCommandPath))
        $inputStream=$entry.Open()
        try{
            if((Get-FileHash -InputStream $inputStream).Hash -ne (Get-FileHash -LiteralPath $PSCommandPath).Hash){throw 'ZIP mismatch'}
        }finally{$inputStream.Dispose()}
    }finally{$zip.Dispose()}
}finally{$stream.Dispose()}
'ZIP entry byte comparison passed'
$split=$r.GetMethod('SplitExperience',$flags)
$cases=0
foreach($ceiling in @(500,999,20000000,39999999)){
    foreach($previous in @(0,($ceiling-1),$ceiling,($ceiling+1))){
        foreach($award in @(0,1,100,1000000000)){
            $params=[object[]]@($previous,$award,$ceiling,0)
            $delta=$split.Invoke($null,$params)
            if($delta -ne [Math]::Min($award,[Math]::Max(0,($ceiling-$previous))) -or ($delta+$params[3]) -ne $award){throw "Incorrect XP split $previous $award $ceiling"}
            $cases++
        }
    }
}
"Validated $cases experience transitions across unit and hero thresholds"
$art=Get-Content (Join-Path $PSScriptRoot 'KingdomArt.cs') -Raw
$stockData=[regex]::Match($art,'(?s)stockArt=\{(.*?)\};').Groups[1].Value
$resourceIcons=[regex]::Matches($stockData,'"([.#wsgcbr/]{110,})"')
if($resourceIcons.Count -ne 3){throw 'Missing resource icon'}
foreach($sprite in $resourceIcons){
    $pixels=$sprite.Groups[1].Value.Split('/')
    if($pixels.Count -ne 11 -or ($pixels|Where-Object Length -ne 11)){throw 'Invalid resource glyph'}
}
'Validated three stock sprites and 363 pixels'
$icons=[regex]::Matches($art,'"([.xw/]+)"')
if($icons.Count -ne $r.GetField('Modes',$flags).GetValue($null).Length+8){throw 'Missing mode or annex emblem'}
foreach($icon in $icons){
    $rows=$icon.Groups[1].Value.Split('/')
    if($rows.Count -ne 9 -or ($rows|Where-Object Length -ne 9)){throw $icon.Value}
}
if(($icons.Value | Sort-Object -Unique).Count -ne $icons.Count){throw 'Duplicate mode emblem'}
Write-Output "Validated $($icons.Count) distinct 9x9 mode and annex emblems"
$rushSchool=$r.GetMethod('RushSchool',$flags)
$heroReceiver=[SuperFantasyKingdom.HeroHealth].GetMethod('ReceiveDamage')
if($heroReceiver.DeclaringType -ne [SuperFantasyKingdom.UnitHealth] -or $heroReceiver.GetParameters()[0].ParameterType -ne [SuperFantasyKingdom.Damage]){throw 'Unexpected boss hit receiver'}
$elementCases=0
foreach($original in [Enum]::GetValues($rushSchool.ReturnType)){
    foreach($chosen in -1..10){
        foreach($status in @($true,$false)){
            foreach($leak in @($true,$false)){
                foreach($power in -1,0,10){
                    $value=$rushSchool.Invoke($null,@($original,$chosen,$status,$leak,[single]$power))
                    $expected=[int]$original
                    if($power -gt 0 -and !$status -and !$leak -and $chosen -ge 0 -and $chosen -le 9){$expected=$chosen}
                    if([int]$value -ne $expected){throw 'Boss element mismatch'}
                    $elementCases++
                }
            }
        }
    }
}
"Validated $elementCases boss hit element cases and hero receiver signature"
$encType=$assembly.GetType('CampaignRules+RushEncounter')
$stepRush=$encType.GetMethod('Advance',$instance)
$healRush=$r.GetMethod('RushHealth',$flags)
foreach($interval in 0..60){
    $enc=[Activator]::CreateInstance($encType,$true)
    $called=0
    foreach($second in 1..120){
        $called+=$stepRush.Invoke($enc,@($true,[single]50,[single]100,$interval))
    }
    $want=0
    if($interval -gt 0){$want=[Math]::Floor(120/$interval)}
    if($called -ne $want){throw "Summon interval $interval"}
    foreach($hp in 49,60,49,0){
        $got=$stepRush.Invoke($enc,@($true,[single]$hp,[single]100,0))
        if($got -ne 0 -and $got -ne 2){throw 'Unexpected summon'}
        $called+=$got
    }
    if($called -ne ($want+2)){throw 'Ambush did not fire exactly once'}
}
foreach($hp in 0..100){
    foreach($rate in 0,0.5,5){
        $newHp=$healRush.Invoke($null,@([single]$hp,[single]100,[single]$rate))
        $expectedHp=if($hp -eq 0){0}else{[Math]::Min(100.0,($hp+$rate))}
        if([Math]::Abs($newHp-$expectedHp) -gt .0001){throw 'Invalid boss regeneration'}
    }
}
'Validated 61 summon intervals, one-shot ambush and 303 regeneration cases'
$sample=$r.GetMethod('SampleFrame',$flags)
foreach($length in 1..24){
    foreach($sourceLength in 1..32){
        $prior=-1
        for($i=0;$i -lt $length;$i++){
            $frame=$sample.Invoke($null,@($i,$length,$sourceLength))
            if($frame -lt $prior -or $frame -ge $sourceLength -or $frame -lt 0 -or ($i -eq 0 -and $frame -ne 0)){throw "Invalid sprite index $frame at $i / $length"}
            $prior=$frame
        }
        if($length -gt 1 -and $prior -ne ($sourceLength-1)){throw 'Missing final sprite'}
    }
}
'Validated 768 animation length pairs'
$advance=$r.GetMethod('AdvanceRest',$flags)
$pending=$r.GetField('repeatBoss',$flags)
$remaining=$r.GetField('restRemaining',$flags)
$indexField=$r.GetField('sequenceIndex',$flags)
$leftField=$r.GetField('bossesLeft',$flags)
$clearChain=$r.GetMethod('ClearSequence',$flags)
$seconds=$r.GetProperty('RestSeconds',$flags)
$nextEncounter=$r.GetProperty('NextEncounter',$flags)
$totalEncounters=$r.GetProperty('EncounterTotal',$flags)
try{
    foreach($total in 2..11){
        $pending.SetValue($null,$true)
        foreach($next in 2..$total){
            $indexField.SetValue($null,($next-2))
            $leftField.SetValue($null,($total-$next+1))
            if($totalEncounters.GetValue($null) -ne $total -or $nextEncounter.GetValue($null) -ne $next){throw 'Boss position mismatch'}
            foreach($rest in 1,5,60){
                $timer=$advance.Invoke($null,@([single]$rest,[single]0.25,$false))
                $timer=$advance.Invoke($null,@($timer,[single]120,$true))
                $remaining.SetValue($null,$timer)
                if($seconds.GetValue($null) -ne $rest -or $timer -ne ($rest-0.25)){throw 'Overlay consumed intermission'}
                $remaining.SetValue($null,$advance.Invoke($null,@($timer,[single]($rest-0.25),$false)))
                if($seconds.GetValue($null) -ne 0){throw 'Intermission failed to expire'}
            }
        }
        $clearChain.Invoke($null,@())
        if($seconds.GetValue($null) -ne -1){throw 'Stale boss countdown'}
    }
}finally{$clearChain.Invoke($null,@())}
'Validated 165 intermission timers and encounter positions across 10 chain lengths'
$evolve=$r.GetMethod('ApplyEvolution',$flags)
$evolutions=0
foreach($level in 0..10){
    foreach($stock in 0..1){
        foreach($copies in 0..2){
            foreach($raised in 0..$copies){
                foreach($catalyst in @($true,$false)){
                    $trial=[Newtonsoft.Json.JsonConvert]::DeserializeObject($saved,$exp,$settings)
                    $trial.Mutations[11]=$level
                    $trial.Catalysts=$stock
                    $creature=$trial.Pens['entity/Slime']
                    $creature.Count=$copies
                    $creature.Raised=$raised
                    $paramsEvo=@($trial,11,$level,$catalyst)
                    $allowed=$level -lt 10 -and (($catalyst -and $stock -gt 0) -or (!$catalyst -and $copies -gt 0))
                    if($evolve.Invoke($null,$paramsEvo) -ne $allowed){throw 'Evolution availability mismatch'}
                    if($evolve.Invoke($null,$paramsEvo)){throw 'Stale evolution applied twice'}
                    $left=$copies-[int]($allowed -and !$catalyst)
                    if($trial.Mutations[11] -ne ($level+[int]$allowed) -or $trial.Catalysts -ne ($stock-[int]($allowed -and $catalyst)) -or $creature.Count -ne $left -or $creature.Raised -ne [Math]::Min($raised,$left)){throw 'Evolution cost mismatch'}
                    $evolutions++
                }
            }
        }
    }
}
"Validated $evolutions evolution payments, tier caps and stale retries"
$payment=$r.GetMethod('PayMaterials',$flags)
$paymentCases=0
foreach($cost in 1..4){
    foreach($taken in 0..5){
        foreach($result in @('ok','false','exception')){
            $wallet=@{amount=10}
            $balance=[Func[int]]{return $wallet.amount}
            $charge=[Func[bool]]{$wallet.amount-=$taken;if($result -eq 'exception'){throw 'payment interrupted'};return ($result -eq 'ok')}
            $refund=[Action[int]]{param($qty) $wallet.amount+=$qty}
            $success=$false
            try{$success=$payment.Invoke($null,@($cost,$balance,$charge,$refund))}
            catch{if($result -ne 'exception' -or $_.Exception.ToString() -notmatch 'payment interrupted'){throw}}
            $expected=($taken -eq $cost -and $result -eq 'ok')
            if($success -ne $expected -or $wallet.amount -ne (10-([int]$expected*$cost))){throw "Payment mismatch $cost $taken $result"}
            $paymentCases++
        }
    }
}
"Validated $paymentCases exact, partial, excessive and interrupted recipe payments"
$percent=$r.GetMethod('RewardPercent',$flags)
$factor=$r.GetMethod('StackedFactor',$flags)
$expectedRates=@(15,12,10,8,20,20)
foreach($index in 0..5){
    foreach($count in 0..120){
        $expect=$expectedRates[$index]*$count
        $total=$percent.Invoke($null,@($index,[long]$count))
        $actual=$factor.Invoke($null,@($index,$count))
        if($total -ne $expect -or [math]::Abs($actual-(1+$expect/100.0)) -gt 0.00001){throw "Reward $index mismatch at $count picks"}
    }
}
'Validated 726 reward totals and gameplay multipliers'
$draw=$r.GetMethod('DrawCards',$flags)
foreach($index in 0..127){
    $seed=731+7919*$index
    $first=$draw.Invoke($null,@($state.Run,$seed))
    $second=$draw.Invoke($null,@($again.Run,$seed))
    if($first.Length -ne 3 -or ($first|Sort-Object -Unique).Count -ne 3 -or ($first -join ',') -ne ($second -join ',') -or ($first|Where-Object {$_ -lt 0 -or $_ -ge 8})){throw "Reward draw failed at $index"}
}
'Validated 128 distinct-card offers across JSON reload'
# Exercise the exact sidecar writer on synthetic data only.
$diskPath=[IO.Path]::Combine($PSScriptRoot,'UC4-test-'+[Guid]::NewGuid().ToString('N')+'.json')
$writer=$r.GetMethod('WriteExpedition',$flags)
$reader=$r.GetMethod('ReadExpedition',$flags)
try{
    $record=[Newtonsoft.Json.JsonConvert]::DeserializeObject($saved,$exp,$settings)
    $record.Paid['Well@0,0']=22
    $record.BaitDay=12
    $record.Remains=17
    $record.Catalysts=4
    $record.FallenKey='entity/Slime'
    $record.Fallen=[Newtonsoft.Json.JsonConvert]::DeserializeObject('{"Species":"Slime","Element":1,"Health":72,"Power":14}',$assembly.GetType("Captive"),$settings)
    $record.Forge=3
    $blueVet=[Activator]::CreateInstance($assembly.GetType("Veteran"),$true)
    $blueVet.Blue=3
    $record.Veterans[777]=$blueVet
    $writer.Invoke($null,@($diskPath,$record,'demo'))
    $record.BossClaims++
    $record.BossPicks[3]++
    $record.TrainingDay=13
    $writer.Invoke($null,@($diskPath,$record,'demo'))
    $previous=$reader.Invoke($null,@(($diskPath+'.bak'),'demo'))
    $latest=$reader.Invoke($null,@($diskPath,'demo'))
    if($previous.BossClaims -ne 3 -or $latest.BossClaims -ne 4 -or $latest.BossPicks[3] -ne 1 -or $latest.Paid['Well@0,0'] -ne 22 -or $latest.BaitDay -ne 12 -or $latest.TrainingDay -ne 13 -or $latest.Forge -ne 3){throw 'Disk state mismatch'}
    if($latest.Veterans[777].Blue -ne 3){throw "Lost blue stars"}
    if($latest.Remains -ne 17 -or $latest.Catalysts -ne 4 -or $latest.Fallen.Species -ne 'Slime' -or $latest.FallenKey -ne 'entity/Slime' -or $latest.Pens['entity/Slime'].Raised -ne 1){throw 'Tower or stock state mismatch'}
    $record.Forge=11
    $rejected=$false
    try{$writer.Invoke($null,@($diskPath,$record,'demo'))}catch{if($_.Exception.GetBaseException() -is [IO.InvalidDataException]){$rejected=$true}else{throw}}
    if(!$rejected -or $reader.Invoke($null,@($diskPath,'demo')).Forge -ne 3 -or $reader.Invoke($null,@(($diskPath+'.bak'),'demo')).BossClaims -ne 3){throw 'Invalid write replaced good save'}
    $recoverRun=$r.GetMethod('RecoverExpedition',$flags)
    [IO.File]::WriteAllText($diskPath,'{"Run":')
    $fallback=$recoverRun.Invoke($null,@($diskPath,'demo'))
    if($fallback.BossClaims -ne 3){throw 'Wrong restored run'}
    $writer.Invoke($null,@($diskPath,$fallback,'demo'))
    if([IO.File]::ReadAllText($diskPath+'.damaged') -ne '{"Run":' -or $reader.Invoke($null,@(($diskPath+'.bak'),'demo')).BossClaims -ne 3){throw 'Lost damaged run or backup'}
    [IO.File]::Delete($diskPath)
    if($recoverRun.Invoke($null,@($diskPath,'demo')).BossClaims -ne 3){throw 'Missing run fallback'}
    'Disk save, reward claim, annex persistence, backup and invalid-write rollback passed'
}finally{
    foreach($suffix in @('','.bak','.tmp','.damaged')){
        $file=$diskPath+$suffix
        if(Test-Path -LiteralPath $file){Remove-Item -LiteralPath $file}
    }
}
$canvas=$assembly.GetType("UltimateChangesCanvas")
$labels=$canvas.GetMethod("FacilityNames",$flags)
$hints=$canvas.GetMethod("FacilityHints",$flags)
foreach($cs in @($false,$true)){
    $names=$labels.Invoke($null,@($cs))
    $details=$hints.Invoke($null,@($cs))
    if($names.Length -ne 27 -or $details.Length -ne 27 -or ($names | Sort-Object -Unique).Count -ne 27){throw 'Missing facility labels'}
    for($i=1;$i -le 26;$i++){
        if(!$names[$i] -or !$details[$i] -or $names[$i] -match 'Decoration|Výzdoba'){throw "Bad facility label $i"}
    }
    if($cs -and ($names[5] -ne 'Sklad' -or $names[6] -ne 'Laboratoř monster')){throw 'Wrong Czech labels'}
    if(!$cs -and ($names[5] -ne 'Warehouse' -or $names[6] -ne 'Monster Laboratory')){throw 'Wrong English labels'}
}
'Validated names and descriptions for sixteen facilities and ten extensions in both languages'




$rankMethod=$r.GetMethod('ApplyRank',$flags)
$schoolMethod=$r.GetMethod('RankElement',$flags)
$currentField=$r.GetField('Current',$flags)
$oldProfile=$currentField.GetValue($null)
try{
    $currentField.SetValue($null,[Activator]::CreateInstance($p,$true))
    $baseStats=@{damage=115;hp=120;cooldown=(100/1.05);range=103;hits=100;amount=100;duration=100;area=100}
    $changes=@{
        Guardian=@{damage=92;hp=168}
        Berserker=@{damage=149.5;hp=90;cooldown=(85/1.05)}
        Paladin=@{cooldown=(115/1.05)}
        Sniper=@{damage=172.5;range=133.9;cooldown=(125/1.05)}
        Ranger=@{damage=82.8;amount=101;cooldown=(80/1.05)}
        Elementalist=@{damage=97.75;area=135;duration=125}
        Pyromancer=@{area=120;range=87.55}
        'Frost Mage'=@{damage=92}
        'Storm Mage'=@{hits=101;cooldown=(120/1.05)}
    }
    $schools=@{Paladin='Light/25';Elementalist='Fire/35';Pyromancer='Fire/45';'Frost Mage'='Ice/20';'Storm Mage'='Electric/30'}
    foreach($pathName in $changes.Keys){
        $veteran=[Activator]::CreateInstance($assembly.GetType('Veteran'),$true)
        $veteran.Path=$pathName
        foreach($kind in $baseStats.Keys){
            $expected=$baseStats[$kind]
            if($changes[$pathName].ContainsKey($kind)){$expected=$changes[$pathName][$kind]}
            if($kind -in 'hp','damage','range','cooldown'){
                $preview=$r.GetMethod('RankChange',$flags)
                $delta=$preview.Invoke($null,@($pathName,0,'entity/demo',$kind))
                if([Math]::Abs($delta+100-$expected) -gt .001){throw "First rank preview $pathName $kind"}
                $again=$preview.Invoke($null,@($pathName,1,'entity/demo',$kind))
                $increment=@{hp=100/6;damage=1500/115;range=300/103;cooldown=-500/110}
                if([Math]::Abs($again-$increment[$kind]) -gt .001){throw "Second rank preview $pathName $kind"}
            }
            $values=[object[]]@($veteran,1,'entity/demo',$kind,[single]100)
            $rankMethod.Invoke($null,$values)
            if([Math]::Abs($values[4]-$expected) -gt .001){throw "$pathName $kind expected $expected got $($values[4])"}
        }
        $values=[object[]]@($pathName,[single]0)
        $school=$schoolMethod.Invoke($null,$values)
        $expected=if($schools.ContainsKey($pathName)){$schools[$pathName]}else{'None/0'}
        if("$school/$($values[1])" -ne $expected){throw "Wrong element for $pathName"}
    }
}finally{$currentField.SetValue($null,$oldProfile)}
'Validated 72 stat results and 9 element assignments across all specializations'
$productMethod=$r.GetMethod('Product',$flags)
$materials=$r.GetField('Materials',$flags).GetValue($null)
$amounts=$r.GetField('Quantities',$flags).GetValue($null)
$recipes=@('Wheat/2/Flour','Flour/1/Bread','Raw/1/Cooked','Wheat/3/Beer','Stone/4/Gold','Gold/2/Ingot')
foreach($id in 9..14){
    $actual="$($materials[$id])/$($amounts[$id])/$($productMethod.Invoke($null,@($id)))"
    if($actual -ne $recipes[$id-9]){throw "Wrong recipe $actual"}
}
'Validated six annex input quantities and output types'
$forecast=$r.GetMethod("PreviewIndex",$flags)
$choose=$r.GetMethod("SelectBoss",$flags)
foreach($count in 1..4){
    $run=[Newtonsoft.Json.JsonConvert]::DeserializeObject($saved,$exp,$settings)
    if($run.LastRushBoss -ne -1){throw "Missing legacy boss default"}
    $prev=-1
    foreach($day in 1..42){
        foreach($slot in 0..10){
            $priorState=[Newtonsoft.Json.JsonConvert]::SerializeObject($run,$settings)
            $prediction=$forecast.Invoke($null,@($run,$day,$slot,$count,$true))
            $standard=$forecast.Invoke($null,@($run,$day,$slot,$count,$false))
            if([Newtonsoft.Json.JsonConvert]::SerializeObject($run,$settings) -ne $priorState){throw "Preview modified expedition"}
            $classic=$choose.Invoke($null,@($run,$day,$slot,$count,$false))
            if($classic -ne (($day-1+$slot)%$count)){throw 'Classic sequence drift'}
            $pick=$choose.Invoke($null,@($run,$day,$slot,$count,$true))
            if($prediction -ne $pick -or $standard -ne $classic){throw "Forecast mismatch"}
            if($pick -lt 0 -or $pick -ge $count -or ($count -gt 1 -and $prev -eq $pick)){throw "Invalid boss on day $day slot $slot"}
            $data=[Newtonsoft.Json.JsonConvert]::SerializeObject($run,$settings)
            $run=[Newtonsoft.Json.JsonConvert]::DeserializeObject($data,$exp,$settings)
            $checkRun.Invoke($null,@($run,'demo'))
            if($choose.Invoke($null,@($run,$day,$slot,$count,$true)) -ne $pick){throw 'Boss changed after reload'}
            $prev=$pick
        }
    }
}
'Validated 1848 classic and random boss selections with reloads'
$morning=$r.GetMethod('MorningDay',$flags)
$logical=$r.GetMethod('LogicalDay',$flags)
foreach($modeName in $r.GetField('Modes',$flags).GetValue($null)){
    foreach($variant in 0..3){
        $loop=$modeName -eq 'Endless Kingdom' -or ($modeName -eq 'Boss Rush' -and $variant -eq 2)
        $run=[Newtonsoft.Json.JsonConvert]::DeserializeObject($saved,$exp,$settings)
        $run.ExtraWeeks=0
        $day=0
        if($morning.Invoke($null,@($modeName,$variant,29,28)) -ne 29){throw 'Unexpected challenge reset'}
        foreach($expectedDay in 1..120){
            $day++
            $next=$morning.Invoke($null,@($modeName,$variant,$day,29))
            if($next -ne $day){
                if(!$loop -or $next -ne 22 -or $day -ne 29){throw "Unexpected reset $modeName $variant"}
                $run.ExtraWeeks++
                $run=[Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($run,$settings),$exp,$settings)
            }
            $day=$next
            if($loop -and $day -gt 28){throw 'Missed endless reset'}
            if($logical.Invoke($null,@($run,$day)) -ne $expectedDay){throw 'Repeated or skipped campaign day'}
            if(!$loop -and $day -eq 29){break}
        }
    }
}
'Validated day rollover for all modes and four rush variants up to logical day 120'
$below=$canvas.GetMethod("BelowStock",$flags)
foreach($case in @(@(0,90,90,140,150),@(201,250,90,140,100),@(-90,0,90,140,100),@(0,90,150,200,100),@(0,90,45,100,100))){
    $argsStock=[single[]]@(100,200,50,$case[0],$case[1],$case[2],$case[3],10)
    if($below.Invoke($null,[object[]]$argsStock) -ne $case[4]){throw 'Stock overlap'}
}
'Validated 5 stock placement cases'
$stockMode=$canvas.GetMethod('StockMode',$flags)
$flag=[SuperFantasyKingdom.CityManager].GetField('m_WorkerToggle',$instance)
if(!$flag -or $flag.FieldType -ne [bool]){throw 'Missing native inspection flag'}
foreach($mode in 0..2){
    foreach($inspecting in @($false,$true,$false)){
        $want=if($mode -eq 2){2}elseif($inspecting){1}else{$mode}
        if($stockMode.Invoke($null,@($mode,$inspecting)) -ne $want){throw 'Stock mode did not follow inspection'}
    }
}
'Validated native inspection flag and nine stock mode transitions'
$ownership=$canvas.GetMethod("NativeStock",$flags)
foreach($slot in 0..6){
    foreach($down in $false,$true){
        foreach($active in $false,$true){
            $expected=$active -or ($down -and $slot -in 1,2,3)
            if($ownership.Invoke($null,@($slot,$down,$active)) -ne $expected){throw "Inspection race at slot $slot"}
        }
    }
}
'Validated 28 stock ownership cases including delayed food panel'
$showStock=$canvas.GetMethod("ShowStock",$flags)
foreach($index in 0..6){
    foreach($setting in 0..2){
        foreach($have in 0,1){
            foreach($source in $false,$true){
                foreach($native in $false,$true){
                    $visible=$showStock.Invoke($null,@($index,$setting,$have,$source,$native))
                    if($native -or $setting -eq 2){$want=$false}
                    elseif($setting -eq 1 -or $source){$want=$true}
                    else{$want=$index -ge 4 -and $have -gt 0}
                    if($visible -ne $want){throw "Unexpected HUD visibility for slot $index"}
                }
            }
        }
    }
}
'Validated 168 stock bar visibility cases'
$profileFile=[IO.Path]::Combine($PSScriptRoot,'UC4-test-'+[Guid]::NewGuid().ToString('N')+'.json')
$writeProfile=$r.GetMethod('WriteProfile',$flags)
$readProfile=$r.GetMethod('ReadProfile',$flags)
try{
    $original=[Activator]::CreateInstance($p)
    $original.Mode='Boss Rush'
    $set.Invoke($original,@('stockRow',[single]1,$null))
    $set.Invoke($original,@('Units.damage',[single]2,'entity/Archer'))
    $writeProfile.Invoke($null,@($profileFile,$original))
    $changed=$readProfile.Invoke($null,@($profileFile))
    $reset.Invoke($changed,@('stockRow',$null))
    $writeProfile.Invoke($null,@($profileFile,$changed))
    $prior=$readProfile.Invoke($null,@(($profileFile+'.bak')))
    if($read.Invoke($prior,@('stockRow',$null)) -ne 1){throw 'Missing prior stock setting'}
    $writeProfile.Invoke($null,@($profileFile,$prior))
    $restored=$readProfile.Invoke($null,@($profileFile))
    $replaced=$readProfile.Invoke($null,@(($profileFile+'.bak')))
    if($read.Invoke($restored,@('stockRow',$null)) -ne 1 -or $read.Invoke($replaced,@('stockRow',$null)) -ne 0){throw 'Restore failed'}
    foreach($check in @($restored,$replaced)){
        if($check.Mode -ne 'Boss Rush' -or $read.Invoke($check,@('Units.damage','entity/Archer')) -ne 2){throw 'Unrelated rules changed'}
    }
    'Profile backup, field reset and restore passed with unrelated overrides intact'
}finally{
    foreach($file in @($profileFile,($profileFile+'.bak'))){if(Test-Path -LiteralPath $file){Remove-Item -LiteralPath $file}}
}


if($InspectSaves){
    $sha=[Security.Cryptography.SHA256]::Create()
    try{
        $checked=0
        foreach($file in Get-ChildItem -LiteralPath "$g/BepInEx/config" -Filter 'UC4-run-*.json*' -File){
            if($file.Name -notmatch '^UC4-run-([0-9A-F]{64})(?:\.slot([1-5]))?\.json(\.bak)?$'){continue}
            $digest=$Matches[1]
            $expectedOwner=[int]$Matches[2]
            $id=([IO.File]::ReadAllText($file.FullName)|ConvertFrom-Json).Run
            if([BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($id))).Replace('-','') -ne $digest){throw 'Expedition filename mismatch'}
            $loaded=$reader.Invoke($null,@($file.FullName,$id))
            if($loaded.OwnerSlot -ne $expectedOwner){throw "Incorrect owner for $($file.Name)"}
            $checked++
            "Validated $($file.Extension) with $($loaded.Allies.Count) allies, $($loaded.Districts.Count) facilities, $($loaded.Remains) remains and $($loaded.Catalysts) catalysts"
        }
        "Read-only inspection of $checked expedition records"
    }finally{$sha.Dispose()}
}
$slotPrefix='UC4-test-'+[guid]::NewGuid().ToString('N')+'-'
$slotRead=$r.GetMethod('ReadSlot',$flags)
$legacyPath=[IO.Path]::Combine($PSScriptRoot,$slotPrefix+'UltimateChanges4.active.json')
$slotPath=[IO.Path]::Combine($PSScriptRoot,$slotPrefix+'UltimateChanges4.active.slot5.json')
try{
    $sample=[Activator]::CreateInstance($p)
    $sample.Mode='Boss Rush'
    $writeProfile.Invoke($null,@($legacyPath,$sample))
    foreach($slot in 4,0,1,2,3,4){
        $loadedSlot=$slotRead.Invoke($null,@($PSScriptRoot,$slot,$slotPrefix))
        $expected=if($slot -eq 4){'Boss Rush'}else{'Vanilla'}
        if($loadedSlot.Mode -ne $expected){throw "Slot isolation failed $slot"}
    }
    if(!(Test-Path -LiteralPath $slotPath)){throw 'Missing migration'}
    $writeProfile.Invoke($null,@([string]$slotPath,$sample))
    [IO.File]::WriteAllText($slotPath,'null')
    $recovered=$slotRead.Invoke($null,@($PSScriptRoot,4,$slotPrefix))
    if($recovered.Mode -ne 'Boss Rush'){throw 'Slot fallback failed'}
    $writeProfile.Invoke($null,@([string]$slotPath,$recovered))
    if([IO.File]::ReadAllText($slotPath+'.damaged') -ne 'null' -or $readProfile.Invoke($null,@(($slotPath+'.bak'))).Mode -ne 'Boss Rush'){throw 'Lost previous slot backup'}
}finally{
    [IO.File]::Delete($slotPath+".bak")
    [IO.File]::Delete($slotPath+".damaged")
    [IO.File]::Delete($legacyPath)
    [IO.File]::Delete($slotPath)
}
$same=$canvas.GetMethod("SameOffer",$flags)
$runA=[object]::new()
$runB=[object]::new()
foreach($owner in $runA,$runB){foreach($boss in $true,$false){foreach($n in 0,1){
    $want=[object]::ReferenceEquals($owner,$runA) -and $boss -and $n -eq 0
    if($same.Invoke($null,@($runA,$true,0,$owner,$boss,$n)) -ne $want){throw 'Offer identity'}
}}}
'Verified slot isolation and offer identity'
$workPhase=$canvas.GetMethod("WorkPhase",$flags)
foreach($working in $true,$false){
    foreach($night in $true,$false){
        foreach($tick in 0..15){
            $want=if($working){1+$tick%4}elseif($night){5+$tick%2}else{0}
            if($workPhase.Invoke($null,@($working,$night,$tick)) -ne $want){throw 'Annex animation mismatch'}
        }
    }
}
$issue=$r.GetMethod('StockIssue',$flags)
foreach($cs in $true,$false){
    foreach($reserved in $true,$false){
        foreach($need in 1..4){
            foreach($qty in 0..5){
                $message=$issue.Invoke($null,@($cs,$qty,$need,$reserved,$false))
                if($qty -ge $need){if($null -ne $message){throw 'Ready recipe blocked'}}
                elseif($message -notlike "*$qty/$need"){throw 'Missing material counts'}
                if(!$issue.Invoke($null,@($cs,$qty,$need,$reserved,$true))){throw 'Unsplit stack accepted'}
            }
        }
    }
}
'Validated 64 annex animation states and 192 material hints'
$compValue=$r.GetMethod('CompanionValue',$flags)
$testAlly=[Activator]::CreateInstance($assembly.GetType('Captive'),$true)
$testAlly.Health=81
$testAlly.Power=16
foreach($tier in 0..2){
    $testAlly.Tier=$tier
    foreach($stage in 0..10){
        foreach($basis in 0,25){
            $factor=1+.15*$stage
            $expectedStats=@{damage=($basis+4)*$factor;hp=($basis+18)*$factor;armor=$basis+2*$tier}
            foreach($fieldName in $expectedStats.Keys){
                $actual=$compValue.Invoke($null,@($testAlly,$fieldName,[single]$basis,$stage))
                if([Math]::Abs($actual-$expectedStats[$fieldName]) -gt .001){throw "Companion scaling mismatch $tier $stage $fieldName"}
            }
        }
    }
}
'Verified 198 companion preview and scaling cases'
$elementOf=$r.GetMethod('CompanionElement',$flags)
foreach($elementId in -1,0,1,2,3,4,5,6,7,8,9,999){
    $expect=if($elementId -in 1..9){$elementId}else{7}
    if([int]$elementOf.Invoke($null,@($elementId)) -ne $expect){throw "Ally element $elementId"}
}
$strike=$r.GetMethod('StrikeFrame',$flags)
foreach($len in 1..32){
    $seq=foreach($phase in 0..4){$strike.Invoke($null,@($phase,$len))}
    if($seq[0] -ne 0 -or $seq[4] -ne 0 -or $seq[2] -ne $len-1 -or $seq[1] -ne $seq[3]){throw 'Strike cycle'}
}
'Verified companion element fallback and 32 strike cycles'
$phaseOf=$r.GetMethod('StrikePhase',$flags)
foreach($len in 1..32){
    $steps=foreach($i in 0..($len-1)){$phaseOf.Invoke($null,@($i,$len))}
    if(2 -notin $steps -or ($len -gt 2 -and ($steps[0] -ne 0 -or $steps[-1] -ne 4))){throw 'Missing impact frame'}
}
'Verified impact frames for template lengths 1 to 32'
$orderMethod=$r.GetMethod('AllyPriority',$flags)
foreach($order in 0..3){
    foreach($life in 1..100){
        $want=if($order -eq 0){-1}elseif($order -eq 1){0}elseif($order -eq 2){2}elseif($life -le 35){0}elseif($life -le 70){2}else{5}
        if($orderMethod.Invoke($null,@($order,[single]$life,[single]100)) -ne $want){throw "Ally priority $order $life"}
    }
}
$party=[Newtonsoft.Json.JsonConvert]::DeserializeObject($saved,$exp,$settings)
$party.Tactics[11]=3
$roundtrip=[Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($party,$settings),$exp,$settings)
$checkRun.Invoke($null,@($roundtrip,'demo'))
if($roundtrip.Tactics[11] -ne 3){throw 'Tactic lost'}
foreach($id in 11,88){
    $party.Tactics[$id]=if($id -eq 11){4}else{1}
    $rejected=$false
    try{$checkRun.Invoke($null,@($party,'demo'))}catch{$rejected=$true}
    if(!$rejected){throw 'Invalid tactic'}
    $party.Tactics.Clear()
}
'Validated 400 ally priorities, persistence and invalid orders'
$reporter=$r.GetMethod('ReportText',$flags)
$summaryState=[Newtonsoft.Json.JsonConvert]::DeserializeObject($saved,$exp,$settings)
$summaryState.Picks[1]=2
$summaryState.Picks[2]=3
foreach($cs in $false,$true){
    $summaryText=$reporter.Invoke($null,@($summaryState,$cs))
    $summaryLines=$summaryText -split "\n"
    if($summaryLines.Count -ne 9){throw "Summary count $summaryText"}
    if(($summaryLines -replace '^.*  ','') -join ',' -ne '1,4,3/4,5,1,3,1,1,6'){throw "Summary data $summaryText"}
    if($cs -ne $summaryText.Contains('Přístavby')){throw 'Wrong report language'}
    if($reporter.Invoke($null,@([Activator]::CreateInstance($exp),$cs)) -ne ''){throw 'Vanilla report should be empty'}
}
'Verified two localized expedition summaries and empty vanilla reports'
$stepMode=$r.GetMethod('StepMode',$flags)
foreach($direction in 1,-1){
    $modeProfile=[Activator]::CreateInstance($p)
    $set.Invoke($modeProfile,@('Units.damage',[single]2,'entity/Archer'))
    $visited=@{}
    foreach($choice in 1..14){
        $key=$modeProfile.Mode
        if($key -eq 'Boss Rush'){$key+=$read.Invoke($modeProfile,@('rushStyle',$null))}
        if($visited.ContainsKey($key)){throw 'Repeated pre-run choice'}
        $visited[$key]=$true
        $stepMode.Invoke($null,@($modeProfile,$direction))
        $validate.Invoke($modeProfile,$null)
    }
    if($modeProfile.Mode -ne 'Vanilla' -or $read.Invoke($modeProfile,@('Units.damage','entity/Archer')) -ne 2){throw 'Mode selector lost profile settings'}
    foreach($variant in 0..3){if(!$visited.ContainsKey("Boss Rush$variant")){throw 'Missing boss variant'}}
}
'Verified pre-run rotation in both directions with all four boss variants'
$beat=$r.GetMethod('AdvanceBeat',$flags)
foreach($school in 'Guardian','Ranger'){
    $interval=if($school -eq 'Guardian'){3}else{4}
    $squad=[Newtonsoft.Json.JsonConvert]::DeserializeObject($saved,$exp,$settings)
    $squad.Veterans[11].Path=$school
    foreach($strikeIndex in 1..36){
        $fires=$beat.Invoke($null,@($squad.Veterans[11]))
        if($fires -ne (($strikeIndex%$interval) -eq 0)){throw "Technique failed $school $strikeIndex"}
        $squad=[Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($squad,$settings),$exp,$settings)
        $checkRun.Invoke($null,@($squad,'demo'))
    }
}
$rally=$r.GetMethod('Rally',$flags)
foreach($life in 0..100){
    $want=if($life -eq 0 -or $life -ge 50){$life}else{[Math]::Min(50,$life+8)}
    if($rally.Invoke($null,@([single]$life,[single]100)) -ne $want){throw "Rally $life"}
}
'Verified 72 technique hits with reloads and 101 rally cases'
$progressTip=$r.GetMethod('ProgressSummary',$flags)
$infoUnit=[Activator]::CreateInstance($assembly.GetType('Veteran'),$true)
$infoUnit.Ranks=2
foreach($cs in $false,$true){
    if($progressTip.Invoke($null,@($null,0,0,-1,0,$cs)) -ne ''){throw 'Unexpected base game tooltip'}
    foreach($school in $changes.Keys){
        $infoUnit.Path=$school
        foreach($cap in -1,0,5){
            $tip=$progressTip.Invoke($null,@($infoUnit,$cap,3,7,3,$cs))
            if(!$tip.Contains("7 / 10") -or $tip.Contains("Mistrovství") -ne $cs -or $tip.Contains("Adaptive") -eq $cs -or $tip.Split([char]10)[0] -eq '3'){throw "Progress tooltip $school"}
            if($tip.Contains(' / 5') -ne ($cap -eq 5)){throw 'Tooltip cap'}
        }
    }
}
'Verified 54 specialization tooltips and two unmodified vanilla cases'
$menuSource=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'MenuV2.cs'))
if(!$menuSource.Contains('CanvasScaler.ScreenMatchMode.Expand') -or !$menuSource.Contains('center.anchoredPosition=Vector2.zero')){throw 'Dashboard sizing changed'}
if($menuSource -notmatch 'referenceResolution=new Vector2\((\d+),(\d+)\)'){throw 'Missing canvas reference'}
$refW=[int]$Matches[1];$refH=[int]$Matches[2]
if($menuSource -notmatch 'Obj\("Panel",dim.transform,0,0,(\d+),(\d+)\)'){throw 'Missing main panel'}
$panelWidth=[int]$Matches[1];$panelHeight=[int]$Matches[2]
foreach($resolution in '1024x768','1280x720','1280x800','1280x1024','1366x768','1920x1080','2560x1440','3440x1440','3840x2160','5120x1440'){
    $w,$h=$resolution.Split('x')
    $scale=[Math]::Min([double]$w/$refW,[double]$h/$refH)
    if(([double]$w/$scale-$panelWidth)/2 -lt 39.9 -or ([double]$h/$scale-$panelHeight)/2 -lt 119.9){throw "Panel bounds $resolution"}
}
$columnsOf=$canvas.GetMethod('StockColumns',$flags)
foreach($shown in 1..7){
    $cols=$columnsOf.Invoke($null,@($shown))
    if($cols -gt 6 -or $cols -lt 1 -or $shown -gt 2*$cols){throw 'Stock row overflow'}
    if($shown -eq 7 -and $cols -ne 4){throw 'Stock split'}
}
'Verified dashboard geometry at 10 resolutions and 7 stock layouts'
$fade=$canvas.GetMethod("OpenOpacity",$flags)
$priorOpacity=0
foreach($ms in -10..200){
    $opacity=$fade.Invoke($null,@([single]($ms/1000)))
    if($opacity -lt $priorOpacity -or $opacity -gt 1 -or ($ms -le 0 -and $opacity -ne 0) -or ($ms -ge 140 -and $opacity -ne 1)){throw "Opening animation $ms"}
    $priorOpacity=$opacity
}
$audioAssembly=[Reflection.Assembly]::LoadFrom("$m/FMODUnity.dll")
$audioApi=$audioAssembly.GetType('FMODUnity.RuntimeManager')
$playClick=$audioApi.GetMethod('PlayOneShot',[type[]]@([string],[UnityEngine.Vector3]))
if(!$playClick -or !$playClick.IsStatic){throw 'Missing UI sound API'}
'Validated fade timing and installed audio method signature'
$snapshotRush=$r.GetMethod('SnapshotRush',$flags)
$resumeKind=$r.GetMethod('ResumeKind',$flags)
$checkpoint=[Newtonsoft.Json.JsonConvert]::DeserializeObject($saved,$exp,$settings)
if($resumeKind.Invoke($null,@($checkpoint,4)) -ne 0){throw 'Legacy save resumed a chain'}
$checkedChains=0
foreach($slot in 0..10){
    foreach($remaining in 0..(10-$slot)){
        foreach($delay in -1,0,2.25,60){
            $snapshotRush.Invoke($null,@($checkpoint,32,$slot,$remaining,[single]$delay))
            $round=[Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($checkpoint,$settings),$exp,$settings)
            $checkRun.Invoke($null,@($round,'demo'))
            $want=if($delay -lt 0){1}elseif($remaining -gt 0){2}else{3}
            if($resumeKind.Invoke($null,@($round,32)) -ne $want -or $resumeKind.Invoke($null,@($round,33)) -ne 0 -or $round.RushSaveSlot -ne $slot -or $round.RushSaveWait -ne $delay -or $round.BossClaims -ne 3 -or $round.BossWins -ne 4){throw 'Rush checkpoint mismatch'}
            $checkedChains++
        }
    }
}
"Verified $checkedChains boss checkpoints across JSON reloads"
$credit=$r.GetMethod('CreditVictory',$flags)
$victoryState=[Newtonsoft.Json.JsonConvert]::DeserializeObject($saved,$exp,$settings)
$wins=$victoryState.BossWins
foreach($day in 1..35){
    foreach($slot in 0..10){
        if(!$credit.Invoke($null,@($victoryState,$day,$slot))){throw 'Missing boss reward'}
        $wins++
        $victoryState=[Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($victoryState,$settings),$exp,$settings)
        $checkRun.Invoke($null,@($victoryState,'demo'))
        foreach($retry in @(@($day,$slot),@($day,0),@(($day-1),10))){
            if($credit.Invoke($null,@($victoryState,$retry[0],$retry[1]))){throw 'Boss reward duplicated'}
        }
        if($wins -ne $victoryState.BossWins -or $victoryState.BossClaims -ne 3){throw 'Boss totals changed'}
    }
}
'Verified 385 distinct victories and 1155 stale reward attempts after reload'
$languageField=$assembly.GetType("UCText").GetField("Czech",$flags)
$priorLang=$languageField.GetValue($null)
try{
    foreach($cs in $true,$false){
        $languageField.SetValue($null,$cs)
        foreach($def in $rules){
            $fieldName=if($cs){'Czech'}else{'English'}
            $expectedLabel=$def.GetType().GetField($fieldName,$instance).GetValue($def)
            $localized=$def.GetType().GetProperty('Label',$instance).GetValue($def,$null)
            if(!$localized -or $localized -cne $expectedLabel -or $localized -match '[\u0400-\u04FF\uFFFD]'){throw "Rule language $localized"}
        }
    }
}finally{$languageField.SetValue($null,$priorLang)}
$installedFile=Join-Path $g 'BepInEx/plugins/UltimateChanges/UltimateChanges.dll'
if($InspectSaves -and (Test-Path -LiteralPath $installedFile)){
    $oldBuild=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes($installedFile))
    $oldRules=$oldBuild.GetType('CampaignRules').GetField('Ordered',$flags).GetValue($null)
    $keys=@{}
    foreach($def in $rules){$keys[$def.GetType().GetField('Key',$instance).GetValue($def)]=$true}
    foreach($def in $oldRules){
        $previousKey=$def.GetType().GetField('Key',$instance).GetValue($def)
        if(!$keys.ContainsKey($previousKey)){throw "Lost installed key $previousKey"}
    }
    "Verified both languages and $($oldRules.Count) installed rule keys"
}
$bossTraits=$canvas.GetMethod("BossTraits",$flags)
$priorRules=$currentField.GetValue($null)
try{
    $bossKeys='Bosses.element','Bosses.rushHeal','Bosses.rushArmor','Bosses.rushSummon','Bosses.rushPhase','enrage'
    foreach($mask in 0..63){
        $testRules=[Activator]::CreateInstance($p)
        $currentField.SetValue($null,$testRules)
        $expectedCount=0
        foreach($idx in 0..5){
            if($mask -band (1 -shl $idx)){
                $scope=if($idx -eq 5){$null}else{'entity/Blob'}
                $set.Invoke($testRules,@($bossKeys[$idx],[single]1,$scope))
                $expectedCount++
            }
        }
        foreach($cs in $false,$true){
            $names=[Collections.Generic.List[string]]::new()
            $details=[Collections.Generic.List[string]]::new()
            $icons=[Collections.Generic.List[int]]::new()
            $bossTraits.Invoke($null,@('entity/Blob',$cs,$names,$details,$icons))
            if($icons.Count -ne $expectedCount -or $names.Count -ne $icons.Count -or $details.Count -ne $icons.Count){throw "Badge count $mask"}
            if(@($icons|Sort-Object -Unique).Count -ne $icons.Count){throw 'Duplicate badge'}
            foreach($id in $icons){if($id -lt 100 -or $id -gt 107){throw 'Badge ID'}}
        }
    }
}finally{$currentField.SetValue($null,$priorRules)}
'Verified 128 localized boss trait combinations'
$gearMatch=$r.GetMethod('GearMatches',$flags)
$gearList=[Collections.Generic.List[string]]::new()
$gearList.Add('item/A')
$gearList.Add('item/B')
foreach($position in -1,0,1,2){
    foreach($wantedItem in $null,'','item/A','item/B','item/C'){
        $ok=($position -eq 0 -and $wantedItem -eq 'item/A') -or ($position -eq 1 -and $wantedItem -eq 'item/B')
        if($gearMatch.Invoke($null,@($gearList,$position,$wantedItem)) -ne $ok){throw 'Unexpected item match'}
    }
}
$gearList.RemoveAt(0)
if($gearMatch.Invoke($null,@($gearList,0,'item/A'))){throw 'Unequipped shifted item'}
'Verified 21 equipment selection cases'
$sections=$r.GetMethod('CheatSection',$flags)
foreach($ownerSlot in 1..5){
    $used=@{}
    foreach($gameSlot in 1..5){
        $section=$sections.Invoke($null,@($gameSlot,$ownerSlot))
        if(!$section -or $used.ContainsKey($section) -or (($section -eq 'Cheats') -ne ($ownerSlot -eq $gameSlot))){throw 'Shared cheat settings'}
        $used[$section]=$true
    }
    foreach($invalid in -1,0,6){
        if($null -ne $sections.Invoke($null,@($invalid,$ownerSlot))){throw 'Invalid cheat slot'}
    }
}
'Verified isolated gameplay toggle sections for all five legacy owners'
$gameAssembly=[Reflection.Assembly]::LoadFrom("$m/Assembly-CSharp.dll")
$typesByName=@{}
foreach($type in $gameAssembly.GetTypes()){
    if(!$typesByName.ContainsKey($type.Name)){$typesByName[$type.Name]=@()}
    $typesByName[$type.Name]+=$type
}
$checkedHooks=0
foreach($file in Get-ChildItem $PSScriptRoot -Filter '*.cs'){
    foreach($row in [regex]::Matches([IO.File]::ReadAllText($file.FullName),'hook\(typeof\(([\w.]+)\),\s*"(\w+)",\s*("?\w+"?),\s*("?\w+"?)\)')){
        $name=$row.Groups[1].Value
        $target=$gameAssembly.GetType($name)
        if(!$target -and $typesByName[$name].Count -eq 1){$target=$typesByName[$name][0]}
        if(!$target){throw "Missing or ambiguous type $name"}
        $original=[HarmonyLib.AccessTools]::Method($target,$row.Groups[2].Value,$null,$null)
        if(!$original){throw "Missing target $row"}
        foreach($idx in 3,4){
            $callback=$row.Groups[$idx].Value.Trim('"')
            if($callback -eq 'null'){continue}
            $patch=$r.GetMethod($callback,$flags)
            if(!$patch){throw "Missing callback $callback"}
            foreach($arg in $patch.GetParameters()){
                $expected=switch -CaseSensitive ($arg.Name){
                    '__instance' {$target}
                    '__state' {
                        $before=$r.GetMethod($row.Groups[3].Value.Trim('"'),$flags)
                        foreach($parameter in $before.GetParameters()){if($parameter.Name -ceq '__state' -and $parameter.ParameterType.IsByRef){$parameter.ParameterType.GetElementType()}}
                    }
                    '__originalMethod' {[Reflection.MethodInfo]}
                    '__result' {$original.ReturnType}
                    {$_.StartsWith('___')} {[HarmonyLib.AccessTools]::Field($target,$_.Substring(3)).FieldType}
                    {$_ -match '^__\d+$'} {$original.GetParameters()[[int]$_.Substring(2)].ParameterType}
                    default {foreach($nativeArg in $original.GetParameters()){if($nativeArg.Name -ceq $arg.Name){$nativeArg.ParameterType}}}
                }
                $actual=$arg.ParameterType
                if($actual.IsByRef){$actual=$actual.GetElementType()}
                if($expected -and $expected.IsByRef){$expected=$expected.GetElementType()}
                if(!$expected -or !$actual.IsAssignableFrom($expected)){throw "$row $callback $arg expected $expected"}
            }
            $checkedHooks++
        }
    }
}
if($checkedHooks -lt 35){throw 'Missing hook registrations'}
"Verified $checkedHooks campaign callbacks against game signatures"




$raiseCheck=$r.GetMethod("RaiseIssue",$flags)
$reserve=$r.GetMethod("ReserveRaised",$flags)
foreach($cz in $false,$true){
    foreach($count in -1,0,1,9998,9999){
        $testState=[Activator]::CreateInstance($assembly.GetType("Expedition"),$true)
        $testRules=[Activator]::CreateInstance($p)
        $testState.FallenKey='slime'
        $testState.Fallen=[Activator]::CreateInstance($assembly.GetType('Captive'),$true)
        $testState.Fallen.Species='Slime'
        if($count -ge 0){
            $oldMob=[Activator]::CreateInstance($assembly.GetType('Captive'),$true)
            $oldMob.Count=$count
            $oldMob.Species='Slime'
            $testState.Pens.Add('slime',$oldMob)
        }
        foreach($remains in 0,2,3,7){
            $testState.Remains=$remains
            foreach($modelAvailable in $false,$true){
                $denied=$raiseCheck.Invoke($null,@($testState,$testRules,$modelAvailable,$cz))
                if([bool]$denied -ne (!$modelAvailable -or $count -ge 9999 -or $remains -lt 3)){throw "Raise availability mismatch $count/$remains"}
            }
        }
        [void]$testRules.Excluded.Add('slime')
        if(!$raiseCheck.Invoke($null,@($testState,$testRules,$true,$cz))){throw 'Excluded mob allowed'}
        $testRules.Excluded.Clear()
        if($count -ge 9999){continue}
        $reserve.Invoke($null,@($testState))
        $raisedMob=$testState.Pens['slime']
        if($raisedMob.Count -ne (1+[Math]::Max(0,$count)) -or $raisedMob.Raised -ne 1 -or $testState.Remains -ne 4 -or !$testState.GetType().GetField("Dirty",$instance).GetValue($testState) -or $testState.Fallen -or $testState.FallenKey){throw 'Wrong tower transaction'}
        if(!$raiseCheck.Invoke($null,@($testState,$testRules,$true,$cz))){throw 'Duplicate raise available'}
    }
}
'Verified tower availability in 80 combinations, exclusions and 8 resurrection transactions'

$offerType=$r.GetNestedType('RewardOffer',[Reflection.BindingFlags]::NonPublic)
$offerCtor=$offerType.GetConstructors($instance)[0]
$applyOffer=$offerType.GetMethod('Apply',$instance)
$offerCards=$offerType.GetField('cards',$instance)
foreach($bossOffer in $false,$true){
    $ledger=[Activator]::CreateInstance($assembly.GetType("Expedition"),$true)
    $ledger.Run="reward-test"
    $ledger.BossWins=100
    foreach($d in 2..101){
        $argsOffer=@($ledger,$bossOffer,$d)
        $native=$offerCtor.Invoke($argsOffer)
        $dashboard=$offerCtor.Invoke($argsOffer)
        $drawn=$offerCards.GetValue($native)
        $pick=$drawn[$d%3]
        if(($drawn -join ',') -ne ($offerCards.GetValue($dashboard) -join ',')){throw 'Offer UI mismatch'}
        if($applyOffer.Invoke($native,@($ledger,(!$bossOffer),$d,$pick))){throw 'Changed mode accepted'}
        if($applyOffer.Invoke($native,@($ledger,$bossOffer,$d,8))){throw 'Unknown reward accepted'}
        if(!$bossOffer -and $applyOffer.Invoke($native,@($ledger,$bossOffer,($d+1),$pick))){throw 'Expired draft'}
        if(!$applyOffer.Invoke($native,@($ledger,$bossOffer,$d,$pick))){throw 'Reward not claimed'}
        foreach($oldCard in $drawn){
            if($applyOffer.Invoke($dashboard,@($ledger,$bossOffer,$d,$oldCard))){throw 'Duplicate reward accepted'}
        }
    }
    if($bossOffer){$total=$ledger.BossPicks}else{$total=$ledger.Picks}
    if(($total | Measure-Object -Sum).Sum -ne 100){throw 'Reward count mismatch'}
}
$artField=$canvas.GetField("rewardArt",$flags)
$icons=$artField.GetValue($null)
if(($icons | Sort-Object -Unique).Count -ne 8){throw 'Reward icon count'}
foreach($sprite in $icons){if($sprite -notmatch '^[.#wsgcbr]{11}(/[.#wsgcbr]{11}){10}$'){throw 'Reward pixel data'}}
'Verified 200 shared offers, 600 duplicate claims rejected and eight reward icons'


$latchType=$canvas.GetNestedType("InsertLatch",[Reflection.BindingFlags]::NonPublic)
$pollInsert=$latchType.GetMethod("Poll",$instance)
$inputFrames=0
foreach($holdLength in 0,1,2,60,180){
    foreach($pressEvent in $false,$true){
        $latch=[Activator]::CreateInstance($latchType,$true)
        for($repeat=0;$repeat -lt 4;$repeat++){
            $accepted=$pollInsert.Invoke($latch,@($true,($holdLength -gt 0),$pressEvent))
            if($accepted -ne ($holdLength -gt 0 -or $pressEvent)){throw 'Missed Insert edge'}
            for($f=0;$f -lt $holdLength;$f++){
                if($pollInsert.Invoke($latch,@($true,$true,($f -eq 0)))){throw 'Repeated Insert while held'}
                $inputFrames++
            }
            if($pollInsert.Invoke($latch,@($true,$false,$false))){throw 'Insert release toggled'}
            if($pollInsert.Invoke($latch,@($false,$true,$true))){throw 'Background input accepted'}
            if($pollInsert.Invoke($latch,@($true,$true,$true))){throw 'Focus restored while held'}
            if($pollInsert.Invoke($latch,@($true,$false,$false))){throw 'Release after focus toggled'}
            $inputFrames+=5
        }
    }
}
"Verified Insert press, release and focus transitions over $inputFrames simulated frames"
$groups=@('Guardian','Berserker','Paladin','Ranger','Sniper','Elementalist','Pyromancer','Frost Mage','Storm Mage')
$groups+=@('Assassin','Beastmaster','Engineer','Necromancer','Blood Mage','Druid','Summoner')
$pathsByGroup=@(0,0,0,1,1,1,2,2,2,0,1,1,2,2,2,2)
$rankIssue=$r.GetMethod('RankIssue',$flags)
if(($r.GetField('RankPaths',$flags).GetValue($null) -join ',') -ne ($groups -join ',')){throw 'Specialization order'}
$rankIcons=$canvas.GetField('trainingArt',$flags).GetValue($null)
if(($rankIcons | Sort-Object -Unique).Count -ne 16){throw 'Specialization icon count'}
foreach($sprite in $rankIcons){if($sprite -notmatch '^[.#wsgcbr]{11}(/[.#wsgcbr]{11}){10}$'){throw 'Specialization pixel data'}}
$rankCases=0
foreach($cs in $false,$true){
    foreach($group in 0..2){
        foreach($candidate in ($groups+@('invalid'))){
            foreach($locked in (@('')+$groups)){
                $rank=if($locked){1}else{0}
                foreach($cap in -1,0,1,2){
                    foreach($pending in $false,$true){
                        $validType=if($locked){$locked -eq $candidate}else{$candidate -in $groups -and $pathsByGroup[[array]::IndexOf($groups,$candidate)] -eq $group}
                        $allow=$validType -and !$pending -and ($cap -lt 0 -or $rank -lt $cap)
                        $reason=$rankIssue.Invoke($null,@($group,$candidate,$locked,$rank,$cap,$pending,$cs))
                        if($allow -eq [bool]$reason){throw "Incorrect rank gate $group $candidate $locked $rank $cap $pending $cs"}
                        $rankCases++
                    }
                }
            }
        }
    }
}
"Verified $rankCases training choices and sixteen specialization icons"

$slotLoader=$r.GetMethod('LoadSlotRun',$flags)
$slotWriter=$r.GetMethod('SaveSlotRun',$flags)
$slotName=$r.GetMethod('RunFile',$flags)
$demoId='slot-copy-'+[Guid]::NewGuid().ToString('N')
$demoPaths=@()
foreach($owner in 0..5){
    $path=$slotName.Invoke($null,@($PSScriptRoot,$demoId,$owner))
    foreach($suffix in '', '.bak', '.damaged'){
        if(Test-Path -LiteralPath ($path+$suffix)){throw 'Test name collision'}
    }
    $demoPaths+=$path
}
if(($demoPaths|Sort-Object -Unique).Count -ne 6){throw 'Identical slot filenames'}
try{
    if($null -ne $slotLoader.Invoke($null,@($PSScriptRoot,$demoId,5,$false))){throw 'Empty tavern generated state'}
    $old=[Activator]::CreateInstance($assembly.GetType('Expedition'),$true)
    $old.Run=$demoId
    $old.Forge=7
    $old.Remains=72
    $writer.Invoke($null,@($demoPaths[0],$old,$demoId))
    $oldHash=(Get-FileHash -LiteralPath $demoPaths[0]).Hash
    foreach($owner in 5,3,2,4,1){
        $save=$slotLoader.Invoke($null,@($PSScriptRoot,$demoId,$owner,$true))
        if($save.OwnerSlot -ne $owner -or $save.Forge -ne 7 -or $save.Remains -ne 72){throw 'Migration lost progress'}
        $save.Forge=$owner
        $slotWriter.Invoke($null,@($PSScriptRoot,$save,$demoId,$owner))
        $save.Remains=100+$owner
        $slotWriter.Invoke($null,@($PSScriptRoot,$save,$demoId,$owner))
        foreach($other in 0..6){
            if($other -eq $owner){continue}
            $rejected=$false
            try{$slotWriter.Invoke($null,@($PSScriptRoot,$save,$demoId,$other))}catch{$rejected=$true}
            if(!$rejected){throw 'Cross-profile save accepted'}
        }
    }
    foreach($owner in 1..5){
        $copy=$slotLoader.Invoke($null,@($PSScriptRoot,$demoId,$owner,$false))
        if($copy.Forge -ne $owner -or $copy.Remains -ne (100+$owner)){throw 'Tavern progress mismatch'}
    }
    [IO.File]::WriteAllBytes($demoPaths[5],[IO.File]::ReadAllBytes($demoPaths[2]))
    foreach($create in $false,$true){
        $recovered=$slotLoader.Invoke($null,@($PSScriptRoot,$demoId,5,$create))
        if($recovered.Forge -ne 5 -or $recovered.Remains -ne 72 -or $recovered.OwnerSlot -ne 5){throw 'Wrong slot recovered'}
    }
    $slotWriter.Invoke($null,@($PSScriptRoot,$recovered,$demoId,5))
    if(!(Test-Path -LiteralPath ($demoPaths[5]+'.damaged'))){throw 'Foreign record not preserved'}
    if((Get-FileHash -LiteralPath $demoPaths[0]).Hash -ne $oldHash){throw 'Legacy save changed'}
    'Verified five independent expedition copies, 30 blocked writes and recovery in tavern and kingdom'
}finally{
    foreach($path in $demoPaths){
        foreach($suffix in '', '.bak', '.damaged'){
            if(Test-Path -LiteralPath ($path+$suffix)){Remove-Item -LiteralPath ($path+$suffix)}
        }
    }
}
$selectorType=$assembly.GetType("RunSelector")
$formatMode=$selectorType.GetMethod('Caption',$flags)
$counter=0
foreach($cs in $false,$true){
    foreach($hint in $false,$true){
        $captions=@{}
        $modeProfile=[Activator]::CreateInstance($p)
        $play=if($cs){'Hrát s kletbou'}else{'Play with curse'}
        foreach($n in 1..14){
            $variant=[int]$read.Invoke($modeProfile,@('rushStyle',$null))
            $caption=$formatMode.Invoke($null,@($play,$modeProfile.Mode,$variant,$cs,$hint))
            if(!$caption.StartsWith($play+[Environment]::NewLine.TrimStart([char]13)+'<size=68%>') -or !$caption.EndsWith('</size>')){throw 'Native play caption lost'}
            $marker=if($cs){'(kolečko)'}else{'(scroll)'}
            if($caption.Contains($marker) -ne $hint -or $captions.ContainsKey($caption)){throw 'Invalid mode hint or duplicate caption'}
            $captions[$caption]=$true
            $stepMode.Invoke($null,@($modeProfile,1))
            $counter++
        }
    }
}
"Verified $counter localized pre-run labels with native curse text"
$standalone=$r.GetMethod('Standalone',$flags)
$dropPlot=$r.GetMethod('DropDistrict',$flags)
foreach($decor in $false,$true){
    foreach($kind in 1..14){
        $clears=$standalone.Invoke($null,@($decor,$kind))
        if($clears -ne ($decor -and $kind -le 8)){throw "Host removal policy $decor $kind"}
        $town=[Activator]::CreateInstance($assembly.GetType("Expedition"),$true)
        $town.Run='plot-test'
        $plot=if($decor){'Decoration@1,2'}else{'Wood@1,2'}
        $town.Districts.Add($plot,$kind)
        $town.Paid.Add($plot,18)
        $town.Districts.Add('Farm@5,4',10)
        $town.Paid.Add('Farm@5,4',5)
        if($dropPlot.Invoke($null,@($town,$plot,($kind+1))) -or $town.Paid[$plot] -ne 18){throw 'Stale removal accepted'}
        if(!$dropPlot.Invoke($null,@($town,$plot,$kind))){throw 'Valid removal rejected'}
        if($dropPlot.Invoke($null,@($town,$plot,$kind))){throw 'Double removal'}
        if($town.Districts.ContainsKey($plot) -or $town.Paid.ContainsKey($plot) -or $town.Districts['Farm@5,4'] -ne 10 -or $town.Paid['Farm@5,4'] -ne 5){throw 'Incorrect plot cleanup'}
        $town.Districts.Add($plot,14)
        if($town.Paid.ContainsKey($plot)){throw 'Old payment on rebuilt plot'}
    }
}
'Verified removal policy, stale orders and payment cleanup for 28 building/host combinations'
$canUnlock=$r.GetMethod('SlotMatches',$flags)
$armyCaption=$r.GetMethod('SlotCapacity',$flags)
$spotChecks=0
foreach($position in 10..46){
    foreach($busy in $true,$false){
        foreach($quote in 0,5,50){
            foreach($test in 0..3){
                $actual=$position
                $price=$quote
                $maxUnits=5
                if($test -eq 1){$actual++}
                if($test -eq 2){$price++}
                if($test -eq 3){$maxUnits++}
                $allowed=!$busy -and $position -gt 10 -and $position -le 45 -and $test -eq 0
                $ok=$canUnlock.Invoke($null,@($position,$actual,$quote,$price,5,$maxUnits,$busy))
                if($ok -ne $allowed){throw 'Slot order changed'}
                $spotChecks++
            }
        }
    }
}
foreach($cz in $false,$true){
    $text=$armyCaption.Invoke($null,@(3,5,$cz))
    if(!$text.Contains('3 / 5') -or !$text.Contains('+1') -or $text.Contains('Armáda') -ne $cz){throw 'Army capacity caption'}
}
$gridType=$gameAssembly.GetType('SuperFantasyKingdom.GridManager')
$gridButton=$gameAssembly.GetType('SuperFantasyKingdom.UI.UIGridButton')
$unlockMethod=$gridType.GetMethod('UnlockGridButton',$instance,$null,[type[]]@($gridButton),$null)
$unlockCallback=$gridType.GetMethod('CallbackUnlockGridButton',$instance,$null,[type[]]@($gridButton,[int]),$null)
if(!$unlockMethod -or !$unlockCallback -or $gridButton.GetField('price',([Reflection.BindingFlags]'Public,NonPublic,Instance')).FieldType -ne [int]){throw 'Native army slot contract changed'}
"Verified $spotChecks army slot combinations, localized preview and native unlock signatures"
$hireMatches=$r.GetMethod('HireMatches',$flags)
$runA=[Activator]::CreateInstance($assembly.GetType("Expedition"),$true)
$runB=[Activator]::CreateInstance($assembly.GetType("Expedition"),$true)
$pet=[Activator]::CreateInstance($assembly.GetType("Captive"),$true)
$runA.Pens.Add('entity/Slime',$pet)
$runB.Pens.Add('entity/Slime',$pet)
$quotes=0
foreach($stockCount in 0..3){
    $pet.Count=$stockCount
    foreach($free in 0..$stockCount){
        $pet.Raised=$free
        foreach($currentRun in $runA,$runB){
            foreach($expectedCount in 0..3){
                foreach($expectedFree in 0..$expectedCount){
                    foreach($paidPrice in 0,10){
                        foreach($quotedPrice in 0,10){
                            $accept=$currentRun -eq $runA -and $stockCount -gt 0 -and $expectedCount -eq $stockCount -and $expectedFree -eq $free -and $quotedPrice -eq $paidPrice
                            $valid=$hireMatches.Invoke($null,@($runA,$currentRun,'entity/Slime',$pet,$expectedCount,$expectedFree,$quotedPrice,$paidPrice))
                            if($valid -ne $accept){throw 'Wrong recruitment quote'}
                            $quotes++
                        }
                    }
                }
            }
        }
    }
}
"Verified $quotes recruitment quotes across run, cost, available and raised counts"
$skyLabel=$r.GetMethod('SkyName',$flags)
$skyIssue=$r.GetMethod('SkyIssue',$flags)
$skyType=$gameAssembly.GetType('SuperFantasyKingdom.Weather.WeatherTypes')
$expectedSkies='None,Rain,Snow,Wind,Thunder,Fog,RainStorm,SnowStorm,ThunderStorm,Ash,BloodMoon,CherryBlossom,SandStorm'.Split(',')
$skyTests=0
foreach($cs in $false,$true){
    $labels=@{}
    foreach($sky in -1..12){
        if($sky -ge 0 -and [Enum]::GetName($skyType,$sky) -ne $expectedSkies[$sky]){throw 'Unexpected weather ID'}
        $label=$skyLabel.Invoke($null,@($sky,$cs))
        if(!$label -or $labels.ContainsKey($label)){throw 'Missing or repeated weather name'}
        $labels[$label]=$true
        foreach($day in 1,2,3,4,27,28,29){
            foreach($record in 6,7){
                foreach($fixedSky in -1,0,9){
                    foreach($materials in 0,1){
                        foreach($normal in 0,7){
                            $reason=$skyIssue.Invoke($null,@($day,$record,$fixedSky,$normal,$sky,$materials,$cs))
                            $expected=($day+1 -in 4..28) -and $record -gt 6 -and $fixedSky -eq -1 -and $materials -gt 0 -and $sky -ne $normal -and $sky -ge 0
                            if([bool]$reason -eq $expected){throw "Weather ritual mismatch $day $record $fixedSky $normal $sky $materials"}
                            $skyTests++
                        }
                    }
                }
            }
        }
    }
}
"Verified all 13 native weather IDs and $skyTests ritual availability cases"
# Exercise the game's managed storage and packet methods with isolated backing arrays.
$storageType=$gameAssembly.GetType('SuperFantasyKingdom.ResourceStorage')
$cargoType=$gameAssembly.GetType('SuperFantasyKingdom.ResourcePacket')
$wood=[SuperFantasyKingdom.ResourceType]::Wood
$indexWood=[int]$wood
$vector=[Activator]::CreateInstance([UnityEngine.Vector2])
$transfer=$r.GetMethod('TransferCargo',$flags)
$remaining=$r.GetMethod('RemainingCargo',$flags)
function New-OfflineStorage {
    $bin=[Runtime.Serialization.FormatterServices]::GetUninitializedObject($storageType)
    foreach($member in 'm_Storage','m_ResourcesAmount','m_AnnouncedResources'){
        $array=New-Object 'int[]' 128
        if($member -eq 'm_Storage'){$array[$indexWood]=6}
        $storageType.GetField($member,$instance).SetValue($bin,$array)
    }
    $packets=$storageType.GetField('m_Resources',$instance)
    $packets.SetValue($bin,[Activator]::CreateInstance($packets.FieldType))
    return $bin
}
$transfers=0
foreach($capacity in 1,3,6){
    foreach($first in 1,2,6){
        $space=$remaining.Invoke($null,@($capacity,$first))
        if($space -ne [Math]::Max(0,$capacity-$first)){throw 'Invalid carrier capacity'}
        foreach($count in 1,2,4){
            foreach($present in 0,4,6){
                foreach($announced in -2,0,2){
                    foreach($reserved in $true,$false){
                        $origin=New-OfflineStorage
                        $dest=New-OfflineStorage
                        $shipment=[Activator]::CreateInstance($cargoType,@(17,$wood,$vector,$count))
                        $origin.AddResourcePacket($shipment,$false)
                        if($reserved){$shipment.Reserve()}
                        if($present){$dest.AddResourcePacket([Activator]::CreateInstance($cargoType,@(18,$wood,$vector,$present)),$false)}
                        $dest.AnnounceResource($wood,$announced)
                        $quantity=$transfer.Invoke($null,@($origin,$dest,$shipment,$space))
                        $expected=if(!$reserved -and $count -le $space -and $present+[Math]::Max(0,$announced)+$count -le 6){$count}else{0}
                        if($quantity -ne $expected -or $origin.GetResourceQuantity($wood,$false) -ne ($count-$expected) -or $dest.GetResourceQuantity($wood,$false) -ne ($present+$expected)){throw "Cargo mismatch $capacity $first $count $present $announced $reserved"}
                        if($dest.GetAnnouncedResourceQuantity($wood) -ne $announced -or $shipment.IsReserved() -ne $reserved){throw 'Reservation changed'}
                        if($transfer.Invoke($null,@($origin,$dest,$shipment,$space)) -ne 0){throw 'Duplicate transfer'}
                        $transfers++
                    }
                }
            }
        }
    }
}
"Verified $transfers transfers using game resource packets and storage methods"
$origin=New-OfflineStorage
$dest=New-OfflineStorage
$shipment=[Activator]::CreateInstance($cargoType,@(17,$wood,$vector,2))
$otherPacket=[Activator]::CreateInstance($cargoType,@(17,$wood,$vector,1))
$origin.AddResourcePacket($shipment,$false)
if($transfer.Invoke($null,@($origin,$dest,$otherPacket,5)) -ne 0){throw 'Stale packet ID accepted'}
if($transfer.Invoke($null,@($origin,$origin,$shipment,5)) -ne 0){throw 'Same-store transfer'}
$dest.AddResourcePacket($otherPacket,$false)
if($transfer.Invoke($null,@($origin,$dest,$shipment,5)) -ne 0){throw 'Duplicate packet ID accepted'}
if(![object]::ReferenceEquals($shipment,$origin.GetResourcePacket(17)) -or ![object]::ReferenceEquals($otherPacket,$dest.GetResourcePacket(17))){throw 'Packet identity changed'}
'Verified stale, same-store and duplicate-ID cargo rejection'
$spendPackets=$r.GetMethod('SpendPackets',$flags)
$planPackets=$r.GetMethod('PlanMaterials',$flags)
$packetTests=0
foreach($firstSize in 1,2,5){
    foreach($secondSize in 1,3,6){
        foreach($reserveA in $false,$true){
            foreach($reserveB in $false,$true){
                foreach($cost in 1..4){
                    $bin=New-OfflineStorage
                    $a=[Activator]::CreateInstance($cargoType,@(44,$wood,$vector,$firstSize))
                    $b=[Activator]::CreateInstance($cargoType,@(45,$wood,$vector,$secondSize))
                    $unrelated=[Activator]::CreateInstance($cargoType,@(46,[SuperFantasyKingdom.ResourceType]::Stone,$vector,3))
                    if($reserveA){$a.Reserve()}
                    if($reserveB){$b.Reserve()}
                    $bin.AddResourcePacket($a,$false)
                    $bin.AddResourcePacket($b,$false)
                    $bin.AddResourcePacket($unrelated,$false)
                    $free=$firstSize*[int](!$reserveA)+$secondSize*[int](!$reserveB)
                    $allowed=$free -ge $cost
                    if($planPackets.Invoke($null,@($bin,$wood,$cost,$null)) -ne [Math]::Min($cost,$free)){throw 'Invalid recipe preview'}
                    if($spendPackets.Invoke($null,@($bin,$wood,$cost)) -ne $allowed){throw 'Invalid recipe result'}
                    $consumeB=if($allowed -and !$reserveB){[Math]::Min($secondSize,$cost)}else{0}
                    $consumeA=if($allowed){$cost-$consumeB}else{0}
                    $expectedA=$firstSize-$consumeA
                    $expectedB=$secondSize-$consumeB
                    if($bin.GetResourceQuantity($wood,$false) -ne ($expectedA+$expectedB)){throw 'Recipe quantity mismatch'}
                    if($expectedA -gt 0){
                        if(![object]::ReferenceEquals($bin.GetResourcePacket(44),$a) -or $a.GetAmount() -ne $expectedA -or $a.IsReserved() -ne $reserveA){throw 'First packet changed'}
                    }elseif($null -ne $bin.GetResourcePacket(44)){throw 'First packet left behind'}
                    if($expectedB -gt 0){
                        if(![object]::ReferenceEquals($bin.GetResourcePacket(45),$b) -or $b.GetAmount() -ne $expectedB -or $b.IsReserved() -ne $reserveB){throw 'Second packet changed'}
                    }elseif($null -ne $bin.GetResourcePacket(45)){throw 'Second packet left behind'}
                    if($bin.GetResourceQuantity([SuperFantasyKingdom.ResourceType]::Stone,$false) -ne 3){throw 'Unrelated ingredient changed'}
                    $packetTests++
                }
            }
        }
    }
}
"Verified $packetTests stack-aware recipe payments and reservation preservation"
$clock=$r.GetMethod('QueueElapsed',$flags)
foreach($speed in @(0.5,1,2,10)){
    foreach($seconds in @(0,0.25,1)){
        $step=$clock.Invoke($null,@([single]$seconds,[single]$speed,[single]2))
        if([math]::Abs($step-$seconds*$speed) -gt 0.00001 -or ($seconds*$speed -eq 2 -and $step -le 2)){throw 'Queue timer mismatch'}
    }
}
$scaleRecipe=$r.GetMethod('ScaleRecipe',$flags)
foreach($kind in @('Wood','Coins','Shards')){
    $sample=[SuperFantasyKingdom.Buildings.CraftingRecipe]::new()
    $sample.ingredients=@([SuperFantasyKingdom.ResourceAmount]::new([SuperFantasyKingdom.ResourceType]::Stone,2))
    $sample.product=$kind
    $sample.amount=4
    $scaledRecipe=$scaleRecipe.Invoke($null,@($sample,[single]3,[single]2))
    if($sample.amount -ne 4 -or $sample.ingredients[0].amount -ne 2 -or $scaledRecipe.ingredients[0].amount -ne 6 -or $scaledRecipe.amount -ne (@{Wood=8;Coins=6;Shards=2}[$kind])){throw "Recipe mismatch $kind"}
}
"Verified queue timing and independent ingredient, product, coin and shard scaling"
[void][Reflection.Assembly]::LoadFrom("$g/BepInEx/core/Mono.Cecil.dll")
$nativeGame=[Mono.Cecil.AssemblyDefinition]::ReadAssembly("$m/Assembly-CSharp.dll")
try {
    $demandType=$nativeGame.MainModule.Types | Where-Object Name -eq BuildingDemand
    $queueOps=($demandType.Methods | Where-Object Name -eq Update).Body.Instructions
    if(@($queueOps|Where-Object {"$_" -match 'ldfld .*::WaitTimer$' -and "$($_.Next)" -match 'Time::get_deltaTime' -and "$($_.Next.Next)" -match ': sub$'}).Count -ne 1){throw 'Unexpected production timer IL'}
    $craftType=$nativeGame.MainModule.Types | Where-Object Name -eq BuildingCrafting
    $reads=0
    $drops=0
    foreach($method in $craftType.Methods){
        $body=$method.Body.Instructions
        $count=@($body | Where-Object {"$_" -match 'CraftingRecipe>::get_Item'}).Count
        if($method.Name -eq 'RemoveIngredients'){
            if($count -ne 1 -or !($body -match '::GetCraftingRecipes')){throw 'Ingredient removal no longer uses adjusted list'}
            continue
        }
        if($count -and ($method.IsStatic -or ($body -match '::GetCraftingRecipes'))){throw "Check repeated recipe adjustment in $method"}
        $reads+=$count
        $drops+=@($body|Where-Object {"$_" -match 'DroppedShardSpawner::Spawn\(UnityEngine.Vector3,System.Int32,SuperFantasyKingdom.ResourceType,System.Boolean\)'}).Count
    }
    if($reads -ne 13 -or $drops -ne 2){throw "Unexpected recipe reads $reads or drops $drops"}
    "Verified native queue subtraction, $reads direct recipe reads, ingredient removal and $drops drop calls"
}finally{$nativeGame.Dispose()}
$gearSummary=$r.GetMethod('GearSummary',$flags)
$gearCases=0
foreach($cs in @($false,$true)){
    foreach($pieces in 0..6){
        foreach($attack in @(0,5,100)){
            foreach($defense in @(0,3,100)){
                $tip=$gearSummary.Invoke($null,@($pieces,[single]$attack,[single]$defense,$cs))
                $rows=@()
                if($pieces*$attack){$rows+=$(if($cs){'Poškození +'}else{'Damage +'})+($pieces*$attack)+'%'}
                if($pieces*$defense){$rows+=$(if($cs){'Fyzická i magická obrana +'}else{'Physical & magic defense +'})+($pieces*$defense)}
                if($rows.Count){$rows=@($(if($cs){"Výbava ($pieces)"}else{"Equipment ($pieces)"}))+$rows}
                if($tip -cne ($rows -join "`n")){throw "Equipment tooltip mismatch $tip"}
                $gearCases++
            }
        }
    }
}
"Verified $gearCases localized equipment summaries including zero modifiers"
$effectiveRank=$r.GetMethod('ActiveRank',$flags -bor [Reflection.BindingFlags]::Public)
$rankLabel=$r.GetMethod('RankLabel',$flags -bor [Reflection.BindingFlags]::Public)
$rankChecks=0
foreach($cs in $false,$true){
    foreach($earned in 0..15){
        $infoUnit.Ranks=$earned
        $infoUnit.Path='Guardian'
        foreach($cap in -1,0,1,3,5,10,-1){
            $active=$effectiveRank.Invoke($null,@($earned,$cap))
            $caption=$rankLabel.Invoke($null,@($earned,$cap,$cs))
            $tip=$progressTip.Invoke($null,@($infoUnit,$cap,0,-1,0,$cs))
            $expected=if($cap -ge 0 -and $earned -gt $cap){$cap}else{$earned}
            if($active -ne $expected -or $infoUnit.Ranks -ne $earned){throw 'Rank cap changed training history'}
            if($cap -ne 0 -and !$caption.StartsWith("$expected / ")){throw 'Incorrect active rank'}
            if(($caption -match 'earned|získáno') -ne ($expected -lt $earned)){throw 'Missing stored rank'}
            if($earned -and !$tip.Contains($caption)){throw 'Tooltip differs from training'}
            if(($tip -match 'Stun|Omráčení') -ne ($active -gt 0)){throw 'Incorrect passive status'}
            $rankChecks++
        }
    }
}
"Verified $rankChecks rank cap transitions and passive descriptions"
$capacityMethod=$r.GetMethod('MasteryCapacity',$flags)
$earnMethod=$r.GetMethod('EarnMastery',$flags)
$masteryText=$r.GetMethod('MasteryText',$flags)
$xpCases=0
foreach($nativeLimit in 16,18){
    foreach($ceiling in 0,16,17,18,19,30,100){
        $capacity=$capacityMethod.Invoke($null,@($ceiling,$nativeLimit))
        if($capacity -ne [Math]::Max(0,100*($ceiling-$nativeLimit))){throw 'Wrong mastery ceiling'}
        foreach($stored in 0,99,100,101,485,9000){
            foreach($gain in 0,1,100,2147483647){
                $earned=$earnMethod.Invoke($null,@($stored,$gain,$capacity))
                if(($earned-$stored) -ne [Math]::Min($gain,[Math]::Max(0,$capacity-$stored))){throw 'Mastery XP loss or overflow'}
                foreach($cs in $false,$true){
                    $caption=$masteryText.Invoke($null,@($earned,$ceiling,$nativeLimit,$cs))
                    if($capacity -and !$caption.Contains("$([Math]::Min($earned,$capacity)) / $capacity")){throw 'Wrong active XP'}
                    if($earned -gt $capacity -and !$caption.Contains(" $earned)")){throw 'Hidden retained XP'}
                    $xpCases++
                }
            }
        }
    }
}
"Verified $xpCases capped mastery awards and localized progress labels"
$levelFloor=$r.GetMethod('LevelFloor',$flags)
$nativeGame=[Mono.Cecil.AssemblyDefinition]::ReadAssembly("$m/Assembly-CSharp.dll")
try {
    $helperType=$nativeGame.MainModule.Types|Where-Object Name -eq Helper
    $setupOps=($helperType.Methods|Where-Object Name -eq .cctor).Body.Instructions
    $levelCases=0
    foreach($kind in 'Unit','Hero'){
        $store=$setupOps|Where-Object {"$_" -match "stsfld .*::m_ExperienceRequired$kind$"}
        [byte[]]$rawXP=$store.Previous.Previous.Operand.Resolve().InitialValue
        [int[]]$thresholds=for($offset=0;$offset -lt $rawXP.Length;$offset+=4){[BitConverter]::ToInt32($rawXP,$offset)}
        if($thresholds.Count -ne (@{Unit=16;Hero=18}[$kind])){throw "Unknown $kind level count"}
        for($level=1;$level -le $thresholds.Length;$level++){
            $floorXP=$levelFloor.Invoke($null,@($thresholds,$level))
            $lastXP=$thresholds[$level-1]-1
            if($floorXP -gt $lastXP -or ($level -eq 1 -and $floorXP -ne 0)){throw 'Invalid XP interval'}
            foreach($testXP in $floorXP,$lastXP){
                $actual=1
                while($actual -le $thresholds.Count -and $thresholds[$actual-1] -le $testXP){$actual++}
                if($level -ne $actual){throw "Wrong $kind level $level at $testXP"}
                $levelCases++
            }
        }
    }
    "Verified $levelCases editor endpoints against installed unit and hero XP tables"
}finally{$nativeGame.Dispose()}
$editType=$assembly.GetType("EditorSession")
[void][Reflection.Assembly]::LoadFrom("$m/UnityEngine.dll")
$sessionTest=[EditorSession]::new($null)
$testXPEntry=[LiveEntry]::new()
$testXPEntry.Key='unit:1:m_Experience'
$testXPEntry.Label='XP'
$script:unitPoints=41
$testXPEntry.Read=[Func[object]]{return $script:unitPoints}
$testXPEntry.Write=[Action[object]]{param($points) $script:unitPoints=$points}
$testLevelEntry=[LiveEntry]::new()
$testLevelEntry.Write=[Action[object]]{throw 'Unexpected level write'}
$testLevelEntry.ExperienceLock=$testXPEntry.Key
$editType.GetMethod("SetHold",$instance).Invoke($sessionTest,@($testXPEntry,41))
$denied=$false
try{$sessionTest.Apply($testLevelEntry,2)}catch{$denied=$_.Exception.ToString() -match 'Unlock experience|odemkni zkušenosti'}
if(!$denied){throw 'XP lock did not block level change'}
$testLevelEntry.ExperienceLock='unit:2:m_Experience'
$editType.GetMethod("RequireUnlockedXP",$instance).Invoke($sessionTest,@($testLevelEntry))
$editType.GetMethod("CommitEdit",$instance).Invoke($sessionTest,@($testXPEntry,67))
$script:unitPoints=0
$editType.GetField('holds',$instance).GetValue($sessionTest)[$testXPEntry.Key].Invoke()
if($script:unitPoints -ne 67){throw 'Lock still used the old value'}
$sessionTest.Undo()
if($script:unitPoints -ne 41 -or $sessionTest.HoldCount -or $sessionTest.UndoCount){throw 'Failed to undo locked edit'}
$editType.GetMethod("SetHold",$instance).Invoke($sessionTest,@($testXPEntry,41))
$sessionTest.Hold($testXPEntry,$null)
if($sessionTest.HoldCount){throw 'Unlock without parsing failed'}
'Verified XP lock isolation, updated held values, undo and empty-input unlock'


$resolver=[Mono.Cecil.DefaultAssemblyResolver]::new()
$resolver.AddSearchDirectory($m)
$resolver.AddSearchDirectory("$g/BepInEx/core")
$reader=[Mono.Cecil.ReaderParameters]::new()
$reader.AssemblyResolver=$resolver
$binary=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $PSScriptRoot 'UltimateChanges.dll'),$reader)
try{
    $checkedMembers=0
    $resolvedModules=@{}
    foreach($reference in $binary.MainModule.GetMemberReferences()){
        $scopeName=$reference.DeclaringType.Scope.Name
        if($scopeName -notmatch '^(Assembly-CSharp|UnityEngine(\..*)?|Unity\..*|FMODUnity|0Harmony|BepInEx|Newtonsoft.Json)$'){continue}
        $definition=$reference.Resolve()
        if(!$definition){throw "Unresolved dependency $reference"}
        $path=[IO.Path]::GetFullPath($definition.Module.FileName)
        if(!(($path.StartsWith([IO.Path]::GetFullPath("$m/"),[StringComparison]::OrdinalIgnoreCase)) -or ($path.StartsWith([IO.Path]::GetFullPath("$g/BepInEx/core/"),[StringComparison]::OrdinalIgnoreCase)))){throw "Unexpected dependency path $path"}
        $resolvedModules[$scopeName]++
        $checkedMembers++
    }
    foreach($required in 'Assembly-CSharp','UnityEngine.CoreModule','BepInEx','0Harmony','FMODUnity','Newtonsoft.Json'){
        if(!$resolvedModules[$required]){throw "Missing dependency $required"}
    }
    "Resolved $checkedMembers binary references across $($resolvedModules.Count) installed modules"
}finally{$binary.Dispose();$resolver.Dispose()}

foreach($lib in 'UnityEngine.UIModule','UnityEngine.UI','Unity.InputSystem','UnityEngine.IMGUIModule'){
    [void][Reflection.Assembly]::LoadFrom("$m/$lib.dll")
}
$number=$assembly.GetType("UCNumberField",$true)
$replace=$number.GetMethod("ReplaceSelection",$flags)
$digit=$number.GetMethod("Digit",$flags)
foreach($keyNum in 0..9){
    foreach($pad in $true,$false){
        $label=if($pad){"Numpad$keyNum"}else{"Digit$keyNum"}
        if($digit.Invoke($null,@($keyNum,$pad)).ToString() -ne $label){throw "Incorrect key $label"}
    }
}
foreach($example in @(@('0',1,0,'2','2',1),@('123',0,3,'0,5','0.5',3),@('18',1,1,'7','178',2),@('18',0,1,'','8',0),@('8',0,0,'-','-8',1),@('1',0,1,'','',0))){
    $arguments=[object[]]@($example[0],$example[1],$example[2],$example[3],0)
    $actual=$replace.Invoke($null,$arguments)
    if($actual -ne $example[4] -or $arguments[4] -ne $example[5]){throw "Numeric replacement failed $example"}
}
'Verified both number rows, reversed selection, decimal paste, insertion, deletion and negative sign'
$numberChange=$number.GetMethod("Change",$flags)
foreach($case in @(
    @('31','9 9 9','999'),
    @('31','back 0 , 5','0.5'),
    @('31','right back 5','35'),
    @('31','left -','-31'),
    @('31','right home del','1'),
    @('31','0 all 7','7'),
    @('31','right left 2 end 4','3214')
)){
    $value=$case[0]
    $start=0
    $finish=$value.Length
    foreach($key in $case[1].Split(' ')){
        $argsForEdit=[object[]]@($value,$key,$start,$finish)
        $value=$numberChange.Invoke($null,$argsForEdit)
        $start=$argsForEdit[2]
        $finish=$argsForEdit[3]
    }
    if($value -cne $case[2]){throw "Numeric editor sequence $case produced $value"}
}
'Verified numeric edits from a selected coin balance using the inline keyboard handler'
$escape=$assembly.GetType("UltimateChangesCanvas").GetMethod('EscapeTarget',$flags)
foreach($shown in $false,$true){foreach($editing in $false,$true){foreach($picker in $false,$true){
    $expected=if(!$shown){0}elseif($editing){1}elseif($picker){2}else{3}
    if($escape.Invoke($null,@($shown,$editing,$picker)) -ne $expected){throw 'Escape routing mismatch'}
}}}
'Verified Escape routing for closed UI, inline field, choice popup and dashboard'

$displayNumber=$number.GetMethod("Display",$flags)
foreach($case in @(@("31",0,2,$true,"[ 31 ]"),@("999",2,2,$true,"99|9"),@("999",2,2,$false,"999"),@("",0,0,$true,"|"))){
    if($displayNumber.Invoke($null,$case[0..3]) -cne $case[4]){throw 'Inline input display mismatch'}
}
'Verified inline selection, cursor and plain numeric display'
$wingPoint=$r.GetMethod('WingPoint',$flags)
$wingIDs=$r.GetField('WingIDs',$flags).GetValue($null)
if(($wingIDs|Sort-Object -Unique).Count -ne 12){throw 'Duplicate wing ID'}
foreach($scale in @(0.25,1,1.5,2)){
    $seenPoints=@{}
    foreach($position in $wingIDs){
        $argsXY=[object[]]@($position,[single](-2*$scale),[single](2*$scale),[single]4,[single]$scale,[single]0,[single]0)
        if(!$wingPoint.Invoke($null,$argsXY)){throw 'Invalid wing'}
        $key="$($argsXY[5]),$($argsXY[6])"
        if($seenPoints[$key] -or [math]::Abs($argsXY[5]) -le 2*$scale -or $position -gt 45 -or ($position%10) -le 5){throw 'Formation overlap'}
        $seenPoints[$key]=$true
    }
}
"Verified twelve distinct extra combat positions outside the original grid at four spacings"
$profileType=$assembly.GetType("CampaignProfile")
$toggleMode=$profileType.GetMethod("ToggleMode",$instance)
$hasMode=$profileType.GetMethod("HasMode",$instance)
$validateMode=$profileType.GetMethod("Validate",$instance)
$allModes=$r.GetField('Modes',$flags).GetValue($null)
$combinedCards=$r.GetMethod("ActiveCards",$flags)
$opts=$r.GetField("Settings",$flags).GetValue($null)
$rewardState=[Activator]::CreateInstance($assembly.GetType("Expedition"),$true)
$rewardState.Run='dual'
$rewardState.BossWins=1
foreach($bossCard in $true,$false){
    $offerBoth=$offerCtor.Invoke(@($rewardState,$bossCard,3))
    $chosenCard=$offerCards.GetValue($offerBoth)[0]
    if(!$applyOffer.Invoke($offerBoth,@($rewardState,$bossCard,3,$chosenCard))){throw 'Missing mixed reward'}
    if($applyOffer.Invoke($offerBoth,@($rewardState,$bossCard,3,$chosenCard))){throw 'Duplicate mixed reward'}
    $rewardState=[Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($rewardState,$opts),$rewardState.GetType(),$opts)
}
foreach($maskModes in 0..1023){
    $combo=[Activator]::CreateInstance($profileType)
    foreach($bit in 1..10){
        if($maskModes -band (1 -shl ($bit-1))){$toggleMode.Invoke($combo,@($allModes[$bit]))}
    }
    $validateMode.Invoke($combo,$null)
    $combo=[Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($combo,$opts),$profileType,$opts)
    foreach($bit in 1..10){
        if($hasMode.Invoke($combo,@($allModes[$bit])) -ne [bool]($maskModes -band (1 -shl ($bit-1)))){throw "Combination mismatch $maskModes"}
    }
    $sumCards=0
    foreach($idx in 0..7){$sumCards+=$combinedCards.Invoke($null,@($combo,$rewardState,$idx,$true))}
    if($sumCards -ne ([int][bool]($maskModes -band 8)+[int][bool]($maskModes -band 32))){throw "Card count mismatch $maskModes"}
    if($combo.ExtraModes.Count){
        $nextMode=$combo.ExtraModes[0]
        $toggleMode.Invoke($combo,@($combo.Mode))
        if($combo.Mode -ne $nextMode){throw 'Lost extra modes'}
    }
    $toggleMode.Invoke($combo,@('Vanilla'))
    if($combo.Mode -ne 'Vanilla' -or $combo.ExtraModes.Count){throw 'Mode reset failed'}
}
'Verified 1024 mode combinations, profile round trips, primary removal and mixed daily/boss bonuses'
$shieldDll=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $PSScriptRoot 'UltimateChanges.dll'))
try {
    $shieldType=$shieldDll.MainModule.GetType('MenuInputShield')
    $uiType=$shieldDll.MainModule.GetType('UltimateChangesCanvas')
    $calls=($shieldType.Methods.Body.Instructions | ForEach-Object ToString) -join "`n"
    if($calls -match 'PlayerInput::(Dea|A)ctivateInput|InputActionMap::(Enable|Disable)'){throw 'Editor changed gameplay map state'}
    if($calls -match 'bindingMask|PlayerInput::'){throw 'Editor altered player bindings'}
    if($calls -match 'Behaviour::set_enabled|FindObjectsOfType'){throw 'Editor must leave native event systems enabled'}
    if($calls -notmatch 'EventSystem::set_current'){throw 'Missing editor event routing'}
    $gate=$uiType.Methods|Where-Object Name -eq AllowGameInput
    if(($gate.Body.Instructions -join " ") -notmatch 'get_activeInHierarchy'){throw 'Missing visibility gate'}
    foreach($name in 'Tick','OnDisable','OnDestroy'){
        $body=(($uiType.Methods | Where-Object Name -eq $name).Body.Instructions | ForEach-Object ToString) -join "`n"
        if($body -notmatch 'MenuInputShield::Release|::ReleaseEditor'){throw "Missing keyboard cleanup $name"}
    }
    'Verified editor keyboard isolation and cleanup paths in compiled assembly'
} finally {$shieldDll.Dispose()}
$evoFraction=$assembly.GetType("CampaignRules").GetMethod("EvolutionFraction",$flags)
$sample=[Activator]::CreateInstance($assembly.GetType('Captive'),$true)
$sample.Health=160
$sample.Power=2.25
foreach($kind in "hp","damage"){
    $baseStat=$compValue.Invoke($null,@($sample,$kind,[single]30,0))
    $previous=$baseStat
    $portion=[single]0.25
    foreach($level in 1..10){
        $newStat=$compValue.Invoke($null,@($sample,$kind,[single]30,$level))
        $portion=$evoFraction.Invoke($null,@($previous,$newStat,$portion))
        if([math]::Abs($newStat*(1-$portion)-$baseStat*.75) -gt .001){throw 'Evolution changed missing HP'}
        $previous=$newStat
    }
    if([math]::Abs($previous-2.5*$baseStat) -gt .001){throw 'Wrong tier ten multiplier'}
}
if($evoFraction.Invoke($null,@([single]10,[single]25,[single]0)) -ne 0){throw 'Evolution revived dead unit'}
'Verified ten Abomination evolutions, damage, HP and wounds'
$mana=$compValue.Invoke($null,@($sample,'hp',[single]-23,0))
foreach($stage in 1..10){
    $nextMana=$compValue.Invoke($null,@($sample,'hp',[single]-23,$stage))
    $equivalent=$compValue.Invoke($null,@($sample,'hp',[single]23,$stage))
    if($nextMana -ge $mana -or $nextMana -ne -$equivalent){throw "Signed mana growth $stage"}
    $ratio=$evoFraction.Invoke($null,@($mana,$nextMana,[single]0.5))
    if([math]::Abs($nextMana*(1-$ratio)-$mana*.5) -gt .001){throw "Mana deficit changed $stage"}
    $mana=$nextMana
}
'Verified ten signed mana upgrades and missing mana'
$skinDll=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $PSScriptRoot 'UltimateChanges.dll'))
try {
    foreach($link in @('CampaignRules Portrait Appearance','CampaignRules DressVisual Appearance','CampaignRules RestoreParty Dress','CampaignRules Tick CheckAllySkins','UltimateChangesCanvas LateUpdate KeepAllySkins')){
        $typeName,$caller,$called=$link.Split(' ')
        $ilBody=($skinDll.MainModule.GetType($typeName).Methods|Where-Object Name -eq $caller).Body.Instructions -join " "
        if(!$ilBody.Contains("::$called(")){throw "Missing skin link $link"}
    }
    'Verified shared portrait source, load and skin refresh hooks'
} finally {$skinDll.Dispose()}
$crules=$assembly.GetType("CampaignRules")
$cfactor=$crules.GetMethod("CastleFactor",$flags)
$cprice=$crules.GetMethod("CastlePrice",$flags)
$ctype=$assembly.GetType('Expedition')
foreach($ct in 0..2){
    $csave=[Activator]::CreateInstance($ctype,$true)
    $csave.CastleStorageTier=$ct
    $restored=[Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($csave),$ctype)
    if($restored.CastleStorageTier -ne $ct -or 32*$cfactor.Invoke($null,@($ct,$true)) -ne @(32,64,128)[$ct] -or $cfactor.Invoke($null,@($ct,$false)) -ne 1 -or $cprice.Invoke($null,@($ct)) -ne @(10,20,0)[$ct]){throw 'Castle tier mismatch'}
}
'Verified castle prices, linked capacity, independent stores and save round trips'
foreach($id in $wingIDs){
    $xy=[object[]]@($id,[single]-2,[single]2,[single]0,[single]1,[single]0,[single]0)
    if(!$wingPoint.Invoke($null,$xy)){throw 'Invalid site'}
    $expected=@{6=-3;7=-4;8=3;9=4}[[int]($id%10)]
    if($xy[5] -ne $expected -or $xy[6] -ne ([math]::Floor($id/10)-1)){throw "Spacing error $id"}
}
'Verified two adjacent columns on both flanks including all six original IDs'
$gridBinary=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $PSScriptRoot 'UltimateChanges.dll'))
try{
    $gridRules=$gridBinary.MainModule.GetType('CampaignRules')
    $workerHooks=($gridRules.Methods|Where-Object Name -eq WorkerRules).Body.Instructions -join " "
    if($workerHooks -notmatch 'ShowGrid.*PrepareWings' -or $gridRules.Methods.Name -contains 'WingOrder'){throw 'Missing native wing path'}
    $gridBuy=($gridRules.Methods|Where-Object Name -eq PrepareWings).Body.Instructions -join " "
    if($gridBuy -match '::Spend|AddToMaxUnitsAmount'){throw 'Opening grid should not buy slots'}
    'Verified native grid integration and removal of separate purchase path'
}finally{$gridBinary.Dispose()}
$transport=$assembly.GetType("CampaignRules").GetMethod("TransportSetting",$flags)
foreach($isHauler in $true,$false){
 foreach($common in 1,3,10){
  foreach($separate in 0,1,5,10){
   $actual=$transport.Invoke($null,@($isHauler,[single]$common,[single]$separate))
   $want=if($isHauler -and $separate){$separate}else{$common}
   if($actual -ne $want){throw 'Carrier override failure'}
  }
 }
}
'Verified shared and independent transport settings for carriers and workers'
$rulesClass=$assembly.GetType("CampaignRules")
$expClass=$assembly.GetType("Expedition")
$state=[Newtonsoft.Json.JsonConvert]::DeserializeObject('{}',$expClass)
$lawCheck=$rulesClass.GetMethod('ValidLaws',$flags)
$lawCost=$rulesClass.GetMethod('LawCost',$flags)
$validCourt=$rulesClass.GetMethod('ValidCourt',$flags)
if(!$lawCheck.Invoke($null,@($state)) -or !$validCourt.Invoke($null,@($state))){throw 'Old campaign defaults'}
foreach($i in 1..10){
 if($lawCost.Invoke($null,@($state,0,$i)) -ne 0){throw 'Initial decree'}
}
foreach($i in 1..2){
 if($lawCost.Invoke($null,@($state,$i,0)) -ne 10*$i){throw 'Court price'}
 $state.ExtraDecrees=$i
}
$state.Decrees=[int[]]@(1,6,9)
if($lawCost.Invoke($null,@($state,1,1)) -ne -1 -or $lawCost.Invoke($null,@($state,1,3)) -ne 5){throw 'Duplicate or replacement'}
$state.TaxDay=8
$tax=$rulesClass.GetMethod('TaxDue',$flags)
if($tax.Invoke($null,@($state,8)) -or !$tax.Invoke($null,@($state,9))){throw 'Tax day'}
$quarter=$rulesClass.GetMethod('Quarter',$flags)
$gain=0
foreach($i in 1..12){$gain+=$quarter.Invoke($null,@($state.TrainingRemainder,10,1))}
if($gain -ne 3){throw 'XP carry'}
$payout=$rulesClass.GetMethod('Payout',$flags)
$odds=@{0=0;10=0;15=0;20=0}
foreach($i in 0..99){$odds[$payout.Invoke($null,@($i))]++}
if($odds[0] -ne 65 -or $odds[10] -ne 20 -or $odds[15] -ne 10 -or $odds[20] -ne 5){throw 'Treasury payout'}
$state.TripUnit=10;$state.TripDay=15;$state.TripKind=2;$state.TripRelic='sample';$state.BetDay=12
$state=[Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($state),$expClass)
if(!$lawCheck.Invoke($null,@($state)) -or !$validCourt.Invoke($null,@($state)) -or $state.TripRelic -ne 'sample' -or $state.BetDay -ne 12 -or $state.Decrees[2] -ne 9){throw 'Court save'}
'Verified decree slots, XP fractions, daily tax, all payout outcomes and court save round trip'
$artClass=$assembly.GetType('UltimateChangesCanvas')
$artData=$artClass.GetField('housePixels',$flags).GetValue($null)
$keys=$artClass.GetField('houseKeys',$flags).GetRawConstantValue()
if(($artData|Sort-Object -Unique).Count -ne 8){throw 'Buildings missing'}
foreach($art in $artData){
 if($art.Split('/').Count -ne 28 -or ($art.Split('/')|Where-Object Length -ne 24) -or $art -cmatch "[^./$keys]"){throw 'Building sprite invalid'}
}
'Verified eight distinct building sprites and 5376 pixels'

$art=$artClass.GetField('grandPixels',$flags).GetValue($null)
if($art.Length -ne 21 -or ($art|Sort-Object -Unique).Count -ne 21){throw 'Grand art count'}
foreach($a in $art){if($a.Split('/').Count -ne 40 -or ($a.Split('/')|Where-Object Length -ne 40) -or $a -cmatch "[^./$keys]"){throw 'Grand pixels'}}
$fits=$rulesClass.GetMethod('FitsPlot',$flags)
foreach($id in 0..23){
 foreach($big in @($true,$false)){
  $expect=if($big){$id -ge 15 -and $id -le 22}else{$id -ge 1 -and $id -le 8}
  if($fits.Invoke($null,@($id,$big)) -ne $expect){throw "Plot $id"}
 }
}
$grandCheck=$rulesClass.GetMethod('ValidGrand',$flags)
$s=[Newtonsoft.Json.JsonConvert]::DeserializeObject('{}',$expClass)
if(!$grandCheck.Invoke($null,@($s))){throw 'Grand migration'}
$s.GrandLevels[6]=2;$s.Studies[2]=3;$s.Balance=120;$s.RestId=23;$s.ArenaDay=7;$s.RestUntil=8;$s.PortalDay=9
$s=[Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($s),$expClass)
if(!$grandCheck.Invoke($null,@($s)) -or $s.RestId -ne 23 -or $s.GrandLevels[6] -ne 2 -or $s.Studies[2] -ne 3 -or $s.Balance -ne 120 -or $s.PortalDay -ne 9){throw 'Grand save'}
$s.GrandLevels[0]=3
if($grandCheck.Invoke($null,@($s))){throw 'Invalid tier accepted'}
$odds=$rulesClass.GetMethod('DuelOdds',$flags)
$prev=100
foreach($i in 0..3){
 $chance=$odds.Invoke($null,@([single]25,[single]4,2,$i,1))
 if($chance -ge $prev -or $chance -lt 5){throw 'Arena risk'}
 $prev=$chance
}
foreach($i in 1..3){if($rulesClass.GetMethod('Interest',$flags).Invoke($null,@(100,$i)) -ne (100+10*$i)){throw 'Interest'}}
'Verified 21 grand sprites, plots, migration, save roundtrip, arena odds and interest'

$share=$rulesClass.GetMethod('Share',$flags)
if($share.Invoke($null,@([single]40,[single]30)) -ne 10 -or $share.Invoke($null,@([single]40,[single]4)) -ne 3){throw 'Guardian transfer'}
'Verified Guardian transfer and minimum HP'
$prices=$rulesClass.GetMethod('GrandPrice',$flags)
$categories=$rulesClass.GetMethod('GrandCategory',$flags)
$tabs=@('Special','Production','Buff','Processing','Special','Processing','Buff','Production')
$bills=@('Stone8 Ingot2','Wood8 Board2','Stone10 Gold4','Stone6 Ingot3','Stone12 Ingot4','Board6 Stone8','Stone10 Board4','Wood5 Stone5 Board5 Gold5 Ingot5')
foreach($k in 15..22){
 if($categories.Invoke($null,@($k)).ToString() -ne $tabs[$k-15]){throw "Category $k"}
 $bill=$prices.Invoke($null,@($k,[single]1))
 if((($bill | ForEach-Object {$_.type.ToString()+$_.amount}) -join ' ') -ne $bills[$k-15]){throw "Materials $k"}
 if($prices.Invoke($null,@($k,[single]0)).Length -ne 0){throw "Sandbox $k"}
}
'Verified eight grand building bills and four native tabs'
$income=$rulesClass.GetMethod('FacilityIncome',$flags)
$glyph=$rulesClass.GetMethod('IncomeGlyph',$flags)
foreach($id in 0..22){
 $expected=if($id -in 1,2,16,21,22){'Happiness'}elseif($id -in 4,7,8,15,17,19){'Faith'}elseif($id -in 3,5,6,18,20){'Coins'}else{'None'}
 $icon=if($expected -eq 'None'){''}else{'<sprite name=Resource'+$expected.Replace('Happiness','Morale')+'>'}
 if($income.Invoke($null,@($id)).ToString() -ne $expected -or $glyph.Invoke($null,@($id)) -ne $icon){throw "Mismatch income $id"}
}
'Verified income and glyphs on 15 facilities and excluded six annexes'
$preview=$assembly.GetType('UltimateChangesCanvas+FacilityWindow').GetMethod('SkillPreview',$flags)
foreach($path in $rulesClass.GetField('RankPaths',$flags).GetValue($null)){
 $en=$preview.Invoke($null,@($path,$false))
 $cs=$preview.Invoke($null,@($path,$true))
 if(!$en -or !$cs -or $en -eq $cs){throw "Missing skill text $path"}
 if($path -eq 'Sniper' -and ($en -notmatch '35%' -or $cs -notmatch '35 %')){throw 'Spotter missing'}
}
'Verified skill previews in both languages'
$skillName=$assembly.GetType('UltimateChangesCanvas+FacilityWindow').GetMethod('SkillName',$flags)
foreach($cs in $true,$false){
 $names=foreach($path in $rulesClass.GetField('RankPaths',$flags).GetValue($null)){
   $name=$skillName.Invoke($null,@($path,$cs))
   if(!$name -or $name.Length -gt 14){throw "Skill heading $name"}
   $text=$preview.Invoke($null,@($path,$cs))
   if($text.Length -gt 85){throw "Long skill description $path"}
   $name
 }
 if(($names|Sort-Object -Unique).Count -ne 16){throw 'Duplicate skill headings'}
}
'Verified 32 skill headings and base description lengths'

$lodge=$artClass.GetField('lodgePixels',$flags).GetValue($null)
if(($lodge|Select-Object -Unique).Count -ne 5){throw 'Lodge tiers'}
foreach($i in 1..5){
 $rows=$lodge[$i-1].Split('/')
 if($rows.Length -ne 40 -or ($rows|Where-Object {$_.Length -ne 40})){throw 'Lodge pixels'}
 if($rulesClass.GetMethod('LodgeStaff',$flags).Invoke($null,@($i)) -ne 3*$i){throw 'Lodge workers'}
}
$sample=[Newtonsoft.Json.JsonConvert]::DeserializeObject('{"LodgeUpgrades":4}',$expClass)
if(!$grandCheck.Invoke($null,@($sample)) -or $sample.LodgeUpgrades -ne 4){throw 'Lodge save'}
$sample.LodgeUpgrades=5
if($grandCheck.Invoke($null,@($sample))){throw 'Lodge limit'}
'Verified lodge tiers, workers, persistence and cap'
$branches=$rulesClass.GetField('HumanBranches',$flags).GetValue($null)
$expectedEnds=@('1100,0,-2,-13','1150,0,-4,-22','1250,0,8,-14','1300,1,5,-17','1400,1,7,-19','1500,0,5,-18','1600,0,6,-18','1700,1,-48,-24','1800,0,-46,-24','1900,0,-45,-24')
$tiles=@{}
foreach($key in '-2,-12','-3,-22','8,-15','6,-15','7,-17','-47,-24','-46,-25','-45,-25'){$tiles[$key]=1}
if($branches.Length -ne 10){throw 'Road count'}
for($j=0;$j -lt 10;$j++){
 $gl,$big,$x0,$y0,$steps=$branches[$j].Split(',')
 $x=[int]$x0;$y=[int]$y0
 if(!$tiles["$x,$y"]){throw "Unconnected branch $gl"}
 foreach($step in $steps.ToCharArray()){
  switch([string]$step){N{$y++} E{$x++} S{$y--} W{$x--} default{throw 'Direction'}}
  if($tiles["$x,$y"]){throw "Overlapping road $gl"}
  $tiles["$x,$y"]=1
 }
 if("$gl,$big,$x,$y" -ne $expectedEnds[$j]){throw "Plot $gl"}
}
'Verified ten Human branches, thresholds, sizes and destinations'


$blueCost=$rulesClass.GetMethod('BlueCost',$flags)
$interval=$rulesClass.GetMethod('WorkInterval',$flags)
$cycleMethod=$rulesClass.GetMethod('Cycle',$flags)
$studyLabel=$rulesClass.GetMethod('StudyText',$flags)
foreach($baseCost in 8,10,16,24,32,40,48,56){
 foreach($earned in -1..4){
  $expectedCost=if($earned -ge 0 -and $earned -le 2){$baseCost+3*($earned+1)}else{0}
  if($blueCost.Invoke($null,@($baseCost,$earned)) -ne $expectedCost){throw 'Blue price or cap'}
 }
}
foreach($lvl in 0..10){
 $period=$interval.Invoke($null,@($lvl))
 $cycleArgs=[object[]]@(0,$period)
 for($hit=1;$hit -le 120;$hit++){
  $want=$lvl -gt 0 -and $hit%(12-$lvl) -eq 0
  if($cycleMethod.Invoke($null,$cycleArgs) -ne $want){throw "Unexpected hit effect $hit at $lvl"}
 }
}
foreach($cs in $true,$false){
 $labels=foreach($branch in 0..2){foreach($tier in 0..2){$studyLabel.Invoke($null,@($branch,$tier,$cs))}}
 if(($labels|Sort-Object -Unique).Count -ne 9 -or ($labels -match '%')){throw 'University titles'}
}
'Verified blue promotions and save, 1320 hit steps, nine studies in both languages'

$catalog=Get-Content "$GamePath/Super Fantasy Kingdom_Data/StreamingAssets/aa/catalog.json" -Raw|ConvertFrom-Json
$lookup=$r.GetMethod('LookupBlue',$flags)
$blueLabel=$r.GetMethod('BlueLabel',$flags)
$units=@($catalog.m_InternalIds|Where-Object {$_ -match '/Units/.*3\.prefab$'})
if($units.Count -lt 56){throw 'Missing ranked unit catalog'}
$seen=@{}
foreach($path in $units){
 $id=[IO.Path]::GetFileNameWithoutExtension($path)
 $skill=$lookup.Invoke($null,@($id))
 if(!$skill){throw "Missing skill $id"}
 foreach($cz in $false,$true){
  $description=$blueLabel.Invoke($null,@($skill,$cz))
  if(!$description -or $seen.ContainsKey($description) -or $description -match 'cooldown|prodleva'){throw "Missing or duplicate ability $id $description"}
  $seen[$description]=$id
 }
}
"Verified $($units.Count) ranked catalog entries and $($seen.Count) distinct blue descriptions"
$rewrite=$r.GetMethod('RewriteCards',$flags)
$tested=0
foreach($a in 0..5){foreach($b in ($a+1)..6){foreach($c in ($b+1)..7){
 foreach($rel in $true,$false){foreach($gear in $true,$false){
  $old=[int[]]@($a,$b,$c)
  $new=$rewrite.Invoke($null,@($old,5,$rel,$gear))
  if(($new|Sort-Object -Unique).Count -ne 3 -or ($new|Where-Object {$_ -in $old -or ($_ -eq 6 -and !$rel) -or ($_ -eq 7 -and !$gear)}|Measure-Object).Count){throw "Bad redraw $old $new"}
  $tested++
 }}
}}}
"Verified $tested scribe combinations"
$sampleWing=[Newtonsoft.Json.JsonConvert]::DeserializeObject('{"Run":"demo","HoneyDay":7,"InkDay":6,"InkOld":[2,4,7],"Veterans":{"11":{"Rune":4,"RuneItem":"Sword","RuneSlot":2,"Blue":3}},"Districts":{"Farm@0,0":23,"Well@0,1":24,"Castle@0,2":25,"Wood@0,3":26}}',$assembly.GetType("Expedition"),$settings)
$sampleWing=[Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($sampleWing,$settings),$assembly.GetType("Expedition"),$settings)
$r.GetMethod('ValidateRun',$flags).Invoke($null,@($sampleWing,'demo'))
if($sampleWing.HoneyDay -ne 7 -or $sampleWing.InkOld[2] -ne 7 -or $sampleWing.Veterans[11].RuneItem -ne 'Sword' -or $sampleWing.Veterans[11].Rune -ne 4){throw 'Wing save'}
foreach($id in 23..26){if(!$sampleWing.Districts.ContainsValue($id) -or !$r.GetMethod('IsWing',$flags).Invoke($null,@($id))){throw "Wing $id"}}
'Verified four wing saves, enchanted gear and honey/ink history'
