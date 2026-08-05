namespace 引擎.数据.当前版本;

/// <summary>
/// 当前版本把人物、出入口、城镇入口和可搜索位置都放在DATA人物表中。
/// 地点槽使用固定的占位头像、职业和阵营值；不能按姓名或编号大小猜。
/// </summary>
public static class 当前版本R场景对象规则
{
    public static bool 是地点槽(DATA人物 人物)
    {
        ArgumentNullException.ThrowIfNull(人物);
        return 人物.Army原值 == byte.MaxValue
            && 人物.职业号 == 50
            && 人物.头像号 is 400 or 439;
    }
}
