using UnityEngine;
using SuperFantasyKingdom;
using SuperFantasyKingdom.Buildings;
using System;
using System.Collections.Generic;

public partial class UltimateChangesCanvas {
    static readonly string[] grandPixels={
        "......................................../...................kk.................../..................kcck................../.................kWccTk................./.................kkTTkk................./................kVvkkaak................/...............kVaaaaaaak.............../..............kVvvvvvvaaak............../..............kVvvvvvvaaak............../.............kVaaaaaaaaaaak............./............kVvvvvvvvvaaaaak............/...........kVvvvvvvvvvvaaaaak.........../..........kVaaaaaaaaaaaaaaaaak........../.........kVvvvvvvvvvvvvaaaaaaak........./.........kVvvvvvvvvvvvvaaaaaaak........./.........kkllllllllllllllllllkk........./...........kakcckakcckakcckak.........../...........kakcckakcckakcckak.........../...........kaddddaddddaddddak.........../...........kakcckakcckakcckak.........../...........kakkkkakkkkakkkkak.........../...........kllllllllllllllllk.........../...........kkkkkkkkkkkkkkkkkk.........../.............kmmmmmmmmmmssk............./.............kmmllmmmllmssk............./.............ymmmmmmmmmmssy............./............oyommkkkkkkmsoyo............/............kyklkllllllkskyk............/.............kmklsssssslksk............./.............bmklskkkkssksb............./.............kmkskwwbbksksk............./.............kmkskwbbbksksk............./.............kmkskwbbbksksk............./.............klkskwkkbksksk............./.............kmkskwbbbksksk............./.............kmkskwbbbksksk............./.............kkkkkkkkkkkkkk............./......................................../......................................../........................................",
        "......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../....kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk..../....ppppRRRRppppRRRRppppRRRRppppRRRR..../....ppppRRRRppppRRRRppppRRRRppppRRRR..../....ppppRRRRppppRRRRppppRRRRppppRRRR..../....ppppRRRRppppRRRRppppRRRRppppRRRR..../....ppppRRRRppppRRRRppppRRRRppppRRRR..../....bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb..../....ppppRRRRppppRRRRppppRRRRppppRRRR..../....khhkkrrkkhhkkrrkkhhkkrrkkhhkkrrk..../....kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk..../.....kdkhkdddddddkhkddddddddddkhkdk...../.....kdkhkdddddddkhkddddddddddkhkdk...../.....kdkhkdddddddkhkddddddddddkhkdk...../.....kdkhkkkkddkkkkkdkkkkddkkkkhkdk...../.....kkkkkRRkkkkGGkkkkyykkkkRRkkkkk...../.....kkGGkRRkyykGGkRRkyykGGkRRkyykk...../.....kkGGkkkkyykkkkRRkkkkGGkkkkyykk...../....kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk..../....khhhhhhhhhhhhhhhhhhhhhhhhhhhhhhk..../....kwbwwwbwwwbwwwbwwwbwwwbwwwbwwwbk..../....kwbwwwbwwwbwwwbwwwbwwwbwwwbwwwbk..../....kwbwwwbwwwbwwwbwwwbwwwbwwwbwwwbk..../....kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk..../......................................../......................................../........................................",
        "......................................../...................kk.................../...................ky.................../.................kkyyyk................./.................kkkykk................./...................ky.................../..................kkyk................../.................kRkkdk................./................kRrrrddk................/...............kRdddddddk.............../...............kRrrrrdddk.............../..............kRrrrrrrdddk............../.............kRdddddddddddk............./............kRrrrrrrrrdddddk............/...........kRrrrrrrrrrrdddddk.........../...........kRdddddddddddddddk.........../...........kkkkkkkkkkkkkkkkkk.........../.............kmmlkyyyykmssk............./...........kRkmmkyUcUcyksskdk.........../..........kRrkmmkycyyUyksskddk........../........kRdddkllkyUyycyksskddddk......../.......kRrrrrkmmkycUcyyksskdddddk......./.....kRrrrrrrkmmmkyyyykmsskdddddddk...../....kRdddddddkmmllkkkklmsskddddddddk..../....kkkkkkkkkkmmmmmmmmmmsskkkkkkkkkk..../......kllmmmlkmmmmmmmmmmsskllmmssk....../......kmmmmmmkllmkkkkkkmsskmmmmssk....../......kmmmmmmkmmkllllllksskmmmmssk....../......kmkkkkmkmklsssssslkskmkkkksk....../......kmkUUkmkmklskkkksskskmkUUksk....../......kmkUUkmkmkskwwbbkskskmkUUksk....../......klddddlkmkskwbbbksksklddddsk....../......kmkUUkmklkskwbbbkskskmkUUksk....../......kmkkkkmkmkskwkkbkskskmkkkksk....../......kmmllmmkmkskwbbbkskskmmllssk....../......kmmmmmmkmkskwbbbkskskmmmmssk....../......kkkkkkkkkkkkkkkkkkkkkkkkkkkk....../......................................../......................................../........................................",
        "......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../.................kkkkkk................./...............khwwwwbbbk.............../.............khwwwwwwwbbbbk............./...........khbbbbbbbbbbbbbbbk.........../.........khwwwwwwwwwwwwbbbbbbbk........./.......khwwwwwwwwwwwwwwwbbbbbbbbk......./.....khbbbbbbbbbbbbbbbbbbbbbbbbbbbk...../...khwwwwwwwwwwwwwwwwwwwwbbbbbbbbbbbk.../..khwwwwwwwwwwwwwwwwwwwwwbbbbbbbbbbbbk../..kkllllllllllllllllllllllllllllllllkk../....kkkkkkkkkkkklmmmllmmmkkkkkkkkkkk..../....kkllllkllllkmmmmmmmmmkllllkllllk..../....kkkkkkkkkkkkmmmmmmmmmkkkkkkkkkkk..../....kmkplkmkplkmmllmmmllmmkplkmkplkk..../....kmkplkmkplkkkkkkkkkkkmkplkmkplkk..../....kmkplkmkplkkkkkkkkkkkmkplkmkplkk..../....klkplklkplkkkllllllkklkplklkplkk..../....kmkplkmkplkklmsssssmkmkplkmkplkk..../....kmkplkmkplkklskkkksmkmkplkmkplkk..../....kmkplkmkplkklslyylsmkmkplkmkplkk..../....kmkplkmkplkklslyylsmkmkplkmkplkk..../....kmkplkmkplkklskkkksmkmkplkmkplkk..../....klkplklkplkklmsssssmklkplklkplkk..../....kmkplkmkplkkkllllllkkmkplkmkplkk..../....kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk..../....kkllllkllllkkkkkkkkkkkllllkllllk..../....kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk..../....kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk..../......................................../......................................../........................................",
        "......................................../......................................../......................................../......................................../......................................../......................................../...............kkkkmmkkkk.............../.............kkmmmmmmmmmmkk............./............kmmmmmmmmmmmmmmk............/..........kksssskkkkkkkksssskk........../..........kmmmkkcccccccckkmmmk........../.........kmmmkcccTTTTTTccckmmmk........./........kmmmkccTTTttttTTTcckmmmk......../........ksskccTTttttttttTTcckssk......../.......kmmkccTTttaaaaaattTTcckmmk......./.......kmmkcTTttaaaaaaaattTTckmmk......./.......mmmkcTttaavvvvvvaattTckmmm......./......kkskcTTtaavvvvvvvvaatTTckskk....../......kckkcTTtaavvvvvvvvaatTTckkck....../.....kWcTkcTttavvvvvvvvvvattTckWcTk...../.....kcTTkcTttavvvvvvvvvvattTckcTTk...../......ktkkcTttavvvvvvvvvvattTckktk....../....kkkkkkkTTtaavvvvvvvvaatTTkkkkkkk..../....kmmmsskTTtaavvvvvvvvaatTTkmmmssk..../....kllmsskcTttaavvvvvvaattTckllmssk..../....kmTTsskcTTttaaaaaaaattTTckmTTssk..../....kmTTsskccTTttaaaaaattTTcckmTTssk..../....kmTTlskkccTTttttttttTTcckkmTTlsk..../....kmTTsskmkccTTTttttTTTcckmkmTTssk..../....kmTTssksskcccTTTTTTcccksskmTTssk..../....klTTsskmmmkkcccccccckkmmmklTTssk..../....kmmmsskkmmmmkkkkkkkkmmmmkkmmmssk..../....kmmmsskkkmmmmmmmmmmmmmmkkkmmmssk..../....kmmllsksssssssssssssssssskmmllsk..../...kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk.../...kssssssssssssssssssssssssssssssssk.../...kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk.../......................................../......................................../........................................",
        "......................................../......................................../......................................../......................................../......................................../..................kkkk................../.................kUuuak................./................kUuuuaak................/...............kUaaaaaaak.............../...............kUuuuuaaak.............../..............kUuuuuuuaaak............../.............kUaaaaaaaaaaak............./............kUuuuuuuuuaaaaak............/............kUuuuuuuuuaaaaak............/............kllllllllllllllk............/...........kUakmmmmmmmmsskaak.........../..........kUuukmkkkkkkkkskaaak........../........kUuuuukmkppkkppkskaaaaak......../......kUaaaaaakmkpplplpkskaaaaaaak....../....kUuuuuuuuuklkppklppkskaaaaaaaaak..../..kUuuuuuuuuuukmkppklppkskaaaaaaaaaaak../.kUaaaaaaaaaaakmkllkkllkskaaaaaaaaaaaak./.kkkkkkkkkkkkkkmkkkkkkkkskkkkkkkkkkkkkk./...kbppppbppppkmmmmmmmmsskppppbppppbk.../...kbppppbppppkmmmmmmmmsskppppbppppbk.../...kbkkkkbkkkkkllmmmllmsskkkkkbkkkkbk.../...kbkyykbkyykkmmkkkkkksskkyykbkyykbk.../...kbkyykbkyykkmkllllllkskkyykbkyykbk.../...kbddddbddddkklsssssslkkddddbddddbk.../...kbkyykbkyykkklskkkksskkkyykbkyykbk.../...kbkkkkbkkkkkkskwwbbkskkkkkkbkkkkbk.../...kbppppbppppkkskwbbbkskkppppbppppbk.../...kbppppbppppkkskwbbbkskkppppbppppbk.../...kbppppbppppkkskwkkbkskkppppbppppbk.../...kbppppbppppkkskwbbbkskkppppbppppbk.../...kppppppppppkkskwbbbkskkppppppppppk.../...kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk.../......................................../......................................../........................................",
        "......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../......kkkkkkkkkkkkkkkkkkkkkkkkkkkk....../.....kwwwwwwwwwwwwwwwwwwwwwwwwwwwwk...../....kwwkkkkwkkkkwkkkkwkkkkwkkkkwkkkk..../...kwwwkddkwkddkwkddkwkddkwkddkwkddkk.../..kwwwwkddkwkddkwkddkwkddkwkddkwkddkwk../..kwwwwkddkwkddkwkddkwkddkwkddkwkddkwk../..kwwwwkddkwkddkwkddkwkddkwkddkwkddkwk../..kwwwwkkkkwkkkkwkkkkwkkkkwkkkkwkkkkwk../..khhhhhhhhhhhhhhhhhhhhhhhhhhhhhhhhhhk../..khhhhhhhhhhhhhhhhhhhhhhhhhhhhhhhhhhk../..kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk../..kmmmmmmmmmmmmmmmmmmmmmmmmmmmmmmmmmmk../..kmmkllkmkllkmmmkkkkkkmmmkllkmkllkmmk../..kmmkddkmkddkmmkllllllkmmkddkmkddkmmk../..kmmkddkmkddkmklsssssslkmkddkmkddkmmk../..kmmkddkmkddkmklskkkksskmkddkmkddkmmk../..kmmkddkmkddkmkskwwbbkskmkddkmkddkmmk../...kmkddkmkddkmkskwbbbkskmkddkmkddkmk.../....kkddkmkddkmkskwbbbkskmkddkmkddkk..../.....kkkkmkkkkmkskwkkbkskmkkkkmkkkk...../......kmmmmmmmmkskwbbbkskmmmmmmmmk....../.......kmmmmmmmkskwbbbkskmmmmmmmk......./........kkkkkkkkkkkkkkkkkkkkkkkk......../......................................../......................................../........................................",
        "......................................../...................kk.................../..................kcck................../.................kWccTk................./.................kkTTkk................./................kVvkkaak................/...............kVaaaaaaak.............../..............kVvvvvvvaaak............../..............kVvvvvvvaaak............../.............kVaaaaaaaaaaak............./............kVvvvvvvvvaaaaak............/...........kVvvvvvvvvvvaaaaak.........../..........kVaaaaaaaaaaaaaaaaak........../.........kVvvvvvvvvvvvvaaaaaaak........./.......kkkVvvvvvvvvvvvvaaaaaaak........./.......kVkkhhhhhhhhhhhhhhhhhhkk........./......kVvvakakcckakcckakcckak.........../......kVaaakakcckakcckakcckak.........../.....kVvvvakaddddaddddaddddak.........../.....kVvvvakakcckakcckakcckak.........../....kVaaaaakakkkkakkkkakkkkak.........../....kVvvvvakhhhhhhhhhhhhhhhhk.........../....khhhhhhkkkkkkkkkkkkkkkkkk.........../.....kllmmsskkmmmmmmmmmmssk............./.....kmkkkkskkmmllmmmllmssk............./.....kmkcckskymmmmmmmmmmssy............./.....kmkccksoyommkkkkkkmsoyo............/.....kmddddskyklkllllllkskyk............/.....kmkcckskkmklsssssslksk............./.....klkkkkskbmklskkkkssksb............./.....kmmmmsskkmkskwwbbksksk............./.....kmmmmsskkmkskwbbbksksk............./.....kmmllsskkmkskwbbbksksk............./.....kmmmmsskklkskwkkbksksk............./.....kmmmmsskkmkskwbbbksksk............./.....kllmmsskkmkskwbbbksksk............./.....kkkkkkkkkkkkkkkkkkkkkk............./......................................../......................................../........................................",
        "......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../..............kkkkkkkkkkkk............../..............kbbkyyyykbbk............../..............kbbkyhoykbbk............../..............kbbkyhoykbbk............../..............kbbkyyyykbbk............../..............kbbbkkkkbbbk............../....kkkkkkkkkkkbbbbbbbbbbkkkkkkkkkkk..../....ppppRRRRppkkkkkkkkkkkkRRppppRRRR..../....ppppRRRRppppRRRRppppRRRRppppRRRR..../....ppppRRRRppppRRRRppppRRRRppppRRRR..../....ppppRRRRppppRRRRppppRRRRppppRRRR..../....ppppRRRRppppRRRRppppRRRRppppRRRR..../....bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb..../....ppppRRRRppppRRRRppppRRRRppppRRRR..../....khhkkrrkkhhkkrrkkhhkkrrkkhhkkrrk..../....kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk..../.....kdkhkdddddddkhkddddddddddkhkdk...../.....kdkhkdddddddkhkddddddddddkhkdk...../.....kdkhkdddddddkhkddddddddddkhkdk...../.....kdkhkkkkddkkkkkdkkkkddkkkkhkdk...../.....kkkkkRRkkkkGGkkkkyykkkkRRkkkkk...../.....kkGGkRRkyykGGkRRkyykGGkRRkyykk...../.....kkGGkkkkyykkkkRRkkkkGGkkkkyykk...../.kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk./.khhhwkhhhhhhhhhhhhhhhhhhhhhhhhhhkhhhwk./.kwbhwkwwwbwwwbwwwbwwwbwwwbwwwbwwkwbhwk./.kbhbbkwwwbwwwbwwwbwwwbwwwbwwwbwwkbhbbk./.khbbbkwwwbwwwbwwwbwwwbwwwbwwwbwwkhbbbk./.kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk./......................................../......................................../........................................",
        "......................................../...................kk.................../...................ky.................../.................kkyyyk................./.................kkkykk................./...................ky.................../..................kkyk................../.................kRkkdk................./................kRrrrddk................/...............kRdddddddk.............../......kkkk.....kRrrrrdddk.............../......kRdk....kRrrrrrrdddk............../.....kRrrdk..kRdddddddddddk............./.....kRdddk.kRrrrrrrrrdddddk............/....kRrrrddkRrrrrrrrrrrdddddk.........../....kRrrrddkRdddddddddddddddk.........../...kRddddddkkkkkkkkkkkkkkkkkk.........../...kRrrrrdddkkmmlkyyyykmssk............./...khhhhhhhhkkmmkyUcUcyksskdk.........../....kllmmsskrkmmkycyyUyksskddk........../....kmkkkkskdkllkyUyycyksskddddk......../....kmkcckskrkmmkycUcyyksskdddddk......./....kmkcckskrkmmmkyyyykmsskdddddddk...../....kmddddskdkmmllkkkklmsskddddddddk..../....kmkcckskkkmmmmmmmmmmsskkkkkkkkkk..../....klkkkksklkmmmmmmmmmmsskllmmssk....../....kmmmmsskmkllmkkkkkkmsskmmmmssk....../....kmmmmsskmkmmkllllllksskmmmmssk....../....kmmlkkkkmkmklsssssslkskmkkkksk....../....kmmmkUUkmkmklskkkksskskmkUUksk....../....kmmmkUUkmkmkskwwbbkskskmkUUksk....../....kllmddddlkmkskwbbbksksklddddsk....../....kmmmkUUkmklkskwbbbkskskmkUUksk....../....kmmmkkkkmkmkskwkkbkskskmkkkksk....../....kmmllsskmkmkskwbbbkskskmmllssk....../....kmmmmsskmkmkskwbbbkskskmmmmssk....../....kkkkkkkkkkkkkkkkkkkkkkkkkkkkkk....../......................................../......................................../........................................",
        "......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../.................kkkkkk................./...............khkyyyykbk.............../.............khwkyhwwhykbbk............./...........khbbbkyhyyhykbbbbk.........../.........khwwwwwkyhyyhykbbbbbbk........./.......khwwwwwwwkyhwwhykbbbbbbbbk......./.....khbbbbbbbbbbkyyyykbbbbbbbbbbbk...../...khwwwwwwwwwwwwwkkkkwwwbbbbbbbbbbbk.../..khwwwwwwwwwwwwwwwwwwwwwbbbbbbbbbbbbk../..kkhhhhhhhhhhhhhhhhhhhhhhhhhhhhhhhhkk../....kkkkkkkkkkkklmmmllmmmkkkkkkkkkkk..../....kkllllkllllkmmmmmmmmmkllllkllllk..../....kkkkkkkkkkkkmmmmmmmmmkkkkkkkkkkk..../....kmkplkmkplkmmllmmmllmmkplkmkplkk..../....kmkplkmkplkkkkkkkkkkkmkplkmkplkk..../....kmkplkmkplkkkkkkkkkkkmkplkmkplkk..../....klkplklkplkkkllllllkklkplklkplkk..../....kmkplkmkplkklmsssssmkmkplkmkplkk..../....kmkplkmkplkklskkkksmkmkplkmkplkk..../....kmkplkmkplkklslyylsmkmkplkmkplkk..../....kmkplkmkplkklslyylsmkmkplkmkplkk..../....kmkplkmkplkklskkkksmkmkplkmkplkk..../....klkplklkplkklmsssssmklkplklkplkk..../....kmkplkmkplkkkllllllkkmkplkmkplkk..../....kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk..../....kkllllkllllkkkkkkkkkkkllllkllllk..../....kkkkkkkkllllllllllllllllkkkkkkkk..../....kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk..../......................................../......................................../........................................",
        "......................................../......................................../......................................../...................kk.................../..................kyyk................../.................kyccyk................./...............kkycWWcykk.............../.............kkmmkyccykmmkk............./............kmmmmmkyykmmmmmk............/..........kksssskkkkkkkksssskk........../..........kmmmkkcccccccckkmmmk........../.........kmmmkcccTTTTTTccckmmmk........./........kmmmkccTTTttttTTTcckmmmk......../.......kksskccTTttttttttTTccksskk......./......kckmkccTTttaaaaaattTTcckmkck....../.....kWcTkkcTTttaaaaaaaattTTckkWcTk...../.....kcTTkkcTttaavvvvvvaattTckkcTTk...../......ktkkcTTtaavvvvvvvvaatTTckktk....../....kkkkkkkTTtaavvvvvvvvaatTTkkkkkkk..../....kmmmsskTttavvvvvvvvvvattTkmmmssk..../....kllmsskTttavvvvvvvvvvattTkllmssk..../....kmmmsskTttavvvvvvvvvvattTkmmmssk..../....kmmmsskTTtaavvvvvvvvaatTTkmmmssk..../....kmmllskTTtaavvvvvvvvaatTTkmmllsk..../....kmmmsskcTttaavvvvvvaattTckmmmssk..../....kmTTsskcTTttaaaaaaaattTTckmTTssk..../....klTTsskccTTttaaaaaattTTccklTTssk..../....kmTTsskkccTTttttttttTTcckkmTTssk..../....kmTTsskmkccTTTttttTTTcckmkmTTssk..../....kmTTlsksskcccTTTTTTcccksskmTTlsk..../....kmTTsskmmmkkcccccccckkmmmkmTTssk..../....kmmmsskkmmmmkkkkkkkkmmmmkkmmmssk..../....kllmsskkkmmmmmmmmmmmmmmkkkllmssk..../....kmmmssksssssssssssssssssskmmmssk..../...kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk.../...kssssssssssssssssssssssssssssssssk.../...kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk.../......................................../......................................../........................................",
        "......................................../...................kkkkkkk............../...................kwRRrrk............../...................kwrrrkk............../...................kbkkkk.............../..................kkkk................../.................kUkkak................./................kUuuuaak................/...............kUaaaaaaak.............../...............kUuuuuaaak.............../..............kUuuuuuuaaak............../.............kUaaaaaaaaaaak............./............kUuuuuuuuuaaaaak............/............kUuuuuuuuuaaaaak............/............khhhhhhhhhhhhhhk............/...........kUakmmmmmmmmsskaak.........../..........kUuukmkkkkkkkkskaaak........../........kUuuuukmkppkkppkskaaaaak......../......kUaaaaaakmkpplplpkskaaaaaaak....../....kUuuuuuuuuklkppklppkskaaaaaaaaak..../..kUuuuuuuuuuukmkppklppkskaaaaaaaaaaak../.kUaaaaaaaaaaakmkllkkllkskaaaaaaaaaaaak./.kkkkkkkkkkkkkkmkkkkkkkkskkkkkkkkkkkkkk./...kbppppbppppkmmmmmmmmsskppppbppppbk.../...kbppppbppppkmmmmmmmmsskppppbppppbk.../...kbkkkkbkkkkkllmmmllmsskkkkkbkkkkbk.../...kbkyykbkyykkmmkkkkkksskkyykbkyykbk.../...kbkyykbkyykkmkllllllkskkyykbkyykbk.../...kbddddbddddkklsssssslkkddddbddddbk.../...kbkyykbkyykkklskkkksskkkyykbkyykbk.../...kbkkkkbkkkkkkskwwbbkskkkkkkbkkkkbk.../...kbppppbppppkkskwbbbkskkppppbppppbk.../...kbppppbppppkkskwbbbkskkppppbppppbk.../...kbppppbppppkkskwkkbkskkppppbppppbk.../...kbppppbppppkkskwbbbkskkppppbppppbk.../...kppppppppppkkskwbbbkskkppppppppppk.../...kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk.../......................................../......................................../........................................",
        "......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../.......kkkkkkk............kkkkkkk......./.......kwRRrrk............kwRRrrk......./.......kwrrrkk............kwrrrkk......./.......kbkkkk.............kbkkkk......../.......kk.................kk............/......kkkkkkkkkkkkkkkkkkkkkkkkkkkk....../.....kwwwwwwwwwwwwwwwwwwwwwwwwwwwwk...../....kwwkkkkwkkkkwkkkkwkkkkwkkkkwkkkk..../...kwwwkddkwkddkwkddkwkddkwkddkwkddkk.../..kwwwwkddkwkddkwkddkwkddkwkddkwkddkwk../..kwwwwkddkwkddkwkddkwkddkwkddkwkddkwk../..kwwwwkkkkkkddkwkddkwkddkkkkkkkkddkwk../..kwwwwkryyrkkkkwkkkkwkkkkkryyrkkkkkwk../..khhhhkryyrkhhhhhhhhhhhhhkryyrkhhhhhk../..khhhhkryyrkhhhhhhhhhhhhhkryyrkhhhhhk../..kkkkkkryyrkkkkkkkkkkkkkkkryyrkkkkkkk../..kmmmmkryyrkmmmmmmmmmmmmmkryyrkmmmmmk../..kmmklkryyrkkmmmkkkkkkmmmkryyrkllkmmk../..kmmkdkrrrrkkmmkllllllkmmkrrrrkddkmmk../..kmmkdkkkkkkkmklsssssslkmkkkkkkddkmmk../..kmmkddkmkddkmklskkkksskmkddkmkddkmmk../..kmmkddkmkddkmkskwwbbkskmkddkmkddkmmk../...kmkddkmkddkmkskwbbbkskmkddkmkddkmk.../....kkddkmkddkmkskwbbbkskmkddkmkddkk..../.....kkkkmkkkkmkskwkkbkskmkkkkmkkkk...../......kmmmmmmmmkskwbbbkskmmmmmmmmk....../.......kmmmmmmmkskwbbbkskmmmmmmmk......./........kkkkkkkkkkkkkkkkkkkkkkkk......../......................................../......................................../........................................",
        "......................................../...................kk.................../..................kcck................../.................kWccTk................./.................kkTTkk................./................kVvkkaak................/...............kVaaaaaaak.............../..............kVvvvvvvaaak............../..............kVvvvvvvaaak............../.............kVaaaaaaaaaaak............./............kVvvvvvvvvaaaaak............/...........kVvvvvvvvvvvaaaaakkkkk......./..........kVaaaaaaaaaaaaaaaaakVak......./.........kVvvvvvvvvvvvvaaaaaaakvak....../.......kkkVvvvvvvvvvvvvaaaaaaakaak....../.......kVkkyyyyyyyyyyyyyyyyyykkvaak...../......kVvvakakcckakcckakcckakvvvaak...../......kVaaakakcckakcckakcckakaaaaaak..../.....kVvvvakaddddaddddaddddakvvvaaak..../.....kVvvvakakcckakcckakcckakyyyyyyk..../....kVaaaaakakkkkakkkkakkkkaklmmssk...../....kVvvvvakyyyyyyyyyyyyyyyykkkkksk...../....kyyyyyykkkkkkkkkkkkkkkkkkkccksk...../.....kllmmsskkmmmmmmmmmmsskkmkccksk...../.....kmkkkkskkmmllmmmllmsskkmddddsk...../.....kmkcckskymmmmmmmmmmssykmkccksk...../.....kmkccksoyommkkkkkkmsoyolkkkksk...../.....kmddddskyklkllllllkskykmmmmssk...../.....kmkcckskkmklsssssslkskkmmmmssk...../.....klkkkkskbmklskkkkssksbkmmllssk...../.....kmmmmsskkmkskwwbbkskskkmmmmssk...../.....kmmmmsskkmkskwbbbkskskkmmmmssk...../.....kmmllsskkmkskwbbbkskskkllmmssk...../.....kmmmmsskklkskwkkbkskskkmmmmssk...../.....kmmmmsskkmkskwbbbkskskkmmmmssk...../.....kllmmsskkmkskwbbbkskskkmmllssk...../.....kkkkkkkkkkkkkkkkkkkkkkkkkkkkkk...../......................................../......................................../........................................",
        "......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../......kkkkkkk.kkkkkkkkkkkk..kkkkkkk...../......kwRRrrk.kbbkyyyykbbk..kwRRrrk...../......kwrrrkk.kbbkyhoykbbk..kwrrrkk...../......kbkkkk..kbbkyhoykbbk..kbkkkk....../......kk......kbbkyyyykbbk..kk........../......kk......kbbbkkkkbbbk..kk........../....kkkkkkkkkkkbbbbbbbbbbkkkkkkkkkkk..../....ppppRRRRppkkkkkkkkkkkkRRppppRRRR..../....ppppRRRRppppRRRRppppRRRRppppRRRR..../....ppppRRRRppppRRRRppppRRRRppppRRRR..../....ppppRRRRppppRRRRppppRRRRppppRRRR..../....ppppRRRRppppRRRRppppRRRRppppRRRR..../....bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb..../....ppppRRRRppppRRRRppppRRRRppppRRRR..../....khhkkrrkkhhkkrrkkhhkkrrkkhhkkrrk..../....kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk..../.....kdkhkdddddddkhkddddddddddkhkdk...../.....kdkhkdddddddkhkddddddddddkhkdk...../.kkkkkkkhkdddddddkhkddddddddddkhkkkkkkk./.khhhwkkhkkkkddkkkkkdkkkkddkkkkhkkhhhwk./.kwbhwkkkkRRkkkkGGkkkkyykkkkRRkkkkwbhwk./.kbhbbkGGkRRkyykGGkRRkyykGGkRRkyykbhbbk./.khbbbkGGkkkkyykkkkRRkkkkGGkkkkyykhbbbk./.kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk./.khhhwkhhhhhhhhhhhhhhhhhhhhhhhhhhkhhhwk./.kwbhwkwwwbwwwbwwwbwwwbwwwbwwwbwwkwbhwk./.kbhbbkwwwbwwwbwwwbwwwbwwwbwwwbwwkbhbbk./.khbbbkwwwbwwwbwwwbwwwbwwwbwwwbwwkhbbbk./.kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk./......................................../......................................../........................................",
        "......................................../...................kk.................../...................ky.................../.................kkyyyk................./.................kkkykk................./...................ky.................../..................kkyk................../.................kRkkdk................./................kRrrrddk................/...............kRdddddddk.............../......kkkk.....kRrrrrdddk.....kkkk....../......kRdk....kRrrrrrrdddk....kRdk....../.....kRrrdk..kRdddddddddddk..kRrrdk...../.....kRdddk.kRrrrrrrrrdddddk.kRdddk...../....kRrrrddkRrrrrrrrrrrdddddkRrrrddk..../....kRrrrddkRdddddddddddddddkRrrrddk..../...kRddddddkkkkkkkkkkkkkkkkkkdddddddk.../...kRrrrrdddkkmmlkyyyykmsskkRrrrrdddk.../...kyyyyyyyykkmmkyUcUcyksskkyyyyyyyyk.../....kllmmsskrkmmkycyyUyksskdkllmmssk..../....kmkkkkskdkllkyUyycyksskdkmkkkksk..../....kmkcckskrkmmkycUcyyksskdkmkccksk..../....kmkcckskrkmmmkyyyykmsskdkmkccksk..../....kmddddskdkmmllkkkklmsskdkmddddsk..../....kmkcckskkkmmmmmmmmmmsskkkmkccksk..../....klkkkksklkmmmmmmmmmmssklklkkkksk..../....kmmmmsskmkllmkkkkkkmsskmkmmmmssk..../....kmmmmsskmkmmkllllllksskmkmmmmssk..../....kmmlkkkkmkmklsssssslkskmkkkklssk..../....kmmmkUUkmkmklskkkksskskmkUUkmssk..../....kmmmkUUkmkmkskwwbbkskskmkUUkmssk..../....kllmddddlkmkskwbbbksksklddddmssk..../....kmmmkUUkmklkskwbbbkskskmkUUkmssk..../....kmmmkkkkmkmkskwkkbkskskmkkkkmssk..../....kmmllsskmkmkskwbbbkskskmkmmllssk..../....kmmmmsskmkmkskwbbbkskskmkmmmmssk..../....kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk..../......................................../......................................../........................................",
        "......................................../......................................../......................................../...................kkkkkkk............../...................kwRRrrk............../...................kwrrrkk............../...................kbkkkk.............../...................kk.................../...................kk.................../.................kkkkkk................./...............khkyyyykbk.............../.............khwkyhwwhykbbk............./...........khbbbkyhyyhykbbbbk.........../.........khwwwwwkyhyyhykbbbbbbk........./.......khwwwwwwwkyhwwhykbbbbbbbbk......./.....khbbbbbbbbbbkyyyykbbbbbbbbbbbk...../...khwwwwwwwwwwwwwkkkkwwwbbbbbbbbbbbk.../..khwwwwwwwwwwwwwwwwwwwwwbbbbbbbbbbbbk../..kkyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyykk../....kkkkkkkkkkkklmmmllmmmkkkkkkkkkkk..../....kkllllkllllkmmmmmmmmmkllllkllllk..../....kkkkkkkkkkkkmmmmmmmmmkkkkkkkkkkk..../....kmkplkmkplkmmllmmmllmmkplkmkplkk..../....kmkplkmkplkkkkkkkkkkkmkplkmkplkk..../....kmkplkmkplkkkkkkkkkkkmkplkmkplkk..../....klkplklkplkkkllllllkklkplklkplkk..../....kmkplkmkplkklmsssssmkmkplkmkplkk..../....kmkplkmkplkklskkkksmkmkplkmkplkk..../....kmkplkmkplkklslyylsmkmkplkmkplkk..../...hhmkplkmkplkklslyylsmkmkplkmkplkhh.../..yyyykplkmkplkklskkkksmkmkplkmkplyyyy../.kyyyykplklkplkklmsssssmklkplklkpkyyyyk./.khhhwkplkmkplkkkllllllkkmkplkmkpkhhhwk./.kwbhwkkkkkkkkkkkkkkkkkkkkkkkkkkkkwbhwk./.kbhbbklllkllllkkkkkkkkkkkllllkllkbhbbk./.khbbbkkkkkkllllllllllllllllkkkkkkhbbbk./.kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk./......................................../......................................../........................................",
        "......................................../......................................../......................................../...................kk.................../..................kyyk................../.................kyccyk................./...............kkycWWcykk.............../.............kkmmkyccykmmkk............./............kmmmmmkyykmmmmmk............/.......k..kksssskkkkkkkksssskk..k......./......kck.kmmmkkcccccccckkmmmk.kck....../.....kWcTkmmmkcccTTTTTTccckmmmkWcTk...../.....kcTTkmmkccTTTttttTTTcckmmkcTTk...../......ktksskccTTttttttttTTcckssktk....../....kkkkkkkccTTttaaaaaattTTcckkkkkkk..../....kmmmsskcTTttaaaaaaaattTTckmmmssk..../....kllmsskcTttaavvvvvvaattTckllmssk..../....kmmmsskTTtaavvvvvvvvaatTTkmmmssk..../....kmmmsskTTtaavvvvvvvvaatTTkmmmssk..../....kmmllskTttavvvvvvvvvvattTkmmllsk..../....kmmmsskTttavvvvvvvvvvattTkmmmssk..../....kmmmsskTttavvvvvvvvvvattTkmmmssk..../....kllmsskTTtaavvvvvvvvaatTTkllmssk..../....kmmmsskTTtaavvvvvvvvaatTTkmmmssk..../....kmmmsskcTttaavvvvvvaattTckmmmssk..../....kmTTlskcTTttaaaaaaaattTTckmTTlsk..../....kmTTsskccTTttaaaaaattTTcckmTTssk..../....kmTTsskkccTTttttttttTTcckkmTTssk..../....klTTsskmkccTTTttttTTTcckmklTTssk..../....kmTTssksskcccTTTTTTcccksskmTTssk..../....kmTTsskmmmkkcccccccckkmmmkmTTssk..../....kmmllskkmmmmkkkkkkkkmmmmkkmmllsk..../....kmmmsskkkmmmmmmmmmmmmmmkkkmmmssk..../....kmmmssksssssssssssssssssskmmmssk..../...kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk.../...kssssssssssssssssssssssssssssssssk.../...kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk.../......................................../......................................../........................................",
        "......................................../...................kkkkkkk............../...................kwRRrrk............../...................kwrrrkk............../...................kbkkkk.............../..................kkkk................../.................kUkkak................./................kUuuuaak................/...............kUaaaaaaak.............../.....kkkk......kUuuuuaaak......kkkk...../....kUuuak....kUuuuuuuaaak....kUuuak..../....kUuuak...kUaaaaaaaaaaak...kUuuak..../...kUaaaaak.kUuuuuuuuuaaaaak.kUaaaaak.../..kUuuuuaaakkUuuuuuuuuaaaaakkUuuuuaaak../..kUuuuuaaakkyyyyyyyyyyyyyykkUuuuuaaak../..kkkkkkkkkkUakmmmmmmmmsskaakkkkkkkkkk../...kwkkkkwkUuukmkkkkkkkkskaaakwkkkkwk.../...kwkyykwkuuukmkppkkppkskaaakwkyykwk.../...kwkyykwkaaakmkpplplpkskaaakwkyykwk.../...kwddddwkuuuklkppklppkskaaakwddddwk.../..kkkkyykkkuuukmkppklppkskaaakkkyykkkk../.kUaakkkkaaaaakmkllkkllkskaaaaakkkkaaak./.kkkkkkkkkkkkkkmkkkkkkkkskkkkkkkkkkkkkk./...kbppppbppppkmmmmmmmmsskppppbppppbk.../...kbppppbppppkmmmmmmmmsskppppbppppbk.../...kbkkkkbkkkkkllmmmllmsskkkkkbkkkkbk.../...kbkyykbkyykkmmkkkkkksskkyykbkyykbk.../...kbkyykbkyykkmkllllllkskkyykbkyykbk.../...kbddddbddddkklsssssslkkddddbddddbk.../...kbkyykbkyykkklskkkksskkkyykbkyykbk.../...kbkkkkbkkkkkkskwwbbkskkkkkkbkkkkbk.../...kbppppbppppkkskwbbbkskkppppbppppbk.../...kbppppbppppkkskwbbbkskkppppbppppbk.../...kbppppbppppkkskwkkbkskkppppbppppbk.../...kbppppbppppkkskwbbbkskkppppbppppbk.../...kppppppppppkkskwbbbkskkppppppppppk.../...kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk.../......................................../......................................../........................................",
        "......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../.......kkkkkkk..kk....kk..kkkkkkk......./...y...kwRRrrk..kyk..kyk..kwRRrrk...y.../..oyo..kwrrrkk..kykkkkyk..kwrrrkk..oyo../..kyk..kbkkkk...kyyyyyyk..kbkkkk...kyk../...k...kk.......khhhhhhk..kk........k.../...b..kkkkkkkkkkkkkkkkkkkkkkkkkkkk..b.../.kkkkkwwwwwwwwwwwwwwwwwwwwwwwwwwwwkkkkk./.kmsskwkkkkwkkkkwkkkkwkkkkwkkkkwkkkmssk./.kllskwkddkwkddkwkddkwkddkwkddkwkdkllsk./.kmsskwkddkwkddkwkddkwkddkwkddkwkdkmssk./.kmsskwkddkwkddkwkddkwkddkwkddkwkdkmssk./.kmsskwkkkkkkddkwkddkwkddkkkkkkkkdkmssk./.kmsskwkryyrkkkkwkkkkwkkkkkryyrkkkkmssk./.kmsskhkryyrkhhhhhhhhhhhhhkryyrkhhkmssk./.kllskhkryyrkhhhhhhhhhhhhhkryyrkhhkllsk./.kmsskkkryyrkkkkkkkkkkkkkkkryyrkkkkmssk./.kmsskmkryyrkmmmmmmmmmmmmmkryyrkmmkmssk./.kmssklkryyrkkmmmkkkkkkmmmkryyrkllkmssk./.kmsskdkrrrrkkmmkllllllkmmkrrrrkddkmssk./.kmsskdkkkkkkkmklsssssslkmkkkkkkddkmssk./.kllskddkmkddkmklskkkksskmkddkmkddkllsk./.kmsskddkmkddkmkskwwbbkskmkddkmkddkmssk./.kmsskddkmkddkmkskwbbbkskmkddkmkddkmssk./.kkkkkddkmkddkmkskwbbbkskmkddkmkddkkkkk./.....kkkkmkkkkmkskwkkbkskmkkkkmkkkk...../......kmmmmmmmmkskwbbbkskmmmmmmmmk....../.......kmmmmmmmkskwbbbkskmmmmmmmk......./........kkkkkkkkkkkkkkkkkkkkkkkk......../......................................../......................................../........................................",
    };
    static readonly string[] lodgePixels={"......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../.......................kkkkkk.........../.......................kmmmmk.........../.......................kkkkkk.........../........................kssk............/.............korooooroooorkk............/............kRrRRRRrRRRRrRRk............/...........krrrrrrrrrrrrrrrrk.........../..........koroooorooooroooorok........../.........kRrRRRRrRRRRrRRRRrRRRk........./........krrrrrrrrrrrrrrrrrrrrrrk......../.......korooooroooorooooroooorook......./.......kkkkkkkkkkkkkkkkkkkkkkkkkk......./.........kbbhhhhhbhhhhhbhhhhhbk........./.........kbbkkkkhbkkkkhbkkkkhbk........./.........kbbkpykhbkpykhbkpykhbk........./.........kbbkpykhbkpykhbkpykhbk........./.........kbbkydwwwwwwwwwwdykhbk........./.........kbbkkddddddddddddkkhbk........./.........kddddddkbbdbbbkddddddk........./.........kddddddkbbdbbbkddddddk........./.........kbhhhhhkbbdbbbkhhhhhbk........./.........kbhhhhhkbbdbbbkhhhhhbk........./.........kbhhhhhkbbdbybkhhhhhbk........./.........kbhhhhhkbbdbbbkhhhhhbk........./.........ksssssskbbdbbbkssssssk........./.........ksssssskbbdbbbkssssssk........./.........kkkkkkmmmmmmmmmmkkkkkk........./......................................../........................................",
"......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../......................................../.......................kkkkkk.........../.......................kmmmmk.........../.......................kkkkkk.........../........................kssk............/.............korooooroooorkk............/............kRrRRRRrRRRRrRRk............/...........krrrrrrrrrrrrrrrrk.........../.......kUakoroooorooooroooorok........../......kuakRrRRRRrRRRRrRRRRrRRRk........./.....kaakrrrrrrrrrrrrrrrrrrrrrrk......../....kUakorooooroooorooooroooorook......./...kuaukkkkkkkkkkkkkkkkkkkkkkkkkk......./..kaaaaaakbbhhhhhbhhhhhbhhhhhbk........./.kUaUUUUakbbkkkkhbkkkkhbkkkkhbk........./.kkkkkkkkkbbkpykhbkpykhbkpykhbk........./...kbbhhhkbbkpykhbkpykhbkpykhbk........./...kbbkkkkbbkydwwwwwwwwwwdykhbk........./...kbbkpykbbkkddddddddddddkkhbk........./...kbbkpykddddddkbbdbbbkddddddk........./...kbbkyykddddddkbbdbbbkddddddk........./...kbbkkkkbhhhhhkbbdbbbkhhhhhbk........./...kdddddkbhhhhhkbbdbbbkhhhhhbk........./...kdddddkbhhhhhkbbdbybkhhhhhbk........./...kssssskbhhhhhkbbdbbbkhhhhhbk........./...kkkkkkksssssskbbdbbbkssssssk........./.........ksssssskbbdbbbkssssssk........./.........kkkkkkmmmmmmmmmmkkkkkk........./......................................../........................................",
"......................................../......................................../......................................../.......................kkkkkk.........../.......................kmmmmk.........../.......................kkkkkk.........../........................kssk............/.............korooooroooorkk............/............kRrRRRRrRRRRrRRk............/...........krrrrrrrrrrrrrrrrk.........../..........koroooorooooroooorok........../.........kRrRRRRrRRRRrRRRRrRRRk........./........krrrrrrrrrrrrrrrrrrrrrrk......../.......korooooroooorooooroooorook......./.......kkkkkkkkkkkkkkkkkkkkkkkkkk......./.........kbbhhhhhbhhhhhbhhhhhbk........./.........kbbkkkkhbkkkkhbkkkkhbk........./.........kbbkpykhbkpykhbkpykhbk........./.......kUkbbkpykhbkpykhbkpykhbk........./......kuakbbkyykhbkyykhbkyykhbk........./.....kaaakbbkkkkhbkkkkhbkkkkhbk........./....kUaUUkddddddddddddddddddddk........./...kuauuukddddddddddddddddddddk........./..kaaaaaakbbhhhhhbhhhhhbhhhhhbk........./.kUaUUUUakbbkkkkhbkkkkhbkkkkhbk........./.kkkkkkkkkbbkpykhbkpykhbkpykhbk........./...kbbhhhkbbkpykhbkpykhbkpykhbk........./...kbbkkkkbbkydwwwwwwwwwwdykhbk........./...kbbkpykbbkkddddddddddddkkhbk........./...kbbkpykddddddkbbdbbbkddddddk........./...kbbkyykddddddkbbdbbbkddddddk........./...kbbkkkkbhhhhhkbbdbbbkhhhhhbk........./...kdddddkbhhhhhkbbdbbbkhhhhhbk........./...kdddddkbhhhhhkbbdbybkhhhhhbk........./...kssssskbhhhhhkbbdbbbkhhhhhbk........./...kkkkkkksssssskbbdbbbkssssssk........./.........ksssssskbbdbbbkssssssk........./.........kkkkkkmmmmmmmmmmkkkkkk........./......................................../........................................",
"......................................../......................................../......................................../.......................kkkkkk.........../.......................kmmmmk.........../.......................kkkkkk.........../........................kssk............/.............korooooroooorkk............/............kRrRRRRrRRRRrRRk............/...........krrrrrrrrrrrrrrrrk.........../..........koroooorooooroooorok........../.........kRrRRRRrRRRRrRRRRrRRRk........./........krrrrrrrrrrrrrrrrrrrrrrk......../.......korooooroooorooooroooorook......./.......kkkkkkkkkkkkkkkkkkkkkkkkkk......./.........kbbhhhhhbhhhhhbhhhhhbk........./.........kbbkkkkhbkkkkhbkkkkhbkUk......./.........kbbkpykhbkpykhbkpykhbkuuk....../.......kUkbbkpykhbkpykhbkpykhbkaaak...../......kuakbbkyykhbkyykhbkyykhbkaUUUk..../.....kaaakbbkkkkhbkkkkhbkkkkhbkuuuuak.../....kUaUUkddddddddddddddddddddkaaaaaak../...kuauuukddddddddddddddddddddkUUaUUUUk./..kaaaaaakbbhhhhhbhhhhhbhhhhhbkkkkkkkkk./.kUaUUUUakbbkkkkhbkkkkhbkkkkhbkbhhhbk.../.kkkkkkkkkbbkpykhbkpykhbkpykhbkbkkkkk.../...kbbhhhkbbkpykhbkpykhbkpykhbkbkpykk.../...kbbkkkkbbkydwwwwwwwwwwdykhbkbkpykk.../...kbbkpykbbkkddddddddddddkkhbkbkyykk.../...kbbkpykddddddkbbdbbbkddddddkbkkkkk.../...kbbkyykddddddkbbdbbbkddddddkdddddk.../...kbbkkkkbhhhhhkbbdbbbkhhhhhbkdddddk.../...kdddddkbhhhhhkbbdbbbkhhhhhbkhhhhbk.../...kdddddkbhhhhhkbbdbybkhhhhhbksssssk.../...kssssskbhhhhhkbbdbbbkhhhhhbksssssk.../...kkkkkkksssssskbbdbbbksssssskkkkkkk.../.........ksssssskbbdbbbkssssssk........./.........kkkkkkmmmmmmmmmmkkkkkk........./......................................../........................................",
"......................................../......................................../...................yy.................../...................yy..kkkkkk.........../..................rrrr.kmmmmk.........../.................RRRRRRkkkkkk.........../................rrrrrrrrkssk............/.............koRRRRRRRRRRrkk............/............kRrrrrrrrrrrrrRk............/...........krRRRRRRRRRRRRRRrk.........../..........korrrrrrrrrrrrrrrrok........../.........kRrRRkppppbbppppkrRRRk........./........krrrrrkppssssssppkrrrrrk......../.......korooookppssssssppkooorook......./.......kkkkkkkkppppbbppppkkkkkkkk......./.........kbbhhkppppbbppppkhhhbk........./.........kbbkkkppppbbppppkkkhbkUk......./.........kbbkpkppppppppppkykhbkuuk....../.......kUkbbkpkkkkkkkkkkkkykhbkaaak...../......kuakbbkyykhbkyykhbkyykhbkaUUUk..../.....kaaakbbkkkkhbkkkkhbkkkkhbkuuuuak.../....kUaUUkddddddddddddddddddddkaaaaaak../...kuauuukddddddddddddddddddddkUUaUUUUk./..kaaaaaakbbhhhhhbhhhhhbhhhhhbkkkkkkkkk./.kUaUUUUakbbkkkkhbkkkkhbkkkkhbkbhhhbk.../.kkkkkkkkkbbkpykhbkpykhbkpykhbkbkkkkk.../...kbbhhhkbbkpykhbkpykhbkpykhbkbkpykk.../...kbbkkkkbbkydwwwwwwwwwwdykhbkbkpykk.../...kbbkpykbbkkddddddddddddkkhbkbkyykk.../...kbbkpykddddddkbbdbbbkddddddkbkkkkk.../...kbbkyykddddddkbbdbbbkddddddkdddddk.../...kbbkkkkbhhhhhkbbdbbbkhhhhhbkdddddk.../...kdddddkbhhhhhkbbdbbbkhhhhhbkhhhhbk.../...kdddddkbhhhhhkbbdbybkhhhhhbksssssk.../...kssssskbhhhhhkbbdbbbkhhhhhbksssssk.../...kkkkkkksssssskbbdbbbksssssskkkkkkk.../.........ksssssskbbdbbbkssssssk........./.........kkkkkkmmmmmmmmmmkkkkkk........./......................................../........................................"};
    readonly Dictionary<int,Sprite> grandFrames=new Dictionary<int,Sprite>();
    Sprite Monument(int k,int level,int frame,float ppu){
        int index=k==22?20+level:(level-1)*7+k-15,key=index*8+frame;
        Sprite sprite;if(grandFrames.TryGetValue(key,out sprite))return sprite;
        var t=new Texture2D(40,40,TextureFormat.RGBA32,false);
        t.filterMode=FilterMode.Point;t.wrapMode=TextureWrapMode.Clamp;
        var pixels=new Color32[1600];string[] rows=(k==22?lodgePixels[level-1]:grandPixels[index]).Split('/');
        for(int y=0;y<40;y++)for(int x=0;x<40;x++){
            char ch=rows[y][x];
            if(k==21&&y>=22&&y<=25&&(x==8||x==31))ch=y==25?'w':y==24?'y':y==23?'o':frame%2==0?'R':ch;
            if(k==19&&frame<4&&Math.Abs(x-19.5f-5*Mathf.Cos(frame*1.5708f))<1&&Math.Abs(y-21-5*Mathf.Sin(frame*1.5708f))<1)ch='c';
            if(k==20&&ch=='p'&&(x+y+frame)%4==0)ch='W';
            if(ch=='c'&&(x+y+frame)%4==0)ch='W';
            if(ch=='y'&&(x+y+frame)%5==0)ch='p';
            if(ch=='R'&&(x+frame)%6==0)ch='o';
            int p=houseKeys.IndexOf(ch);if(p<0)continue;
            int c=houseColors[p];pixels[(39-y)*40+x]=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
        }
        t.SetPixels32(pixels);t.Apply(false,true);
        sprite=Sprite.Create(t,new Rect(0,0,40,40),new Vector2(.5f,5f/40),ppu,0,SpriteMeshType.FullRect);
        sprite.name="Monument "+k+" tier "+level;
        return grandFrames[key]=sprite;
    }
}
internal sealed partial class Expedition {
 public int LodgeUpgrades,ScholarDay=-1;
 public int[] GrandLevels=new int[7],Studies=new int[3];
 public int ArenaResult;
 public int PortalDay,PortalTier,Laurels,BlessDay,ArenaDay,RestUntil,RestId=-1,Spells,CastDay,Balance,Debt,BankDay,MarketDay,Deals;
 public bool PortalStarted;
}
internal static partial class CampaignRules {
 internal static bool FitsPlot(int k,bool big){return big?k>=15&&k<=22:k>=1&&k<=8;}
 internal static int LevelOf(int k){return k==22?1+Run.LodgeUpgrades:Run.GrandLevels[k-15]+1;}
 static void ScholarMorning(){
    if(Run.ScholarDay==CampaignDay||ResourceManager.Instance==null||UnitManager.Instance==null)return;
    int trade=Study(0),army=Study(1);
    if(trade+army==0)return;
    Run.ScholarDay=CampaignDay;Run.Dirty=true;
    foreach(var t in new[]{ResourceType.Board,ResourceType.Stone,ResourceType.Ingot}){
        if(trade--<=0)break;
        if(Room(t))ResourceManager.Instance.AddResource(t,1);else Credit(1);
    }
    if(army>0)TrainArmy(1);
    if(army>=2)foreach(var u in UnitManager.Instance.GetAllUnits()){
        if(!ActiveFighter(u))continue;
        var h=u.GetHealth();if(h==null||!h.IsAlive())continue;
        if(h.GetMaxHealth()>0)h.SetHitPoints(Math.Min(h.GetMaxHealth(),h.GetHitpoints()+4));
        if(army>=3&&h.GetMaxShield()>0)h.SetShieldPercentage(1);
    }
 }
 internal static string StudyText(int branch,int tier,bool cs){
    return (cs?new[]{"Ráno prkno","Ráno i kámen","Ráno i cihla","Ráno 1 XP všem","Ráno léčí 4 HP","Ráno doplní štíty","6. zásah zapálí","5. zásah dá šok","4. zásah zmrazí"}:
        new[]{"Board at dawn","Add a stone","Add an ingot","1 XP at dawn","Heal 4 at dawn","Refill shields","Burn every 6 hits","Shock every 5 hits","Freeze every 4 hits"})[3*branch+tier];
 }
 static int Study(int i){return Run==null?0:Run.Studies[i];}
 static bool ValidGrand(Expedition s){
    return s.LodgeUpgrades>=0&&s.LodgeUpgrades<=4&&s.GrandLevels!=null&&s.GrandLevels.Length==7&&Array.TrueForAll(s.GrandLevels,x=>x>=0&&x<=2)
      &&s.Studies!=null&&s.Studies.Length==3&&Array.TrueForAll(s.Studies,x=>x>=0&&x<=3)
      &&s.Spells>=0&&s.Spells<=3&&s.Balance>=0&&s.Balance<=9999&&(s.Debt==0||s.Debt==24)
      &&s.PortalTier>=0&&s.PortalTier<=3&&s.PortalDay>=0&&s.Laurels>=0&&s.ArenaDay>=0&&s.RestUntil>=0&&s.Deals>=0&&s.Deals<=9;
 }
 internal static bool GrandReady(int k){
    if(Run==null||DaytimeManager.Instance.IsNight())return false;
    int d=CampaignDay,l=LevelOf(k);
    switch(k){
     case 22:return l<5&&lodgeHost!=null&&Affordable(PlotPrice(lodgeHost,22));
       case 15:return Run.Spells<l||Run.CastDay!=d&&Run.Spells>0&&CombatManager.Instance!=null&&CombatManager.Instance.GetAllMonsters().Count>0;
     case 16:return Run.MarketDay!=d||Run.Deals<3*l;
     case 17:return Run.BlessDay!=d||Array.Exists(UnitManager.Instance.GetAllUnits(),u=>u!=null&&!u.IsAway()&&(u.IsDead()?!u.IsHero()&&!Current.HasMode("Hardcore"):u.GetHealth().GetHitpoints()<u.GetHealth().GetMaxHealth()));
     case 18:return Run.Balance>0||Run.Debt==0||ResourceManager.Instance.GetCoins()>=24;
     case 19:return Run.PortalDay==0;
     case 20:return Array.Exists(Run.Studies,x=>x<l);
     default:return Run.ArenaDay!=d&&Array.Exists(UnitManager.Instance.GetAllUnits(),Scout);
    }
 }
 static int Interest(int amount,int level){return Math.Min(9999,amount+amount*level/10);}
 static BuildingCity lodgeHost;
 static int lodgeIssued;
 internal static int LodgeStaff(int level){return 3*level;}
 internal static string LodgeCost(ResourceAmount[] bill,bool cs){
    if(bill.Length==0)return cs?"Zdarma":"Free";
    return (cs?"Po ":"")+bill[0].amount+(cs?"× dřevo, kámen, prkna, ruda, cihly":" each: wood, stone, boards, ore, ingots");
 }
 static void DismissLodge(BuildingCity b){
    lodgeHost=null;lodgeIssued=0;
    var jobs=JobManager.Instance;if(jobs==null)return;
    foreach(var w in jobs.GetWorker().ToArray()){
        if(w==null||w.GetHome()!=b)continue;
        if(w.GetJob()!=null)w.AbortWork();
        jobs.UnregisterWorker(w);
        UnityEngine.Object.Destroy(w.gameObject);
    }
 }
 static void StaffLodge(){
    if(CityManager.Instance==null||JobManager.Instance==null||RaceManager.Instance==null)return;
    int target=LodgeStaff(LevelOf(22));
    if(lodgeHost!=null&&lodgeIssued>=target)return;
    foreach(var b in CityManager.Instance.GetBuildings()){
        if(b==null||b.ShouldRemove()||District(b)!=22)continue;
        var workers=JobManager.Instance.GetWorker();
        if(lodgeHost!=b){
            lodgeHost=b;lodgeIssued=0;
            foreach(var w in workers)if(w!=null&&w.GetHome()==b)lodgeIssued++;
        }
        int room=128-workers.Count;
        while(lodgeIssued<target&&room-->0){
            if(RaceManager.Instance.SpawnWorker(b.GetPosition(),b,null,false)==null)break;
            lodgeIssued++;
        }
        break;
    }
 }
 internal static void UpgradeLodge(BuildingCity b,ResourceAmount[] bill){
    if(LevelOf(22)>=5||!SamePrice(bill,PlotPrice(b,22))||!Affordable(bill))
        throw new Exception(UCText.Pick("Reopen building","Znovu otevři budovu"));
    var manager=ResourceManager.Instance;int paid=0;
    try{
        foreach(var c in bill){
            var t=c.type;int n=c.amount;
            if(!PayMaterials(n,()=>manager.GetResourceAvailableAmount(t,false),()=>ConsumeIngredients(manager,t,n),count=>manager.AddResource(t,count)))
                throw new Exception(UCText.Pick("Materials unavailable","Suroviny nejsou dostupné"));
            paid++;
        }
        Run.LodgeUpgrades++;
    }catch{
        while(paid>0){var c=bill[--paid];manager.AddResource(c.type,c.amount);}
        throw;
    }
 }
 static void GrandTick(){
    if(!CustomRun||Run==null||DaytimeManager.Instance.IsLoading()||UnitManager.Instance==null)return;
    var s=Run;int d=CampaignDay;
    if(s.Districts.ContainsValue(22))StaffLodge();
    if(s.BankDay<d&&s.Balance>0&&Built(18)){s.BankDay=d;s.Balance=Interest(s.Balance,LevelOf(18));s.Dirty=true;}
    if(s.PortalDay>0&&d>s.PortalDay){
        if(s.PortalStarted){s.Catalysts+=2*s.PortalTier;s.Laurels++;}
        s.PortalDay=0;s.PortalStarted=false;s.Dirty=true;
    }
    if(s.RestId<0)return;
    foreach(var u in UnitManager.Instance.GetAllUnits()){
        if(u==null||u.IsHero()||u.GetIdentifier()!=s.RestId)continue;
        if(!u.IsDead()){
            if(d>=s.RestUntil){if(u.IsAway())u.Return();}
            else if(!u.IsAway())u.GoAway();
        }
        if(d>=s.RestUntil){s.RestId=-1;s.Dirty=true;}
        break;
    }
 }
 internal static Action GrandOrder(BuildingCity b,int k,int cost,Action act){
    var s=Run;int day=CampaignDay,l=LevelOf(k);bool used=false;
    if(DaytimeManager.Instance.IsNight())return null;
    return delegate{
        if(used||!CustomRun||s!=Run||b==null||District(b)!=k||day!=CampaignDay||l!=LevelOf(k)||DaytimeManager.Instance.IsNight())throw new Exception(UCText.Pick("Reopen building","Znovu otevři budovu"));
        used=true;Spend(cost);s.Dirty=true;act();
    };
 }
 internal static void SetBalance(ResourceManager r,int amount){
     r.SetCoins(amount);
     // SetCoins only stores the value. Notify native counters separately after committing.
     try{r.ResourceAmountChanged(ResourceType.Coins);}
     catch(System.Exception e){UnityEngine.Debug.LogException(e);}
 }
 internal static void Credit(int n){var r=ResourceManager.Instance;SetBalance(r,r.GetCoins()+n);}
 internal static int Quote(int day,int i){return 2+i+new System.Random(day*31+i*131).Next(4);}
 internal static bool Room(ResourceType t){
    var b=CityManager.Instance.GetBuilding(RaceManager.Instance.GetBuildingTypeToTakeFrom(t));
    return b!=null&&b.GetStorage()!=null&&b.GetStorage().SpaceForResource(t,true)>0&&b.GetStorage().SpaceForResource(t,false)>0;
 }
 internal static void MarketTrade(ResourceType t,int price,bool buy){
    if(!GrandReady(16))return;
    var r=ResourceManager.Instance;
    if(buy){
        if(!Room(t))throw new Exception(UCText.Pick("Storage full","Plný sklad"));
        Spend(price);int n=r.GetResourceAvailableAmount(t,false);r.AddResource(t,1);
        if(r.GetResourceAvailableAmount(t,false)<=n){Credit(price);return;}
    }else{
        if(r.GetResourceAvailableAmount(t,true)<1||!ConsumeIngredients(r,t,1))return;
        Credit(price-1);
    }
    if(Run.MarketDay!=CampaignDay){Run.MarketDay=CampaignDay;Run.Deals=0;}Run.Deals++;
 }
 internal static void Cast(int i){
    var hero=UnitManager.Instance.GetHero();if(hero==null||hero.IsDead()||Run.CastDay==CampaignDay)return;
    var mobs=new List<MonsterBase>(CombatManager.Instance.GetAllMonsters());
    foreach(var m in mobs){
        if(m==null||!m.GetHealth().IsAlive())continue;
        Run.CastDay=CampaignDay;
        if(i==2)m.GetHealth().ReceiveDamage(new Damage{origin=hero,originIdentifier=hero.GetIdentifier(),damageElement=DamageElement.Electric,damageType=DamageTypes.Magic,isStatus=true,damageAmount=30*LevelOf(15)},false,false);
        else Inflict(m,hero,i==0?DamageElement.Fire:DamageElement.Ice,100*LevelOf(15));
    }
 }
 internal static int DuelOdds(float hp,float damage,int level,int difficulty,int tier){
    return Math.Max(5,Math.Min(95,(int)(60+Math.Sqrt(Math.Max(0,hp))+Math.Sqrt(Math.Max(0,damage))*2+level+5*tier-20*difficulty)));
 }
 internal static void Duel(UnitBase u,int diff,int odds){
    GrandTick();if(!Scout(u)||Run.ArenaDay==CampaignDay||Run.RestId>=0)return;
    Run.ArenaDay=CampaignDay;Run.ArenaResult=-(diff+1);
    if(waveRandom.Next(100)>=odds){
        Run.RestId=u.GetIdentifier();Run.RestUntil=CampaignDay+1;u.GoAway();
        UltimateChanges.Self.Session.Status=UCText.Pick("Defeat • recovering until dawn","Prohra • zotavení do rána");return;
    }
    Run.ArenaResult=diff+1;var a=AddressablesManager.Instance;
    if(diff==0){Credit(6);UnitManager.Instance.AddExperience(u,10);}
    if(diff==1){
        foreach(var t in new[]{ResourceType.Wood,ResourceType.Stone})if(Room(t))ResourceManager.Instance.AddResource(t,1);else Credit(2);
        var items=a.GetAllItemIdentifiers().FindAll(x=>a.GetAllItems().ContainsKey(x)&&a.GetAllItems()[x]!=null);
        if(items.Count>0)ItemManager.Instance.SpawnDragItem(items[waveRandom.Next(items.Count)],u.transform.position,false);else Credit(8);
    }
    if(diff==2){
        var relics=TripRelics();if(relics.Count==0||RelicManager.Instance.AddRelic(relics[waveRandom.Next(relics.Count)])==null)Credit(15);
        var rare=new List<MonsterBase>();
        int best=-1;
        foreach(var candidate in a.GetAllMonster().Values){
            MonsterBase m=candidate;if(m==null)continue;
            string id=TypeKey(m);
            if(Current.Excluded.Contains(id)||Current.Allowed.Count>0&&!Current.Allowed.Contains(id))continue;
            int rank=(m is MiniBoss?4:0)+(int)Current.Read("rarity",id);
            if(rank>best){rare.Clear();best=rank;}
            if(rank==best)rare.Add(m);
        }
        rare.Sort((x,y)=>y.GetStats().maxHealth.GetBaseValue().CompareTo(x.GetStats().maxHealth.GetBaseValue()));
        if(rare.Count>0){
            var m=rare[waveRandom.Next(Math.Max(1,rare.Count/4))];string key=TypeKey(m);Captive c;
            if(!Run.Pens.TryGetValue(key,out c))Run.Pens[key]=c=SnapshotMob(m,m is MiniBoss?1:0);
            c.Count=Math.Min(9999,c.Count+1);
        }else Run.Catalysts+=3;
    }
    if(diff==3){Run.Laurels++;Run.Catalysts+=5;}
    UltimateChanges.Self.Session.Status=UCText.Pick("Arena victory!","Vítězství v aréně!");
 }
}

public partial class UltimateChangesCanvas {
 void ShowGrandBadge(SpriteRenderer body,int id){
    if(body.sprite==null||CampaignRules.Current.Read("hideCrests")!=0){if(crests[id]!=null)crests[id].enabled=false;return;}
    var flag=crests[id];
    if(flag==null){flag=crests[id]=new GameObject("UC action").AddComponent<SpriteRenderer>();flag.sprite=RewardIcon((id-15)%6);}
    float pixel=Mathf.Abs(body.transform.lossyScale.x)/body.sprite.pixelsPerUnit;
    flag.transform.localScale=Vector3.one*(pixel*flag.sprite.pixelsPerUnit);
    flag.sortingLayerID=body.sortingLayerID;flag.sortingOrder=body.sortingOrder+2;
    flag.transform.position=body.bounds.center+Vector3.up*(body.bounds.extents.y+pixel*5);
    flag.enabled=body.gameObject.activeInHierarchy;
 }
 sealed partial class FacilityWindow {
    void Offer(string name,string hint,int price,bool ok,Action act){
        Action order=ok?CampaignRules.GrandOrder(building,kind,price,act):null;
        Add(name,hint,order==null?null:(Action)delegate{Done(order);},ResourceType.Coins,price);
    }
    void GrandMenu(bool first){
        var s=CampaignRules.Run;int l=CampaignRules.LevelOf(kind),d=CampaignRules.CampaignDay;
        title+=" "+new[]{"","I","II","III","IV","V"}[l];
        bool ready=CampaignRules.GrandReady(kind);
        if(kind==22){
            Add(T("Workers","Dělníci"),CampaignRules.LodgeStaff(l)+" / 15",null);
            if(l<5){
                var bill=CampaignRules.PlotPrice(building,kind);
                Offer(T("Upgrade +3","Vylepšit +3"),bill.Length==0?T("Free","Zdarma"):"",0,CampaignRules.Affordable(bill),delegate{CampaignRules.UpgradeLodge(building,bill);});
                ((FacilityAction)rows[rows.Count-1]).costs=bill;
            }
        }
        if(kind==15){
            string[] names=cs?new[]{"Ohnivý déšť","Ledová vlna","Bouře"}:new[]{"Fire rain","Ice wave","Storm"};
            for(int j=0;j<l;j++){
                int i=j;bool known=i<s.Spells;
                Offer(names[i],!known?T("Research","Vyzkoumat"):s.CastDay==d?T("Used today","Dnes použito"):T("Cast on all foes","Na všechny nepřátele"),known?0:6,
                    known?s.CastDay!=d&&CombatManager.Instance.GetAllMonsters().Count>0:i==s.Spells,delegate{if(known)CampaignRules.Cast(i);else s.Spells++;});
            }
        }
        if(kind==16){
            int left=3*l-(d==s.MarketDay?s.Deals:0);
            Add(T("Buy","Nákup"),T("Trades left ","Zbývá obchodů ")+left,ready?(Action)delegate{Market(true,0);}:null);
            Add(T("Sell","Prodej"),T("Daily prices","Denní ceny"),ready?(Action)delegate{Market(false,0);}:null);
        }
        if(kind==17){
            var army=UnitManager.Instance.GetAllUnits();
            Offer(T("Blessing","Požehnání"),T("+15% damage today","Dnes +15 % útok"),5,ready,delegate{s.BlessDay=d;});
            Offer(T("Heal army","Léčit vojsko"),"+"+10*l+" HP",4,Array.Exists(army,u=>u!=null&&!u.IsAway()&&!u.IsDead()&&u.GetHealth().GetHitpoints()<u.GetHealth().GetMaxHealth()),delegate{
                foreach(var u in army)if(u!=null&&!u.IsAway()&&!u.IsDead()){var h=u.GetHealth();if(h.GetMaxHealth()>0)h.SetHitPoints(Mathf.Min(h.GetMaxHealth(),h.GetHitpoints()+10*l));}
            });
            var dead=Array.Find(army,u=>u!=null&&!u.IsHero()&&u.IsDead()&&!u.IsAway());
            int price=18-3*l;
            Offer(T("Revive","Oživit"),dead==null?"—":dead.GetName(false),price,dead!=null&&!CampaignRules.Current.HasMode("Hardcore"),delegate{if(!dead.Revive(false))CampaignRules.Credit(price);});
        }
        if(kind==18){
            Offer(T("Deposit","Vložit"),"+"+l*10+T("% at dawn"," % ráno"),10,s.Balance<=9989&&s.Debt==0,delegate{s.Balance+=10;s.BankDay=d;});
            Offer(T("Withdraw all","Vybrat vše"),T("Balance ","Zůstatek ")+s.Balance,0,s.Balance>0,delegate{CampaignRules.Credit(s.Balance);s.Balance=0;});
            bool loan=s.Debt==0;
            Offer(loan?T("Borrow 20","Půjčit 20"):T("Repay","Splatit"),T("Repayment 24","Splátka 24"),loan?0:24,s.Balance==0,delegate{if(loan)CampaignRules.Credit(20);s.Debt=loan?24:0;});
        }
        if(kind==19){
            Offer(ready?T("Open tomorrow","Otevřít zítra"):T("Portal active","Portál aktivní"),"+"+(50+25*l)+T("% enemies"," % nepřátel"),0,ready,delegate{s.PortalDay=d+1;s.PortalTier=l;s.PortalStarted=false;});
            Add(T("Survive for +5% ATK","Přežij pro +5 % útok"),"+"+2*l+T(" catalysts"," katalyzátory"),null);
        }
        if(kind==20){
            for(int j=0;j<3;j++){
                int i=j,n=s.Studies[i];string name=(cs?new[]{"Obchod","Vojsko","Runy"}:new[]{"Trade","Army","Runes"})[i];
                Offer(name+" "+n+"/3",n==3?T("Complete","Hotovo"):n>=l?T("Upgrade university","Vylepši univerzitu"):CampaignRules.StudyText(i,n,cs),n<l?6*(n+1):0,n<l,delegate{s.Studies[i]++;});
            }
        }
        if(kind==21){
            Add(T("Enter arena","Vstoupit do arény"),ready?T("Choose fighter","Vybrat bojovníka"):s.ArenaDay==d?T("Back tomorrow","Zítra znovu"):T("No free units","Nikdo není volný"),ready?(Action)delegate{Fighter(0);}:null);
            if(s.ArenaResult!=0)Add(s.ArenaResult>0?T("Victory","Vítězství"):T("Defeat","Prohra"),T("Day ","Den ")+s.ArenaDay+(s.RestId>=0?T(" · Resting"," · Zotavení"):""),null);
            Add(T("Victory laurels","Vavříny vítězství"),"+"+5*s.Laurels+T("% army damage"," % útok vojska"),null);
        }
        if(kind!=22&&l<3)Offer(T("Upgrade","Vylepšit"),(cs?new[]{"Další kouzlo","+3 obchody","+10 HP léčení","+10 % úrok","+25 % nepřátel","Další výzkum","+5 bodů šance"}:new[]{"New spell","+3 trades","+10 healing","+10% interest","+25% enemies","Next research","+5 win chance"})[kind-15],12*l,true,delegate{s.GrandLevels[kind-15]++;});
        var remove=CampaignRules.RemovalOrder(building);
        bool locked=kind==18&&(s.Debt+s.Balance>0)||kind==19&&!ready||DaytimeManager.Instance.IsNight();
        Add(T("Dismantle","Rozebrat"),locked?T("Pending action","Nevyřízená akce"):T("Free plot","Uvolnit parcelu"),locked?null:(Action)delegate{
            Add(T("Confirm","Potvrdit"),T("Refund ","Vrátí se ")+CampaignRules.Refund(building),delegate{Done(remove);});Back();Show();
        });
        Show(first);
    }
    void Market(bool buy,int start){
        var ts=new[]{ResourceType.Wood,ResourceType.Wheat,ResourceType.Stone,ResourceType.Board,ResourceType.Gold,ResourceType.Ingot};
        for(int j=start;j<start+3;j++){
            var t=ts[j];int p=CampaignRules.Quote(CampaignRules.CampaignDay,j);
            var order=CampaignRules.GrandOrder(building,kind,0,delegate{CampaignRules.MarketTrade(t,p,buy);});
            bool ok=order!=null&&(buy?CampaignRules.Room(t):ResourceManager.Instance.GetResourceAvailableAmount(t,true)>0);
            Add((cs?new[]{"Dřevo","Pšenice","Kámen","Prkno","Zlato","Ingot"}:new[]{"Wood","Wheat","Stone","Board","Gold","Ingot"})[j],
               buy?T("Buy one","Koupit kus"):T("Sell for ","Prodat za ")+(p-1),ok?(Action)delegate{Done(order);}:null,ResourceType.Coins,buy?p:0,RaceManager.Instance.GetResourceData(t).icon);
        }
        Add(T("More","Další"),start==0?"1/2":"2/2",delegate{Market(buy,3-start);});Back();Show();
    }
    void Fighter(int n){
        var army=Array.FindAll(UnitManager.Instance.GetAllUnits(),CampaignRules.Scout);
        if(army.Length>0){
            n%=army.Length;var u=army[n];
            Add(u.GetName(false),T("Next fighter","Další bojovník"),delegate{Fighter(n+1);},ResourceType.None,0,u.GetIcon());
            Add(T("Simulate duel","Simulovat duel"),T("Loss: rest until dawn","Prohra: den klidu"),delegate{Difficulties(u);});
        }
        Back();Show();
    }
    void Difficulties(UnitBase u){
        var bosses=new List<Boss>(AddressablesManager.Instance.GetAllBosses().Values);
        for(int j=0;j<4;j++){
            int i=j;int odds=CampaignRules.DuelOdds(u.GetHealth().GetHitpoints(),u.GetStats().damage.Value,u.GetLevel(),i,CampaignRules.LevelOf(kind));
            string name=(cs?new[]{"Lehká","Normální","Těžká","Legendární"}:new[]{"Easy","Normal","Hard","Legendary"})[i];
            string prize=(cs?new[]{"6 mincí a 10 XP","Zásoby a výbava","Relikvie a monstrum","Vavřín a 5 katalyz."}:new[]{"6 coins and 10 XP","Supplies and gear","Relic and monster","Laurel and 5 catalysts"})[i];
            if(i==3){
                if(bosses.Count==0)continue;
                var boss=bosses[CampaignRules.CampaignDay%bosses.Count];
                name=boss.GetName(false);
                var stats=boss.GetStats();
                odds=Math.Max(5,odds-Math.Min(20,(int)Math.Sqrt(Math.Max(0,stats.maxHealth.GetBaseValue()+stats.damage.GetBaseValue()))/3));
                prize=T("Legendary · Laurel","Legenda · vavřín");
            }
            Offer(name,odds+"% · "+prize,0,true,delegate{CampaignRules.Duel(u,i,odds);});
        }
        Back();Show();
    }
 }
}
