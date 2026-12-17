namespace DMS.NF.Retrofit
{
    // 改造状态
    public enum RetrofitState
    {
        // 未安装
        None,
        // 已安装
        Installed,
        // 等待安装
        Install,
        // 等待卸载
        Uninstall
    }
}
