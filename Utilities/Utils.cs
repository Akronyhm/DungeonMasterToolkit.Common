using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace DungeonMasterToolkit.Common.Utilities;

public static class Utils
{
    public static string GetExecutingDirectory()
    {
        var execPath = System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;
        var dir = Path.GetDirectoryName(execPath);
        return dir ?? "";
    }

    public static string CallerName([System.Runtime.CompilerServices.CallerMemberName] string propertyName = "")
    {
        return propertyName;
    }

    public static void ReflectionCopy(object source, object destination, bool copyKeys = true)
    {
        var srcT = source.GetType();
        var dstT = destination.GetType();

        foreach (PropertyInfo dstProp in dstT.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            var srcProp = srcT.GetProperty(dstProp.Name);

            var cp = (srcProp != null);

            if (false == copyKeys)
            {
                cp &= false == dstProp.GetCustomAttributes(false).Any(a => a is System.ComponentModel.DataAnnotations.KeyAttribute);
            }

            if (cp)
            {
                dstProp.SetValue(destination, srcProp.GetValue(source, null), null);
            }
        }
    }
}
