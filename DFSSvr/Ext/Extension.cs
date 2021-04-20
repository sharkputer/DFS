using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DFSSvr
{
    public static class ExtensionClass
    {
        /// <summary>
        /// double -> int
        /// </summary>
        /// <param name="arg"></param>
        /// <returns></returns>
        public static int ToInt(this object arg)
        {
            return arg == null ? 0 : Convert.ToInt32(arg);
        }

        /// <summary>
        /// double -> int
        /// </summary>
        /// <param name="arg"></param>
        /// <returns></returns>
        public static int ToInt(this double? arg)
        {
            return arg == null ? 0 : Convert.ToInt32(arg);
        }

        /// <summary>
        /// string -> int
        /// </summary>
        /// <param name="arg"></param>
        /// <returns></returns>
        public static int ToInt(this string arg)
        {
            return arg == null ? 0 : (arg == "" ? 0 : Convert.ToInt32(arg));
        }

        /// <summary>
        /// string -> double
        /// </summary>
        /// <param name="arg"></param>
        /// <returns></returns>
        public static double ToDouble(this string arg)
        {
            return Convert.ToDouble(arg);
        }

        public static void AddOnUI<T>(this ICollection<T> collection, T item)
        {
            Action<T> addMethod = collection.Add;
            App.Current.Dispatcher.BeginInvoke(addMethod, item);
        }

    }
}
