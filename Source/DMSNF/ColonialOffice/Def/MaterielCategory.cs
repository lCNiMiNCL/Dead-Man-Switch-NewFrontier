namespace DMSNF.ColonialOffice
{
    /// <summary>物资配给顶栏分类；与 <see cref="MaterielCatalog"/> 栏索引一致（固定七栏）。</summary>
    public enum MaterielCategory
    {
        /// <summary>技术资料：书籍类（DMS / 原版 Schematic、TextBook）。</summary>
        TechnicalDocuments = 0,
        FoodAndDrug = 1,
        RawMaterials = 2,
        Fabric = 3,
        ManufacturingEngineering = 4,
        Weapons = 5,
        /// <summary>弹药栏：原版炮弹（主目录）与 CE 子弹（LoadFolders 按需加载）；不要求安装 CE。</summary>
        Ammo = 6
    }
}
