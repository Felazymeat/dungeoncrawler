using System;
using System.Collections.Generic;

namespace LostMemories.Combat
{
    // Factory methods that preserve the prototype player, companion, shop, and floor enemy data.
    public static class LostMemoriesData
    {
        public static PlayerState CreatePlayer()
        {
            return new PlayerState();
        }

        public static List<Companion> CreateCompanions()
        {
            return new List<Companion>
            {
                new Companion("Kael", "Sparring partner lama. Cepat & agresif.", "Iron Blade", "Rend", "PHY single, ATK x1.5. Robek pertahanan.", DamageType.Physical, 2, true),
                new Companion("Lyra", "Ahli sihir kuno.", "Crystal Staff", "Arcane Surge", "MAG single+splash. ATK x1.0, x0.4 adjacent.", DamageType.Magic, 2, true),
                new Companion("Vance", "Sniper mematikan.", "Shadow Crossbow", "Snipe", "RNG single, bypass EVA.", DamageType.Range, 2, true),
                new Companion("Mira", "Penyembuh & pelindung.", "Ancient Tome", "Mystic Barrier", "Block 2 PHY/MAG. 3 turn.", DamageType.Magic, 3, false),
                new Companion("Thorne", "Prajurit veteran.", "Greatsword", "Overwhelm", "PHY single, ATK x2.0. Full commit.", DamageType.Physical, 3, false),
                new Companion("Eira", "Ia selalu melihat apa yang orang lain lewatkan.", "Phantom Bow", "Volley", "RNG semua, 70% ATK, bypass EVA.", DamageType.Range, 3, false),
                new Companion("Colt", "Hanya serangan yang lebih keras.", "Knuckle Blade", "Iron Break", "PHY single, ATK x2.2 & DEF musuh -30% (2 turn).", DamageType.Physical, 3, false),
                new Companion("Seraph", "Kenangan hangat yang paling menyakitkan.", "Divine Lantern", "Soul Drain", "MAG single, normal DMG + pulihkan HP 40% DMG.", DamageType.Magic, 3, false)
            };
        }

        public static List<ItemStack> CreateShop()
        {
            return new List<ItemStack>
            {
                new ItemStack("Health Potion", "Heal 80 HP", ItemKind.Heal, 80, 50, 5, 5),
                new ItemStack("Mega Potion", "Heal 150 HP", ItemKind.Heal, 150, 120, 3, 3),
                new ItemStack("Super Potion", "Heal 300 HP", ItemKind.Heal, 300, 350, 2, 2),
                new ItemStack("Power Shard", "+8 ATK (3 turn)", ItemKind.AttackBuff, 8, 80, 3, 3),
                new ItemStack("Speed Crystal", "+5 SPD (3 turn)", ItemKind.SpeedBuff, 5, 70, 3, 3),
                new ItemStack("Evasion Charm", "+10 EVA (3 turn)", ItemKind.EvasionBuff, 10, 60, 3, 3)
            };
        }

        public static List<EnemyState> GenerateLevel(int level)
        {
            var enemies = new List<EnemyState>();

            EnemyState Mk(string name, EnemyPosition pos, DamageType dmgType, int hp, int atk, int def, int spd, int acc, int eva, int mxMp = 0)
            {
                return new EnemyState(name, pos, dmgType, hp, atk, def, spd, acc, eva, mxMp);
            }

            switch (level)
            {
                case 1:
                    enemies.Add(Mk("Goblin Guard", EnemyPosition.Front, DamageType.Physical, 80, 22, 8, 8, 80, 5));
                    enemies.Add(Mk("Goblin Archer", EnemyPosition.Back, DamageType.Range, 55, 18, 2, 9, 85, 12));
                    break;
                case 2:
                    enemies.Add(Mk("Orc Warrior", EnemyPosition.Front, DamageType.Physical, 105, 28, 10, 8, 80, 5));
                    enemies.Add(Mk("Dark Acolyte", EnemyPosition.Mid, DamageType.Magic, 72, 24, 5, 10, 88, 0, 60));
                    break;
                case 3:
                    enemies.Add(Mk("Stone Knight", EnemyPosition.Front, DamageType.Physical, 125, 32, 14, 8, 82, 8));
                    enemies.Add(Mk("Hexblade", EnemyPosition.Mid, DamageType.Magic, 88, 28, 6, 11, 88, 0, 80));
                    enemies.Add(Mk("Hawk Scout", EnemyPosition.Back, DamageType.Range, 72, 24, 3, 13, 90, 18));
                    break;
                case 4:
                    enemies.Add(Mk("Iron Colossus", EnemyPosition.Front, DamageType.Physical, 145, 36, 16, 8, 82, 6));
                    enemies.Add(Mk("Void Crusher", EnemyPosition.Front, DamageType.Physical, 115, 30, 12, 9, 80, 5));
                    enemies.Add(Mk("Soul Wraith", EnemyPosition.Mid, DamageType.Magic, 92, 32, 7, 11, 90, 0, 90));
                    enemies.Add(Mk("Plague Sniper", EnemyPosition.Back, DamageType.Range, 82, 26, 3, 13, 92, 20));
                    break;
                case 5:
                    enemies.Add(Boss(Mk("The Forgotten King", EnemyPosition.Mid, DamageType.Physical, 600, 45, 20, 12, 88, 10, 100)));
                    enemies.Add(Mk("Memory Shade", EnemyPosition.Front, DamageType.Physical, 130, 30, 10, 10, 82, 8));
                    enemies.Add(Mk("Echo Specter", EnemyPosition.Back, DamageType.Range, 95, 28, 5, 12, 88, 15));
                    break;
                case 6:
                    enemies.Add(Mk("Withered Sentinel", EnemyPosition.Front, DamageType.Physical, 160, 38, 18, 9, 82, 6));
                    enemies.Add(Mk("Sorrow Witch", EnemyPosition.Mid, DamageType.Magic, 110, 36, 8, 12, 88, 8));
                    enemies.Add(Mk("Ash Drifter", EnemyPosition.Back, DamageType.Range, 95, 30, 4, 14, 90, 20));
                    break;
                case 7:
                    enemies.Add(Mk("Tome Colossus", EnemyPosition.Front, DamageType.Physical, 178, 40, 20, 8, 80, 5));
                    enemies.Add(Mk("Dream Reader", EnemyPosition.Mid, DamageType.Magic, 122, 38, 9, 12, 90, 10));
                    enemies.Add(Mk("Script Phantom", EnemyPosition.Back, DamageType.Range, 105, 32, 4, 15, 90, 22));
                    break;
                case 8:
                    enemies.Add(Mk("War Revenant", EnemyPosition.Front, DamageType.Physical, 195, 42, 22, 9, 82, 6));
                    enemies.Add(Mk("Siege Phantom", EnemyPosition.Front, DamageType.Physical, 170, 38, 18, 10, 80, 5));
                    enemies.Add(Mk("Bone Shaman", EnemyPosition.Mid, DamageType.Magic, 132, 40, 10, 12, 88, 8));
                    enemies.Add(Mk("Ruin Archer", EnemyPosition.Back, DamageType.Range, 110, 34, 4, 15, 92, 24));
                    break;
                case 9:
                    enemies.Add(Mk("Siegebreaker", EnemyPosition.Front, DamageType.Physical, 215, 44, 24, 9, 82, 5));
                    enemies.Add(Mk("Ash Vanguard", EnemyPosition.Front, DamageType.Physical, 190, 40, 20, 10, 80, 5));
                    enemies.Add(Mk("Chaos Mage", EnemyPosition.Mid, DamageType.Magic, 145, 42, 11, 13, 90, 10));
                    enemies.Add(Mk("Phantom Sniper", EnemyPosition.Back, DamageType.Range, 120, 36, 4, 16, 92, 26));
                    break;
                case 10:
                    enemies.Add(Boss(Mk("The Architect of Silence", EnemyPosition.Mid, DamageType.Magic, 850, 52, 25, 14, 90, 10)));
                    enemies.Add(Mk("Suppressed Memory", EnemyPosition.Mid, DamageType.Magic, 160, 40, 12, 11, 88, 8));
                    enemies.Add(Mk("Erased Thought", EnemyPosition.Back, DamageType.Range, 130, 36, 5, 13, 90, 15));
                    break;
                case 11:
                    enemies.Add(Mk("Abyssal Paladin", EnemyPosition.Front, DamageType.Physical, 235, 46, 26, 10, 82, 6));
                    enemies.Add(Mk("Void Echo", EnemyPosition.Front, DamageType.Physical, 210, 42, 22, 11, 80, 6));
                    enemies.Add(Mk("Null Scholar", EnemyPosition.Mid, DamageType.Magic, 155, 44, 12, 14, 90, 10));
                    enemies.Add(Mk("Extinction Archer", EnemyPosition.Back, DamageType.Range, 130, 38, 5, 17, 92, 28));
                    break;
                case 12:
                    enemies.Add(Mk("Denial", EnemyPosition.Front, DamageType.Physical, 260, 48, 28, 11, 82, 6));
                    enemies.Add(Mk("Grief", EnemyPosition.Mid, DamageType.Magic, 170, 46, 13, 14, 88, 10));
                    enemies.Add(Mk("Fear", EnemyPosition.Back, DamageType.Range, 140, 40, 5, 17, 92, 28));
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(level), "Lost Memories currently supports floors 1 through 12.");
            }

            return enemies;
        }

        private static EnemyState Boss(EnemyState enemy)
        {
            enemy.IsBoss = true;
            return enemy;
        }
    }
}
