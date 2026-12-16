internal static partial class CampaignRules
{
    static CampaignRules()
    {
        RegisterElements();
        AddLogistics();
        foreach(string group in new[]{"Heroes","Units","Enemies","Bosses"}){
            Add(group,group+".hp","Health","Zdraví",1,.1f,100,true);
            Add(group,group+".damage","Damage","Poškození",1,.1f,100,true);
            Add(group,group+".speed","Movement speed","Rychlost pohybu",1,.1f,10,true);
            Add(group,group+".shield","Shield","Štít",1,0,100,true);
            Add(group,group+".crit","Critical chance bonus (%)","Bonus kritické šance (%)",0,0,100,true);
            Add(group,group+".armor","Physical defense","Fyzická obrana",1,0,10,true);
            Add(group,group+".resist","Magic defense","Magická obrana",1,0,10,true);
            Add(group,group+".knockback","Knockback","Odhození",1,0,10,true);
            if(group=="Enemies"||group=="Bosses")continue;
            Add(group,group+".critDamage","Critical damage multiplier","Násobič kritického poškození",1,.1f,10,true);
            Add(group,group+".charm","Charm on hit (%)","Okouzlení při zásahu (%)",0,0,100,true);
            Add(group,group+".shieldRegen","Shield regeneration","Obnova štítu",1,0,10,true);
            Add(group,group+".manaRegen","Mana regeneration","Obnova many",1,0,10,true);
            Add(group,group+".target","Target priority","Priorita cíle",-1,-1,6,true,true);
            Add(group,group+".element","Attack element","Element útoku",-1,-1,9,true,true);
            Add(group,group+".velocity","Projectile speed","Rychlost projektilu",1,.1f,5,true);
            Add(group,group+".cost","Recruitment cost","Cena náboru",1,0,20,true);
            Add(group,group+".cooldown","Attack cooldown","Prodleva útoku",1,.05f,10,true);
            Add(group,group+".range","Range","Dosah",1,.1f,10,true);
            Add(group,group+".area","Area","Plocha",1,.1f,10,true);
            Add(group,group+".duration","Duration","Trvání",1,.1f,10,true);
            Add(group,group+".amount","Extra projectiles","Další projektily",0,0,32,true,true);
            Add(group,group+".hits","Extra hits","Další zásahy",0,0,32,true,true);
            Add(group,group+".xp","Experience","Zkušenosti",1,.1f,100,true);
            Add(group,group+".regen","Health per second","Zdraví za sekundu",0,0,100,true);
        }
        Add("Evolution","rankLimit","Extra ranks (0 off, -1 unlimited)","Dalsi hodnosti (0 vyp, -1 bez limitu)",0,-1,100,true,true);
        Add("Evolution","rankDamage","Damage per rank (%)","Poškození za hodnost (%)",15,0,100,true);
        Add("Evolution","rankHealth","Health per rank (%)","Zdraví za hodnost (%)",20,0,100,true);
        Add("Evolution","rankSpeed","Attack speed per rank (%)","Rychlost útoku za hodnost (%)",5,0,100,true);
        Add("Evolution","rankRange","Range per rank (%)","Dosah za hodnost (%)",3,0,100,true);
        Add("Evolution","independentRanks","Independent ranks (1 on)","Nezávislé hodnosti (1 zap)",0,0,1,false,true);
        Add("Evolution","levelCap","Mastery cap (0 off, above native level)","Limit mistrovství (0 vyp, nad základní limit)",0,0,100,true,true);
        Add("Evolution","upgradeCost","Upgrade cost","Cena vylepšení",1,0,10,true);
        Add("Recruitment","capture","Capture chance (%) / -1 vanilla","Šance na zajetí (%) / -1 původní",-1,-1,100,true);
        Add("Recruitment","captureBoss","Boss capture (1 on)","Zajetí bossů (1 zap)",0,0,1,false,true);
        Add("Recruitment","captureMini","Miniboss capture (1 on)","Zajetí minibossů (1 zap)",0,0,1,false,true);
        Add("Recruitment","rarity","Rarity (0 common to 3 legendary)","Vzácnost (0 běžná až 3 legendární)",0,0,3,true,true);
        Add("Recruitment","hireCost","Recruitment cost","Cena nájmu",10,0,10000,true,true);
        Add("Waves","population","Wave size","Velikost vlny",1,.1f,20);
        Add("Waves","interval","Spawn interval","Prodleva příchodu",1,.1f,10);
        Add("Waves","evolution","Evolution chance (%) / -1 vanilla","Šance na evoluci (%) / -1 původní",-1,-1,100);
        Add("Waves","elite","Elite chance (%)","Šance na elitu (%)",0,0,100);
        Add("Waves","dailyBoss","Boss every day (1 on)","Boss každý den (1 zap)",0,0,1,false,true);
        Add("Waves","randomWaves","Shuffle species (1 on)","Náhodné druhy (1 zap)",0,0,1,false,true);
        Add("Waves","rushStyle","Boss Rush variant","Varianta Boss Rush",0,0,3,false,true);
        Add("Waves","bossRest","Break between bosses (seconds)","Pauza mezi bossy (sekundy)",5,1,60);
        Add("Bosses","Bosses.element","Boss Rush / hit element","Boss Rush / element zásahu",-1,-1,9,true,true);
        Add("Bosses","Bosses.rushHeal","Boss Rush / healing (% HP per second)","Boss Rush / obnova (% zdraví za sekundu)",0,0,5,true);
        Add("Bosses","Bosses.rushArmor","Boss Rush / extra physical defense","Boss Rush / fyzická obrana navíc",0,0,50,true,true);
        Add("Bosses","Bosses.rushSummon","Boss Rush / summon interval (s, 0 off)","Boss Rush / posily (sekundy, 0 vyp.)",0,0,60,true,true);
        Add("Bosses","Bosses.rushPhase","Boss Rush / ambush below 50% HP (1 on)","Boss Rush / přepadení pod 50 % zdraví (1 zap.)",0,0,1,true,true);
        Add("Waves","enrage","Boss Rush / max damage from lost HP (%)","Boss Rush / poškození při ztrátě zdraví (%)",0,0,200);
        Add("Waves","bossCount","Extra bosses","Další bossové",0,0,10,false,true);
        Add("Workers","workerSpeed","Walking speed","Rychlost chůze",1,.1f,10);
        Add("Workers","capacity","Cargo per trip","Nosnost",1,1,10,false,true);
        Add("Workers","carrierSpeed","Carrier speed (0 = walking speed)","Rychlost přepravců (0 = rychlost chůze)",0,0,10);
        Add("Workers","carrierCapacity","Carrier cargo (0 = shared limit)","Nosnost přepravců (0 = společná)",0,0,10,false,true);
        Add("Buildings","production","Production speed","Rychlost výroby",1,.1f,20,true);
        Add("Buildings","yield","Output quantity","Objem výroby",1,.1f,20,true);
        Add("Buildings","recipeInput","Recipe ingredients","Spotřeba surovin v receptech",1,.1f,5,true);
        Add("Buildings","recipeOutput","Recipe output","Výsledek výroby",1,.1f,10,true);
        string[] goods={"Water","Wood","Board","Stone","Wheat","Flour","Bread","Berry","Fish","Gold","Ingot","Beer","Raw","Cooked","Gourmet","Ammunition","Ore","Rock","Corpse","SuperMetal"};
        string[] goodsCs={"Voda","Dřevo","Prkna","Kámen","Pšenice","Mouka","Chléb","Bobule","Ryby","Zlato","Slitky","Pivo","Syrové jídlo","Vařené jídlo","Lahůdky","Munice","Ruda","Skála","Ostatky","Superkov"};
        for(int i=0;i<goods.Length;i++){
            var resource=(SuperFantasyKingdom.ResourceType)System.Enum.Parse(typeof(SuperFantasyKingdom.ResourceType),goods[i]);
            string key="capacity."+goods[i];
            storageKeys[resource]=key;
            Add("Buildings",key,"Storage / "+goods[i],"Sklad / "+goodsCs[i],1,.1f,20,true);
        }
        Add("Buildings","storage","Storage capacity","Kapacita skladu",1,.1f,20,true);
        Add("Buildings","workers","Extra workplaces","Další pracovní místa",0,0,32,true,true);
        Add("Buildings","buildCost","Construction cost","Cena stavby",1,0,10,true);
        Add("Buildings","refund","Demolition refund (%)","Vrácení za demolici (%)",50,0,100);
        Add("Buildings","renovation","Building upgrade cost","Cena vylepšení budovy",1,0,20,true);
        Add("Buildings","outpostLevel","Outpost level requirement (−1 default)","Úroveň pro základnu (−1 původní)",-1,-1,45,true,true);
        Add("Buildings","repeatPlots","Repeat production buildings (1 on)","Více výrobních budov stejného typu",0,0,1,true,true);
        Add("Kingdom","encounters","World event probability","Pravděpodobnost světových událostí",1,0,10);
        Add("Kingdom","gloryGain","Glory gain","Zisk slávy",1,0,20);
        Add("Elements","rageGen","Rage generation","Tvorba zuřivosti",1,0,10);
        Add("Elements","ragePower","Rage effect","Účinek zuřivosti",1,0,10);
        Add("Elements","rageDelay","Rage recovery time","Doba obnovy zuřivosti",1,.1f,10);
        Add("Elements","manaDelay","Mana recovery delay","Prodleva obnovy many",1,0,10);
        Add("Elements","shieldDelay","Shield recovery delay","Prodleva obnovy štítu",1,0,10);
        Add("Buildings","hideCrests","Hide annex crests (1 on)","Skrýt znaky přístaveb (1 zap)",0,0,1,false,true);
        Add("Kingdom","stockRow","Extra stock bar (0 auto, 1 always, 2 off)","Další zásoby (0 auto, 1 vždy, 2 vyp.)",0,0,2,false,true);
        Add("Kingdom","manualRewards","Choose rewards manually (1 on)","Ruční výběr odměn (1 zap.)",0,0,1,false,true);
        Add("Kingdom","showInsert","Show Insert button (1 on)","Zobrazit tlačítko Insert (1 zap.)",1,0,1,false,true);
        Add("Kingdom","faith","Faith gain","Zisk víry",1,0,20);
        Add("Kingdom","mood","Happiness changes","Změny nálady",1,0,20);
        Add("Kingdom","productivity","Productivity","Produktivita",1,.1f,10);
        Add("Time","daySpeed","Day clock speed","Rychlost dne",1,.1f,10);
        Add("Time","nightSpeed","Night clock speed","Rychlost noci",1,.1f,10);
    }
}
