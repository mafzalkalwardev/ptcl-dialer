namespace PtclDialer.Core.Dialing;

public static class PkNumber
{
    private static readonly HashSet<string> ShortCodes = new(StringComparer.Ordinal)
    {
        "15", "16", "115", "1122", "130"
    };

    public static DialPlan Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return DialPlan.Invalid("Enter a number.");

        var trimmed = input.Trim();
        var hasPlus = trimmed.StartsWith('+');
        if (trimmed.Any(c => !IsAllowed(c)))
            return DialPlan.Invalid("Use digits only.");

        var digits = new string(trimmed.Where(char.IsDigit).ToArray());
        if (digits.Length == 0)
            return DialPlan.Invalid("Enter a number.");

        var service = new string(trimmed.Where(c => char.IsDigit(c) || c is '*' or '#').ToArray());
        if (!hasPlus && service.IndexOfAny(['*', '#']) >= 0)
            return DialPlan.Valid(service, service, needsInternationalConfirm: false);

        if (!hasPlus && ShortCodes.Contains(digits))
            return DialPlan.Valid(digits, digits, needsInternationalConfirm: false);

        if (!hasPlus && digits.StartsWith("00", StringComparison.Ordinal))
        {
            if (digits.Length < 8)
                return DialPlan.Invalid("That international number is too short.");

            return DialPlan.Valid(digits, digits, needsInternationalConfirm: true);
        }

        if (hasPlus && digits.StartsWith("92", StringComparison.Ordinal))
        {
            var national = digits[2..];
            if (national.StartsWith('0'))
                return DialPlan.Invalid("Drop the trunk 0 after +92.");

            if (national.Length is < 8 or > 11)
                return DialPlan.Invalid("A Pakistani number needs 8 to 11 digits after +92.");

            return DialPlan.Valid("+" + digits, "0" + national, needsInternationalConfirm: false);
        }

        if (hasPlus)
        {
            if (digits.Length < 8)
                return DialPlan.Invalid("That international number is too short.");

            var dial = "00" + digits;
            return DialPlan.Valid(dial, dial, needsInternationalConfirm: true);
        }

        if (digits.StartsWith('0'))
        {
            var national = digits[1..];
            if (national.Length is < 7 or > 11)
                return DialPlan.Invalid("That landline or mobile number looks incomplete.");

            return DialPlan.Valid("+92" + national, digits, needsInternationalConfirm: false);
        }

        return DialPlan.Invalid("Start the number with 0 or +92.");
    }

    private static bool IsAllowed(char c) =>
        char.IsDigit(c) || char.IsWhiteSpace(c) || c is '+' or '-' or '(' or ')' or '.' or '*' or '#';
}
