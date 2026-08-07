using 引擎.数据.当前版本;

namespace 引擎.核心.状态;

public enum 装备槽位
{
    武器,
    防具,
    辅助,
}

public sealed record 装备事务结果(
    游戏状态 状态,
    bool 成功,
    string 说明);

/// <summary>
/// 当前曹操传引擎版本的装备资格、仓库和商店事务。
/// 画面只调用这里，不能自己改人物或背包。
/// </summary>
public static class 当前版本装备与商店规则
{
    public const int 仓库最大格数 = 200;
    public const int 单种物品最大数量 = 255;
    public const int 金钱上限 = 999_999;

    public static 装备槽位? 取得装备槽位(DATA基础物品 物品) =>
        取得物品大类(物品) switch
        {
            0 => 装备槽位.武器,
            1 => 装备槽位.防具,
            2 => 装备槽位.辅助,
            _ => null,
        };

    public static bool 可以装备(
        DATA字段表 数据,
        int 职业号,
        int 物品号)
    {
        if (职业号 < 0 || 职业号 >= 数据.职业详细.Count
            || 物品号 < 0 || 物品号 >= 数据.基础物品.Count)
        {
            return false;
        }

        return 可以装备(数据.职业详细[职业号], 数据.基础物品[物品号]);
    }

    public static bool 可以装备(DATA职业详细 职业, DATA基础物品 物品)
    {
        var 大类 = 取得物品大类(物品);
        if (大类 == 3)
        {
            return false;
        }

        if (大类 is 0 or 1)
        {
            return 物品.类型 < 职业.装备许可.Length
                && 职业.装备许可[物品.类型] != 0;
        }

        var 兵种系 = 详细职业转兵种系(职业.职业号);
        var 限制 = 物品.升级成长;
        var 特效 = 物品.类型参数;
        return 限制 == byte.MaxValue
            || 限制 == 兵种系
            || (限制 == 7 && 兵种系 is 6 or 12)
            || (特效 == 0x3A && 兵种系 is 9 or 10 or 11 or 19)
            || (特效 == 0x31 && 兵种系 != 1);
    }

    public static int 详细职业转兵种系(int 职业号)
    {
        // 原版0x40687C/0x4077D0只读取详细职业号的低BYTE。
        // 0..59每3个职业归并为一系，60..79映射到20..39，
        // 80..255是原版兼容区，统一归并到40而不是越界错误。
        var 原版职业号 = unchecked((byte)职业号);
        return 原版职业号 switch
        {
            <= 59 => 原版职业号 / 3,
            < 80 => 原版职业号 - 40,
            _ => 40,
        };
    }

    public static 装备事务结果 装备仓库物品(
        游戏状态 状态,
        DATA字段表 数据,
        int 人物号,
        Guid 仓库实例ID)
    {
        var 人物位置 = 查找人物位置(状态, 人物号);
        var 仓库 = 状态.背包和金钱.装备实例.ToList();
        var 仓库位置 = 仓库.FindIndex(项 => 项.实例ID == 仓库实例ID);
        if (仓库位置 < 0)
        {
            return new 装备事务结果(状态, false, "仓库里已经没有这件装备。");
        }

        var 新装备 = 仓库[仓库位置];
        var 槽位 = 取得装备槽位(数据.基础物品[新装备.物品号]);
        if (槽位 is null)
        {
            return new 装备事务结果(状态, false, "这件物品不能装备。");
        }

        var 人物 = 状态.队伍与人物.人物[人物位置];
        if (!可以装备(数据, 人物.职业号, 新装备.物品号))
        {
            return new 装备事务结果(状态, false, $"{人物.姓名}的当前职业不能装备这件物品。");
        }

        var 旧装备 = 读取人物槽位(人物, 槽位.Value);
        仓库.RemoveAt(仓库位置);
        if (旧装备.物品号 is int 旧物品号)
        {
            // 先移出新装备再放回旧装备，所以仓库满200格时也能安全交换。
            仓库.Add(new 装备实例状态(
                Guid.NewGuid(),
                旧物品号,
                旧装备.等级,
                旧装备.经验,
                []));
        }

        var 人物列表 = 状态.队伍与人物.人物.ToArray();
        人物列表[人物位置] = 写入人物槽位(
            人物,
            槽位.Value,
            new 装备运行状态(新装备.物品号, 新装备.等级, 新装备.经验));
        return new 装备事务结果(
            状态 with
            {
                队伍与人物 = 状态.队伍与人物 with { 人物 = 人物列表 },
                背包和金钱 = 状态.背包和金钱 with { 装备实例 = 仓库 },
            },
            true,
            $"{人物.姓名}已经装备{数据.基础物品[新装备.物品号].名称}。");
    }

    public static 装备事务结果 卸下装备(
        游戏状态 状态,
        DATA字段表 数据,
        int 人物号,
        装备槽位 槽位)
    {
        var 人物位置 = 查找人物位置(状态, 人物号);
        var 人物 = 状态.队伍与人物.人物[人物位置];
        var 旧装备 = 读取人物槽位(人物, 槽位);
        if (旧装备.物品号 is not int 旧物品号)
        {
            return new 装备事务结果(状态, false, "这个装备槽本来就是空的。");
        }

        if (状态.背包和金钱.装备实例.Count >= 仓库最大格数)
        {
            return new 装备事务结果(状态, false, "装备仓库已经满了，不能直接卸下。");
        }

        var 仓库 = 状态.背包和金钱.装备实例
            .Append(new 装备实例状态(
                Guid.NewGuid(),
                旧物品号,
                旧装备.等级,
                旧装备.经验,
                []))
            .ToArray();
        var 人物列表 = 状态.队伍与人物.人物.ToArray();
        人物列表[人物位置] = 写入人物槽位(
            人物,
            槽位,
            new 装备运行状态(null, 0, 0));
        return new 装备事务结果(
            状态 with
            {
                队伍与人物 = 状态.队伍与人物 with { 人物 = 人物列表 },
                背包和金钱 = 状态.背包和金钱 with { 装备实例 = 仓库 },
            },
            true,
            $"{人物.姓名}已经卸下{数据.基础物品[旧物品号].名称}。");
    }

    public static int 计算买价(DATA基础物品 物品) =>
        checked(物品.价格除以一百 * 100);

    public static int 计算卖价(DATA基础物品 物品, int 等级 = 1)
    {
        if (物品.价格除以一百 == byte.MaxValue)
        {
            return 0;
        }

        var 基础卖价 = checked(物品.价格除以一百 * 75);
        var 大类 = 取得物品大类(物品);
        var 是普通武器护具 = 大类 is 0 or 1 && 物品.宝物图鉴标记 == 0;
        return 是普通武器护具
            ? checked(基础卖价 * Math.Max(1, 等级 + 1) / 2)
            : 基础卖价;
    }

    public static 装备事务结果 买入(
        游戏状态 状态,
        DATA字段表 数据,
        int 商店号,
        int 物品号,
        int 数量)
    {
        if (数量 <= 0)
        {
            return new 装备事务结果(状态, false, "购买数量必须大于零。");
        }

        var 商店 = 数据.商店.SingleOrDefault(项 => 项.商店号 == 商店号);
        if (商店 is null || 物品号 < 0 || 物品号 >= 数据.基础物品.Count)
        {
            return new 装备事务结果(状态, false, "商店或物品编号不存在。");
        }

        var 物品 = 数据.基础物品[物品号];
        var 是装备 = 取得装备槽位(物品) is not null;
        var 在货架 = (是装备 ? 商店.可售装备物品号 : 商店.可售消耗物品号)
            .Contains((byte)物品号);
        if (!在货架)
        {
            return new 装备事务结果(状态, false, "这家商店不出售该物品。");
        }

        var 总价 = checked(计算买价(物品) * 数量);
        if (总价 <= 0 || 状态.背包和金钱.金钱 < 总价)
        {
            return new 装备事务结果(状态, false, "金钱不足。");
        }

        var 背包 = 状态.背包和金钱;
        if (是装备)
        {
            if (背包.装备实例.Count + 数量 > 仓库最大格数)
            {
                return new 装备事务结果(状态, false, "装备仓库放不下这么多装备。");
            }

            var 装备 = 背包.装备实例.ToList();
            for (var i = 0; i < 数量; i += 1)
            {
                装备.Add(new 装备实例状态(Guid.NewGuid(), 物品号, 1, 0, []));
            }

            背包 = 背包 with { 装备实例 = 装备 };
        }
        else
        {
            var 物品表 = 背包.物品.ToList();
            var 位置 = 物品表.FindIndex(项 => 项.物品号 == 物品号);
            var 原数量 = 位置 < 0 ? 0 : 物品表[位置].数量;
            if (原数量 + 数量 > 单种物品最大数量)
            {
                return new 装备事务结果(状态, false, "这种物品最多只能持有255件。");
            }

            if (位置 < 0)
            {
                物品表.Add(new 物品数量状态(物品号, 数量));
            }
            else
            {
                物品表[位置] = 物品表[位置] with { 数量 = 原数量 + 数量 };
            }

            背包 = 背包 with { 物品 = 物品表 };
        }

        return new 装备事务结果(
            状态 with
            {
                背包和金钱 = 背包 with { 金钱 = 背包.金钱 - 总价 },
            },
            true,
            $"已经买入{物品.名称}×{数量}。");
    }

    public static 装备事务结果 卖出装备(
        游戏状态 状态,
        DATA字段表 数据,
        Guid 实例ID)
    {
        var 装备 = 状态.背包和金钱.装备实例.ToList();
        var 位置 = 装备.FindIndex(项 => 项.实例ID == 实例ID);
        if (位置 < 0)
        {
            return new 装备事务结果(状态, false, "仓库里已经没有这件装备。");
        }

        var 实例 = 装备[位置];
        var 物品 = 数据.基础物品[实例.物品号];
        var 价格 = 计算卖价(物品, 实例.等级);
        if (价格 <= 0)
        {
            return new 装备事务结果(状态, false, "这件装备不能出售。");
        }

        装备.RemoveAt(位置);
        var 金钱 = Math.Min(金钱上限, checked(状态.背包和金钱.金钱 + 价格));
        return new 装备事务结果(
            状态 with
            {
                背包和金钱 = 状态.背包和金钱 with
                {
                    金钱 = 金钱,
                    装备实例 = 装备,
                },
            },
            true,
            $"已经卖出{物品.名称}，获得{价格}金钱。");
    }

    public static 装备事务结果 卖出物品(
        游戏状态 状态,
        DATA字段表 数据,
        int 物品号,
        int 数量)
    {
        if (数量 <= 0 || 物品号 < 0 || 物品号 >= 数据.基础物品.Count)
        {
            return new 装备事务结果(状态, false, "出售的物品或数量不正确。");
        }

        var 物品 = 数据.基础物品[物品号];
        var 单价 = 计算卖价(物品);
        var 物品表 = 状态.背包和金钱.物品.ToList();
        var 位置 = 物品表.FindIndex(项 => 项.物品号 == 物品号);
        if (单价 <= 0 || 位置 < 0 || 物品表[位置].数量 < 数量)
        {
            return new 装备事务结果(状态, false, "物品数量不足，或者该物品不能出售。");
        }

        var 剩余 = 物品表[位置].数量 - 数量;
        if (剩余 == 0)
        {
            物品表.RemoveAt(位置);
        }
        else
        {
            物品表[位置] = 物品表[位置] with { 数量 = 剩余 };
        }

        var 收入 = checked(单价 * 数量);
        var 金钱 = Math.Min(金钱上限, checked(状态.背包和金钱.金钱 + 收入));
        return new 装备事务结果(
            状态 with
            {
                背包和金钱 = 状态.背包和金钱 with { 金钱 = 金钱, 物品 = 物品表 },
            },
            true,
            $"已经卖出{物品.名称}×{数量}，获得{收入}金钱。");
    }

    private static int 取得物品大类(DATA基础物品 物品) =>
        物品.类型 switch
        {
            < 20 => 0,
            < 26 => 1,
            < 71 => 2,
            < 89 => 3,
            _ => 物品.类型参数 == byte.MaxValue ? 3 : 2,
        };

    private static int 查找人物位置(游戏状态 状态, int 人物号)
    {
        var 位置 = 状态.队伍与人物.人物
            .Select((人物, 索引) => (人物, 索引))
            .FirstOrDefault(项 => 项.人物.静态人物号 == 人物号)
            .索引;
        if (位置 < 0
            || 位置 >= 状态.队伍与人物.人物.Count
            || 状态.队伍与人物.人物[位置].静态人物号 != 人物号)
        {
            throw new ArgumentOutOfRangeException(nameof(人物号));
        }

        return 位置;
    }

    private static 装备运行状态 读取人物槽位(人物运行状态 人物, 装备槽位 槽位) =>
        槽位 switch
        {
            装备槽位.武器 => 人物.武器,
            装备槽位.防具 => 人物.防具,
            装备槽位.辅助 => 人物.辅助,
            _ => throw new ArgumentOutOfRangeException(nameof(槽位)),
        };

    private static 人物运行状态 写入人物槽位(
        人物运行状态 人物,
        装备槽位 槽位,
        装备运行状态 装备) =>
        槽位 switch
        {
            装备槽位.武器 => 人物 with { 武器 = 装备 },
            装备槽位.防具 => 人物 with { 防具 = 装备 },
            装备槽位.辅助 => 人物 with { 辅助 = 装备 },
            _ => throw new ArgumentOutOfRangeException(nameof(槽位)),
        };
}
