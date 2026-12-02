namespace Memoria.Accessibility.Navigation
{
    public static class WorldTerrainRules
    {
        public static int Topography(int id) { return (id & 0xfc) >> 2; }
        public static bool InMask(uint high, uint low, int id) { int bit=Topography(id); return bit>=32 ? ((high>>(bit-32))&1)!=0 : ((low>>bit)&1)!=0; }
        public static int Remap(TransportRules rules,int id) { return (rules.ControlMode==2 || rules.ControlMode==3) && (id==56 || id==57) ? 54 : id; }
        internal static bool SameEventArea(TransportRules rules, WorldSurface surface, int cell, int endpoint)
        {
            if (cell == endpoint)
                return true;

            // Stock World03/09 tags A269 and A26D run the same Lindblum
            // Harbor prompt. The adjoining water faces belong to one entrance.
            const int leftHarborCell = 34 * 48 + 26;
            const int rightHarborCell = leftHarborCell + 1;
            return rules.LinkedBlueNarcissHarborCells && rules.ControlMode == 7 && rules.ControlType == 2 &&
                surface.BlockId == 421 && surface.TerrainId == 0x40e4 &&
                (cell == leftHarborCell && endpoint == rightHarborCell || cell == rightHarborCell && endpoint == leftHarborCell);
        }
        public static bool CanTraverse(TransportRules rules,WorldSurface from,WorldSurface to)
        {
            if(rules==null || from==null || to==null)return false;
            int id=Remap(rules,to.TerrainId),previous=Remap(rules,from.TerrainId);
            if(!InMask(rules.LimitHigh,rules.LimitLow,id))return false;
            if(rules.PreventGroundWaterCrossing) {
                bool nextWater=InMask(0x23ED0000,0,id),nextGround=InMask(0x5C126670,0x18FF3CFF,id);
                bool oldWater=InMask(0x23ED0000,0,previous),oldGround=InMask(0x5C126670,0x18FF3CFF,previous);
                if(nextGround && oldWater || oldGround && nextWater)return false;
            }
            return true;
        }
    }
}
