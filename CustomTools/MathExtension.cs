using System;

namespace CustomControl
{
    public static class MathExtension
    {
        private static readonly decimal Ln10 = 2.3025850929940456840179914546844m;
        private static readonly decimal Ln2 = 0.69314718055994530941723212145818m;

        public static decimal Pow(decimal x, decimal y)
        {
            if (x == 0m)
            {
                if (y == 0m)
                    throw new ArgumentException("0^0 is undefined.");
                return y > 0m ? 0m : throw new ArgumentException("0 raised to a negative exponent is undefined.");
            }

            if (x < 0m)
            {
                decimal integerPart = Math.Truncate(y);
                if (y != integerPart)
                    throw new ArgumentException("Negative base cannot be raised to a non-integer exponent.");
            }

            long integerExponent = (long)Math.Truncate(y);
            decimal fractionalExponent = y - integerExponent;

            decimal powerInteger = PowerInteger(x, integerExponent);
            if (fractionalExponent == 0m)
                return powerInteger;

            decimal lnX = Ln(x);
            decimal powerFractional = Exp(fractionalExponent * lnX);
            return powerInteger * powerFractional;
        }

        private static decimal PowerInteger(decimal x, long n)
        {
            if (n == 0) return 1m;
            bool isNegative = n < 0;
            long absN = Math.Abs(n);
            decimal result = 1m;

            while (absN > 0)
            {
                if ((absN & 1) == 1)
                    result *= x;
                x *= x;
                absN >>= 1;
            }

            return isNegative ? 1m / result : result;
        }

        private static decimal Ln(decimal x)
        {
            if (x <= 0m)
                throw new ArgumentException("Natural logarithm is only defined for positive numbers.");

            int k = 0;
            decimal m = x;
            while (m >= 1m)
            {
                m /= 10m;
                k++;
            }
            while (m < 0.1m)
            {
                m *= 10m;
                k--;
            }

            decimal t = m - 1m;
            decimal ln_m = 0m;
            decimal term = t;
            int i = 1;

            do
            {
                ln_m += term / i;
                term *= -t;
                i++;
            } while (Math.Abs(term / i) > 1e-28m);

            return ln_m + k * Ln10;
        }

        private static decimal Exp(decimal y)
        {
            int n = (int)Math.Round(y / Ln2);
            decimal r = y - n * Ln2;

            decimal e_r = 1m;
            decimal term = 1m;
            int i = 1;

            do
            {
                term *= r / i;
                e_r += term;
                i++;
            } while (Math.Abs(term) > 1e-28m);

            decimal factor = 1m;
            decimal two = 2m;
            int absN = Math.Abs(n);
            while (absN > 0)
            {
                if ((absN & 1) == 1)
                    factor *= two;
                two *= two;
                absN >>= 1;
            }

            return n >= 0 ? e_r * factor : e_r / factor;
        }

        public static int Pow(int baseNum, int exponent)
        {
            // 处理底数为0的情况
            if (baseNum == 0) return 0;

            // 处理指数为0的情况
            if (exponent == 0) return 1;

            // 处理负指数（返回0或按需求调整）
            if (exponent < 0) return 0;

            // 快速幂算法实现
            int result = 1;
            int currentBase = baseNum;

            while (exponent > 0)
            {
                // 当指数为奇数时，乘入当前基数
                if ((exponent & 1) == 1)
                {
                    // 溢出检查（先检查后运算）
                    if (result > int.MaxValue / currentBase) return int.MaxValue;
                    result *= currentBase;
                }

                // 平方基数（每次指数右移相当于除以2）
                currentBase *= currentBase;

                // 指数右移（相当于除以2）
                exponent >>= 1;
            }

            return result;
        }

        public static decimal SimplePow(decimal baseNum, decimal exponent)
        {
            // 处理底数为0的情况
            if (baseNum == 0) return 0m;

            // 处理指数为0的情况（除0^0外）
            if (exponent == 0) return 1m;

            // 处理负指数
            bool isNegativeExponent = exponent < 0;
            if (isNegativeExponent)
            {
                // 对于decimal类型，负指数需要取倒数，这里简化处理为返回0（根据需求调整）
                return 0m; // 或 throw new ArgumentException("Negative exponent not supported");
            }

            // 快速幂算法实现（适用于整数指数）
            decimal result = 1m;
            decimal currentBase = baseNum;
            decimal integralExponent = decimal.Truncate(exponent);
            decimal fractionalExponent = exponent - integralExponent;

            // 处理整数部分
            while (integralExponent > 0)
            {
                if ((integralExponent % 2) == 1)
                {
                    result *= currentBase;
                }
                currentBase *= currentBase;
                integralExponent /= 2;
            }

            // 处理小数部分（使用牛顿迭代法或泰勒展开）
            if (fractionalExponent != 0)
            {
                // 简单实现：使用自然对数和指数函数（实际开发中需要优化）
                result *= (decimal)Math.Exp((double)fractionalExponent * Math.Log((double)baseNum));
            }

            return result;
        }

        public static int SimplePow10(int exponent)
        {
            int result = 1;
            while (exponent > 0)
            {
                result *= 10;
                exponent -= 1;
            }
            return result;
        }

        public static decimal SimplePow10(decimal exponent)
        {
            decimal result = 1m;
            while (exponent > 0m)
            {
                result *= 10m;
                exponent -= 1m;
            }
            return result;
        }
    }
}
