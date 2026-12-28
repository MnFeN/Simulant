using FFXIV_ACT_Plugin.Logfile;
using System;
using System.Reflection;

namespace Simulant.ACT
{
    internal static class XivPluginInterop
    {
        private static FFXIV_ACT_Plugin.FFXIV_ACT_Plugin _plugin;
        private static volatile ILogOutput _logOutput;

        // 模拟日志和解析日志共用当前解析插件的写入服务，只在切换插件时查找。
        internal static ILogOutput LogOutput => _logOutput;

        internal static FFXIV_ACT_Plugin.FFXIV_ACT_Plugin plugin
        {
            get => _plugin;
            set
            {
                _logOutput = null;
                _plugin = value;
                if (value == null)
                    return;

                var services = typeof(FFXIV_ACT_Plugin.FFXIV_ACT_Plugin)
                    .GetField("_iocContainer", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(value) as IServiceProvider;
                _logOutput = services?.GetService(typeof(ILogOutput)) as ILogOutput;
            }
        }

        private static bool TrySetNetworkTimeOut(int seconds)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var collection = plugin?.GetType().GetField("_dataCollection", flags)?.GetValue(plugin);
            var monitor = collection?.GetType().GetField("_monitor", flags)?.GetValue(collection);
            var field = monitor?.GetType().GetField("<Timeout>k__BackingField", flags);
            field?.SetValue(monitor, seconds);
            return field != null;
        }

        /// <summary>暂停解析插件的自动断流提示。</summary>
        internal static bool TrySuspendNetworkTimeout()
            => TrySetNetworkTimeOut(int.MaxValue);

        /// <summary>将当前解析插件的收包超时阈值设回 MonitorNetwork 的默认值。</summary>
        internal static bool TryRestoreNetworkTimeout()
            => TrySetNetworkTimeOut(60);

        /// <summary>
        /// 获取FFXIV解析插件的区域信息。
        /// </summary>
        /// <param name="ffxiv_plugin"></param>
        /// <returns></returns>
        public static string GetRegion(FFXIV_ACT_Plugin.FFXIV_ACT_Plugin ffxiv_plugin)
        {
            switch (GetLanguageId(ffxiv_plugin))
            {
                case 1:
                case 2:
                case 3:
                case 4:
                    return "intl";
                case 5:
                    return "cn";
                case 6:
                    return "ko";
                default:
                    return null;
            }
        }

        /// <summary>
        /// 直接获取原始的FFXIV解析插件语言ID。
        /// </summary>
        /// <param name="ffxiv_plugin"></param>
        /// <returns></returns>
        public static int GetLanguageId(FFXIV_ACT_Plugin.FFXIV_ACT_Plugin ffxiv_plugin)
        {
            if (ffxiv_plugin == null)
            {
                if (plugin == null)
                    return 0;

                ffxiv_plugin = plugin;
            }

            try
            {
                return (int)ffxiv_plugin.DataRepository.GetSelectedLanguageID();
            }
            catch
            {
                return 0;
            }
        }
    }
}
