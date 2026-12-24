namespace Simulant.Core.Entity
{
    /// <summary>练习队友：固定中原之民女性体型、白色波奇套装。只引用客户端表，不依赖使用者的角色或装备。</summary>
    internal static class WhitePigOutfit
    {
        // Item 15478 波奇头套 / 15479 波奇服：同为模型 6023，变体 1。
        // Stain 101 无瑕白，第二染色留空。连体服占用手腿脚，其他部位与眼镜均不继承。
        private const uint WhitePig = 0x00011787u | (101u << 24);

        internal static PlayerAppearanceSnapshot Create(PlayerAppearanceSnapshot source)
        {
            // BNpcCustomize 77：中原之民女性，标准身高。各队员独立数组，不修改来源。
            var result = new PlayerAppearanceSnapshot
            {
                Level = source.Level,
                HomeWorld = source.HomeWorld,
                CurrentWorld = source.CurrentWorld,
                Customize = new byte[]
                {
                    1, 1, 1, 50, 1, 1, 1, 0, 152, 71, 5, 0, 0,
                    0, 0, 71, 0, 0, 0, 0, 0, 0, 0, 50, 0, 0
                }
            };
            result.Equipment[0] = result.Equipment[1] = WhitePig;
            return result;
        }
    }
}
