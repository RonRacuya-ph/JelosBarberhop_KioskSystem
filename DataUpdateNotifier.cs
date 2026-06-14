using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JelosBarbershopSystem
{
    internal class DataUpdateNotifier
    {
        public static event Action ServicesUpdated;
        public static event Action ChairsUpdated;
        public static event Action PackagesUpdated;
        public static event Action AddOnsUpdated;
        public static event Action BarbersUpdated;

        public static void NotifyServicesUpdated() => ServicesUpdated?.Invoke();
        public static void NotifyChairsUpdated() => ChairsUpdated?.Invoke();
        public static void NotifyPackagesUpdated() => PackagesUpdated?.Invoke();
        public static void NotifyAddOnsUpdated() => AddOnsUpdated?.Invoke();
        public static void NotifyBarbersUpdated() => BarbersUpdated?.Invoke();
    }
}
