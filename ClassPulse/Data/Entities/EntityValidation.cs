using System;
using System.Runtime.CompilerServices;

namespace At.luki0606.ClassPulse.Data.Entities
{
    internal static class EntityValidation
    {
        public static string RequireTrimmed(
            string? value,
            [CallerArgumentExpression(nameof(value))] string? paramName = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value, paramName);
            return value.Trim();
        }

        public static string? TrimOptional(string? value)
        {
            return value?.Trim();
        }

        public static void ThrowIfEmpty(
            Guid value,
            [CallerArgumentExpression(nameof(value))] string? paramName = null)
        {
            if (value == Guid.Empty)
            {
                throw new ArgumentException("Identifier cannot be empty.", paramName);
            }
        }
    }
}
