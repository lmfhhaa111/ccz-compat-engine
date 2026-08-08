using 引擎.核心.模组;
using 引擎.核心.状态;

namespace 引擎.战斗;

/// <summary>
/// 原版受伤结算末尾的自动玉真散规则。它会同时修改人物HP和我军背包，
/// 因而属于可保存的战斗规则，不能只放在画面或某一种攻击表现里。
/// </summary>
public static class 受伤后自动用药规则
{
    public static (战场单位状态 单位, 背包和金钱状态 背包和金钱) 应用玉真散(
        只读模组包 模组,
        队伍与人物状态 队伍与人物,
        战场单位状态 单位,
        背包和金钱状态 背包和金钱)
    {
        ArgumentNullException.ThrowIfNull(模组);
        ArgumentNullException.ThrowIfNull(队伍与人物);
        ArgumentNullException.ThrowIfNull(单位);
        ArgumentNullException.ThrowIfNull(背包和金钱);

        var 特殊效果 = new 当前版本特殊效果规则(模组);
        if (!单位.参与战场 || 特殊效果.取得装备效果值(单位, 0x46) == 0)
        {
            return (单位, 背包和金钱);
        }

        var 人物 = 队伍与人物.人物.FirstOrDefault(
            项 => 项.静态人物号 == 单位.静态人物号)
            ?? throw new InvalidDataException(
                $"人物{单位.静态人物号}没有可用于计算HP上限的运行状态。");
        var 最大HP = 特殊效果.计算最大HP(单位, 人物);

        // 0x405966的敌方自动用药不读取我军库存；我军一侧必须实际拥有
        // 87号玉真散，而且缺失HP达到80才会消耗一件。
        if (单位.原版阵营分类 >= 2)
        {
            return (单位 with { HP = Math.Min(最大HP, 单位.HP + 80) }, 背包和金钱);
        }

        if (最大HP - 单位.HP < 80)
        {
            return (单位, 背包和金钱);
        }

        var 物品 = 背包和金钱.物品.ToList();
        var 位置 = 物品.FindIndex(项 => 项.物品号 == 87 && 项.数量 > 0);
        if (位置 < 0)
        {
            return (单位, 背包和金钱);
        }

        if (物品[位置].数量 == 1)
        {
            物品.RemoveAt(位置);
        }
        else
        {
            物品[位置] = 物品[位置] with { 数量 = 物品[位置].数量 - 1 };
        }

        return (
            单位 with { HP = Math.Min(最大HP, 单位.HP + 80) },
            背包和金钱 with { 物品 = 物品 });
    }
}
