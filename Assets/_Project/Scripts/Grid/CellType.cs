namespace KaziCevheri.Grid
{
    public enum CellType
    {
        Dirt,
        Empty,
        Boulder,
        Diamond,
        Wall,
        PlayerStart,
        Exit,
        VaultKey,
        TNT,
        Key,
        Door,
        Ice,
        Crystal,
        Magnet,
        MetalDoor,
        Lava,
        CoolingStone,
        Portal,
        MovingBlock,
        Gas,
        Darkness,
        AncientCrystal,
        PressurePlate,
        FallingFloor,
        OneWayGate,
        TimedBlock,

        MetalBoulder,
        IronBall,
        CrystalEnergy,
        AncientPart,
        SecretCapsule,
        RadioactiveCrystal,
        LaserSource,
        MirrorSlash,
        MirrorBackslash,
        Gold,

        // Dirt Variants
        Dirt2, Dirt3, Dirt4, Dirt5, Dirt6, Dirt7, Dirt8, Dirt9, Dirt10,
        // Wall Variants
        Wall2, Wall3, Wall4, Wall5, Wall6, Wall7, Wall8, Wall9, Wall10,
        // Diamond Variants
        Diamond2, Diamond3, Diamond4, Diamond5, Diamond6, Diamond7, Diamond8, Diamond9, Diamond10,
        // Boulder Variants
        Boulder2, Boulder3, Boulder4, Boulder5, Boulder6, Boulder7, Boulder8, Boulder9, Boulder10
    }

    public static class CellTypeExtensions
    {
        public static bool IsWall(this CellType type)
        {
            return type == CellType.Wall || (type >= CellType.Wall2 && type <= CellType.Wall10);
        }

        public static bool IsDirt(this CellType type)
        {
            return type == CellType.Dirt || (type >= CellType.Dirt2 && type <= CellType.Dirt10);
        }

        public static bool IsDiamond(this CellType type)
        {
            return type == CellType.Diamond || (type >= CellType.Diamond2 && type <= CellType.Diamond10);
        }

        public static bool IsBoulder(this CellType type)
        {
            return type == CellType.Boulder || (type >= CellType.Boulder2 && type <= CellType.Boulder10) || type == CellType.MetalBoulder;
        }

        public static bool IsAffectedByGravity(this CellType type)
        {
            return type.IsBoulder() || type.IsDiamond() || type == CellType.CoolingStone ||
                   type == CellType.IronBall || type == CellType.CrystalEnergy ||
                   type == CellType.AncientPart || type == CellType.SecretCapsule ||
                   type == CellType.RadioactiveCrystal;
        }

        public static bool IsMagnetic(this CellType type)
        {
            return type == CellType.MetalBoulder || type == CellType.IronBall ||
                   type == CellType.Diamond || type == CellType.Gold;
        }

        public static bool IsMirror(this CellType type)
        {
            return type == CellType.MirrorSlash || type == CellType.MirrorBackslash;
        }
    }
}

