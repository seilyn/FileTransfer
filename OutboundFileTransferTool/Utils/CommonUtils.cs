using System;
using System.Linq.Expressions;
using System.Reflection;

namespace OutboundFileTransferTool.Utils
{
    public class CommonUtils
    {

        public static string GetMethodInfo<T>(System.Linq.Expressions.Expression<Action<T>> expression)
        {
            /*var unaryExpression = (System.Linq.Expressions.UnaryExpression)expression.Body;
            var methodCallExpression = (System.Linq.Expressions.MethodCallExpression)unaryExpression.Operand;
            var methodInfoExpression = (System.Linq.Expressions.ConstantExpression)methodCallExpression.Arguments.Last();
            var methodInfo = (MemberInfo)methodInfoExpression.Value;
             * */
            var call = (MethodCallExpression)expression.Body;
            return call.Method.Name;
        }

        public static string GetAssemblyVersion()
        {
            string version = null;

            try
            {
                version = string.Format("Ver {0}", Assembly.GetExecutingAssembly().GetName().Version);
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }

            return version;
        }

        public static string CutString(string data, int dataLength, int startIndex, int returnStringLength)
        {
            try
            {
                if (dataLength >= returnStringLength)
                {
                    return data.Substring(startIndex, returnStringLength);
                }
                else
                {
                    Log.Error("입력 데이터 길이보다 출력데이터 요구가 더 큽니다.");
                    return null;
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static string GetAssemblyDescription()
        {
            string description = "Interface";

            try
            {
                Type type = typeof(AssemblyDescriptionAttribute);

                if (AssemblyDescriptionAttribute.IsDefined(Assembly.GetExecutingAssembly(), type))
                {
                    var attribute = (AssemblyDescriptionAttribute)AssemblyDescriptionAttribute.GetCustomAttribute(Assembly.GetExecutingAssembly(), type);

                    if (attribute != null)
                    {
                        description = attribute.Description;
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }

            return description;
        }

        public static bool IsNullOrEmptyOrWhiteSpace(object strData)
        {
            try
            {
                if (strData.Equals(string.Empty) || strData.Equals(" ") || strData.Equals(null))
                {
                    return true;
                }
                else
                {
                    return false;
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex);
                return false;
            }
        }
    }
}
