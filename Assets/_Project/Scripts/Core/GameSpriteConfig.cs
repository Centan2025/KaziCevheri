using UnityEngine;
using KaziCevheri.Grid;

namespace KaziCevheri.Core
{
    [CreateAssetMenu(fileName = "GameSpriteConfig", menuName = "KaziCevheri/Sprite Config")]
    public class GameSpriteConfig : ScriptableObject
    {
        [Header("Player")]
        public Sprite playerSprite;

        [Header("Cell Variants")]
        public Sprite[] dirtSprites = new Sprite[10];
        public Sprite[] wallSprites = new Sprite[10];
        public Sprite[] diamondSprites = new Sprite[10];
        public Sprite[] boulderSprites = new Sprite[10];

        [Header("Other Cells")]
        public Sprite exitSprite;
        public Sprite vaultKeySprite;
        public Sprite tntSprite;
        public Sprite keySprite;
        public Sprite doorSprite;
        public Sprite iceSprite;
        public Sprite crystalSprite;
        public Sprite magnetSprite;
        public Sprite metalDoorSprite;
        public Sprite lavaSprite;
        public Sprite coolingStoneSprite;
        public Sprite portalSprite;
        public Sprite movingBlockSprite;
        public Sprite gasSprite;
        public Sprite darknessSprite;
        public Sprite ancientCrystalSprite;
        public Sprite pressurePlateSprite;
        public Sprite fallingFloorSprite;
        public Sprite oneWayGateSprite;
        public Sprite timedBlockSprite;

        [Header("New Expansion Cells")]
        public Sprite metalBoulderSprite;
        public Sprite ironBallSprite;
        public Sprite crystalEnergySprite;
        public Sprite ancientPartSprite;
        public Sprite secretCapsuleSprite;
        public Sprite radioactiveCrystalSprite;
        public Sprite laserSourceSprite;
        public Sprite mirrorSlashSprite;
        public Sprite mirrorBackslashSprite;
        public Sprite goldSprite;

        public Sprite GetSpriteForCellType(CellType type)
        {
            switch (type)
            {
                case CellType.PlayerStart: return playerSprite;
                case CellType.Dirt: return GetDirtSprite(0);
                case CellType.Dirt2: return GetDirtSprite(1);
                case CellType.Dirt3: return GetDirtSprite(2);
                case CellType.Dirt4: return GetDirtSprite(3);
                case CellType.Dirt5: return GetDirtSprite(4);
                case CellType.Dirt6: return GetDirtSprite(5);
                case CellType.Dirt7: return GetDirtSprite(6);
                case CellType.Dirt8: return GetDirtSprite(7);
                case CellType.Dirt9: return GetDirtSprite(8);
                case CellType.Dirt10: return GetDirtSprite(9);

                case CellType.Wall: return GetWallSprite(0);
                case CellType.Wall2: return GetWallSprite(1);
                case CellType.Wall3: return GetWallSprite(2);
                case CellType.Wall4: return GetWallSprite(3);
                case CellType.Wall5: return GetWallSprite(4);
                case CellType.Wall6: return GetWallSprite(5);
                case CellType.Wall7: return GetWallSprite(6);
                case CellType.Wall8: return GetWallSprite(7);
                case CellType.Wall9: return GetWallSprite(8);
                case CellType.Wall10: return GetWallSprite(9);

                case CellType.Diamond: return GetDiamondSprite(0);
                case CellType.Diamond2: return GetDiamondSprite(1);
                case CellType.Diamond3: return GetDiamondSprite(2);
                case CellType.Diamond4: return GetDiamondSprite(3);
                case CellType.Diamond5: return GetDiamondSprite(4);
                case CellType.Diamond6: return GetDiamondSprite(5);
                case CellType.Diamond7: return GetDiamondSprite(6);
                case CellType.Diamond8: return GetDiamondSprite(7);
                case CellType.Diamond9: return GetDiamondSprite(8);
                case CellType.Diamond10: return GetDiamondSprite(9);

                case CellType.Boulder: return GetBoulderSprite(0);
                case CellType.Boulder2: return GetBoulderSprite(1);
                case CellType.Boulder3: return GetBoulderSprite(2);
                case CellType.Boulder4: return GetBoulderSprite(3);
                case CellType.Boulder5: return GetBoulderSprite(4);
                case CellType.Boulder6: return GetBoulderSprite(5);
                case CellType.Boulder7: return GetBoulderSprite(6);
                case CellType.Boulder8: return GetBoulderSprite(7);
                case CellType.Boulder9: return GetBoulderSprite(8);
                case CellType.Boulder10: return GetBoulderSprite(9);

                case CellType.Exit: return exitSprite;
                case CellType.VaultKey: return vaultKeySprite;
                case CellType.TNT: return tntSprite;
                case CellType.Key: return keySprite;
                case CellType.Door: return doorSprite;
                case CellType.Ice: return iceSprite;
                case CellType.Crystal: return crystalSprite;
                case CellType.Magnet: return magnetSprite;
                case CellType.MetalDoor: return metalDoorSprite;
                case CellType.Lava: return lavaSprite;
                case CellType.CoolingStone: return coolingStoneSprite;
                case CellType.Portal: return portalSprite;
                case CellType.MovingBlock: return movingBlockSprite;
                case CellType.Gas: return gasSprite;
                case CellType.Darkness: return darknessSprite;
                case CellType.AncientCrystal: return ancientCrystalSprite;
                case CellType.PressurePlate: return pressurePlateSprite;
                case CellType.FallingFloor: return fallingFloorSprite;
                case CellType.OneWayGate: return oneWayGateSprite;
                case CellType.TimedBlock: return timedBlockSprite;

                case CellType.MetalBoulder: return metalBoulderSprite;
                case CellType.IronBall: return ironBallSprite;
                case CellType.CrystalEnergy: return crystalEnergySprite;
                case CellType.AncientPart: return ancientPartSprite;
                case CellType.SecretCapsule: return secretCapsuleSprite;
                case CellType.RadioactiveCrystal: return radioactiveCrystalSprite;
                case CellType.LaserSource: return laserSourceSprite;
                case CellType.MirrorSlash: return mirrorSlashSprite;
                case CellType.MirrorBackslash: return mirrorBackslashSprite;
                case CellType.Gold: return goldSprite;

                default: return null;
            }
        }

        private Sprite GetDirtSprite(int idx)
        {
            if (dirtSprites != null && idx >= 0 && idx < dirtSprites.Length)
                return dirtSprites[idx];
            return null;
        }

        private Sprite GetWallSprite(int idx)
        {
            if (wallSprites != null && idx >= 0 && idx < wallSprites.Length)
                return wallSprites[idx];
            return null;
        }

        private Sprite GetDiamondSprite(int idx)
        {
            if (diamondSprites != null && idx >= 0 && idx < diamondSprites.Length)
                return diamondSprites[idx];
            return null;
        }

        private Sprite GetBoulderSprite(int idx)
        {
            if (boulderSprites != null && idx >= 0 && idx < boulderSprites.Length)
                return boulderSprites[idx];
            return null;
        }
    }
}
