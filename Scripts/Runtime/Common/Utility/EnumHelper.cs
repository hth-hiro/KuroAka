using System;
using Unity.Collections.LowLevel.Unsafe;

namespace KuroAka
{
    public static class EnumHelper
    {
        public static int ToInt32<TEnum>(TEnum id) where TEnum : unmanaged, Enum
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (UnsafeUtility.SizeOf<TEnum>() != 4)
            {
                KuLogger.LogError($"{typeof(TEnum).Name}은 32비트(int) 기반이 아닙니다!");
            }
#endif

            return UnsafeUtility.As<TEnum, int>(ref id);
        }
    }
}