// BigPuzzleSDK: the 78 plant types (trees, bushes, ferns, logs...) the game paints on its terrain, in the order of the game's tree list, then the seaweed.
// Generated from the running game (harness "treeinfo"). The editor looks the meshes and materials up by these names in the game's own files.
namespace BigPuzzleSDK.GameAssets {

internal static class TerrainPlantTable {
    // prefab name, LOD0 mesh name, vertices, material name, alpha cutoff, how many the game has placed
    internal static readonly string[][] Plants = {
        new[] { "BrownStringybark_Hero", "BrownStringybark_Hero_LOD0 7700 (TVE Model)", "5492", "BrownStringybark_Hero_LOD0 7702 (TVE Material)", "0.3", "131" }, // 0
        new[] { "BrownStringybark_Dead", "BrownStringybark_Dead_LOD0 5402 (TVE Model)", "815", "BrownStringybark_Dead_LOD0 5400 (TVE Material)", "0.3", "127" }, // 1
        new[] { "BrownStringybark_Short", "BrownStringybark_Short_LOD0 4302 (TVE Model)", "3552", "BrownStringybark_Short_LOD0 4300 (TVE Material)", "0.3", "921" }, // 2
        new[] { "SheoakDrooping", "SheoakDrooping_LOD0 4201 (TVE Model)", "3401", "SheoakDrooping_LOD0 4200 (TVE Material)", "0.25", "455" }, // 3
        new[] { "SheoakDrooping_Short", "SheoakDrooping_Short_LOD0 0201 (TVE Model)", "2626", "SheoakDrooping_Short_LOD0 0200 (TVE Material)", "0.25", "648" }, // 4
        new[] { "BanksiaCoast", "BanksiaCoast_LOD0 DE02 (TVE Model)", "3050", "BanksiaCoast_LOD0 DE00 (TVE Material)", "0.35", "279" }, // 5
        new[] { "SouthernSassafrass", "SouthernSassafrass_LOD0 3602 (TVE Model)", "2769", "SouthernSassafrass_LOD0 3600 (TVE Material)", "0.25", "91" }, // 6
        new[] { "MyrtleBeech", "MyrtleBeech_LOD0 4802 (TVE Model)", "3053", "MyrtleBeech_LOD0 4800 (TVE Material)", "0.3", "185" }, // 7
        new[] { "FernMan", "FernMan_LOD0 A402 (TVE Model)", "1239", "FernMan_LOD0 A400 (TVE Material)", "0.3", "559" }, // 8
        new[] { "FernKing", "FernKing_LOD0 9801 (TVE Model)", "1212", "FernKing_LOD0 9800 (TVE Material)", "0.3", "728" }, // 9
        new[] { "BrownStringybark_Feature", "BrownStringybark_Feature_LOD0 DC02 (TVE Model)", "4817", "BrownStringybark_Feature DC00 (TVE Material)", "0.3", "1" }, // 10
        new[] { "BrownStringybark_Tall", "BrownStringybark_Tall_LOD0 3802 (TVE Model)", "2507", "BrownStringybark_Tall_LOD0 3800 (TVE Material)", "0.3", "109" }, // 11
        new[] { "BrownStringybark_Bush", "BrownStringybark_Bush_LOD0 5602 (TVE Model)", "960", "BrownStringybark_Bush 5600 (TVE Material)", "0.3", "347" }, // 12
        new[] { "BrownStringybark", "BrownStringybark_LOD0 3B01 (TVE Model)", "3119", "BrownStringybark_LOD0 3B00 (TVE Material)", "0.3", "609" }, // 13
        new[] { "BrownStringybark_Dead_Short", "BrownStringybark_Dead_Short_LOD0 A401 (TVE Model)", "829", "BrownStringybark_Dead_Short A400 (TVE Material)", "0.3", "147" }, // 14
        new[] { "BushyNeedlewood", "BushyNeedlewood_LOD0 9C01 (TVE Model)", "2057", "BushyNeedlewood_LOD0 9C00 (TVE Material)", "0.2", "637" }, // 15
        new[] { "GrassTree", "GrassTree_LOD0 1B02 (TVE Model)", "1181", "GrassTree_LOD0 1B00 (TVE Material)", "0.25", "211" }, // 16
        new[] { "GrassTree_NoFlower", "GrassTree_NoFlower_LOD0 1502 (TVE Model)", "1042", "GrassTree_NoFlower_LOD0 1500 (TVE Material)", "0.25", "144" }, // 17
        new[] { "GrassTree_Short", "GrassTree_Short_LOD0 3101 (TVE Model)", "905", "GrassTree_Short_LOD0 3100 (TVE Material)", "0.25", "167" }, // 18
        new[] { "GrassTree_Short_NoFlower", "GrassTree_Short_NoFlower_LOD0 B402 (TVE Model)", "742", "GrassTree_Short_NoFlower B400 (TVE Material)", "0.25", "1167" }, // 19
        new[] { "Litter_Log_Dry", "Litter_Log_Dry_LOD0 B201 (TVE Model)", "740", "Litter_Log_Dry_LOD0 B200 (TVE Material)", "0.3", "373" }, // 20
        new[] { "Litter_Log_Dry_Small", "Litter_Log_Dry_Small_LOD0 6A01 (TVE Model)", "974", "Litter_Log_Dry_Small 6A00 (TVE Material)", "0.3", "426" }, // 21
        new[] { "TeatreeCoast_Dead_Tall", "TeatreeCoast_Dead_Tall_LOD0 9101 (TVE Model)", "740", "TeatreeCoast_Dead_Tall_LOD0 9100 (TVE Material)", "0.3", "1903" }, // 22
        new[] { "HazelPomaderris", "HazelPomaderris_LOD0 8401 (TVE Model)", "1682", "HazelPomaderris_LOD0 8400 (TVE Material)", "0.2", "2224" }, // 23
        new[] { "BrownStringybark_Dead_Skinny", "BrownStringybark_Dead_Skinny_LOD0 3600 (TVE Model)", "992", "BrownStringybark_Dead_Skinny 3601 (TVE Material)", "0.3", "170" }, // 24
        new[] { "PricklyMoses", "PricklyMoses_LOD0 D101 (TVE Model)", "2109", "PricklyMoses_LOD0 D100 (TVE Material)", "0.4", "1267" }, // 25
        new[] { "Messmate_Hero", "Messmate_Hero_LOD0 6401 (TVE Model)", "7260", "Messmate_Hero_LOD0 6400 (TVE Material)", "0.3", "0" }, // 26
        new[] { "Messmate_OpenForest_Short", "Messmate_OpenForest_Short_LOD0 B302 (TVE Model)", "3905", "Messmate_OpenForest_Short B300 (TVE Material)", "0.3", "141" }, // 27
        new[] { "Messmate_OpenForest", "Messmate_OpenForest_LOD0 9B02 (TVE Model)", "3437", "Messmate_OpenForest_LOD0 9B00 (TVE Material)", "0.3", "461" }, // 28
        new[] { "Messmate_Dead", "Messmate_Dead_LOD0 4402 (TVE Model)", "821", "Messmate_Dead_LOD0 4400 (TVE Material)", "0.3", "23" }, // 29
        new[] { "Messmate_Dead_Short", "Messmate_Dead_Short_LOD0 0502 (TVE Model)", "825", "Messmate_Dead_Short 0500 (TVE Material)", "0.3", "30" }, // 30
        new[] { "AustralianBlackthorn", "AustralianBlackthorn_LOD0 A701 (TVE Model)", "1283", "AustralianBlackthorn_LOD0 A700 (TVE Material)", "0.25", "41" }, // 31
        new[] { "AustralianBlackthorn_Bush", "AustralianBlackthorn_Bush_LOD0 7D02 (TVE Model)", "1198", "AustralianBlackthorn_Bush_LOD0 7D00 (TVE Material)", "0.25", "353" }, // 32
        new[] { "MyrtleBeech_Sunk", "MyrtleBeech_Short_LOD0 0B01 (TVE Model)", "1487", "MyrtleBeech_Short_LOD0 0B00 (TVE Material)", "0.3", "556" }, // 33
        new[] { "TreeBroomHeath", "TreeBroomHeath_LOD0 6C01 (TVE Model)", "1704", "TreeBroomHeath_LOD0 6C00 (TVE Material)", "0.35", "128" }, // 34
        new[] { "Litter_Log_Wet", "Litter_Log_Wet_LOD0 AC02 (TVE Model)", "994", "Litter_Log_Wet_LOD0 AC00 (TVE Material)", "0.3", "496" }, // 35
        new[] { "Litter_Log_Wet_Small", "Litter_Log_Wet_Small_LOD0 0302 (TVE Model)", "688", "Litter_Log_Wet_Small 0300 (TVE Material)", "0.3", "347" }, // 36
        new[] { "Blackwood", "Blackwood_LOD0 5A02 (TVE Model)", "2218", "Blackwood_LOD0 5A00 (TVE Material)", "0.25", "79" }, // 37
        new[] { "FernRough", "FernRough_LOD0 9402 (TVE Model)", "1191", "FernRough_LOD0 9400 (TVE Material)", "0.3", "371" }, // 38
        new[] { "FernMan_Short", "FernMan_Short_LOD0 F601 (TVE Model)", "674", "FernMan_Short_LOD0 F600 (TVE Material)", "0.3", "982" }, // 39
        new[] { "Litter_Stump_Wet", "Litter_Stump_Wet_LOD0 DB01 (TVE Model)", "423", "Litter_Stump_Wet_LOD0 DB00 (TVE Material)", "0.3", "67" }, // 40
        new[] { "LillyPilly_ForestTall", "LillyPilly_ForestTall_LOD0 7801 (TVE Model)", "2176", "LillyPilly_ForestTall_LOD0 7800 (TVE Material)", "0.3", "258" }, // 41
        new[] { "LillyPilly", "LillyPilly_LOD0 5B01 (TVE Model)", "2747", "LillyPilly_LOD0 5B00 (TVE Material)", "0.25", "52" }, // 42
        new[] { "FernSlender", "FernSlender_LOD0 4C01 (TVE Model)", "1186", "FernSlender_LOD0 4C00 (TVE Material)", "0.3", "73" }, // 43
        new[] { "LillyPilly_ForestTall_Dead", "LillyPilly_ForestTall_Dead_LOD0 6D00 (TVE Model)", "1094", "LillyPilly_ForestTall_Dead 6D02 (TVE Material)", "0.3", "289" }, // 44
        new[] { "AustralianMulberry", "AustralianMulberry_LOD0 7202 (TVE Model)", "937", "AustralianMulberry_LOD0 7200 (TVE Material)", "0.4", "566" }, // 45
        new[] { "Messmate_ClosedForest", "Messmate_ClosedForest_LOD0 6202 (TVE Model)", "2334", "Messmate_ClosedForest_LOD0 6200 (TVE Material)", "0.3", "906" }, // 46
        new[] { "Banyalla", "Banyalla_LOD0 AD02 (TVE Model)", "1991", "Banyalla_LOD0 AD00 (TVE Material)", "0.5", "137" }, // 47
        new[] { "Messmate_Dead_ClosedForest", "Messmate_Dead_ClosedForest_LOD0 7602 (TVE Model)", "602", "Messmate_Dead_ClosedForest 7600 (TVE Material)", "0.3", "245" }, // 48
        new[] { "Stinkwood", "Stinkwood_LOD0 6E02 (TVE Model)", "2043", "Stinkwood_LOD0 6E00 (TVE Material)", "0.4", "221" }, // 49
        new[] { "BlanketLeaf", "BlanketLeaf_LOD0 CC02 (TVE Model)", "1889", "BlanketLeaf_LOD0 CC00 (TVE Material)", "0.4", "47" }, // 50
        new[] { "HazelPomaderris_Thicket", "HazelPomaderris_Thicket_LOD0 8402 (TVE Model)", "2445", "HazelPomaderris_Thicket 8400 (TVE Material)", "0.2", "92" }, // 51
        new[] { "TeatreeCoast_Hero", "TeatreeCoast_Hero_LOD0 9401 (TVE Model)", "2387", "TeatreeCoast_Hero_LOD0 9400 (TVE Material)", "0.3", "375" }, // 52
        new[] { "TeatreeCoast", "TeatreeCoast_LOD0 F301 (TVE Model)", "3074", "TeatreeCoast_LOD0 F300 (TVE Material)", "0.3", "6375" }, // 53
        new[] { "KangarooApple", "KangarooApple_LOD0 8B01 (TVE Model)", "2405", "KangarooApple_LOD0 8B00 (TVE Material)", "0.4", "385" }, // 54
        new[] { "CoastBeardHeath_Tall", "CoastBeardHeath_Tall_LOD0 1101 (TVE Model)", "2081", "CoastBeardHeath_Tall_LOD0 1100 (TVE Material)", "0.3", "1109" }, // 55
        new[] { "TeatreeCoast_Solo", "TeatreeCoast_Solo_LOD0 5201 (TVE Model)", "993", "TeatreeCoast_Solo_LOD0 5200 (TVE Material)", "0.3", "4594" }, // 56
        new[] { "TeatreeCoast_Wall", "TeatreeCoast_Wall_LOD0 D801 (TVE Model)", "376", "TeatreeCoast_Wall D800 (TVE Material)", "0.3", "1134" }, // 57
        new[] { "Paperbark_Thicket", "Paperbark_Thicket_LOD0 1401 (TVE Model)", "3303", "Paperbark_Thicket_LOD0 1400 (TVE Material)", "0.3", "657" }, // 58
        new[] { "Paperbark_Bush", "Paperbark_Bush_LOD0 0F01 (TVE Model)", "1117", "Paperbark_Bush_LOD0 0F00 (TVE Material)", "0.3", "2030" }, // 59
        new[] { "TreeEverlasting", "TreeEverlasting_LOD0 BC01 (TVE Model)", "3268", "TreeEverlasting_LOD0 BC00 (TVE Material)", "0.5", "529" }, // 60
        new[] { "Paperbark", "Paperbark_LOD0 0602 (TVE Model)", "1883", "Paperbark_LOD0 0600 (TVE Material)", "0.3", "334" }, // 61
        new[] { "ButtonGrass", "ButtonGrass_LOD0 D602 (TVE Model)", "898", "ButtonGrass_LOD0 D600 (TVE Material)", "0.25", "712" }, // 62
        new[] { "CoastSaltbush", "CoastSaltBush_LOD0 0C01 (TVE Model)", "1766", "CoastSaltBush_LOD0 0C00 (TVE Material)", "0.3", "396" }, // 63
        new[] { "SeaberrySaltbush", "SeaberrySaltbush_LOD0 2500 (TVE Model)", "2260", "SeaberrySaltbush_LOD0 2501 (TVE Material)", "0.3", "1597" }, // 64
        new[] { "SaltMarshRush", "SaltMarshRush_LOD0 1001 (TVE Model)", "2981", "SaltMarshRush_LOD0 1000 (TVE Material)", "0.25", "1272" }, // 65
        new[] { "BanksiaCoast_Senior", "BanksiaCoast_Senior_LOD0 7002 (TVE Model)", "1555", "BanksiaCoast_Senior 7000 (TVE Material)", "0.35", "155" }, // 66
        new[] { "BanksiaCoast_Dead", "BanksiaCoast_Dead_LOD0 4202 (TVE Model)", "1120", "BanksiaCoast_Dead_LOD0 4200 (TVE Material)", "0.3", "133" }, // 67
        new[] { "BanksiaCoast_Tall", "BanksiaCoast_Tall_LOD0 9401 (TVE Model)", "1957", "BanksiaCoast_Tall_LOD0 9400 (TVE Material)", "0.35", "35" }, // 68
        new[] { "BanksiaCoast_Juvenile", "BanksiaCoast_Juvenile_LOD0 0001 (TVE Model)", "474", "BanksiaCoast_Juvenile_LOD0 0000 (TVE Material)", "0.35", "332" }, // 69
        new[] { "SheoakSwamp", "SheoakSwamp_LOD0 4401 (TVE Model)", "661", "SheoakSwamp_LOD0 4400 (TVE Material)", "0.25", "210" }, // 70
        new[] { "TeatreeCoast_Dead", "TeatreeCoast_Dead_LOD0 8A01 (TVE Model)", "1354", "TeatreeCoast_Dead_LOD0 8A00 (TVE Material)", "0.3", "244" }, // 71
        new[] { "PovertyBush", "PovertyBush_LOD0 6C01 (TVE Model)", "2300", "PovertyBush_LOD0 6C00 (TVE Material)", "0.4", "1752" }, // 72
        new[] { "LemonBottlebrush", "LemonBottlebrush_LOD0 DA02 (TVE Model)", "1980", "LemonBottlebrush_LOD0 DA00 (TVE Material)", "0.3", "208" }, // 73
        new[] { "CorreaWhite_Bush", "CorreaWhite_Bush_LOD0 4501 (TVE Model)", "1819", "CorreaWhite_Bush_LOD0 4500 (TVE Material)", "0.3", "604" }, // 74
        new[] { "CoastalWattle_Bush", "CoastalWattle_Bush_LOD0 0E01 (TVE Model)", "2220", "CoastalWattle_Bush_LOD0 0E00 (TVE Material)", "0.3", "387" }, // 75
        new[] { "CommonBoobialla", "CommonBoobialla_LOD0 C601 (TVE Model)", "2010", "CommonBoobialla_LOD0 C600 (TVE Material)", "0.3", "551" }, // 76
        new[] { "TeatreeCoast_Bush", "TeatreeCoast_Bush_LOD0 C501 (TVE Model)", "685", "TeatreeCoast_Bush_LOD0 C500 (TVE Material)", "0.3", "9" }, // 77
        new[] { "SeaNymph", "SeaNymph_LOD0 D201 (TVE Model)", "164", "SeaNymph D200 (TVE Material)", "0.1", "terrain detail" }, // 78: not a game tree type; the mod copies the game's seaweed to each spot
    };
}

}
